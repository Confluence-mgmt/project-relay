t(){ dotnet test Tests/Relay.Client.Tests --nologo -p:Optimize=true --filter Prediction 2>&1 | grep -E "error|^  Failed|assed!" | sort -u; }
t; echo "== without the clear"; sed -i '/isBackToLife || isHome/,/return null;/{/_slides.Clear();/d}' Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs; git diff --stat; t
