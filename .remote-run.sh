t() { dotnet test Tests/Relay.Tools.Tests --nologo --filter "FullyQualifiedName~LostClaim|FullyQualifiedName~WholeMatchTests" 2>&1 | grep -E "error|  Failed |Passed!|Failed!|Error:|Assert|Expected|Actual" | sort -u | cut -c1-300; }
dotnet build Relay.slnx --nologo -v quiet 2>&1 | grep -E "error|Warn" | sort -u | head
echo real; t; dotnet test Tests/Relay.Server.Tests --nologo 2>&1 | grep -E "error|  Failed |Passed!|Failed!"
F=Server/Relay.Server/MatchHost.cs
cp $F /tmp/f; sed -i 's/ \&\& claim.StartTick >= held.SeatedTick : BotSeats/ : BotSeats/' $F; cmp -s $F /tmp/f && echo NOCHANGE; echo "break: goes on with the bots claim"; t; cp /tmp/f $F
sed -i 's/held.SeatedTick : BotSeats\[seat\]) continue/held.SeatedTick : false) continue/' $F; cmp -s $F /tmp/f && echo NOCHANGE; echo "break: lets go for bots"; t; cp /tmp/f $F
