using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using NUnit.Framework; using UnityEngine; using UnityStandIns;
namespace Relay.Game.Tests { public class ZzProbe {
 sealed class Stop : Exception { }
 sealed class Disk : ISettingsDisk { public Dictionary<string,string> F = new(); public int At = -1, N; public bool Full; public Action Hook = () => {}; public HashSet<string> Locked = new();
  void S(string w, Action a) { Hook(); if (N++ == At) throw new Stop(); a(); }
  void L(params string[] n) { if (n.Any(Locked.Contains)) throw new IOException("in use"); }
  public string Read(string n) { Hook(); L(n); return F.TryGetValue(n, out var t) ? t : null; }
  public void Write(string n, string t) { Hook(); L(n); if (N++ == At || Full) { F[n] = t.Substring(0, 300); if (Full) throw new IOException("full"); throw new Stop(); } F[n] = t; }
  public void Delete(string n) => S("d", () => { L(n); F.Remove(n); });
  public void Move(string a, string b) => S("m", () => { L(a, b); if (!F.ContainsKey(a)) throw new FileNotFoundException(a); if (F.ContainsKey(b)) throw new IOException("exists"); F[b] = F[a]; F.Remove(a); }); }
 static GameSettings G(int music) { var g = new GameSettings(); g.Set(SettingId.Music, music); return g; }
 static int M(ISettingsDisk d, out int notes) { var g = new SettingsFile(d).Load(); notes = g.Notes.Count; return g[SettingId.Music]; }
 [Test] public void Files() { var o = new StringBuilder();
  // two stops, or a stop and a full disk
  foreach (bool full in new[] { false, true }) for (int first = 0; first < 5; first++) { var d = new Disk(); new SettingsFile(d).Save(G(10)); new SettingsFile(d).Save(G(20)); d.N = 0; d.At = first; try { new SettingsFile(d).Save(G(30)); } catch (Stop) {} d.At = -1; int seen = M(d, out _);
   d.N = 0; if (full) d.Full = true; else d.At = 0; try { new SettingsFile(d).Save(G(40)); } catch (Stop) {} d.At = -1; d.Full = false; int then = M(d, out int notes); o.AppendLine($"{(full ? "stop, then full disk" : "two stops")}, first at step {first}: he had {seen}, wanted 40, gets {then}, notes {notes}{(then != seen && then != 40 ? "   <-- LOST" : "")}"); }
  // a lock while the file changes places
  { var d = new Disk(); new SettingsFile(d).Save(G(10)); new SettingsFile(d).Save(G(20)); d.Locked.Add(SettingsFile.Name); o.AppendLine($"settings.txt in use while loading: gets {M(d, out int n)}, notes {n}, was 20"); }
  { var d = new Disk(); new SettingsFile(d).Save(G(10)); new SettingsFile(d).Save(G(20)); d.Locked.Add(SettingsFile.Old); bool ok = new SettingsFile(d).Save(G(30)); d.Locked.Clear(); o.AppendLine($"settings.old.txt cannot be replaced (read-only): saved {ok}, next start {M(d, out int n)}"); }
  // two games: every way in which the steps of two saves can mix
  int mixes = 0, bad = 0; var odd = new Dictionary<string,int>();
  for (int mask = 0; mask < 1 << 12; mask++) { var d = new Disk(); new SettingsFile(d).Save(G(10)); new SettingsFile(d).Save(G(20)); int turn = 0; var gate = new object(); int m = mask; var done = new bool[2]; int cur = 0; 
   int[] who = Enumerable.Range(0, 12).Select(i => m >> i & 1).ToArray();
   void Wait(int me) { lock (gate) { while (true) { if (done[1 - me]) return; if (turn >= who.Length || who[turn] == me) { turn++; return; } System.Threading.Monitor.Pulse(gate); System.Threading.Monitor.Wait(gate, 20); } } }
   var me = new System.Threading.ThreadLocal<int>(); d.Hook = () => Wait(me.Value); var res = new bool[2];
   var ts = Enumerable.Range(0, 2).Select(k => new System.Threading.Thread(() => { me.Value = k; try { res[k] = new SettingsFile(d).Save(G(50 + 10 * k)); } catch (Exception e) { lock (odd) odd[e.GetType().Name] = 1; } lock (gate) { done[k] = true; System.Threading.Monitor.PulseAll(gate); } })).ToArray();
   if (mask % 8 != 0) continue; foreach (var t in ts) t.Start(); foreach (var t in ts) t.Join(); d.Hook = () => {}; int got = M(d, out int n); mixes++; if (got != 50 && got != 60) { bad++; } else if (n > 0) { odd["note"] = odd.GetValueOrDefault("note") + 1; } if (!res[0] && !res[1]) odd["both failed"] = odd.GetValueOrDefault("both failed") + 1; }
  o.AppendLine($"two games: {mixes} mixes, {bad} end with neither of the two, {string.Join(", ", odd.Select(p => p.Key + " " + p.Value))}");
  // save fails once, is it tried again?
  { var d = new Disk(); var s = new GameSettings(); var w = new SettingsWindow(s, new SettingsFile(d)); var cam = new GameObject("c").AddComponent<Camera>(); w.Open(SettingPage.Sound); s.Set(SettingId.Music, 15); w.Update(default, cam, 1); d.Locked.Add(SettingsFile.New); w.Update(default, cam, 2); string said = w.Message; d.Locked.Clear(); w.Update(default, cam, 5); w.Close(); w.SaveNow(); o.AppendLine($"disk busy once: said '{said}', after closing on disk: {(d.F.Count == 0 ? "nothing" : M(d, out _).ToString())}"); }
  // chooses what is already shown
  { var d = new Disk(); d.F[SettingsFile.Name] = "version 7\ncolours = achroma\nend\n"; var f = new SettingsFile(d); var s = f.Load(); var w = new SettingsWindow(s, f); w.Open(); s.Set(SettingId.Colours, 0); w.Close(); o.AppendLine("chose 'usual' over an unknown one: " + d.F[SettingsFile.Name].Split('\n').First(l => l.StartsWith("colours"))); }
  // a clash inside a line of a newer version
  { string t = "version 7\nkey.q = Q\nkey.w = Q, Gamepad7\nend\n"; var s = SettingsText.Read(t); s.Keys.Set(GameAction.Q, 0, GameKey.C, out _); var again = SettingsText.Read(SettingsText.Write(s)); o.AppendLine($"Q now on {(s.Keys.ActionOf(GameKey.Q)?.ToString() ?? "nobody")}, after a restart on {(again.Keys.ActionOf(GameKey.Q)?.ToString() ?? "nobody")}"); }
  { string l = "x=" + new string('a', 398); var s = SettingsText.Read(l + "\nend"); int a = s.Unknown.Count; o.AppendLine($"unknown line of 400: kept {a}, after the next start {SettingsText.Read(SettingsText.Write(s)).Unknown.Count}"); }
  { var t = new StringBuilder(); var r = new System.Random(1); while (t.Length < 1_000_000) t.Append((char)('a' + r.Next(26))).Append(r.Next(1000000)).Append("=").Append(r.Next(99)).Append('\n'); t.Append("end"); var sw = System.Diagnostics.Stopwatch.StartNew(); var s = SettingsText.Read(t.ToString()); o.AppendLine($"a megabyte of junk: {sw.ElapsedMilliseconds} ms, kept {s.Unknown.Count}"); }
  // memory
  { var s = new GameSettings(); var w = new SettingsWindow(s, null); var cam = new GameObject("c2").AddComponent<Camera>(); var pen = new HudPen(); w.Open(); w.Draw(pen, cam); w.Close(); var rd = new KeyReader(); var c = new SettingsControls(); for (int i = 0; i < 50; i++) { w.Update(default, cam, i); w.Draw(pen, cam); rd.Read(s.Keys); c.Read(false); }
   long A(Action a) { long b = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) a(); return (GC.GetAllocatedBytesForCurrentThread() - b) / 1000; }
   o.AppendLine($"bytes a frame, closed: window {A(() => { w.Update(default, cam, 1); w.Draw(pen, cam); })}, reader {A(() => rd.Read(s.Keys))}, controls {A(() => c.Read(false))}"); }
  File.WriteAllText("/tmp/zz.txt", o.ToString()); } } }
