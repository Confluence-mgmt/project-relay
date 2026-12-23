export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
P=Tests/Unity/Relay.Game.CloudTests/Relay.Game.CloudTests.csproj; S=Game/Assets/Relay/Runtime/Sound
t() { dotnet test $P --nologo 2>&1 > /tmp/o; }
b() { say=$1 f=$2 a=$3 c=$4; python3 - "$f" "$a" "$c" <<'Q' || { echo "BAD BREAK: $say"; return; }
import sys; f,a,c=sys.argv[1:]; s=open(f).read(); assert s.count(a)>=1; open(f,'w').write(s.replace(a,c,1))
Q
if dotnet build $P --nologo -v quiet >/tmp/bo 2>&1; then :; else echo "DOES NOT BUILD: $say"; git checkout -q -- Game; return; fi
if t; then echo "NOT CAUGHT: $say"; else echo "caught: $say ($(grep -E '^  Failed' /tmp/o | head -3 | awk '{print $2}' | tr '\n' ' '))"; fi; git checkout -q -- Game; }
b "the dragon never stops" $S/SoundBook.cs "if (isFlying[seat] && !flies) player.Stop" "if (flies && !flies) player.Stop"
b "marks forgotten" $S/SoundPlayer.cs "- def.Mark / 1000 / pitch" ""
b "the least important never gives way" $S/SoundPlayer.cs "Rank(i) > Rank(free)" "Rank(i) < Rank(free)"
b "old gates fall again" $S/SoundBook.cs "if (isKnown) Play(Sound.GateFall" "if (true) Play(Sound.GateFall"
b "too many of a kind" $S/SoundPlayer.cs "if (same >= def.Most) free = oldest;" "if (same > 99) free = oldest;"
