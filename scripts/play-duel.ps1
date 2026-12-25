# Play the duel on this PC: a server and two game windows side by side, blue on the left and red on the right.
# Double-click scripts\play-duel.cmd, or run:
#   powershell -ExecutionPolicy Bypass -File scripts\play-duel.ps1
#   powershell -ExecutionPolicy Bypass -File scripts\play-duel.ps1 -Bot      one window, and a bot plays red
# The first run builds the game, which takes some minutes and needs Unity closed. After that only when something changed.
# Close a game window or this one to stop: everything ends together, and nothing stays behind. Starting it a second time ends
# the first duel and begins a new one. Press Enter in both windows after a match to play again: a new server is always ready.
[CmdletBinding()]
param(
    # Play against the bot.
    [switch]$Bot,
    # A whole match in one window, with minions, gates and camps, instead of a duel. scripts\play-match.cmd uses it.
    [switch]$WholeMatch,
    # Who plays the other five heroes of a whole match. With 'none', or a server that has no bots yet, they stand still.
    [ValidateSet('beginner', 'regular', 'strong', 'none')]
    [string]$Bots = 'beginner',
    # Whom you play in a whole match. Each has a place where he is at home: Jinwoo or Vex above, Braum in the jungle, Kite, Sable or Mira below.
    [ValidateSet('jinwoo', 'braum', 'kite', 'sable', 'vex', 'mira')]
    [string]$Hero = 'jinwoo',
    # What the others call you. Up to 16 letters.
    [string]$Name = '',
    # Build the game again even if nothing seems to have changed.
    [switch]$Rebuild,
    # Build what is needed, see that the game starts, and stop.
    [switch]$BuildOnly,
    # Dragon Kick from 01:30 on, as in a real match. Without this it works from the start.
    [switch]$RealKit,
    # Also shows how well the own hero was guessed. Only for us who build it.
    [switch]$Test,
    # Do not wait for Enter after a problem.
    [switch]$NoPause,
    [ValidateRange(1024, 65535)]
    [int]$Port = 47600,
    # Path of Unity.exe, if it is not where Unity Hub puts it.
    [string]$Editor = $env:UNITY_EDITOR
)

$PortIsGiven = $PSBoundParameters.ContainsKey('Port') # Asked now: the next line brings parameters of its own.
. (Join-Path $PSScriptRoot 'unity-setup.ps1') -Editor $Editor -FunctionsOnly

$Artifacts = Join-Path $Root 'artifacts'
$GameFolder = Join-Path $Artifacts 'duel-win'
$Game = Join-Path $GameFolder 'Relay.exe'
$Stamp = Join-Path $Artifacts 'duel-win.built'
$Started = New-Object Collections.ArrayList

# Windows ends everything in this group when the script ends, also when its window is closed or it is killed. Nothing else on
# this PC is ever in it.
$Group = [IntPtr]::Zero
$GroupCode = @'
using System;
using System.Runtime.InteropServices;

