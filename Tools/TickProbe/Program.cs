using Relay.Protocol; using Relay.Server; using Relay.Sim; using System.Diagnostics;
var ch = LocalNetwork.Connect(int.Parse(args[0])); var clock = Stopwatch.StartNew(); bool joined=false; var buf=new byte[MessageCodec.MaxMessageBytes]; int q=0; double lastAt=0; int lastTick=-1; var gaps=new List<(double,int)>(); 
while (clock.Elapsed.TotalSeconds < double.Parse(args[1]) && ch.State != ChannelState.Closed) {
  ch.Poll(clock.ElapsedMilliseconds);
  if (!joined && ch.State==ChannelState.Open) { Send(new JoinMessage(GameVersion.Build, GameVersion.RulesHash, 1, SeatToken.For(0))); joined=true; }
  while (ch.TryReceive(out var m)) { MessageCodec.Decode(m.Payload.Span, MessageSender.Server, out var r); if (r is SnapshotMessage s) { double at=clock.Elapsed.TotalMilliseconds; if (lastTick>=0 && s.Tick>0) gaps.Add((at-lastAt,s.Tick)); lastAt=at; lastTick=s.Tick; if (s.IsFull) Send(new SnapshotAckMessage(s.Tick)); if (s.Tick>0 && s.Tick%30==0) Send(new CommandMessage(1,new[]{new CommandIntent(++q,0,Verb.Move,0,s.Tick<900?-30000:0,26000)})); } }
  Thread.Sleep(1);
}
Console.WriteLine("client: longest waits for a snapshot (66.7 is normal): "+string.Join("; ",gaps.OrderByDescending(g=>g.Item1).Take(8).Select(g=>$"{g.Item1:0} ms before tick {g.Item2}")));
void Send(Message m){ MessageCodec.Encode(m,buf,out int n); ch.Send(ChannelLane.Reliable, buf.AsSpan(0,n)); }
