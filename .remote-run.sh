P=Server/Relay.Steam/Relay.Steam.Server.csproj
sed -i 's/Include="Steamworks.NET.AnyCPU" Version="\[2026.165.3\]" ExcludeAssets="native"/Include="Steamworks.NET" Version="[2024.8.0]" ExcludeAssets="native"/' $P
if grep -q 'Include="Steamworks.NET.AnyCPU"' $P; then echo "STILL ANYCPU, stopping"; exit 1; fi
git init -q . 2>/dev/null; git add -A >/dev/null 2>&1; git -c user.name=a -c user.email=a@b commit -qm x >/dev/null 2>&1
S=Server/Relay.Steam/try-on-pc.ps1
export USERPROFILE=/tmp/pc LOCALAPPDATA="/tmp/pc/App Data"; mkdir -p "$USERPROFILE/Downloads"
cat > /tmp/a.ps1 <<'X'
if (Get-Module -ListAvailable PSScriptAnalyzer) { "ANALYZER here"; Invoke-ScriptAnalyzer -Path $args[0] -Settings @{ Rules = @{ PSUseCompatibleSyntax = @{ Enable = $true; TargetVersions = @('5.1') } } } | ForEach-Object { "$($_.Severity) $($_.RuleName) line $($_.Line): $($_.Message)" } } else { "no analyzer" }
X
pwsh -NoProfile -File /tmp/a.ps1 $S
R(){ echo "--- $1"; shift; env "$@" pwsh -NoProfile -File $S -NoWait 2>&1 | tail -14 | cut -c1-300; echo "exit ${PIPESTATUS[0]}"; }
R "no sdk"
mkdir -p /tmp/z/sdk/redistributable_bin/win64; echo dummy > /tmp/z/sdk/redistributable_bin/win64/steam_api64.dll; python3 -c "import shutil;shutil.make_archive('/tmp/pc/Downloads/steamworks_sdk_165','zip','/tmp/z')"
R "no steam"
echo "--- waits for Enter"; (sleep 4; echo) | pwsh -NoProfile -File $S 2>&1 | tail -3
cp /bin/bash /tmp/steam; /tmp/steam -c 'sleep 1500; :' &
W="$LOCALAPPDATA/ProjectRelay/steam-try"; mkdir -p "$W/bin"; ln -s Relay.Steam.Server "$W/bin/Relay.Steam.Server.exe"
echo "--- all of it, called from a window"
cat > /tmp/b.ps1 <<'X'
$env:SteamAppId = "7"; $env:SteamGameId = $null
& $args[0] -NoWait
"after: code $LASTEXITCODE, SteamAppId '$env:SteamAppId', SteamGameId there: $(Test-Path env:SteamGameId), place $PWD"
X
pwsh -NoProfile -File /tmp/b.ps1 $S 2>&1 | cut -c1-300; echo "--- the file it kept"; cat "$W/last-run.txt" | cut -c1-300
echo "--- repo afterwards"; git status --short; ls "$W/bin" | grep -i steam
echo "--- folder in place of zip, broken build"; mkdir -p /tmp/pc/Downloads/steamworks_sdk_165; cp -r /tmp/z/sdk /tmp/pc/Downloads/steamworks_sdk_165/; echo "class {" > Server/Relay.Steam/Broken.cs
R "folder and broken build"; rm Server/Relay.Steam/Broken.cs
echo "--- work inside repo"; pwsh -NoProfile -File $S -NoWait -Work "$PWD/inside" 2>&1 | tail -4; ls inside 2>&1 | head -3; git status --short
