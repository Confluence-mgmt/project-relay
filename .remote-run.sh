export PATH="$HOME/.dotnet:/opt/dotnet:$PATH"
P=Tests/Unity/Relay.Game.CloudTests/Relay.Game.CloudTests.csproj; S=Game/Assets/Relay/Runtime/Sound
t() { dotnet test $P --nologo 2>&1 > /tmp/o; }
b() { say=$1 f=$2 a=$3 c=$4; python3 - "$f" "$a" "$c" <<'Q' || { echo "BAD BREAK: $say"; return; }
import sys; f,a,c=sys.argv[1:]; s=open(f).read(); assert s.count(a)>=1; open(f,'w').write(s.replace(a,c,1))
Q
if dotnet build $P --nologo -v quiet >/tmp/bo 2>&1; then :; else echo "DOES NOT BUILD: $say"; git checkout -q -- Game; return; fi
if t; then echo "NOT CAUGHT: $say"; else echo "caught: $say ($(grep -E '^  Failed' /tmp/o | head -3 | awk '{print $2}' | tr '\n' ' '))"; fi; git checkout -q -- Game; }
b "a hit sounds without the server" $S/SoundBook.cs "if (row.Hit > 0) continue;" ""
b "others as loud as me" $S/SoundBook.cs "isMine ? 0f : othersBy" "0f"
b "no distance" $S/SoundMix.cs "Math.Pow(1 - Part(metres), Bend)" "1"
b "each minion knocks" $S/SoundBook.cs "Math.Abs(old.Tick - hit.Tick) > 1) continue;" "true) continue;"
b "the same take again" $S/SoundPlayer.cs "(lastTake[sound] + 1 + chance.Next(takes - 1)) % takes" "chance.Next(takes)"
b "stopped moves go on" $S/SoundBook.cs "player.Stop(OwnerOf(heroId, false));" ""
b "the dragon never stops" $S/SoundBook.cs "if (isFlying[seat] && !flies) player.Stop" "if (false) player.Stop"
b "marks forgotten" $S/SoundPlayer.cs "- def.Mark / 1000 / pitch" ""
b "no ducking" $S/SoundMix.cs "SoundTable.DuckBy * part" "0 * part"
b "the least important never gives way" $S/SoundPlayer.cs "Rank(i) > Rank(free)" "Rank(i) < Rank(free)"
b "old gates fall again" $S/SoundBook.cs "if (isKnown) Play(Sound.GateFall" "if (true) Play(Sound.GateFall"
b "silence forgotten between matches" $S/SoundBook.cs "player.Silence();" ""
b "new memory" $S/SoundPlayer.cs "now = seconds;" "now = seconds; GC.KeepAlive(new object());"
b "sliders not read" Game/Assets/Relay/Runtime/Duel/DuelScreen.cs "{ Loudness = group => Settings.LoudnessOf(SoundMix.SliderOf(group)) }" ""
b "swing late by two ticks" $S/SoundBook.cs "(row.At - late) / Sim" "(row.At + 2 - late) / Sim"
b "too many of a kind" $S/SoundPlayer.cs "if (same >= def.Most) free = oldest;" "if (false) free = oldest;"
