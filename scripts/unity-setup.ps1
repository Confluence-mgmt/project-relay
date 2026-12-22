# Sets up the Unity project and tests it, without opening the editor window. Run it on the Windows PC:
#   powershell -ExecutionPolicy Bypass -File scripts\unity-setup.ps1
# Close Unity first. The first run imports every package and can take many minutes. Safe to run again.
# Results and logs go to artifacts\unity\. The exit code is 0 only if everything passed.
[CmdletBinding()]
param(
    # Path of Unity.exe, if it is not where Unity Hub puts it.
    [string]$Editor = $env:UNITY_EDITOR,
    # Only load the functions below. scripts\package-win.ps1 does this.
    [switch]$FunctionsOnly
)

Set-StrictMode -Version 2.0
$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root 'Game'

function Get-PinnedVersion {
    $file = Join-Path $Project 'ProjectSettings\ProjectVersion.txt'
    if (-not (Test-Path -LiteralPath $file)) { throw "$file is missing." }
    $found = [regex]::Match([IO.File]::ReadAllText($file), 'm_EditorVersion:\s*(\S+)')
    if (-not $found.Success) { throw "$file names no editor version." }
    # The same number is fixed in RelaySetup.cs. Opening the project in another Unity rewrites only the text file.
    $code = [IO.File]::ReadAllText((Join-Path $Project 'Assets\Relay\Editor\RelaySetup.cs'))
    $pinned = [regex]::Match($code, 'PinnedEditor = "([^"]+)"').Groups[1].Value
    if ($found.Groups[1].Value -ne $pinned) {
        throw "ProjectVersion.txt says $($found.Groups[1].Value) but the project is pinned to $pinned. Was it opened in another Unity? Undo the changes in Game\ProjectSettings with git, then run this again."
    }
    return $pinned
}

function Get-EditorVersion([string]$Exe) {
    $pattern = '\d+\.\d+\.\d+[abfp]\d+'
    $found = [regex]::Match([string](Get-Item -LiteralPath $Exe).VersionInfo.ProductVersion, $pattern)
    if ($found.Success) { return $found.Value }
    # Not in the file details, so ask the editor itself. "-version" prints it and closes.
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $Exe
    $info.Arguments = '-version'
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $process = [Diagnostics.Process]::Start($info)
    $text = $process.StandardOutput.ReadToEnd()
    $process.WaitForExit()
    return [regex]::Match($text, $pattern).Value
}