public static class RelayGroup
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Basic
    {
        public long PerProcessUserTimeLimit, PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize, MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass, SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Extended
    {
        public Basic BasicLimitInformation;
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
        public UIntPtr ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemoryUsed, PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateJobObjectW(IntPtr attributes, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr job, int kind, ref Extended information, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    public static IntPtr Create()
    {
        IntPtr job = CreateJobObjectW(IntPtr.Zero, null);
        if (job == IntPtr.Zero) return job;
        Extended limits = new Extended();
        // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE, and BREAKAWAY_OK so that a tool that insists on a group of its own still starts.
        limits.BasicLimitInformation.LimitFlags = 0x2000 | 0x0800;
        // 9 is JobObjectExtendedLimitInformation.
        return SetInformationJobObject(job, 9, ref limits, Marshal.SizeOf(typeof(Extended))) ? job : IntPtr.Zero;
    }

    public static bool Add(IntPtr job, IntPtr process) { return AssignProcessToJobObject(job, process); }
}
'@

# What this run has started, for the next start: "number|start time|name" on each line. The start time is there because
# Windows uses the numbers again.
$RunFile = Join-Path $Artifacts "duel-run-$PID.txt"

function Register-Program([Diagnostics.Process]$Process) {
    [void]$Started.Add($Process)
    try {
        if ($Group -ne [IntPtr]::Zero) { [void][RelayGroup]::Add($Group, $Process.Handle) }
        $line = '{0}|{1}|{2}' -f $Process.Id, $Process.StartTime.ToUniversalTime().Ticks, $Process.ProcessName
        [IO.File]::AppendAllText($RunFile, $line + [Environment]::NewLine)
    }
    catch {
        # It may be over already. Any other reason is a real problem.
        if (-not $Process.HasExited) { throw }
    }
}

function Stop-Program([Diagnostics.Process]$Process) {
    try {
        if ($Process.HasExited) { return }
        $Process.Kill()
        [void]$Process.WaitForExit(5000)
    }
    catch { }
}

# Ends what an earlier run of this script left behind, or a duel that still runs. Never anything that is not in its list with
# the same number, name and start time, give or take a second.
function Stop-EarlierRuns {
    foreach ($file in @(Get-ChildItem -LiteralPath $Artifacts -Filter 'duel-run-*.txt' -File)) {
        $old = @()
        foreach ($line in [IO.File]::ReadAllLines($file.FullName)) {
            # A PC that lost power can leave half a line.
            if ($line -notmatch '^(\d{1,9})\|(\d{1,18})\|(.+)$') { continue }
            $number, $time, $name = [int]$Matches[1], [long]$Matches[2], $Matches[3]
            $process = Get-Process -Id $number -ErrorAction SilentlyContinue
            if (-not $process) { continue }
            # While the handle is held, Windows cannot give the number to another program between this look and the end.
            try { $null = $process.Handle; $isOurs = $process.ProcessName -eq $name -and [Math]::Abs($process.StartTime.ToUniversalTime().Ticks - $time) -lt 10000000 }
            catch { $isOurs = $false }
            if ($isOurs) { $old += $process }
        }
        if ($old.Count -gt 0) { Write-Host '== end the duel from before' }
        # The windows first: an earlier script that still runs then knows that it is over, and starts no new server.
        foreach ($process in @($old | Where-Object { $_.ProcessName -eq 'Relay' })) { Stop-Program $process }
        foreach ($process in @($old | Where-Object { $_.ProcessName -ne 'Relay' })) { Stop-Program $process }
        Remove-Item -LiteralPath $file.FullName -ErrorAction SilentlyContinue
    }
}

# Instead of the one in unity-setup.ps1: a build ends with this window too, or Unity would go on unseen and hold the project.
function Invoke-Program([string]$Exe, [string[]]$Arguments, [int]$TimeoutMinutes) {
    $process = Start-Program $Exe $Arguments
    if (-not $process.WaitForExit($TimeoutMinutes * 60000)) {
        Stop-Program $process
        throw "$(Split-Path -Leaf $Exe) did not finish in $TimeoutMinutes minutes and was stopped."
    }
    return $process.ExitCode
}

function Find-Dotnet {
    $places = @()
    $known = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($known) { $places += $known.Path }
    foreach ($folder in $env:ProgramFiles, $env:LOCALAPPDATA, $env:USERPROFILE) {
        if (-not $folder) { continue }
        $places += Join-Path $folder 'dotnet\dotnet.exe'
        $places += Join-Path $folder 'Microsoft\dotnet\dotnet.exe'
        $places += Join-Path $folder '.dotnet\dotnet.exe'
    }
    foreach ($place in $places) {
        if ((Test-Path -LiteralPath $place -PathType Leaf) -and ((& $place --list-sdks) -match '^10\.')) { return $place }
    }
    return $null
}

# True when a file of the game is newer than the last build. The .meta files do not count: Unity writes them itself.
function Test-GameIsOld {
    if (-not (Test-Path -LiteralPath $Game) -or -not (Test-Path -LiteralPath $Stamp)) { return $true }
    $built = (Get-Item -LiteralPath $Stamp).LastWriteTimeUtc
    foreach ($folder in 'Assets', 'Packages') {
        $newer = Get-ChildItem -LiteralPath (Join-Path $Project $folder) -Recurse -File |
            Where-Object { $_.Extension -ne '.meta' -and $_.LastWriteTimeUtc -gt $built } | Select-Object -First 1
        if ($newer) { return $true }
    }
    return $false
}

function Build-Game {
    $version = Get-PinnedVersion
    $unity = Find-Editor $version $Editor
    Assert-ProjectClosed
    Assert-AssemblyReferences
    Write-Host "== build the game with Unity $version (some minutes, longer the first time)"
    # Start empty, and without the stamp, so a build that fails is never taken for a good one.
    if (Test-Path -LiteralPath $Stamp) { Remove-Item -LiteralPath $Stamp }
    if (Test-Path -LiteralPath $GameFolder) { Remove-Item -LiteralPath $GameFolder -Recurse -Force }
    [void](New-Item -ItemType Directory -Force -Path $GameFolder)
    $log = Join-Path $Artifacts 'duel-win.log'
    $code = Invoke-Unity $unity $log @('-quit', '-executeMethod', 'Relay.Game.Editor.WindowsBuild.BuildDuel', '-relayOutput', $Game)
    if ($code -ne 0 -or -not (Test-Path -LiteralPath $Game) -or -not (Test-Log $log 'Relay build: OK')) {
        Write-Host "  FAILED: exit code $code"
        Show-LogProblems $log
        throw 'The game could not be built.'
    }
    [IO.File]::WriteAllText($Stamp, 'The game in duel-win was built when this file was written.')
    Write-Host "  $Game"
}

# Starts a program and gives it back at once. It ends when this script ends, however that happens, see $Group. With -Tied it also
# sees to that itself: the server and the bot watch their input, which Windows closes together with this window.
function Start-Program([string]$Exe, [string[]]$Arguments, [switch]$Tied) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $Exe
    if ($Tied) { $Arguments += '--child' }
    $info.Arguments = (@($Arguments | ForEach-Object { Format-Argument $_ }) -join ' ')
    $info.WorkingDirectory = $Root
    $info.UseShellExecute = $false
    $info.RedirectStandardInput = [bool]$Tied
    $process = [Diagnostics.Process]::Start($info)
    Register-Program $process
    return $process
}

# Whether this server has an option. It is asked with one that no server has: then it names all of its own and stops.
function Test-ServerKnows([string]$Option) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $serverExe
    $info.Arguments = (@(@($serverStartsWith) + '--which-options' | ForEach-Object { Format-Argument $_ }) -join ' ')
    $info.UseShellExecute = $false
    $info.RedirectStandardError = $true
    $process = [Diagnostics.Process]::Start($info)
    $said = $process.StandardError.ReadToEnd()
    $process.WaitForExit()
    return $said -match ([regex]::Escape($Option) + '\b')
}

