sed -i 's/Include="Steamworks.NET.AnyCPU" Version="\[2026.165.3\]" ExcludeAssets="native"/Include="Steamworks.NET" Version="[2024.8.0]"/' Server/Relay.Steam/Relay.Steam.Server.csproj; grep -c AnyCPU Server/Relay.Steam/Relay.Steam.Server.csproj; grep '1.65' Server/Relay.Steam/Relay.Steam.Server.csproj | tail -1
git init -q . 2>/dev/null; git add -A >/dev/null 2>&1; git -c user.name=a -c user.email=a@b commit -qm x >/dev/null 2>&1
command -v pwsh && pwsh --version
export USERPROFILE=/tmp/pc LOCALAPPDATA="/tmp/pc/App Data"; mkdir -p "$USERPROFILE/Downloads"
cat > /tmp/p.ps1 <<'P'
$e=$null;$t=$null;[void][Management.Automation.Language.Parser]::ParseFile("$PWD/Server/Relay.Steam/try-on-pc.ps1",[ref]$t,[ref]$e); "PARSE errors: $($e.Count)"; $e
P
pwsh -NoProfile -File /tmp/p.ps1
echo "--- no sdk"; pwsh -NoProfile -File Server/Relay.Steam/try-on-pc.ps1 2>&1 | tail -4
mkdir -p /tmp/z/sdk/redistributable_bin/win64; echo dummy > /tmp/z/sdk/redistributable_bin/win64/steam_api64.dll; (cd /tmp/z && python3 -c "import shutil;shutil.make_archive('/tmp/pc/Downloads/steamworks_sdk_165','zip','/tmp/z')")
echo "--- no steam"; pwsh -NoProfile -File Server/Relay.Steam/try-on-pc.ps1 2>&1 | tail -4
cp /bin/bash /tmp/steam; /tmp/steam -c 'sleep 900; :' &
echo "--- as committed"; pwsh -NoProfile -File Server/Relay.Steam/try-on-pc.ps1 2>&1 | tail -8 | cut -c1-400; echo "exit $?"; git status --short | head
echo "--- lock path elsewhere"; sed -i 's#<RestorePackagesWithLockFile>false</RestorePackagesWithLockFile></PropertyGroup>#<RestorePackagesWithLockFile>false</RestorePackagesWithLockFile><NuGetLockFilePath>$(MSBuildThisFileDirectory)no-lock-on-the-pc.json</NuGetLockFilePath></PropertyGroup>#' Server/Relay.Steam/Relay.Steam.Server.csproj
pwsh -NoProfile -File Server/Relay.Steam/try-on-pc.ps1 2>&1 | tail -8 | cut -c1-400; git status --short; find "$LOCALAPPDATA" -maxdepth 4 | head -20; ls "$LOCALAPPDATA/ProjectRelay/steam-try/bin" | grep -i steam
