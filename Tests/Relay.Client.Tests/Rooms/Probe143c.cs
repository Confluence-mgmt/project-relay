using System.Net;
using System.Text;
using Relay.Client.Rooms;
using Xunit.Abstractions;
namespace Relay.Client.Tests.Rooms
{
    public class Probe143c(ITestOutputHelper o)
    {
        [Theory] [InlineData("missing")] [InlineData("null")] [InlineData("extra")] [InlineData("newlevel")]
        public async Task C1_Older(string how)
        {
            await using var place = await Place.OpenAsync(); using var mia = new Friend(place.Address, "Mia");
            mia.Wire.Fault = async (q, real) => { var a = await real(); string t = await a.Content.ReadAsStringAsync(); t = how switch { "missing" => t.Replace(",\"botLevel\":\"beginner\"", ""), "null" => t.Replace("\"botLevel\":\"beginner\"", "\"botLevel\":null"), "newlevel" => t.Replace("\"botLevel\":\"beginner\"", "\"botLevel\":\"easy\""), _ => t.Replace("\"botLevel\":", "\"brandNew\":[1],\"botLevel\":") }; a.Content = new StringContent(t, Encoding.UTF8, "application/json"); return a; };
            var p = await mia.DoneAsync(mia.Client.Open()); string end = "";
            try { await mia.UntilAsync(() => mia.Client.Status == RoomClientStatus.Online && mia.Client.Room != null, "x", 6); end = "reads the room, level " + mia.Client.Room!.BotLevel; } catch (Exception) { end = "never reads it"; }
            o.WriteLine($"{how}: press {p.Problem} {p.Outcome}; {mia.Client.Status} {mia.Client.Problem}; {end}");
        }
    }
}
