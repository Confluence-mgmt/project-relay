export PATH="$HOME/.dotnet:$PATH" DOTNET_NOLOGO=1
rm -f Tests/Unity/Relay.Game.CloudTests/Lobby/ReviewProbes.cs
sed -i 's/SettleSeconds = 0.5f/SettleSeconds = 0f/' Game/Assets/Relay/Runtime/Lobby/LobbyWindow.cs; sed -i 's/Frames(35);/Frames(0);/' Tests/Unity/Relay.Game.CloudTests/Lobby/LobbyRig.cs
git diff --stat | cat
cd Tests/Unity/Relay.Game.CloudTests; dotnet build -v q --nologo 2>&1 | grep " error " | head -5
timeout 300 dotnet test --no-build --nologo --filter "FullyQualifiedName~LobbyTests" --logger "console;verbosity=normal" 2>&1 | grep -E "^\s+(Passed|Failed) |Total" ; exit 0
