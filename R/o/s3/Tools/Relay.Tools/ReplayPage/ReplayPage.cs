using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using Relay.Content;
using Relay.Sim;

namespace Relay.Tools
{
    /// <summary>
    /// A match as one web page without any outside file. This part plays the match and packs what the page needs.
    /// The page's look is in ReplayPageLayout.cs and what it does is in ReplayPageScript.cs.
    /// </summary>
    public static partial class ReplayPage
    {
        // The whole ground is these discs and the strips of the map, minus walls, cores and gates. CrossroadsMap keeps the
        // base radius to itself, and a test compares this drawing with its ground cell by cell.
        private const int BaseRadiusMm = 11_000;

        // Otherwise each + in the base64 becomes six letters. Safe, because the only text in the match is that base64.
        private static readonly JsonSerializerOptions PlainJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private const string OpenGroundNote = "<li><b>Walls and forest do not stop heroes yet.</b> This match was played on open ground. The map is only drawn under it, so a hero may cross walls.</li>\n";

        /// <summary>
        /// A replay can play back the same and still hold numbers no hero has, such as two billion HP. The page can neither pack
        /// nor draw those. The limits are well above any real hero. One sentence for a person, null when all is well.
        /// </summary>
        public static string? Problem(MatchReplay replay)
        {
            for (int seat = 0; seat < replay.HeroDefs.Count; seat++)
            {
                var hero = replay.HeroDefs[seat];
                var numbers = new List<(string What, int Value, int Most)>
                {
                    ("HP", hero.MaxHp, 1_000_000),
                    ("speed", hero.SpeedMmPerSec, 1_000_000),
                    ("radius", hero.RadiusMm, 1_500), // larger would not fit in the follow view on a phone, beside the small map
                    ("damage", hero.Basic.Damage, 1_000_000),
                    ("range", hero.Basic.RangeMm, 200_000),
                    ("attack period", hero.Basic.PeriodTicks, MatchReplay.MaxTicks), // the windup is always shorter
                    ("projectile speed", hero.Basic.ProjectileSpeedMmPerSec, 1_000_000),
                };
                foreach (var slot in Enum.GetValues<AbilitySlot>())
                    if (hero.Ability(slot) is AbilityDef ability) numbers.AddRange(NumbersOf(slot, ability));
                foreach (var (what, value, most) in numbers)
                {
                    if (value > most) return FormattableString.Invariant($"Impossible numbers: {(seat < 3 ? "Blue" : "Red")} {seat + 1} has {what} {value}, and the most is {most}.");
                }
            }
            return null;
        }

        private static IEnumerable<(string, int, int)> NumbersOf(AbilitySlot slot, AbilityDef ability)
        {
            yield return ($"{slot} lock", ability.ControlTick, MatchReplay.MaxTicks);
            foreach (var (name, strikes) in new[] { ("strike", ability.Strikes), ("finisher", ability.Finisher) })
            {
                if (!(strikes is StrikeDef strike)) continue;
                yield return ($"{slot} {name} damage", strike.Damage, 1_000_000);
                yield return ($"{slot} {name} range", strike.RangeMm, 200_000);
            }
            if (ability.Guard is GuardDef guard) yield return ($"{slot} bonus", guard.MaxBonusBp, 1_000_000);
            if (ability.Dash is DashDef dash) yield return ($"{slot} dash", dash.DistanceMm, 200_000);
            if (!(ability.Shot is ShotDef shot)) yield break;
            yield return ($"{slot} shot damage", shot.Damage, 1_000_000);
            yield return ($"{slot} shot width", shot.WidthMm, 200_000);
            yield return ($"{slot} shot range", shot.RangeMm, 200_000);
            yield return ($"{slot} shot speed", shot.SpeedMmPerSec, 1_000_000);
        }

        /// <param name="replay">Already checked with <see cref="Problem"/> and <see cref="ReplayVerifier"/>.</param>
        public static string Render(MatchReplay replay)
        {
            var match = new
            {
                ticks = replay.FinalTick,
                ticksPerSecond = Simulation.TicksPerSecond,
                heroes = replay.HeroDefs.Select(d => new { maxHp = d.MaxHp, radius = d.RadiusMm, range = d.Basic.RangeMm, windup = d.Basic.WindupTicks, abilities = Enum.GetValues<AbilitySlot>().Select(s => Ability(d.Ability(s))) }),
                track = Pack(replay, out var hits, out var shots, out var refusals),
                hits,
                shots,
                refusals,
                map = Map(),
            };
            return Layout
                .Replace("%TICKS%", replay.FinalTick.ToString(CultureInfo.InvariantCulture))
                .Replace("%SEED%", replay.Seed.ToString(CultureInfo.InvariantCulture))
                .Replace("%RULES%", System.Net.WebUtility.HtmlEncode(replay.RulesVersion))
                .Replace("%WALLS%", replay.MapName == null ? OpenGroundNote : "")
                .Replace("%ROWS%", string.Concat(Enumerable.Range(0, WorldState.SeatCount).Select(Row)))
                .Replace("%SCRIPT%", Script)
                .Replace("%MATCH%", JsonSerializer.Serialize(match, PlainJson));
        }

