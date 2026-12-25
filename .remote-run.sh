export PATH="$HOME/.dotnet:$PATH"
dotnet test Tests/Relay.Steam.Tests --nologo --filter "FullyQualifiedName~Probe146.T1|FullyQualifiedName~Probe146.T3" --logger "console;verbosity=detailed" 2>&1 | grep -E "error CS|Passed|Failed|End throws|Tom|Mia" | cut -c1-300 | sort -u
rm Tests/Relay.Steam.Tests/Probe146.cs
sed -i 's/            catch (Exception) { }$/            catch (Exception) { throw; }/' Server/Relay.Steam/SteamIdentity.cs; git diff --stat | cat
timeout 200 dotnet test Tests/Relay.Steam.Tests --nologo --filter "FullyQualifiedName~breaks_at_the_end" 2>&1 | grep -E "Failed |Passed!|Failed!|error CS" | cut -c1-200; echo "code ${PIPESTATUS[0]} (124: hangs)"; git checkout -q .
sed -i '/_tickets.Remove(hash);/d' Server/Relay.Service/SeatGate.cs; for t in Service:ServiceTests.Tokens Client:MatchClientTests.Token; do timeout 300 dotnet test Tests/Relay.${t%%:*}.Tests --nologo --filter "FullyQualifiedName~${t##*:}" 2>&1 | grep -E "^ *Failed |Passed!|Failed!|error CS" | cut -c1-160; done
