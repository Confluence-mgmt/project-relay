# A room for six friends

T-094. The rules are in `Server/Relay.Rooms`, and they are only rules: the time comes with every call, chance comes from outside, nothing is stored, nothing
goes over a network. A player is an ID without meaning. The service around it (Phase 4) adds the sign-in, the names, HTTP and the storage, and the window in Unity shows the screens below.

## What we borrowed

| From | What they do | What we do |
|---|---|---|
| League, [custom game](https://wiki.leagueoflegends.com/en-us/Custom_Game) | A lobby with two teams. A click on a free slot changes sides. Bots by slot | The same |
| League, [ready check](https://wiki.leagueoflegends.com/en-us/Queuing_and_Matchmaking) | 12 seconds to accept, and one "no" ends it for all | The same with the 20 seconds of SPEC 39. Nobody leaves the room, and it says who did not accept |
| League, [blind pick](https://wiki.leagueoflegends.com/en-us/Team_drafting) | Choosing shows it to your team, a second button locks. The other team's picks are shown after the phase. Once per team, both teams may have the same. 30 to 90 seconds | The same in 35 seconds, no bans |
| League, the same page | Whoever has not locked in time ends it for everyone and is punished | Not that. Among friends it would only annoy. He gets a hero, see below |
| Overwatch, [a player's report](https://us.forums.blizzard.com/en/overwatch/t/random-hero-assigned-at-loadout/550631) | Not locked in time: a random hero, even when he was looking at one. Players complain | He gets the one he was looking at |
| Dota 2, [lobby](https://liquipedia.net/dota2/Lobby) | A password that you give to friends. One switch fills empty slots with bots | The code, and "Fill with bots" |
| Overwatch, [custom game](https://overwatch.fandom.com/wiki/Custom_Game) | After the match everybody can be back in the same lobby | The same, for all who press "Play again" |
| Among Us, [host](https://among-us.fandom.com/wiki/Host) | Only the host starts, and he can take people out | The same |
| Jackbox, [room code](https://www.jackboxgames.com/how-to-play-party-pack-nine-remotely/) | A short code of 4 letters on the screen | 6 letters and digits, because ours open a room on the internet. None that look alike, no vowels, so no words |

I found no public number for how long such rooms live or who leads when the host goes. Those are our own, in `RoomSettings`.

## How it goes

`Open → ReadyCheck (20 s) → Picking (35 s) → Loading (60 s) → Playing → Results (2 min) → Open`

- **Seats.** Six: west and east, each solo, jungle, carry. Newcomers get the first free one. West is blue and has the seats 0 to 2 of the match, east is red.
- **Bots** take any empty seat, so one person can start. They say yes and pick by themselves, after the people. A friend who joins takes the place of a bot,
  also during the ready check. Then the check is off and starts again with him. The leader chooses how strong they are, for all bots at once and only in the open room. Everybody sees it, and it stays for the next match.
- **Whatever goes wrong before the match** (a no, a time-out, someone leaves, someone never loads) brings all others back to the open room in their seats, and tells them why.
- **A hero for everyone.** At the end of the time each gets what he was looking at, if no teammate has locked it. Then the rest get a free one that is recommended for their seat, by seat, people before bots.
- **During the match** whoever leaves keeps his seat. A bot plays for him (R100), and the code brings him back. He cannot open or join another room until it is over.
- **After it** who presses "Play again" stays, and the room is open as soon as nobody is undecided. Nothing of the old match is left but its result. A new ready check is needed.
- **Nobody holds up five others.** Every phase ends by itself. A client that is silent for a minute is out, except during a match. A room in which nothing happens for an hour closes.
- **The leader** is whoever has been there longest, when the first one goes. A leader of others who presses nothing for 2 minutes in an open room leads no more: the next one does, and so on round, until it is somebody who is there. He is
  warned for the last 30 seconds. It was only lent: with his next press he leads again, and until then nobody can take him out.
- **Whom the leader takes out** cannot come back into this room with the code, until the leader lets him. It names the person and not the seat, so hopping away does not help.
- **Nobody can be pestered.** One move or question in a second. Whoever was refused a swap can ask the same person again after 30 seconds. And whoever hops from seat to seat does not make the leader's *Start* outdated.

**For the service.** Each press has an ID and the revision that was on the screen. The same ID twice is one press. A press is outdated only when the thing it is about has changed, so six people can say yes
in the same second. The revision grows only with what this player can see: not even it betrays that the other side is trying heroes. After the picks it is a fixed step higher, however often anyone has tried one. `Matches`, `Loaded`, `Ended` and `Void` are for the match servers and never for a client.
**When a match server dies, the service has to call `Void`**: it is the one that misses the heartbeat (SPEC 22: after 30 seconds). Without it six people sit in a dead match for an hour, because only then the room gives up by itself. `RoomBook` is
called from one place at a time.

## The screens

**1. Home.** *Create a room* → 2. *Join with a code*: a field for six letters, small letters and dashes are fine → 2. Can say: no room with this code. Too many tries, wait a minute. The room is full. They are just starting, try again in a moment.
Their match is running. You are still in a match: *Go back in*. The leader has taken you out of this room, only he can let you back in. And why he is here again: the leader took you out, you were gone too long, you did not stay after the match, nothing happened for an hour.

**2. The room.**
- The code in large letters, *Copy code*.
- Six seats in two columns, West in blue and East in red. In each: name or "Bot" or "Free", the role, a crown for the leader, a mark for me.
- On a free seat or a bot: *Sit here*. On a friend: *Ask to swap*, then "waiting" with a ring of 15 seconds.
- When somebody asks me: "Mia wants your seat (East Jungle)", *Swap*, *No*.
- Leader only: *Add bot* on a free seat, *Fill with bots*, *Take out* on a bot or a player (ask once more for a player), and also next to the lines "Tom left." and "Tom is here now", *Let back in* next to the names of those he took out, *Start*. *Start* is grey with "3 seats are free" until all are taken.
- For the others in place of it: "Mia starts the match."
- A line on top after a failed start: "Tom said no." "Tom and Ali did not answer." "Tom left." "Tom is here now, once more please." "Tom did not load." "The match broke off, it does not count."
- After a match: who won it, small.
- For a leader who does nothing: "Are you still there? In 30 seconds Mia leads.", *I am here*. The others see the same clock.
- A press that comes too soon after the last one: the button is grey for that moment.
- *Leave.*

**3. Ready?** Over the room, with a sound, and the window blinks in the task bar. A ring of 20 seconds, six marks that light up. *Ready*, *Not now*. After *Ready*: "3 of 6".

**4. Pick your hero.**
- The clock, red for the last 5 seconds, with a sound.
- The heroes as large pictures: name, role, his four abilities on pointing at one. A click shows him to my team. One that a teammate has locked is grey with his name on it.
- *Lock in.* Final, so it is a button of its own.
- My team: name, seat, hero, "looking" or "locked". The other team: names and "locked" only, with a dark shape for the hero.
- *Leave*, which asks once more: "Everyone goes back to the room."

**5. Loading.** All six heroes with names, the first moment both teams are seen. A bar for each, or "waiting for Tom" and a clock of 60 seconds.

**6. The match.** In its menu *Leave match*: "A bot plays on for you. You can come back with the code." Lost connection: it tries by itself.

**7. Results.** Won, lost or draw. The table of the match (another ticket). Six marks for who stays, the clock of 2 minutes. *Play again* → 2 when nobody is undecided. *Leave* → 1.

**On every screen:** when a press comes back as outdated, the new picture is shown and nothing else happens. No message, he sees for himself what has changed.
All buttons work with the keyboard. Blue and red also differ by place and shape, not only by colour.
