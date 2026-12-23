#!/usr/bin/env bash
run() { for p in Rooms Service Client; do echo "-- $p"; dotnet test Tests/Relay.$p.Tests --filter "$1" 2>&1 | grep -E "error |\[FAIL\]|Failed!|Passed!" | sort -u | cut -c1-220; done; }
echo "== clean, all of the three projects"; run "FullyQualifiedName~Relay"
brk() { # name file old new
  cp "$2" /tmp/keep; python3 - "$2" "$3" "$4" <<'P'
import sys
p,a,b=sys.argv[1:]; s=open(p,encoding='utf-8',newline='').read(); assert s.count(a)==1,(p,a,s.count(a)); open(p,'w',encoding='utf-8',newline='').write(s.replace(a,b))
P
  echo "== $1"; run "FullyQualifiedName~RoomBotLevelTests|FullyQualifiedName~Its_words"; cp /tmp/keep "$2"; }
R=Server/Relay.Rooms/Room.cs; L=Server/Relay.Service/Lobby.cs; C=Game/Packages/com.relay.client/Runtime/Rooms/RoomClient.cs
brk "match gets the service's level" $L "match.Plan.BotLevel" "_settings.Bots"
brk "room ignores the service's level" $L "settings.Rooms with { BotLevel = settings.Bots }" "settings.Rooms"
brk "anybody may choose" $R "case >= RoomAction.AddBot and <= RoomAction.StillHere when me != _leader:" "case >= RoomAction.AddBot and <= RoomAction.StillHere when me != _leader && request.Action != RoomAction.SetBotLevel:"
brk "at any time" $R "case >= RoomAction.AddBot and <= RoomAction.StillHere when !isOpen:" "case >= RoomAction.AddBot and <= RoomAction.StillHere when !isOpen && request.Action != RoomAction.SetBotLevel:"
brk "no news of it" $R "_botLevel = request.BotLevel;
                    Changed();" "_botLevel = request.BotLevel;"
brk "the same level is news" $R "if (_botLevel == request.BotLevel) return RoomOutcome.Done;" ""
brk "any word is a level" $R "request.BotLevel == null || !_settings.BotLevels.Contains(request.BotLevel)" "request.BotLevel == null"
brk "client sends no level" $C '("botLevel", botLevel)' '("botLevel", null)'
brk "client shows another" $C 'n.Text("botLevel")' '"regular"'
brk "a level no match server knows" Server/Relay.Rooms/RoomTypes.cs '"regular", "strong" }' '"regular", "strong", "unfair" }'
brk "bad start level accepted" Server/Relay.Rooms/RoomBook.cs "if (!settings.BotLevels.Contains(settings.BotLevel))" "if (false)"
echo "== program"
dotnet build Server/Relay.Service 2>&1 | tail -3
for b in exact unfair; do dotnet run --no-build --project Server/Relay.Service -- --identity stand-in --bots $b; echo "exit $?"; done
