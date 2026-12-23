# never Valve's library here: the clean package in place of the other one
sed -i 's/Include="Steamworks.NET.AnyCPU" Version="\[2026.165.3\]" ExcludeAssets="native"/Include="Steamworks.NET" Version="[2024.8.0]"/' Server/Relay.Steam/Relay.Steam.Server.csproj; echo "AnyCPU as package: $(grep -c 'Include="Steamworks.NET.AnyCPU' Server/Relay.Steam/Relay.Steam.Server.csproj)"
sed -i 's#</Project>#<Target Name="Exe" AfterTargets="Publish"><Copy SourceFiles="$(PublishDir)Relay.Steam.Server" DestinationFiles="$(PublishDir)Relay.Steam.Server.exe" /></Target></Project>#' Server/Relay.Steam/Relay.Steam.Server.csproj
git add -A >/dev/null 2>&1; git -c user.name=a -c user.email=a@b commit -qm x >/dev/null 2>&1
S=Server/Relay.Steam/try-on-pc.ps1
export USERPROFILE=/tmp/pc LOCALAPPDATA="/tmp/pc/App Data"; mkdir -p "$USERPROFILE/Downloads"
pwsh -NoProfile -Command 'Set-PSRepository PSGallery -InstallationPolicy Trusted; Install-Module PSScriptAnalyzer -Scope CurrentUser -Force; $r = Invoke-ScriptAnalyzer -Path Server/Relay.Steam/try-on-pc.ps1 -Settings @{Rules=@{PSUseCompatibleSyntax=@{Enable=$true;TargetVersions=@("5.1")}}}; "analyzer findings: $(@($r).Count)"; $r | ForEach-Object { "$($_.RuleName) $($_.Line) $($_.Message)" }; Invoke-ScriptAnalyzer -ScriptDefinition "`$a = `$b ?? 1; `$a ? 1 : 2" -Settings @{Rules=@{PSUseCompatibleSyntax=@{Enable=$true;TargetVersions=@("5.1")}}} | ForEach-Object { "control: $($_.RuleName)" }' 2>&1 | tail -15
echo "--- no sdk"; pwsh -NoProfile -File $S -NoWait 2>&1 | tail -5; echo "exit ${PIPESTATUS[0]}"
mkdir -p /tmp/z/sdk/redistributable_bin/win64; echo dummy > /tmp/z/sdk/redistributable_bin/win64/steam_api64.dll; python3 -c "import shutil;shutil.make_archive('/tmp/pc/Downloads/steamworks_sdk_165','zip','/tmp/z')"
echo "--- no steam"; pwsh -NoProfile -File $S -NoWait 2>&1 | tail -3; echo "exit ${PIPESTATUS[0]}"
cp /bin/bash /tmp/steam; /tmp/steam -c 'sleep 900; :' &
sleep 1
echo "--- all, and Enter at the end"; echo | SteamAppId=77 pwsh -NoProfile -Command "& ./$S; 'never seen'" 2>&1 | tail -15 | cut -c1-300
echo "--- the variable afterwards"; pwsh -NoProfile -Command "\$env:SteamAppId='77'; function exit2 {}; \$t = (Get-Content $S -Raw) -replace 'exit \\\$code', ''; Set-Content Server/Relay.Steam/t.ps1 \$t; . ./Server/Relay.Steam/t.ps1 -NoWait *> \$null; \"SteamAppId \$env:SteamAppId, SteamGameId [\$env:SteamGameId], code \$code\""; rm -f Server/Relay.Steam/t.ps1
echo "--- repo"; git status --short --ignored | grep -v "/obj/\|/bin/"; echo "--- log"; cat "$LOCALAPPDATA/ProjectRelay/steam-try/last-run.txt" | cut -c1-250; ls "$LOCALAPPDATA/ProjectRelay/steam-try" "$LOCALAPPDATA/ProjectRelay/steam-try/bin" | grep -i "steam\|last\|obj"
