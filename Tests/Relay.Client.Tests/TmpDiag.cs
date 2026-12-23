using Relay.Protocol; using Relay.Sim;
namespace Relay.Client.Tests { public class TmpDiag {
 [Fact] public void Look() {
  var sb = new System.Text.StringBuilder();
  foreach (var slot in new[]{AbilitySlot.Q,AbilitySlot.E,AbilitySlot.R}) foreach (bool windup in new[]{false,true}) foreach (int rtt in new[]{30,80,140}) foreach (int wait in new[]{100,110,120,130}) {
   var s = new SmallServer(rtt, setUp: w => { w.Heroes[0].Position = new Vec2(0,0); w.Heroes[3].Position = new Vec2(1900,0); });
   s.Run(1000);
   if (windup) { s.Client.Attack(4); s.RunUntil(() => s.Own.Windup.HasValue, 200); }
   s.Run(wait); double t = s.Own.Tick; s.Client.Cast(slot, new Vec2(0,1)); s.Run(1000);
   var st = s.Events.Where(e => e.Kind == SimEventKind.CastStarted).Select(e => e.Tick);
   sb.AppendLine($"{slot} windup={windup} {rtt} {wait}: pressed {t:0.00} server {string.Join(",", st)} corr {string.Join(" ", s.Corrections.Select(c => c.Tick + ":" + c.SizeMm))}");
  }
  throw new Exception(sb.ToString());
 } } }
