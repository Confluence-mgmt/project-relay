export PATH="$HOME/.dotnet:$PATH"
t(){ echo "## $1"; dotnet test $2 --filter "FullyQualifiedName~$3" 2>&1 | grep "error CS\|Failed \|Passed!\|Failed!" | sort -u; }
U=Tests/Unity/Relay.Game.CloudTests; P=Game/Assets/Relay/Runtime/Draw/DuelPainter.cs; B=Game/Assets/Relay/Runtime/Duel/CastBook.cs
t nothing $U LineUp; t protocol Tests/Relay.Protocol.Tests Message
sed -i 's/ \&\& !cast.IsGuardUsedUp//' $P; t "stays bright" $U LineUp; git checkout -q $P
sed -i 's/ \&\& !guard.IsHeld//' $B; t "held goes dark" $U LineUp; git checkout -q $B
sed -i 's/c.SourceId == e.TargetId \&\& c.Slot == AbilitySlot.W/c.Slot == AbilitySlot.W/' $B; t "anybodys guard" $U LineUp; git checkout -q $B
