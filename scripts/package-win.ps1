# Builds the Windows x64 release player and checks that it starts. Run it on the Windows PC:
#   powershell -ExecutionPolicy Bypass -File scripts\package-win.ps1
# Close Unity first, and run scripts\unity-setup.ps1 once before the first build.
# The game goes to artifacts\package-win\Relay.exe, the logs beside it to artifacts\. Exit code 0 means it works.
[CmdletBinding()]
param(
    # Path of Unity.exe, if it is not where Unity Hub puts it.
    [string]$Editor = $env:UNITY_EDITOR,
    # Build only. Do not open the game for a moment to see that it starts.
    [switch]$NoStart
)

. (Join-Path $PSScriptRoot 'unity-setup.ps1') -Editor $Editor -FunctionsOnly

try {
    $version = Get-PinnedVersion
    $unity = Find-Editor $version $Editor
    Assert-ProjectClosed
    if (-not (Test-Path -LiteralPath (Join-Path $Project 'Assets\Relay\Scenes\Boot.unity'))) {
        throw 'There is no Boot scene yet. Run scripts\unity-setup.ps1 first.'
    }

    $artifacts = Join-Path $Root 'artifacts'
    $folder = Join-Path $artifacts 'package-win'
    $exe = Join-Path $folder 'Relay.exe'
    # Start empty, so a file from an older build can never be shipped.
    if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force }
    [void](New-Item -ItemType Directory -Force -Path $folder)

    Write-Host "== build with Unity $version"
    $log = Join-Path $artifacts 'package-win.log'
    $code = Invoke-Unity $unity $log @('-quit', '-executeMethod', 'Relay.Game.Editor.WindowsBuild.BuildRelease', '-relayOutput', $exe)
    $built = (Test-Path -LiteralPath $exe) -and (Select-String -LiteralPath $log -SimpleMatch 'Relay build: OK' -Quiet)
    if ($code -ne 0 -or -not $built) {
        Write-Host "  FAILED: exit code $code"
        Show-LogProblems $log
        throw 'The build did not finish.'
    }
    $size = (Get-ChildItem -LiteralPath $folder -Recurse -File | Measure-Object -Property Length -Sum).Sum
    Write-Host ('  {0} ({1:N0} MB)' -f $exe, ($size / 1MB))

    if (-not $NoStart) {
        Write-Host '== start it (a window opens for a moment)'
        $playerLog = Join-Path $artifacts 'package-win-player.log'
        if (Test-Path -LiteralPath $playerLog) { Remove-Item -LiteralPath $playerLog }
        $code = Invoke-Program $exe @('-relay-smoke-test', '-logFile', $playerLog, '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720') 2
        if ($code -ne 0 -or -not (Select-String -LiteralPath $playerLog -SimpleMatch 'Relay smoke test: OK' -Quiet)) {
            Write-Host "  FAILED: exit code $code"
            Show-LogProblems $playerLog
            throw 'The game was built but did not start cleanly.'
        }
        Write-Host '  it starts'
    }
    Write-Host 'package-win: PASSED'
    exit 0
}
catch {
    Write-Host "package-win: FAILED. $($_.Exception.Message)"
    exit 1
}