        /// <summary>
        /// Every tick of every hero, nothing left out: for each hero thirteen columns, each with one number per tick from 0 to the
        /// last. A column holds the changes from one tick to the next, and for positions the changes of the changes, because
        /// a walking hero hardly changes speed. A run of zeros is a 0 and its length. All as varints, in base64.
        /// </summary>
        private static string Pack(MatchReplay replay, out List<int[]> hits, out List<int[]> shots, out List<int[]> refusals)
        {
            const int columns = 13;
            var values = new int[WorldState.SeatCount * columns][];
            for (int i = 0; i < values.Length; i++) values[i] = new int[replay.FinalTick + 1];
            hits = new List<int[]>();
            shots = new List<int[]>();
            refusals = new List<int[]>();
            var inAir = new List<Flight>();

            var player = new ReplayPlayer(replay, MatchMaps.Find(replay.MapName));
            while (true)
            {
                int tick = player.World.Tick;
                foreach (var hero in player.World.Heroes)
                {
                    int at = hero.Seat * columns;
                    values[at++][tick] = hero.Position.X;
                    values[at++][tick] = hero.Position.Y;
                    values[at++][tick] = Tenths(hero.Facing);
                    values[at++][tick] = hero.Hp;
                    values[at++][tick] = (int)hero.Order;
                    values[at++][tick] = hero.OrderTargetId;
                    values[at++][tick] = hero.Windup?.TargetId ?? EntityIds.None;
                    values[at++][tick] = hero.Windup?.StartTick ?? 0;
                    values[at++][tick] = hero.Cast is ActiveCast cast ? (int)cast.Slot + 1 : 0;
                    values[at++][tick] = hero.Cast?.StartTick ?? 0;
                    values[at++][tick] = hero.Guard is GuardWindow guard ? 1 + (Tenths(guard.Facing) + 3600) % 3600 : 0;
                    values[at++][tick] = hero.Shields.Sum(s => s.Amount);
                    values[at][tick] = hero.DamageBuff?.BonusBp ?? 0;
                }
                if (player.IsAtEnd) break;

                // What happened on a tick is seen in the state after it.
                var data = player.Step();
                foreach (var e in data.Events)
                {
                    if (e.Kind == SimEventKind.CastReleased)
                    {
                        // The owner stands where he fired, and a cast keeps its aim. The shot itself may be gone already.
                        var owner = player.World.Heroes[e.SourceId - 1];
                        if (owner.Def.Ability((AbilitySlot)e.Amount)?.Shot is ShotDef shot) inAir.Add(new Flight(e, shot, owner.Position, owner.Facing));
                    }
                    if (e.Kind == SimEventKind.AttackStarted || e.Kind == SimEventKind.AttackCancelled || e.Kind == SimEventKind.CastReleased) continue;
                    hits.Add(new[] { tick + 1, e.SourceId, e.TargetId, e.Amount, (e.Flags & SimEventFlags.Lethal) != 0 ? 1 : 0, (int)e.Kind });
                }
                foreach (var flight in inAir)
                    if (player.IsAtEnd || player.World.Projectiles.All(p => p.CastId != flight.CastId)) shots.Add(flight.Row(tick + 1));
                inAir.RemoveAll(f => player.World.Projectiles.All(p => p.CastId != f.CastId));
                // A flood of the same refusal on one tick is shown once.
                refusals.AddRange(data.Rejections.Select(r => (r.Seat, r.Reason)).Distinct().Select(r => new[] { tick + 1, r.Seat, (int)r.Reason }));
            }

            shots.Sort((a, b) => a[0].CompareTo(b[0]));

            var bytes = new MemoryStream();
            for (int i = 0; i < values.Length; i++) WriteColumn(bytes, values[i], differences: i % columns < 2 ? 2 : 1);
            return Convert.ToBase64String(bytes.ToArray());
        }

        private static int Tenths(Direction direction) => (int)Math.Round(Math.Atan2(direction.Y, direction.X) * 1800 / Math.PI);

        /// <summary>What the page needs to draw a cast. Null for a button without an ability.</summary>
        private static object? Ability(AbilityDef? ability) => ability == null ? null : new
        {
            @lock = ability.ControlTick,
            reach = Math.Max(ability.Strikes?.RangeMm ?? 0, ability.Finisher?.RangeMm ?? 0),
            half = ability.Strikes?.HalfAngleDegrees ?? ability.Guard?.HalfAngleDegrees ?? 0,
        };

