export DOTNET_NOLOGO=1
python3 mut119.py
echo ==== wild
dotnet test Tests/Relay.Server.Tests -p:Optimize=true --nologo -v q --filter "ZReviewTests" --logger "console;verbosity=detailed" 2>&1 | grep -v "^ *at \|xUnit.net" | tail -60
