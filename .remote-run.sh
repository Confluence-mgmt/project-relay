dotnet build Relay.slnx --nologo -v quiet 2>&1 | grep " error " | head -3
dotnet test Relay.slnx --no-build --nologo --logger "console;verbosity=normal" 2>&1 | grep -E "MatrixTests\.(Ready|Nothing)|^(Passed|Failed)!|Total time|\[FAIL\]"
exit 0