function Start-Window([int]$Seat, [string]$Log, [string]$Place, [int]$Width, [int]$Height) {
    $called = @()
    if ($Name) { $called = @('-relay-name', $Name) }
    if ($Test) { $called += '-relay-test' }
    return Start-Program $Game ($called + @('-relay-seat', "$Seat", '-relay-port', "$Port", '-relay-place', $Place, '-relay-kit', $kit, '-relay-map', $map,
        '-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height",
        '-logFile', (Join-Path $Artifacts "duel-$Log.log")))
}

function Test-PortTaken {
    $open = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveUdpListeners()
    return [bool](@($open | Where-Object { $_.Port -eq $Port }).Count)
}

# Some other program may have the usual port. Then the next free one does as well. One that was asked for is not changed.
function Select-Port([bool]$IsAskedFor) {
    if (-not (Test-PortTaken)) { return }
    if ($IsAskedFor) { throw "Port $Port is in use by another program. Leave out -Port and a free one is found." }
    $first = $Port
    for ($script:Port = $first + 1; $script:Port -le $first + 50; $script:Port++) {
        if (-not (Test-PortTaken)) { return }
    }
    throw "The ports $first to $($first + 50) are all in use."
}

$failed = $false
try {
    if ($Bot -and $WholeMatch) { throw 'The bot of -Bot only knows the duel.' }
    [void](New-Item -ItemType Directory -Force -Path $Artifacts)
    Stop-EarlierRuns
    try {
        Add-Type -TypeDefinition $GroupCode
        $Group = [RelayGroup]::Create()
    }
    catch { }
    if ($Group -eq [IntPtr]::Zero) { Write-Host '  Windows gave no program group. Stop by closing a game window, not this one.' }

    # The server is built here with the .NET 10 SDK. On a PC without it, a ready-made one in artifacts\duel-server is used.
    # It carries its own .NET. If it is older or newer than the game, joining is refused and the window says why.
    $dotnet = Find-Dotnet
    $ready = Join-Path $Artifacts 'duel-server'
    if ($dotnet) {
        $part = 'Relay.Server'
        if ($Bot) { $part = 'Relay.Tools' }
        $source = Join-Path (Join-Path $Root 'Server') 'Relay.Server'
        if ($Bot) { $source = Join-Path (Join-Path $Root 'Tools') 'Relay.Tools' }
        Write-Host '== build the server'
        # Without the last two .NET leaves helpers running for the next build.
        $code = Invoke-Program $dotnet @('build', $source, '-c', 'Debug', '--nologo', '-v', 'quiet', '-clp:ErrorsOnly', '-nodeReuse:false', '-p:UseSharedCompilation=false') 15
        if ($code -ne 0) { throw "$part could not be built. The errors are above." }
        # The tools have the server beside them.
        $output = [IO.Path]::Combine($source, 'bin', 'Debug', 'net10.0')
        $serverStartsWith = @(Join-Path $output 'Relay.Server.dll')
        $botStartsWith = @(Join-Path $output 'Relay.Tools.dll')
        $serverExe = $dotnet
        $botExe = $dotnet
    }
    elseif (Test-Path -LiteralPath (Join-Path $ready 'Relay.Server.exe') -PathType Leaf) {
        Write-Host '== use the ready-made server'
        $serverStartsWith = @()
        $botStartsWith = @()
        $serverExe = Join-Path $ready 'Relay.Server.exe'
        $botExe = Join-Path $ready 'Relay.Tools.exe'
    }
    else {
        throw 'The .NET 10 SDK was not found. The server needs it. Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this again.'
    }

    if ($Rebuild -or (Test-GameIsOld)) { Build-Game }

    if ($BuildOnly) {
        Write-Host '== start the game for a moment'
        $log = Join-Path $Artifacts 'duel-smoke.log'
        if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log }
        $code = Invoke-Program $Game @('-relay-smoke-test', '-logFile', $log, '-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720') 2
        if ($code -ne 0 -or -not (Test-Log $log 'Relay smoke test: OK')) {
            Show-LogProblems $log
            throw 'The game was built but did not start cleanly.'
        }
        Write-Host 'play-duel: BUILT'
    }
    else {
        # For the server and for the windows: both get this one, so they cannot play by different rules.
        $kit = 'practice'
        if ($RealKit) { $kit = 'real' }
        # The same goes for the map. A match begins with one player: the bots have the other seats.
        $map = 'duel'
        $players = '2'
        if ($WholeMatch) { $map = 'full'; $players = '1' }
        $botOptions = @()
        if ($WholeMatch -and $Bots -ne 'none') {
            if (Test-ServerKnows '--bots') { $botOptions = @('--bots', $Bots) }
            else { Write-Host '== this server has no bots yet, so the other five heroes stand still' }
        }
        # The same three for both teams, and the seat of whoever was chosen. The server tells the window who is who.
        $lineUp = @('jinwoo', 'braum', 'kite')
        if ($Hero -in 'sable', 'mira') { $lineUp[2] = $Hero.ToLowerInvariant() }
        if ($Hero -eq 'vex') { $lineUp[0] = 'vex' }
        $seat = 0
        if ($WholeMatch) {
            $botOptions += @('--heroes', ($lineUp -join ','))
            $seat = [Array]::IndexOf($lineUp, $Hero.ToLowerInvariant())
        }
        $replay = Join-Path $Artifacts 'duel-play.replay'
        $windows = @()
        $serverProcess = $null
        $botProcess = $null

        Write-Host ''
        Write-Host '  Right click: move or attack     S: stop     H: hold     Q W E R: cast toward the cursor'
        if ($WholeMatch) { Write-Host '  B: go home, five seconds without moving or being hit. A click on the small map walks there. Tab: all six. The first waves meet after about 15 seconds.' }
        else { Write-Host '  Blue starts on the far left and red on the far right. Walk to the middle to meet.' }
        Write-Host '  Close a game window or this one to stop. All of it ends together.'
        Write-Host ''

        Select-Port $PortIsGiven
        $wasUp = $false
        $botStart = [DateTime]::MinValue
        while ($true) {
            # First of all, so that no new server starts when it is over. A window that crashed ends it too.
            if (@($windows | Where-Object { $_.HasExited }).Count -gt 0) { break }

            # One server plays one match. When it is done the next one is started, for whoever wants to play again.
            if ($null -eq $serverProcess -or $serverProcess.HasExited) {
                if ($null -ne $serverProcess -and -not $wasUp) { throw 'The server stopped before anyone could join. What it said is above.' }
                if ($null -ne $botProcess) { Stop-Program $botProcess }
                $botProcess = $null
                $wasUp = $false
                $seed = Get-Random -Minimum 1 -Maximum 1000000
                $serverProcess = Start-Program $serverExe ($serverStartsWith + @('--port', "$Port", '--kit', $kit, '--map', $map, '--players', $players, '--seed', "$seed", '--replay', $replay) + $botOptions) -Tied
            }
            if (-not $wasUp) { $wasUp = Test-PortTaken }

            # The bot does not wait long for a server, so it comes when the server listens. If it gave up all the same, it tries
            # again. After a match it is done, and the next server gets the next one.
            $botIsNeeded = $Bot -and $wasUp -and ($null -eq $botProcess -or ($botProcess.HasExited -and $botProcess.ExitCode -ne 0))
            if ($botIsNeeded -and ((Get-Date) - $botStart).TotalSeconds -ge 2) {
                $botStart = Get-Date
                $botProcess = Start-Program $botExe ($botStartsWith + @('duel-client', "$Port", '1', '3', "$seed")) -Tied
            }

            # The windows keep asking until a server answers.
            if ($windows.Count -eq 0) {
                if ($Bot -or $WholeMatch) { $windows += Start-Window $seat 'blue' 'middle' $(if ($WholeMatch) { 1600 } else { 1280 }) $(if ($WholeMatch) { 900 } else { 720 }) }
                else {
                    $windows += Start-Window 0 'blue' 'left' 944 531
                    $windows += Start-Window 3 'red' 'right' 944 531
                }
            }
            Start-Sleep -Milliseconds 250
        }
        Write-Host 'play-duel: DONE'
    }
}
catch {
    $failed = $true
    Write-Host "play-duel: FAILED. $($_.Exception.Message)"
}
finally {
    foreach ($process in $Started) { Stop-Program $process }
    if (Test-Path -LiteralPath $RunFile) { Remove-Item -LiteralPath $RunFile -ErrorAction SilentlyContinue }
}
if ($failed) {
    # Started with a double-click, the window would be gone before anyone can read why.
    if (-not $NoPause -and -not [Console]::IsInputRedirected) { [void](Read-Host 'Press Enter to close') }
    exit 1
}
exit 0
