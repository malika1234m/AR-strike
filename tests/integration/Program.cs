using System;
using System.Threading.Tasks;
using System.Threading.Channels;
using Newtonsoft.Json.Linq;
using Strike.Mobile;

var root = Environment.GetEnvironmentVariable("API") ?? "http://127.0.0.1:8088";
using var a = new Session(root, Environment.GetEnvironmentVariable("SOCKET"));
using var b = new Session(root, Environment.GetEnvironmentVariable("SOCKET"));
var seen = Channel.CreateUnbounded<JObject>();
a.Received += e => seen.Writer.TryWrite(e);
b.Received += e => seen.Writer.TryWrite(e);
async Task<JObject> Wait(string kind, string phase = null)
{
    while (true)
    {
        var e = await seen.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(6));
        if ((string)e["type"] == "ERROR") throw new Exception(e.ToString());
        if ((string)e["type"] == kind && (phase == null || (string)e["snapshot"]["phase"] == phase)) return e;
    }
}
await a.Login("guest", "", "");
await Wait("AUTHENTICATE");
await b.Login("guest", "", "");
await Wait("AUTHENTICATE");
await a.Renew();
await Wait("HEARTBEAT");
Console.WriteLine("PASS · mobile access renewal on the existing socket");
await a.Send("LOBBY_CREATE");
await Wait("MATCH_STATE", "WAITING_FOR_PLAYERS");
await b.Send("LOBBY_JOIN", new {code = a.Code});
while (b.State == null) await Wait("MATCH_STATE");
var ready = new { ready = true, consent = true, arenaSafe = true };
await a.Send("PLAYER_READY", ready);
await b.Send("PLAYER_READY", ready);
await Wait("MATCH_STATE","READY");
await a.Send("MATCH_START");
await Wait("MATCH_STATE", "IN_PROGRESS");
await a.Send("TAG_REQUEST", new { marker = (string)b.State["players"][1]["marker"] });
var accepted = await Wait("TAG_ACCEPTED");
if ((int)accepted["snapshot"]["players"][1]["health"] != 75) throw new Exception("incorrect health");
Console.WriteLine("PASS · two portable Unity C# clients started a live match and confirmed a tag");

var detector = new BadgeDetector();
var frame = new byte[180*180];
for(int n = 0; n < 1024; n++)
{
    var key = n.ToString("x4") + "fedcba987654";
    for(int y=0;y<180;y++)
    for(int x=0;x<180;x++)
        frame[(179-x)*180+y] = BadgeDetector.White(n,x/20-1,y/20-1)?(byte)229:(byte)25;
    if (detector.Observe(frame,180,180,new[]{key},out var confidence) != key || confidence < 0.75f)
        throw new Exception("rotated badge " + n);
    if (detector.Observe(frame,180,180,Array.Empty<string>(),out _) != null)
        throw new Exception("unregistered marker accepted");
}
Console.WriteLine("PASS · all 1,024 synthetic rotated badge IDs and empty-roster rejection");
var mock=new SimulationDetector { Selection="0001fedcba987654" };
if(mock.Observe(null,0,0,new[]{mock.Selection},out _)!=mock.Selection ||
   mock.Observe(null,0,0,new[]{"notregistered"},out _)!=null ||
   detector.Observe(frame,180,180,new[]{"malformed",null},out _)!=null ||
   !ClientRules.ValidCode("ABC12345".Replace('1','Z')) || ClientRules.ValidCode("../admin") ||
   ClientRules.CanTag(false,mock.Selection,9) || ClientRules.CanTag(true,mock.Selection,0) ||
   !ClientRules.Gate(2,4,0).StartsWith("Switch"))throw new Exception("client policy");
Console.WriteLine("PASS · client gating, invalid markers and deterministic provider");