        /// <summary>A shot from the tick that fired it until it is over.</summary>
        private sealed record Flight(int CastId, int OwnerId, int FiredTick, ShotDef Shot, Vec2 Origin, Direction Way)
        {
            public Flight(SimEvent fired, ShotDef shot, Vec2 origin, Direction way) : this(fired.CastId, fired.SourceId, fired.Tick, shot, origin, way) { }

            /// <summary>The first tick that shows it, owner, width, place, the tick on which it is over, and where that is.</summary>
            public int[] Row(int endTick)
            {
                Vec2 from = PlaceAt(FiredTick + 1), to = PlaceAt(endTick);
                return new[] { FiredTick + 1, OwnerId, Shot.WidthMm, from.X, from.Y, endTick, to.X, to.Y };
            }

            private Vec2 PlaceAt(int tick) =>
                Origin + Way.Offset((int)Math.Min(Shot.RangeMm, (long)Shot.SpeedMmPerSec * (tick - FiredTick) / Simulation.TicksPerSecond));
        }

        private static void WriteColumn(Stream to, int[] column, int differences)
        {
            for (; differences > 0; differences--)
                for (int i = column.Length - 1; i > 0; i--) column[i] -= column[i - 1];

            for (int i = 0; i < column.Length;)
            {
                if (column[i] != 0)
                {
                    int value = column[i++];
                    WriteVarint(to, value > 0 ? 2 * value : -2 * value - 1);
                    continue;
                }
                int start = i;
                while (i < column.Length && column[i] == 0) i++;
                WriteVarint(to, 0);
                WriteVarint(to, i - start);
            }
        }

        private static void WriteVarint(Stream to, int value)
        {
            for (; value > 127; value >>= 7) to.WriteByte((byte)(value & 127 | 128));
            to.WriteByte((byte)value);
        }

        /// <summary>In millimetres, like the game. The page turns north up.</summary>
        private static object Map() => new
        {
            halfWidth = Crossroads.HalfWidthMm,
            halfHeight = Crossroads.HalfHeightMm,
            strips = CrossroadsMap.JunglePaths.Append(CrossroadsMap.Road(Lane.Upper)).Append(CrossroadsMap.Road(Lane.Lower))
                .Select(p => p.Points.SelectMany(v => new[] { v.X, v.Y }).Prepend(p.WidthMm)),
            discs = CrossroadsMap.Cores.Select(c => Disc(c.Center, BaseRadiusMm))
                .Concat(CrossroadsMap.Camps.Select(c => Disc(c.Home, MapCamp.ClearingRadiusMm)))
                .Append(Disc(CrossroadsMap.Pit.Center, CrossroadsMap.Pit.RadiusMm)),
            walls = CrossroadsMap.SightWalls.Select(Corners),
            brush = CrossroadsMap.Brush.Select(Corners),
            camps = CrossroadsMap.Camps.Select(c => Disc(c.Home, MapCamp.ClearingRadiusMm)),
            pit = Disc(CrossroadsMap.Pit.Center, CrossroadsMap.Pit.RadiusMm),
            fountains = CrossroadsMap.Fountains.Select(f => Disc(f.Center, f.RadiusMm)),
            // Team, then the disc. The first two are the cores.
            structures = CrossroadsMap.Cores.Select((c, team) => Disc(c.Center, c.RadiusMm).Prepend(team))
                .Concat(CrossroadsMap.Gates.Select(g => Disc(g.Footprint.Center, g.Footprint.RadiusMm).Prepend((int)g.Team))),
        };

        private static int[] Disc(Vec2 center, int radius) => new[] { center.X, center.Y, radius };
        private static int[] Corners(MapRect r) => new[] { r.SouthWest.X, r.SouthWest.Y, r.NorthEast.X, r.NorthEast.Y };

        private static string Row(int seat)
        {
            string role = new[] { "solo", "jungle", "carry" }[seat % 3], team = seat < 3 ? "Blue" : "Red";
            string shape = seat < 3 ? "<circle cx=\"12\" cy=\"12\" r=\"10\"/>" : "<polygon points=\"12,0 24,12 12,24 0,12\"/>";
            return $"<button type=\"button\" class=\"row {team.ToLowerInvariant()}\" data-hero=\"{seat}\" aria-pressed=\"false\"><svg viewBox=\"0 0 24 24\" aria-hidden=\"true\">{shape}<text x=\"12\" y=\"12.5\">{seat + 1}</text></svg>"
                + $"<span class=\"who\"><b>{team} {seat + 1}</b> <small>{role}</small></span><span class=\"hp\"></span><span class=\"bar\"><i></i></span><span class=\"doing\"></span></button>\n";
        }
    }
}
