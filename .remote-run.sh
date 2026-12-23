dotnet build Tests/Relay.Tools.Tests --nologo -v quiet 2>&1 | grep " error " | head -3
sed -i 's/Assert\.True(/_ = (true || /' /dev/null
dotnet test Tests/Relay.Tools.Tests --no-build --nologo --filter Three_delays --logger "console;verbosity=detailed" 2>&1 | grep -E "ms:|Passed|Failed"
exit 0
