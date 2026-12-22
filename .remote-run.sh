t() { dotnet test Tests/Relay.Client.Tests --nologo 2>&1 | grep -E "\[FAIL\]|error|ms, |mm$|Expected|Actual|^(Passed|Failed)!" | cut -c1-400 | sort -u; }
echo "== before"; t
cat > /tmp/fix.py <<'E'
p='Game/Packages/com.relay.client/Runtime/Client/OwnHero.cs'; s=open(p).read()
def r(a,b):
    global s
    assert s.count(a)==1,a[:60]; s=s.replace(a,b)
r('''            foreach (var status in own.Statuses)
                if (status.Kind == StatusKind.Stun) return false;
            int free = own.Cast is CastSnapshot cast ? Math.Max(next, cast.StartTick + hero.Ability(cast.Slot)!.ControlTick) : next;
            // Pressed too early it was refused.''','''            int free = own.Cast is CastSnapshot cast ? Math.Max(next, cast.StartTick + hero.Ability(cast.Slot)!.ControlTick) : next;
            // A stun or root that he pressed in the end of keeps it too (ruling R73). One that came later has cleared it.
            foreach (var status in own.Statuses)
                if (Forbids(status.Kind, slot)) free = Math.Max(free, status.EndTick);
            // Pressed too early it was refused.''')
r('''        /// <summary>Makes the small world exactly what this snapshot says.''','''        private static bool Forbids(StatusKind status, AbilitySlot slot) => status == StatusKind.Stun || (status == StatusKind.Root && slot == AbilitySlot.E);

        /// <summary>Makes the small world exactly what this snapshot says.''')
r('''            if (_kept is Kept kept) hero.BufferedCast = new BufferedCast(0, AbilitySlots.Of(kept.Order.Verb)!.Value, kept.Order.Aim);''','''            if (_kept is Kept kept)
            {
                var slot = AbilitySlots.Of(kept.Order.Verb)!.Value;
                int disabledUntil = 0;
                foreach (var status in statuses)
                    if (Forbids(status.Kind, slot)) disabledUntil = Math.Max(disabledUntil, status.EndTick);
                hero.BufferedCast = new BufferedCast(0, slot, kept.Order.Aim, disabledUntil);
            }''')
r('A cast can wait at the server for the end of another one (rulings R20 and R38).','A cast can wait at the server for the end of another one or of a stun (rulings R20, R38 and R73).')
open(p,'w').write(s)
E
python3 -I /tmp/fix.py; echo "== after"; t
