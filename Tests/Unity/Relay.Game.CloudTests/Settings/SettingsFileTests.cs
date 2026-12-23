using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Relay.Game.Tests
{
    /// <summary>T-114: what a player has set is still there tomorrow, whatever happened to his PC in between.</summary>
    public class SettingsFileTests
    {
        private sealed class Stopped : Exception { }

        /// <summary>A disk whose PC stops at a certain step, before it, in the middle of it, or right after it.</summary>
        private sealed class ShakyDisk : ISettingsDisk
        {
            public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
            public int StopAt = -1, Steps;
            public double Part = 1;
            public bool LeavesZeros;
            public Func<string, Exception> Fault = _ => null;
            public Func<string, string, bool> IsLocked = (what, name) => false;
            public int Reads;

            public string Read(string name)
            {
                Reads++;
                Check("read", name);
                return Fault("read") is Exception fault ? throw fault : Files.TryGetValue(name, out string text) ? text : null;
            }

            private void Check(string what, string name)
            {
                if (IsLocked(what, name)) throw new IOException($"{what} {name}");
            }

            public void Write(string name, string text)
            {
                if (IsLocked("write", name)) Files[name] = text.Substring(0, 100); // full after the first bytes
                Check("write", name);
                Step(() => Files[name] = text, () =>
                {
                    string begun = text.Substring(0, (int)(text.Length * Part));
                    Files[name] = LeavesZeros ? begun + new string('\0', text.Length - begun.Length) : begun;
                });
            }

            public void Delete(string name)
            {
                Check("delete", name);
                Step(() => Files.Remove(name));
            }

            public void Move(string from, string to)
            {
                Check("move", from);
                Step(() =>
                {
                    Assert.IsFalse(Files.ContainsKey(to), "a move onto a file fails on Windows");
                    Files.Add(to, Files[from]);
                    Files.Remove(from);
                });
            }

            private void Step(Action all, Action half = null)
            {
                if (Fault("write") is Exception fault) throw fault;
                if (Steps++ != StopAt) all();
                else
                {
                    if (Part > 0) (half ?? all)();
                    throw new Stopped();
                }
            }
        }

        private static GameSettings Some(int seed)
        {
            var random = new Random(seed);
            var settings = new GameSettings();
            foreach (SettingInfo info in SettingInfo.All) settings.Set(info.Id, random.Next(info.Least, info.Most + 1));
            var keys = ((GameKey[])Enum.GetValues(typeof(GameKey))).Where(k => k != GameKey.None && KeyNames.WhyNot(k) == null).ToArray();
            for (int i = 0; i < 25; i++) settings.Keys.Set((GameAction)random.Next(ActionInfo.All.Count), random.Next(2), keys[random.Next(keys.Length)], out _, ClashAnswer.Swap);
            for (int i = 0; i < 6; i++) settings.Keys.Clear((GameAction)random.Next(ActionInfo.All.Count), random.Next(2));
            return settings;
        }

        private static string All(GameSettings s) => string.Join(" ", SettingInfo.All.Select(i => s[i.Id]).Cast<object>()
            .Concat(ActionInfo.All.Select(a => (object)$"{s.Keys.Of(a.Action, 0)}/{s.Keys.Of(a.Action, 1)}")));

        private static readonly string Start = All(new GameSettings());

        [Test]
        public void Everything_comes_back()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                GameSettings settings = Some(seed), read = SettingsText.Read(SettingsText.Write(settings));
                Assert.AreEqual(All(settings), All(read));
                CollectionAssert.IsEmpty(read.Notes);
                CollectionAssert.IsEmpty(read.Unknown);
                Assert.AreEqual(SettingsText.Write(settings), SettingsText.Write(read));
            }
        }

        /// <summary>
        /// The PC stops at every step of a save, before it, after a part of it, and right after it. Next time there are the settings from before or the new
        /// ones, whole, and never the start. And from there the next save works.
        /// </summary>
        [Test]
        public void A_crash_never_loses_it()
        {
            GameSettings first = Some(1), second = Some(2), third = Some(3), fourth = Some(4);
            int old = 0, fresh = 0;
            foreach (int before in new[] { 0, 1, 2 }) // saves that went well
                for (int step = 0; step < 6; step++)
                    foreach (double part in new[] { 0, 0.001, 0.3, 0.999, 1 })
                        foreach (bool zeros in new[] { false, true })
                        {
                            var disk = new ShakyDisk();
                            var file = new SettingsFile(disk);
                            if (before > 0) Assert.IsTrue(file.Save(first));
                            if (before > 1) Assert.IsTrue(file.Save(second));
                            string last = before == 0 ? Start : All(before == 1 ? first : second);
                            (disk.Steps, disk.StopAt, disk.Part, disk.LeavesZeros) = (0, step, part, zeros);
                            bool isStopped = false;
                            try { file.Save(third); }
                            catch (Stopped) { isStopped = true; }
                            disk.StopAt = -1;

                            GameSettings now = file.Load();
                            string what = $"{before} saves, step {step}, {part} of it, zeros {zeros}";
                            Assert.IsTrue(All(now) == All(third) || isStopped && All(now) == last, what);
                            CollectionAssert.IsEmpty(now.Notes, what);
                            if (All(now) == All(third)) fresh++;
                            else old++;

                            Assert.IsTrue(file.Save(fourth), what);
                            Assert.AreEqual(All(fourth), All(new SettingsFile(disk).Load()), what);
                        }
            Assert.IsTrue(old > 20 && fresh > 50, $"{old} {fresh}");
        }

        /// <summary>
        /// Twice in a row: the PC stops at some step of a save, and next day at some step of the next one. What was there after the first time is still there
        /// after the second, or the newer ones are.
        /// </summary>
        [Test]
        public void A_second_crash_never_loses_it_either()
        {
            GameSettings first = Some(1), second = Some(2), third = Some(3), fourth = Some(4);
            int withLeftOver = 0;
            foreach (int before in new[] { 0, 1, 2 })
                for (int step = 0; step < 6; step++)
                    foreach (double part in new[] { 0, 0.5, 1 })
                        for (int nextStep = 0; nextStep < 9; nextStep++)
                            foreach (double nextPart in new[] { 0, 0.5, 1 })
                            {
                                var disk = new ShakyDisk();
                                if (before > 0) new SettingsFile(disk).Save(first);
                                if (before > 1) new SettingsFile(disk).Save(second);
                                Try(disk, third, step, part);
                                GameSettings middle = new SettingsFile(disk).Load();
                                if (SettingsText.IsWhole(disk.Read(SettingsFile.New))) withLeftOver++;
                                bool isDone = Try(disk, fourth, nextStep, nextPart);

                                GameSettings now = new SettingsFile(disk).Load();
                                string what = $"{before} saves, step {step}, {part} of it, then step {nextStep}, {nextPart} of it";
                                Assert.IsTrue(All(now) == All(fourth) || !isDone && All(now) == All(middle), what);
                                CollectionAssert.IsEmpty(now.Notes, what);
                            }
            Assert.Greater(withLeftOver, 100);

            static bool Try(ShakyDisk disk, GameSettings settings, int step, double part)
            {
                (disk.Steps, disk.StopAt, disk.Part) = (0, step, part);
                try { return new SettingsFile(disk).Save(settings); }
                catch (Stopped) { return false; }
                finally { disk.StopAt = -1; }
            }
        }

        /// <summary>First the new file cannot take its place, and then the disk is full. The newest whole ones are in the new file only, and stay.</summary>
        [Test]
        public void Two_faults_in_a_row()
        {
            var disk = new ShakyDisk();
            var file = new SettingsFile(disk);
            Assert.IsTrue(file.Save(Some(1)) && file.Save(Some(2)));
            disk.IsLocked = (what, name) => what == "move" && name == SettingsFile.New;
            Assert.IsFalse(file.Save(Some(3)));
            Assert.AreEqual(All(Some(3)), All(file.Load()));
            Assert.IsFalse(file.Save(Some(4)), "still so");
            Assert.AreEqual(All(Some(3)), All(file.Load()));
            disk.IsLocked = (what, name) => what == "write";
            Assert.IsFalse(file.Save(Some(4)));
            GameSettings read = file.Load();
            Assert.AreEqual((All(Some(3)), 0), (All(read), read.Notes.Count));
            // And nobody writes over a new one that he cannot look at.
            disk.Files[SettingsFile.New] = SettingsText.Write(Some(5));
            disk.IsLocked = (what, name) => what == "read" && name == SettingsFile.New;
            Assert.IsFalse(file.Save(Some(6)));
            disk.IsLocked = (what, name) => false;
            Assert.AreEqual(All(Some(5)), All(file.Load()));
            Assert.IsTrue(file.Save(Some(6)));
            Assert.AreEqual(All(Some(6)), All(file.Load()));
        }

        /// <summary>Something else has a file for a moment, a virus scanner for example. That is not the same as no file.</summary>
        [TestCase(SettingsFile.Name)]
        [TestCase(SettingsFile.New)]
        public void A_file_that_cannot_be_read_now(string locked)
        {
            var disk = new ShakyDisk();
            new SettingsFile(disk).Save(Some(1));
            new SettingsFile(disk).Save(Some(2));
            disk.Files[locked] = SettingsText.Write(Some(3));
            string[] before = Kept();

            // A moment: nobody notices.
            int left = 2;
            disk.IsLocked = (what, name) => what == "read" && name == locked && left-- > 0;
            var file = new SettingsFile(disk);
            GameSettings read = file.Load();
            Assert.AreEqual((All(Some(3)), 0), (All(read), read.Notes.Count));

            // Longer: he is told, the game does not wait for ever, and nothing touches the files, also when they can be read again.
            disk.IsLocked = (what, name) => what == "read" && name == locked;
            disk.Reads = 0;
            read = file.Load();
            CollectionAssert.AreEqual(new[] { SettingsFile.NotRead }, read.Notes);
            Assert.LessOrEqual(disk.Reads, 9);
            read.Set(SettingId.Shake, 1);
            Assert.IsFalse(file.Save(read));
            StringAssert.Contains(locked, file.Problem);
            disk.IsLocked = (what, name) => false;
            Assert.IsFalse(file.Save(read));
            CollectionAssert.AreEqual(before, Kept());

            // Next day, or as soon as somebody reads them again.
            read = file.Load();
            Assert.AreEqual((All(Some(3)), 0), (All(read), read.Notes.Count));
            Assert.IsTrue(file.Save(Some(4)));

            // It could be read at the start, but not when he saves. The new ones wait beside it.
            before = Kept();
            disk.IsLocked = (what, name) => what == "read" && name == SettingsFile.Name;
            Assert.IsFalse(file.Save(Some(5)));
            CollectionAssert.IsSubsetOf(before, Kept());
            disk.IsLocked = (what, name) => false;
            Assert.AreEqual(All(Some(5)), All(file.Load()));
            Assert.IsTrue(file.Save(Some(5)));

            string[] Kept() => disk.Files.OrderBy(f => f.Key, StringComparer.Ordinal).Select(f => f.Key + f.Value).ToArray();
        }

        /// <summary>The good one of before is still there when the file itself is damaged, and a damaged one never takes its place.</summary>
        [Test]
        public void A_damaged_file()
        {
            var disk = new ShakyDisk();
            var file = new SettingsFile(disk);
            file.Save(Some(1));
            file.Save(Some(2));
            disk.Files[SettingsFile.Name] = disk.Files[SettingsFile.Name].Substring(0, 300);
            GameSettings read = file.Load();
            Assert.AreEqual((All(Some(1)), 1), (All(read), read.Notes.Count));
            string damaged = disk.Files[SettingsFile.Name], good = disk.Files[SettingsFile.Old];
            Assert.IsTrue(file.Save(Some(3)));
            Assert.AreEqual((damaged, good), (disk.Files[SettingsFile.Broken], disk.Files[SettingsFile.Old]));
            Assert.AreEqual(All(Some(3)), All(file.Load()));

            // A hole of zeros in the middle, with a good end behind it.
            string whole = disk.Files[SettingsFile.Name];
            disk.Files[SettingsFile.Name] = whole.Substring(0, 200) + new string('\0', 100) + whole.Substring(300);
            Assert.AreEqual((All(Some(1)), 1), (All(file.Load()), file.Load().Notes.Count));

            // Nothing whole anywhere: what can be read is read.
            disk.Files.Clear();
            disk.Files[SettingsFile.Name] = "version 1\nshake = on\nsound.music = 15\nkey.q = X\nkey.w = MouseB";
            read = file.Load();
            Assert.AreEqual((1, 15, GameKey.X, false, 1), (read[SettingId.Shake], read[SettingId.Music], read.Keys.Of(GameAction.Q, 0), read.Keys.HasKey(GameAction.W), read.Notes.Count));
        }

        [TestCase("")]
        [TestCase("end")]
        [TestCase("\0\0\0\0\0\0")]
        [TestCase("{\"json\": true}")]
        [TestCase("= = =\n=\nversion\nversion x\nversion 99999999999999\nkey. = Q\nkey.q\n = 5\nend")]
        [TestCase("\uFEFF\u202Eabc\nend\nend = end\nend")]
        public void Rubbish_is_the_start(string text)
        {
            var disk = new ShakyDisk();
            disk.Files[SettingsFile.Name] = text;
            GameSettings read = new SettingsFile(disk).Load();
            Assert.AreEqual(Start, All(read));
            Assert.IsTrue(new SettingsFile(disk).Save(read));
            Assert.AreEqual(Start, All(new SettingsFile(disk).Load()));
        }

        /// <summary>A line with a key that we do not know goes back as it was. But not when it lost its other key to a clash, or it would want that one again.</summary>
        [Test]
        public void A_line_that_lost_a_key_does_not_come_back()
        {
            GameSettings read = SettingsText.Read("version 9\nkey.attack-move = A\nkey.shop = F13, A\nend");
            Assert.AreEqual((GameAction.AttackMove, 1), (read.Keys.ActionOf(GameKey.A).Value, read.Notes.Count));
            read.Keys.Set(GameAction.AttackMove, 0, GameKey.T, out _);
            read.Keys.Set(GameAction.Ping, 0, GameKey.A, out _);
            GameSettings tomorrow = SettingsText.Read(SettingsText.Write(read));
            Assert.AreEqual((GameAction.Ping, 0), (tomorrow.Keys.ActionOf(GameKey.A).Value, tomorrow.Notes.Count));
            Assert.AreEqual(All(read), All(tomorrow));
        }

        /// <summary>Real files with letters thrown about in them. It always reads, always something that makes sense, and saves again.</summary>
        [Test]
        public void Nothing_in_a_file_stops_the_game()
        {
            var random = new Random(7);
            for (int i = 0; i < 3_000; i++)
            {
                char[] text = SettingsText.Write(Some(i % 20)).ToCharArray();
                for (int hits = random.Next(1, 40); hits > 0; hits--) text[random.Next(text.Length)] = random.Next(4) == 0 ? (char)random.Next(0xFFFF) : text[random.Next(text.Length)];
                GameSettings read = SettingsText.Read(new string(text));
                foreach (SettingInfo info in SettingInfo.All) Assert.AreEqual(info.Allowed(read[info.Id]), read[info.Id]);
                GameKey[] used = ActionInfo.All.SelectMany(a => new[] { read.Keys.Of(a.Action, 0), read.Keys.Of(a.Action, 1) }).Where(k => k != GameKey.None).ToArray();
                CollectionAssert.AllItemsAreUnique(used);
                Assert.IsTrue(used.All(k => KeyNames.WhyNot(k) == null));
                string again = SettingsText.Write(read);
                Assert.IsTrue(SettingsText.IsWhole(again));
                Assert.AreEqual(All(read), All(SettingsText.Read(again)));
            }
        }

        /// <summary>
        /// A newer version wrote things that this one does not know: whole entries, an option, a key. They are still there after this one has saved, and only what
        /// the player changes is changed.
        /// </summary>
        [Test]
        public void A_newer_file_loses_nothing()
        {
            const string newer = "version 7\nhaptics = strong\nkey.emote = Digit5\ncolours = achroma\nsound.music = 25\nkey.w = W, Gamepad7\nkey.q = X\nend\n";
            GameSettings read = SettingsText.Read(newer);
            Assert.AreEqual((25, ColourSight.Usual, GameKey.X, GameKey.W, GameKey.None), (read[SettingId.Music], read.Colours, read.Keys.Of(GameAction.Q, 0), read.Keys.Of(GameAction.W, 0), read.Keys.Of(GameAction.W, 1)));
            read.Set(SettingId.Shake, 1);
            string[] saved = Lines(SettingsText.Write(read));
            CollectionAssert.IsSubsetOf(new[] { "version 7", "haptics = strong", "key.emote = Digit5", "colours = achroma", "key.w = W, Gamepad7", "shake = on", "key.q = X" }, saved);
            Assert.AreEqual(saved, Lines(SettingsText.Write(SettingsText.Read(string.Join("\n", saved)))));

            // Now he chooses himself, also what he already seems to have.
            read.Set(SettingId.Colours, (int)ColourSight.Usual);
            read.Keys.Set(GameAction.W, 1, GameKey.C, out _);
            CollectionAssert.IsSubsetOf(new[] { "colours = usual", "key.w = W, C", "haptics = strong" }, Lines(SettingsText.Write(read)));
            read.Reset(SettingPage.Keys);
            CollectionAssert.Contains(Lines(SettingsText.Write(read)), "key.w = W");

            string[] Lines(string text) => text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
        }

        /// <summary>An older version did not have an action yet. It gets its usual key, but never one that somebody has put elsewhere.</summary>
        [Test]
        public void An_older_file()
        {
            GameSettings read = SettingsText.Read("version 1\nkey.q = B\nend");
            Assert.AreEqual((GameKey.B, false, GameKey.W, GameKey.Tab), (read.Keys.Of(GameAction.Q, 0), read.Keys.HasKey(GameAction.Recall), read.Keys.Of(GameAction.W, 0), read.Keys.Of(GameAction.Table, 0)));
            // Somebody took a key away on purpose. That is something else than an old file.
            Assert.IsFalse(SettingsText.Read("key.hold = none\nend").Keys.HasKey(GameAction.Hold));
        }

        [Test]
        public void One_key_on_two_actions_in_the_file()
        {
            GameSettings read = SettingsText.Read("key.r = Q\nkey.q = Q\nkey.e = Q, E\nend");
            Assert.AreEqual((GameAction.Q, GameKey.None, GameKey.E, false), (read.Keys.ActionOf(GameKey.Q).Value, read.Keys.Of(GameAction.E, 0), read.Keys.Of(GameAction.E, 1), read.Keys.HasKey(GameAction.R)));
            Assert.AreEqual(2, read.Notes.Count);
            StringAssert.Contains("First ability", read.Notes[0]);
        }

        [TestCase("sound.music = 999", 100)]
        [TestCase("sound.music = -5", 0)]
        [TestCase("sound.music = 23", 25)]
        [TestCase("SOUND.Music=35", 35)]
        [TestCase("sound.music = loud", 60)]
        [TestCase("sound.music = 99999999999999999999", 60)]
        [TestCase("sound.music = 10\nsound.music = 20", 20)]
        public void Numbers(string line, int music) => Assert.AreEqual(music, SettingsText.Read(line + "\nend")[SettingId.Music]);

        /// <summary>No disk, a full one, a folder that belongs to somebody else: he plays, and is told once that nothing was kept.</summary>
        [Test]
        public void Without_a_disk()
        {
            foreach (Exception fault in new Exception[] { new IOException("full"), new UnauthorizedAccessException("not yours") })
            {
                var disk = new ShakyDisk();
                var file = new SettingsFile(disk);
                file.Save(Some(1));
                disk.Fault = _ => fault;
                Assert.AreEqual(Start, All(file.Load()));
                Assert.IsFalse(file.Save(Some(2)));
                Assert.AreEqual(fault.Message, file.Problem);
                disk.Fault = _ => null;
                Assert.AreEqual(All(Some(1)), All(file.Load()));
                Assert.IsTrue(file.Save(Some(2)));
                Assert.IsNull(file.Problem);
            }
        }

        [Test]
        public void On_the_real_disk()
        {
            string folder = Path.Combine(Path.GetTempPath(), $"relay-{Guid.NewGuid():N}", "deep");
            try
            {
                var file = new SettingsFile(new SettingsDisk(folder));
                Assert.AreEqual(Start, All(file.Load()));
                for (int seed = 1; seed <= 3; seed++)
                {
                    Assert.IsTrue(file.Save(Some(seed)), file.Problem);
                    Assert.AreEqual(All(Some(seed)), All(new SettingsFile(new SettingsDisk(folder)).Load()));
                }
                CollectionAssert.AreEquivalent(new[] { SettingsFile.Name, SettingsFile.Old }, Directory.GetFiles(folder).Select(Path.GetFileName));
                File.WriteAllBytes(Path.Combine(folder, SettingsFile.Name), new byte[3_000_000]);
                GameSettings read = file.Load();
                Assert.AreEqual((All(Some(2)), 1), (All(read), read.Notes.Count));
                // Far too large, even if it ends well: nobody waits for that.
                File.WriteAllText(Path.Combine(folder, SettingsFile.Name), new string('#', 3_000_000) + "\nend");
                Assert.AreEqual(All(Some(2)), All(file.Load()));

                // A name that is there and is no file to read: that is not "no such file".
                File.Delete(Path.Combine(folder, SettingsFile.Name));
                Directory.CreateDirectory(Path.Combine(folder, SettingsFile.Name));
                Assert.Throws<UnauthorizedAccessException>(() => new SettingsDisk(folder).Read(SettingsFile.Name));
                Assert.IsNull(new SettingsDisk(folder).Read(SettingsFile.New));
                Assert.IsNull(new SettingsDisk(Path.Combine(folder, "nowhere")).Read(SettingsFile.Name));
                CollectionAssert.AreEqual(new[] { SettingsFile.NotRead }, file.Load().Notes);
            }
            finally
            {
                Directory.Delete(Path.GetDirectoryName(folder), true);
            }
        }

        [Test]
        public void The_list_of_settings()
        {
            CollectionAssert.AreEqual(Enum.GetValues(typeof(SettingId)), SettingInfo.All.Select(i => i.Id));
            string[] names = SettingInfo.All.Select(i => i.Key).Concat(ActionInfo.All.Select(a => SettingsText.KeyPrefix + a.Id)).ToArray();
            CollectionAssert.AllItemsAreUnique(names);
            foreach (SettingInfo info in SettingInfo.All)
            {
                Assert.AreEqual(info.Start, info.Allowed(info.Start), info.Name);
                Assert.AreEqual(info.Most, info.Allowed(int.MaxValue), info.Name);
                Assert.AreEqual(info.Least, info.Allowed(int.MinValue), info.Name);
                CollectionAssert.AllItemsAreUnique(info.OptionKeys);
                for (int value = info.Least; value <= info.Most; value += info.Step)
                {
                    Assert.IsTrue(info.TryRead(info.Write(value), out int read));
                    Assert.AreEqual(value, read);
                }
            }
            // SPEC 18 and 19.
            var start = new GameSettings();
            Assert.IsFalse(start.IsOn(SettingId.Shake));
            Assert.AreEqual(0.48f, start.LoudnessOf(SettingId.Music), 0.001f);
            Assert.AreEqual(0.8f, start.LoudnessOf(SettingId.Master), 0.001f);
        }
    }
}
