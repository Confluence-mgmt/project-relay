# For the PC on which Valve's agreement was accepted: tries identity and a match over Steam, with Valve's test game 480.
# Steam has to run and be signed in. Right click on this file, "Run with PowerShell". Or in a window:
#   powershell -ExecutionPolicy Bypass -File Server\Relay.Steam\try-on-pc.ps1
# It takes one file, steam_api64.dll, out of the SDK in Downloads and builds in a folder of its own. Nothing of Valve's gets into the repo, and no key is needed.
# For the PowerShell 5.1 of Windows. What it says is also in last-run.txt in the working folder.
param([string]$Sdk = "", [string]$Work = (Join-Path $env:LOCALAPPDATA "ProjectRelay\steam-try"), [switch]$NoWait)
$ErrorActionPreference = "Stop"
$log = Join-Path $Work "last-run.txt"
$code = 1
$before = @{ SteamAppId = $env:SteamAppId; SteamGameId = $env:SteamGameId }

function Say([string]$text) {
    Write-Host $text
    if (Test-Path $Work) { Add-Content -Path $log -Value $text -Encoding UTF8 }
}

# Runs a program and shows and keeps all that it says. With "Stop" the old PowerShell takes the first line on the error output for the end.
function Run([scriptblock]$what) {
    $ErrorActionPreference = "Continue"
    & $what 2>&1 | ForEach-Object { Say "$_" }
}

try {
    $repo = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
    if ([IO.Path]::GetFullPath($Work).StartsWith($repo, [StringComparison]::OrdinalIgnoreCase)) { throw "The working folder must be outside the repo." }
    $out = Join-Path $Work "bin"
    New-Item -ItemType Directory -Force $out | Out-Null
    Set-Content -Path $log -Value "$(Get-Date -Format s)" -Encoding UTF8

    Say "This tries our game with Steam. It takes about five minutes, and you do not have to do anything."
    Say "- It downloads the package Steamworks.NET.AnyCPU 2026.165.3 from nuget.org. That one carries Valve's library, for which you have accepted Valve's agreement."
    Say "- For some minutes your friends may see on Steam that you play 'Spacewar'. That is Valve's test game."
    Say "- Everything goes into $Work, and nothing into the repo."
    Say ""

    if (-not $Sdk) {
        $Sdk = Get-ChildItem (Join-Path $env:USERPROFILE "Downloads") -Filter "steamworks_sdk_165*" -ErrorAction SilentlyContinue | Sort-Object { $_.PSIsContainer } -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $Sdk -or -not (Test-Path $Sdk)) { throw "I do not find steamworks_sdk_165 in Downloads. Say where it is with -Sdk." }
    if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { throw "Steam does not run. Start it, sign in, and try again." }
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw "The .NET SDK 10 is not installed. It is at https://dotnet.microsoft.com/download" }

    $library = "redistributable_bin/win64/steam_api64.dll"
    $target = Join-Path $out "steam_api64.dll"
    if (Test-Path $Sdk -PathType Leaf) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [IO.Compression.ZipFile]::OpenRead($Sdk)
        try {
            $entry = $zip.Entries | Where-Object { $_.FullName.Replace("\", "/").EndsWith($library) } | Select-Object -First 1
            if (-not $entry) { throw "There is no $library in $Sdk." }
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
        } finally { $zip.Dispose() }
    } else {
        $found = Get-ChildItem $Sdk -Recurse -Filter "steam_api64.dll" | Where-Object { $_.FullName.Replace("\", "/").EndsWith($library) } | Select-Object -First 1
        if (-not $found) { throw "There is no $library in $Sdk." }
        Copy-Item $found.FullName $target -Force
    }

    Say "Building..."
    # --artifacts-path: everything that the build makes stays out of the repo as well.
    Run { dotnet publish (Join-Path $repo "Server/Relay.Steam/Relay.Steam.Server.csproj") -c Debug "-p:Optimize=true" "-p:SteamSdk=1.65" --artifacts-path (Join-Path $Work "obj") -o $out --nologo -v quiet }
    if ($LASTEXITCODE -ne 0) { throw "The build did not work." }

    Say "Trying..."
    $env:SteamAppId = "480"
    $env:SteamGameId = "480"
    Push-Location $out
    try { Run { & (Join-Path $out "Relay.Steam.Server.exe") "try" } } finally { Pop-Location }
    $code = $LASTEXITCODE
} catch {
    Say "STOPPED: $($_.Exception.Message)"
    $code = 1
} finally {
    # Null takes it away again.
    $env:SteamAppId = $before.SteamAppId
    $env:SteamGameId = $before.SteamGameId
}
Say ""
Say "Ended with code $code. 0 means that all went well. The same text is in $log"
if (-not $NoWait) { Read-Host "Press Enter to close" | Out-Null }
exit $code
