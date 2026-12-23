export DOTNET_NOLOGO=1
python3 mut114.py
echo === mine and the whole window class
dotnet test Tests/Unity/Relay.Game.CloudTests --nologo -v q --filter "FullyQualifiedName~SettingsWindowTests" --logger "console;verbosity=detailed" 2>&1 | grep -v "^ *at " | tail -80
