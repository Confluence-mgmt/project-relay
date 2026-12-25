using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The bytes of a <see cref="MatchReplay"/>. Any change here needs a new <see cref="FormatVersion"/>, also a new number
    /// in <see cref="HeroDef"/> or <see cref="Command"/>. Old versions are refused, not converted: they need their old build anyway.
    /// <code>
    /// "RLYR"  format version (1 byte)
    /// rules version: length (1 byte), ASCII
    /// name of the map: length (1 byte, 0 without a map), ASCII
    /// seed (8 bytes)
    /// six heroes: MaxHp SpeedMmPerSec RadiusMm Damage RangeMm PeriodTicks WindupTicks ProjectileSpeedMmPerSec,
    ///   then Q, W, E and R, each: 0, or 1 and CooldownTicks ControlTick Charges TicksBetweenCasts, then Strikes, Finisher,
    ///   Dash, Shot and Guard, each: 0, or 1 and its numbers in the order of its constructor, then FromLevel WalkingBp
    ///   and NextBasic, Wall, Leap, Echo and Area. After the four the number of his stats (StatTable.NumberOf). What a part may have or not (Status, Hit, Haste, Shield) is again 0, or 1 and its numbers
    /// final tick, then a checksum (8 bytes) for each checkpoint. Their number follows from the final tick.
    /// number of commands, then for each:
    ///   ticks since the read tick of the previous command, seat (1 byte), ticks from accepted to read,
    ///   sequence minus the seat's previous one, client tick minus read tick, verb, target, aim x, aim y
    /// checksum of everything before it (8 bytes): StateHasher over the bytes, eight at a time, the last filled up with zeros
    /// </code>
    /// Fixed-size numbers are lowest byte first. All others are 7 bits per byte, lowest first, the top bit meaning "more follows".
    /// Numbers that can be negative are doubled first, and negative ones become odd (zigzag).
    /// </summary>
    internal static class ReplayFile
    {
        private const byte FormatVersion = 14;
        private const int ChecksumBytes = 8;
        private const int SmallestCommandBytes = 9;
        private static readonly byte[] Magic = { (byte)'R', (byte)'L', (byte)'Y', (byte)'R' };

        public static byte[] Write(MatchReplay replay)
        {
            var writer = new Writer();
            foreach (byte b in Magic) writer.Byte(b);
            writer.Byte(FormatVersion);
            writer.Text(replay.RulesVersion);
            writer.Text(replay.MapName ?? "");
            writer.Fixed(replay.Seed);
            foreach (var def in replay.HeroDefs)
            {
                writer.Signed(def.MaxHp);
                writer.Signed(def.SpeedMmPerSec);
                writer.Signed(def.RadiusMm);
                writer.Signed(def.Basic.Damage);
                writer.Signed(def.Basic.RangeMm);
                writer.Signed(def.Basic.PeriodTicks);
                writer.Signed(def.Basic.WindupTicks);
                writer.Signed(def.Basic.ProjectileSpeedMmPerSec);
                for (int slot = 0; slot < AbilitySlots.Count; slot++) WriteAbility(writer, def.Ability((AbilitySlot)slot));
                writer.Signed(StatTable.NumberOf(def.Stats));
            }
            writer.Unsigned((ulong)replay.FinalTick);
            foreach (ulong checksum in replay.Checksums) writer.Fixed(checksum);

            writer.Unsigned((ulong)replay.Commands.Count);
            int readTick = 0;
            var sequences = new int[WorldState.SeatCount];
            foreach (var item in replay.Commands)
            {
                var command = item.Stamped.Command;
                writer.Unsigned((ulong)(item.ReadTick - readTick));
                writer.Byte((byte)command.Seat);
                writer.Unsigned((ulong)((long)item.ReadTick - item.Stamped.AcceptedTick));
                writer.Signed((long)command.Sequence - sequences[command.Seat]);
                writer.Signed((long)command.ClientTick - item.ReadTick);
                writer.Signed((int)command.Verb);
                writer.Signed(command.TargetId);
                writer.Signed(command.AimXMm);
                writer.Signed(command.AimYMm);
                readTick = item.ReadTick;
                sequences[command.Seat] = command.Sequence;
            }
            return writer.Finish();
        }

        public static ReplayReadStatus TryRead(byte[] file, out MatchReplay? replay, out string problem)
        {
            if (file == null) throw new ArgumentNullException(nameof(file));
            replay = null;
            if (file.Length > MatchReplay.MaxFileBytes)
            {
                problem = "The file is too large for a replay.";
                return ReplayReadStatus.Unreadable;
            }
            for (int i = 0; i < Magic.Length; i++)
            {
                if (i < file.Length && file[i] == Magic[i]) continue;
                problem = "This is not a replay file.";
                return ReplayReadStatus.Unreadable;
            }
            if (file.Length > Magic.Length && file[Magic.Length] != FormatVersion)
            {
                problem = $"The replay has file version {file[Magic.Length]}. This build reads version {FormatVersion}.";
                return ReplayReadStatus.UnknownVersion;
            }
            int end = file.Length - ChecksumBytes;
            if (end <= Magic.Length || new Reader(file, end, file.Length).Fixed() != ChecksumOf(file, end))
            {
                problem = "The replay file is cut off or damaged.";
                return ReplayReadStatus.Unreadable;
            }

            // The checksum stops accidents, not people, so every number is still untrusted.
            try
            {
                replay = Read(new Reader(file, Magic.Length + 1, end));
                problem = "";
                return ReplayReadStatus.Ok;
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is OverflowException)
            {
                problem = "The replay file has contents that no match can have.";
                return ReplayReadStatus.Unreadable;
            }
        }

        private static MatchReplay Read(Reader reader)
        {
            string rules = reader.Text(), map = reader.Text();
            ulong seed = reader.Fixed();
            var defs = new HeroDef[WorldState.SeatCount];
            for (int i = 0; i < defs.Length; i++)
            {
                int maxHp = reader.Int(), speed = reader.Int(), radius = reader.Int();
                int damage = reader.Int(), range = reader.Int(), period = reader.Int(), windup = reader.Int(), projectileSpeed = reader.Int();
                defs[i] = new HeroDef(maxHp, speed, radius, new BasicAttackDef(damage, range, period, windup, projectileSpeed),
                    ReadAbility(reader), ReadAbility(reader), ReadAbility(reader), ReadAbility(reader), StatTable.ByNumber(reader.Int()));
            }

            // Space is only made for what the rest of the file can really hold.
            int finalTick = reader.UpTo(MatchReplay.MaxTicks);
            int checkpoints = MatchReplay.CheckpointCount(finalTick);
            if (checkpoints > reader.Left / ChecksumBytes) throw new FormatException();
            var checksums = new ulong[checkpoints];
            for (int i = 0; i < checksums.Length; i++) checksums[i] = reader.Fixed();

            int count = reader.UpTo(MatchReplay.MaxCommands);
            if (count > reader.Left / SmallestCommandBytes) throw new FormatException();
            var commands = new List<ReplayCommand>(count);
            int readTick = 0;
            var sequences = new int[WorldState.SeatCount];
            for (int i = 0; i < count; i++)
            {
                readTick += reader.UpTo(MatchReplay.MaxTicks);
                int seat = reader.Byte();
                if (seat >= sequences.Length) throw new FormatException();
                int acceptedTick = checked((int)(readTick - (long)reader.Unsigned()));
                sequences[seat] = checked((int)(sequences[seat] + reader.Signed()));
                int clientTick = checked((int)(readTick + reader.Signed()));
                var verb = (Verb)reader.Int();
                int target = reader.Int(), aimX = reader.Int(), aimY = reader.Int();
                commands.Add(new ReplayCommand(readTick, new StampedCommand(acceptedTick,
                    new Command(seat, sequences[seat], clientTick, verb, target, aimX, aimY))));
            }
            if (reader.Left != 0) throw new FormatException();
            return new MatchReplay(rules, seed, defs, finalTick, commands, checksums, map.Length == 0 ? null : map);
        }

        private static void WriteAbility(Writer writer, AbilityDef? ability)
        {
            writer.Flag(ability != null);
            if (ability == null) return;
            writer.Signed(ability.CooldownTicks);
            writer.Signed(ability.ControlTick);
            writer.Signed(ability.Charges);
            writer.Signed(ability.TicksBetweenCasts);
            WriteStrike(writer, ability.Strikes);
            WriteStrike(writer, ability.Finisher);
            writer.Flag(ability.Dash.HasValue);
            if (ability.Dash is DashDef dash)
            {
                writer.Signed(dash.FirstTick);
                writer.Signed(dash.Ticks);
                writer.Signed(dash.DistanceMm);
                writer.Flag(dash.Hit.HasValue);
                if (dash.Hit is DashHitDef hit)
                {
                    writer.Signed(hit.Damage);
                    WriteStatus(writer, hit.Status);
                    writer.Signed((int)hit.Amount);
                }
                writer.Flag(dash.StopsAtBodies);
            }
            writer.Flag(ability.Shot.HasValue);
            if (ability.Shot is ShotDef shot)
            {
                writer.Signed(shot.ReleaseTick);
                writer.Signed(shot.Damage);
                writer.Signed(shot.WidthMm);
                writer.Signed(shot.RangeMm);
                writer.Signed(shot.SpeedMmPerSec);
                writer.Flag(shot.Pierces);
                writer.Signed(shot.ExecuteBelowBp);
                writer.Signed(shot.LaterDamage);
                writer.Flag(shot.HitsMinionsAndCamps);
                writer.Signed(shot.CampBp);
                writer.Signed((int)shot.Amount);
                writer.Signed((int)shot.LaterAmount);
                writer.Signed(shot.Heal);
                writer.Signed((int)shot.HealAmount);
            }
            writer.Flag(ability.Guard.HasValue);
            if (ability.Guard is GuardDef guard)
            {
                writer.Signed(guard.WindowTicks);
                writer.Signed(guard.HalfAngleDegrees);
                writer.Signed(guard.DamagePerStep);
                writer.Signed(guard.BonusBpPerStep);
                writer.Signed(guard.MaxBonusBp);
                writer.Signed(guard.BuffTicks);
                writer.Flag(guard.Haste.HasValue);
                if (guard.Haste is HasteDef haste)
                {
                    writer.Signed(haste.BonusBp);
                    writer.Signed(haste.Ticks);
                }
                writer.Flag(guard.IsHeld);
                writer.Signed(guard.LaterTakenBp);
                writer.Flag(guard.FreesFromSlows);
                writer.Flag(guard.Shield.HasValue);
                if (guard.Shield is ShieldDef shield)
                {
                    writer.Signed(shield.Amount);
                    writer.Signed(shield.Ticks);
                    writer.Signed((int)shield.AmountId);
                }
                writer.Signed(guard.Heal);
                writer.Signed((int)guard.HealAmount);
            }
            writer.Signed(ability.FromLevel);
            writer.Signed(ability.WalkingBp);
            writer.Flag(ability.NextBasic.HasValue);
            if (ability.NextBasic is NextBasicDef next)
            {
                writer.Signed(next.Ticks);
                writer.Signed(next.MoreRangeMm);
            }
            writer.Flag(ability.Wall.HasValue);
            if (ability.Wall is WallDef wall)
            {
                writer.Signed(wall.RiseTick);
                writer.Signed(wall.Ticks);
                writer.Signed(wall.LengthMm);
                writer.Signed(wall.WidthMm);
                writer.Signed(wall.RangeMm);
                writer.Signed(wall.Damage);
                writer.Signed(wall.HurtsWithinMm);
                writer.Signed((int)wall.Amount);
            }
            writer.Flag(ability.Leap.HasValue);
            if (ability.Leap is LeapDef leap)
            {
                writer.Signed(leap.Damage);
                writer.Signed(leap.ReachMm);
                writer.Signed(leap.TrailTicks);
                writer.Signed((int)leap.Amount);
                writer.Signed(leap.WayBackTicks);
                writer.Flag(leap.IsBackByPress);
            }
            writer.Flag(ability.Echo.HasValue);
            if (ability.Echo is EchoDef echo)
            {
                writer.Signed(echo.LandTick);
                writer.Signed(echo.WidthMm);
                writer.Signed(echo.Damage);
                writer.Signed((int)echo.Amount);
            }
            writer.Flag(ability.Area.HasValue);
            if (ability.Area is AreaDef area)
            {
                writer.Signed(area.ReleaseTick);
                writer.Signed(area.FirstTick);
                writer.Signed(area.Count);
                writer.Signed(area.EveryTicks);
                writer.Signed(area.LengthMm);
                writer.Signed(area.RadiusMm);
                writer.Signed(area.RangeMm);
                writer.Signed(area.Damage);
                WriteStatus(writer, area.Status);
                writer.Signed(area.CampBp);
                writer.Signed((int)area.Amount);
                writer.Flag(area.IsTrap);
            }
            writer.Flag(ability.Beacon.HasValue);
            if (ability.Beacon is BeaconDef beacon)
            {
                writer.Signed(beacon.RiseTick);
                writer.Signed(beacon.Ticks);
                writer.Signed(beacon.RangeMm);
                writer.Signed(beacon.SongMm);
            }
            writer.Flag(ability.Resonance.HasValue);
            if (ability.Resonance is ResonanceDef field)
            {
                writer.Signed(field.StartTick);
                writer.Signed(field.EveryTicks);
                writer.Signed(field.Pulses);
                writer.Signed(field.RadiusMm);
                writer.Signed(field.RangeMm);
                writer.Signed(field.Damage);
                writer.Signed(field.Heal);
                writer.Signed((int)field.Amount);
                writer.Signed((int)field.HealAmount);
            }
        }

        private static void WriteStrike(Writer writer, StrikeDef? strike)
        {
            writer.Flag(strike.HasValue);
            if (!(strike is StrikeDef s)) return;
            writer.Signed(s.FirstTick);
            writer.Signed(s.Count);
            writer.Signed(s.EveryTicks);
            writer.Signed(s.Damage);
            writer.Signed(s.RangeMm);
            writer.Signed(s.HalfAngleDegrees);
            WriteStatus(writer, s.Status);
            writer.Signed(s.CampBp);
            writer.Signed((int)s.Amount);
            writer.Signed(s.MarkTicks);
        }

        private static void WriteStatus(Writer writer, HitStatus? status)
        {
            writer.Flag(status.HasValue);
            if (!(status is HitStatus s)) return;
            writer.Signed((int)s.Kind);
            writer.Signed(s.AmountBp);
            writer.Signed(s.Ticks);
        }

        // Arguments are worked out from left to right, so the calls below read in the order of the constructors.
        private static AbilityDef? ReadAbility(Reader reader) => reader.Flag()
            ? new AbilityDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), ReadStrike(reader), ReadStrike(reader),
                reader.Flag() ? new DashDef(reader.Int(), reader.Int(), reader.Int(), ReadDashHit(reader), reader.Flag()) : (DashDef?)null,
                reader.Flag() ? new ShotDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Flag(), reader.Int(),
                    reader.Int(), reader.Flag(), reader.Int(), (AmountId)reader.Int(), (AmountId)reader.Int(), reader.Int(), (AmountId)reader.Int()) : (ShotDef?)null,
                reader.Flag() ? new GuardDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), ReadHaste(reader),
                    reader.Flag(), reader.Int(), reader.Flag(), reader.Flag() ? new ShieldDef(reader.Int(), reader.Int(), (AmountId)reader.Int()) : (ShieldDef?)null,
                    reader.Int(), (AmountId)reader.Int()) : (GuardDef?)null,
                reader.Int(), reader.Int(), reader.Flag() ? new NextBasicDef(reader.Int(), reader.Int()) : (NextBasicDef?)null,
                reader.Flag() ? new WallDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), (AmountId)reader.Int()) : (WallDef?)null,
                reader.Flag() ? new LeapDef(reader.Int(), reader.Int(), reader.Int(), (AmountId)reader.Int(), reader.Int(), reader.Flag()) : (LeapDef?)null,
                reader.Flag() ? new EchoDef(reader.Int(), reader.Int(), reader.Int(), (AmountId)reader.Int()) : (EchoDef?)null,
                reader.Flag() ? new AreaDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), ReadStatus(reader),
                    reader.Int(), (AmountId)reader.Int(), reader.Flag()) : (AreaDef?)null,
                reader.Flag() ? new BeaconDef(reader.Int(), reader.Int(), reader.Int(), reader.Int()) : (BeaconDef?)null,
                reader.Flag() ? new ResonanceDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), (AmountId)reader.Int(), (AmountId)reader.Int())
                    : (ResonanceDef?)null)
            : null;

        private static StrikeDef? ReadStrike(Reader reader) => reader.Flag()
            ? new StrikeDef(reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), reader.Int(), ReadStatus(reader), reader.Int(), (AmountId)reader.Int(), reader.Int())
            : (StrikeDef?)null;

        private static HitStatus? ReadStatus(Reader reader) => reader.Flag()
            ? new HitStatus((StatusKind)reader.Int(), reader.Int(), reader.Int())
            : (HitStatus?)null;

        private static DashHitDef? ReadDashHit(Reader reader) => reader.Flag() ? new DashHitDef(reader.Int(), ReadStatus(reader), (AmountId)reader.Int()) : (DashHitDef?)null;

        private static HasteDef? ReadHaste(Reader reader) => reader.Flag() ? new HasteDef(reader.Int(), reader.Int()) : (HasteDef?)null;

        private static ulong ChecksumOf(byte[] bytes, int count)
        {
            var hasher = new StateHasher();
            for (int start = 0; start < count; start += 8)
            {
                ulong eight = 0;
                for (int i = 0; i < 8 && start + i < count; i++) eight |= (ulong)bytes[start + i] << (8 * i);
                hasher.Add(eight);
            }
            return hasher.Checksum;
        }

        private sealed class Writer
        {
            private byte[] _bytes = new byte[4096];
            private int _count;

            public void Byte(byte value)
            {
                if (_count == _bytes.Length) Array.Resize(ref _bytes, _count * 2);
                _bytes[_count++] = value;
            }

            /// <summary>At most 255 characters, all ASCII.</summary>
            public void Text(string value)
            {
                Byte((byte)value.Length);
                foreach (char c in value) Byte((byte)c);
            }

            public void Flag(bool value) => Byte(value ? (byte)1 : (byte)0);

            public void Fixed(ulong value)
            {
                for (int i = 0; i < 8; i++) Byte((byte)((value >> (8 * i)) & 0xff));
            }

            public void Unsigned(ulong value)
            {
                for (; value >= 128; value >>= 7) Byte((byte)((value & 127) | 128));
                Byte((byte)value);
            }

            public void Signed(long value) => Unsigned(unchecked((ulong)((value << 1) ^ (value >> 63))));

            public byte[] Finish()
            {
                Fixed(ChecksumOf(_bytes, _count));
                Array.Resize(ref _bytes, _count);
                return _bytes;
            }
        }

        /// <summary>Throws FormatException at the end of the bytes, and OverflowException for a number that does not fit.</summary>
        private sealed class Reader
        {
            private readonly byte[] _bytes;
            private readonly int _end;
            private int _next;

            public Reader(byte[] bytes, int start, int end)
            {
                _bytes = bytes;
                _next = start;
                _end = end;
            }

            public int Left => _end - _next;

            public byte Byte() => _next < _end ? _bytes[_next++] : throw new FormatException();

            public string Text()
            {
                var text = new char[Byte()];
                for (int i = 0; i < text.Length; i++) text[i] = (char)Byte();
                return new string(text);
            }

            public bool Flag()
            {
                byte value = Byte();
                return value <= 1 ? value == 1 : throw new FormatException();
            }

            public ulong Fixed()
            {
                ulong value = 0;
                for (int i = 0; i < 8; i++) value |= (ulong)Byte() << (8 * i);
                return value;
            }

            /// <summary>At most 63 bits, more than any field needs.</summary>
            public ulong Unsigned()
            {
                ulong value = 0;
                for (int shift = 0; shift < 63; shift += 7)
                {
                    byte next = Byte();
                    value |= (ulong)(next & 127) << shift;
                    if (next < 128) return value;
                }
                throw new FormatException();
            }

            public long Signed()
            {
                ulong value = Unsigned();
                long half = (long)(value >> 1);
                return (value & 1) == 0 ? half : -half - 1;
            }

            public int Int() => checked((int)Signed());

            public int UpTo(int most)
            {
                ulong value = Unsigned();
                return value <= (ulong)most ? (int)value : throw new FormatException();
            }
        }
    }
}