function Find-Editor([string]$Version, [string]$Given) {
    if ($Given) {
        if (-not (Test-Path -LiteralPath $Given -PathType Leaf)) { throw "There is no Unity.exe at $Given." }
        $places = @($Given)
    }
    else {
        $places = @()
        if ($env:ProgramFiles) {
            $places += Join-Path $env:ProgramFiles "Unity\Hub\Editor\$Version\Editor\Unity.exe"
            $places += Join-Path $env:ProgramFiles "Unity $Version\Editor\Unity.exe"
            $places += Join-Path $env:ProgramFiles 'Unity\Editor\Unity.exe'
        }
        # Unity Hub writes the other install folder here, if one was chosen.
        if ($env:APPDATA) {
            $hub = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
            if (Test-Path -LiteralPath $hub) {
                $folder = [IO.File]::ReadAllText($hub).Trim().Trim('"').Replace('\\', '\')
                if ($folder) { $places += [IO.Path]::Combine($folder, $Version, 'Editor\Unity.exe') }
            }
        }
    }
    $others = @()
    foreach ($place in $places) {
        if (-not (Test-Path -LiteralPath $place -PathType Leaf)) { continue }
        $actual = Get-EditorVersion $place
        if ($actual -eq $Version) { return $place }
        $others += "  $place is version '$actual'"
    }
    $message = "Unity $Version was not found. No other version will do."
    if ($others) { $message += "`n" + ($others -join "`n") }
    else { $message += "`nLooked at:`n  " + ($places -join "`n  ") }
    throw "$message`nInstall it with Unity Hub, or pass -Editor `"<path>\Unity.exe`"."
}

function Assert-ProjectClosed {
    $lock = Join-Path $Project 'Temp\UnityLockfile'
    if (-not (Test-Path -LiteralPath $lock)) { return }
    # An open editor holds this file. After a crash it is left behind, but nothing holds it.
    try { [IO.File]::Open($lock, 'Open', 'ReadWrite', 'None').Dispose() }
    catch { throw 'The project is open in Unity. Close Unity, then run this again.' }
}

# Unity compiles an assembly with only the references its own .asmdef lists. It does not look through them to the next
# one, but .NET does, so a missing one is easy to overlook until Unity refuses to compile. Finding it here takes a second.
function Assert-AssemblyReferences {
    $assemblies = @()
    foreach ($folder in 'Assets', 'Packages') {
        foreach ($file in Get-ChildItem -LiteralPath (Join-Path $Project $folder) -Recurse -File -Filter '*.asmdef') {
            $json = [IO.File]::ReadAllText($file.FullName) | ConvertFrom-Json
            $assemblies += New-Object PSObject -Property @{ Name = $json.name; References = @($json.references); Folder = $file.DirectoryName }
        }
    }
    # Longest name first, so that Relay.Game.Editor is not taken for Relay.Game.
    $names = @($assemblies | ForEach-Object { $_.Name } | Sort-Object -Property Length -Descending)
    $missing = @()
    foreach ($assembly in $assemblies) {
        foreach ($file in Get-ChildItem -LiteralPath $assembly.Folder -Recurse -File -Filter '*.cs') {
            foreach ($using in [regex]::Matches([IO.File]::ReadAllText($file.FullName), '(?m)^\s*using\s+(?:static\s+|\w+\s*=\s*)?([\w.]+)\s*;')) {
                $space = $using.Groups[1].Value
                $needed = $names | Where-Object { $space -eq $_ -or $space.StartsWith("$_.") } | Select-Object -First 1
                if ($space.StartsWith('UnityEngine.Rendering.Universal')) { $needed = 'Unity.RenderPipelines.Universal.Runtime' }
                if ($needed -and $needed -ne $assembly.Name -and $assembly.References -notcontains $needed) {
                    $missing += "  $($assembly.Name).asmdef must list $needed ($($file.Name) uses it)"
                }
            }
        }
    }
    if ($missing) { throw "Assembly references are missing:`n" + (($missing | Select-Object -Unique) -join "`n") }
}

# True only if the log exists and has this text. A program can end with exit code 0 and leave no log.
function Test-Log([string]$Log, [string]$Text) {
    return (Test-Path -LiteralPath $Log) -and [bool](Select-String -LiteralPath $Log -SimpleMatch $Text -Quiet)
}

function Format-Argument([string]$Text) {
    if ($Text -match '[\s"]') { return '"' + $Text.Replace('"', '\"') + '"' }
    return $Text
}

# Runs a program and gives back its exit code. Start-Process is not used: Windows PowerShell 5.1 does not quote
# arguments that contain spaces, and its -Wait also waits for helpers that Unity leaves running.
function Invoke-Program([string]$Exe, [string[]]$Arguments, [int]$TimeoutMinutes) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $Exe
    $info.Arguments = (@($Arguments | ForEach-Object { Format-Argument $_ }) -join ' ')
    $info.WorkingDirectory = $Root
    $info.UseShellExecute = $false
    $process = [Diagnostics.Process]::Start($info)
    if (-not $process.WaitForExit($TimeoutMinutes * 60000)) {
        $process.Kill()
        throw "$(Split-Path -Leaf $Exe) did not finish in $TimeoutMinutes minutes and was stopped."
    }
    return $process.ExitCode
}

function Invoke-Unity([string]$Exe, [string]$Log, [string[]]$Arguments) {
    if (Test-Path -LiteralPath $Log) { Remove-Item -LiteralPath $Log }
    $all = @('-batchmode', '-projectPath', $Project, '-buildTarget', 'win64', '-logFile', $Log) + $Arguments
    return Invoke-Program $Exe $all 90
}

function Show-LogProblems([string]$Log) {
    if (-not (Test-Path -LiteralPath $Log)) { Write-Host "  No log was written at $Log"; return }
    $problem = 'error CS\d+|Exception:|BuildFailedException|^Error|Aborting batchmode|No valid Unity Editor license|another Unity instance|An error occurred while resolving packages'
    $lines = @(Get-Content -LiteralPath $Log -Encoding UTF8 | Where-Object { $_ -match $problem } | Select-Object -Unique -First 25)
    if ($lines.Count -eq 0) { $lines = @(Get-Content -LiteralPath $Log -Encoding UTF8 -Tail 25) }
    $lines | ForEach-Object { Write-Host "  $_" }
    if ($lines -match 'license') { Write-Host '  Open Unity Hub, sign in and activate the free Personal license. Then run this again.' }
    Write-Host "  Full log: $Log"
}

# Runs one kind of test. Gives back $true only if at least one ran and all passed.
function Invoke-Tests([string]$Exe, [string]$Platform, [string]$Out) {
    Write-Host "== $Platform tests"
    $results = Join-Path $Out "$Platform-results.xml"
    $log = Join-Path $Out "$Platform.log"
    if (Test-Path -LiteralPath $results) { Remove-Item -LiteralPath $results }
    # No -quit here: the test runner closes the editor itself, and -quit would stop it too early.
    $code = Invoke-Unity $Exe $log @('-runTests', '-testPlatform', $Platform, '-testResults', $results)
    if (-not (Test-Path -LiteralPath $results)) {
        Write-Host "  FAILED: no results, exit code $code"
        Show-LogProblems $log
        return $false
    }
    $xml = New-Object Xml.XmlDocument
    $xml.Load($results)
    $run = $xml.DocumentElement
    $total = [int]$run.GetAttribute('total')
    $passed = [int]$run.GetAttribute('passed')
    Write-Host "  $passed of $total passed, exit code $code"
    foreach ($case in $xml.SelectNodes('//test-case[@result!="Passed"]')) {
        Write-Host "  $($case.GetAttribute('result')): $($case.GetAttribute('fullname'))"
        $message = $case.SelectSingleNode('failure/message')
        if ($message) { Write-Host "    $($message.InnerText.Trim())" }
    }
    return ($code -eq 0 -and $total -gt 0 -and $passed -eq $total)
}

if ($FunctionsOnly) { return }

try {
    $version = Get-PinnedVersion
    $unity = Find-Editor $version $Editor
    Assert-ProjectClosed
    Assert-AssemblyReferences
    $out = Join-Path $Root 'artifacts\unity'
    [void](New-Item -ItemType Directory -Force -Path $out)
    Write-Host "Unity $version at $unity"

    Write-Host '== setup (the first time this imports everything, so give it a while)'
    $log = Join-Path $out 'setup.log'
    $code = Invoke-Unity $unity $log @('-quit', '-executeMethod', 'Relay.Game.Editor.RelaySetup.Run')
    if ($code -ne 0 -or -not (Test-Log $log 'Relay setup: OK')) {
        Write-Host "  FAILED: exit code $code"
        Show-LogProblems $log
        throw 'Setup did not finish, so the tests were not run.'
    }
    Write-Host '  done'

    # Both kinds run even if the first one fails, so one run shows everything.
    $edit = Invoke-Tests $unity 'EditMode' $out
    $play = Invoke-Tests $unity 'PlayMode' $out
    if (-not ($edit -and $play)) { throw "Tests failed. Results and logs are in $out" }
    Write-Host 'unity-setup: PASSED'
    exit 0
}
catch {
    Write-Host "unity-setup: FAILED. $($_.Exception.Message)"
    exit 1
}
