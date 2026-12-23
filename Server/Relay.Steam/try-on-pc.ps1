# For the PC on which Valve's agreement was accepted: tries identity and a match over Steam, with Valve's test game 480.
# Steam has to run and be signed in. Double click does not work, so: right click, "Run with PowerShell". Or in a window:
#   powershell -ExecutionPolicy Bypass -File Server\Relay.Steam\try-on-pc.ps1
# It takes one file, steam_api64.dll, out of the SDK in Downloads and builds in a folder of its own. Nothing of Valve's gets into the repo, and no key is needed.
param([string]$Sdk = "", [string]$Work = (Join-Path $env:LOCALAPPDATA "ProjectRelay\steam-try"))
$ErrorActionPreference = "Stop"
$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
if ([IO.Path]::GetFullPath($Work).StartsWith($repo, [StringComparison]::OrdinalIgnoreCase)) { throw "The working folder must be outside the repo." }
if (-not $Sdk) {
    $Sdk = Get-ChildItem (Join-Path $env:USERPROFILE "Downloads") -Filter "steamworks_sdk_165*" | Sort-Object { $_.PSIsContainer } -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $Sdk -or -not (Test-Path $Sdk)) { throw "I do not find steamworks_sdk_165 in Downloads. Say where it is with -Sdk." }
if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { throw "Steam does not run. Start it, sign in, and try again." }

$out = Join-Path $Work "bin"
New-Item -ItemType Directory -Force $out | Out-Null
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

# --artifacts-path: everything that the build makes stays out of the repo as well.
dotnet publish (Join-Path $repo "Server\Relay.Steam\Relay.Steam.Server.csproj") -c Debug "-p:Optimize=true" "-p:SteamSdk=1.65" --artifacts-path (Join-Path $Work "obj") -o $out --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "The build did not work." }

$env:SteamAppId = "480"
$env:SteamGameId = "480"
Push-Location $out
try { & (Join-Path $out "Relay.Steam.Server.exe") "try"; $code = $LASTEXITCODE } finally { Pop-Location }
exit $code
