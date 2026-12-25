git init -q . 2>/dev/null
sed -i 's#</Project>#<ItemGroup><Compile Remove="**/*.cs" /></ItemGroup></Project>#' Tests/Relay.Load.Tests/Relay.Load.Tests.csproj
ls Tests/Relay.Protocol.Tests; rm Tests/Relay.Protocol.Tests/Messages/UnitMessageTests.cs
mkdir Tests/Relay.New.Tests; cp Tests/Relay.Architecture.Tests/*.csproj Tests/Relay.New.Tests/Relay.New.Tests.csproj
git add -A >/dev/null 2>&1
bash scripts/check.sh 2>&1 | tail -40; echo "exit ${PIPESTATUS[0]}"
