using System;
using System.Threading.Tasks;
using System.Threading.Channels;
using Newtonsoft.Json.Linq;
using Strike.Mobile;

CameraChecks.Run();
if (args.Length == 1 && args[0] == "--camera-only") return;

var root = Environment.GetEnvironmentVariable("API") ?? "http://127.0.0.1:8088";
using var a = new Session(root, Environment.GetEnvironmentVariable("SOCKET"));
using var b = new Session(root, Environment.GetEnvironmentVariable("SOCKET"));
using var c = new Session(root, Environment.GetEnvironmentVariable("SOCKET"));
var seen = Channel.CreateUnbounded<JObject>();
c.Received += e => seen.Writer.TryWrite(e);
a.Received += e => seen.Writer.TryWrite(e);
b.Received += e => seen.Writer.TryWrite(e);
async Task<JObject> Wait(string kind, string phase = null)
{
    using var limit = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(8));
    while (true)
    {
        var e = await seen.Reader.ReadAsync(limit.Token);
        if ((string)e["type"] is "ERROR" or "TAG_REJECTED") throw new Exception(e.ToString());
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
await c.Login("guest","","");
await Wait("AUTHENTICATE");
await c.Send("LOBBY_JOIN",new {code=a.Code});
while (c.State == null) await Wait("MATCH_STATE");
var ready = new { ready = true, consent = true, arenaSafe = true };
await a.Send("PLAYER_READY", ready);
await b.Send("PLAYER_READY", ready);
await c.Send("PLAYER_READY", ready);
await Wait("MATCH_STATE","READY");
await a.Send("MATCH_START");
await Wait("MATCH_STATE", "IN_PROGRESS");
JToken Player(JObject state, string id)
{
    foreach (var player in state["players"]) if ((string)player["id"]==id) return player;
    throw new Exception("Missing player");
}

async Task CameraHit(Session shooter, Session recipient, Session bystander)
{
    var until = DateTime.UtcNow.AddSeconds(5);
    while ((string)shooter.State["phase"]!="IN_PROGRESS" || (string)recipient.State["phase"]!="IN_PROGRESS")
    {
        if (DateTime.UtcNow>until)throw new Exception("Late match start");
        await Task.Delay(10);
    }
    var before=Player(recipient.State,recipient.Id);
    var unchanged=(int)Player(shooter.State,bystander.Id)["health"];
    var actual=new TaskCompletionSource<JObject>(TaskCreationOptions.RunContinuationsAsynchronously);
    void OnRecipient(JObject e)
    {
        if(e["snapshot"] is JObject snap && Aim.Damage(before,Player(snap,recipient.Id))>0)
            actual.TrySetResult(snap);
    }
    recipient.Received+=OnRecipient;
    try
    {
        var target=(string)Player(shooter.State,recipient.Id)["marker"];
        var distractor=(string)Player(shooter.State,bystander.Id)["marker"];
        var observed=CameraChecks.Acquire(shooter.State,shooter.Id,target,distractor);
        await shooter.Send("TAG_REQUEST",new {marker=observed});
        var accepted=await Wait("TAG_ACCEPTED");
        var remote=await actual.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var after=Player(remote,recipient.Id);
        if((int)after["health"]!=75 || Aim.Damage(before,after)!=25 || Aim.Damage(after,after)!=0 ||
           (int)Player(remote,bystander.Id)["health"]!=unchanged ||
           (int)Player((JObject)accepted["snapshot"],recipient.Id)["health"]!=75)
            throw new Exception("Hit was not synchronized");
    }
    finally {recipient.Received-=OnRecipient;}
}

await CameraHit(a,b,c);
await CameraHit(b,c,a);
Console.WriteLine("PASS · three live clients, two synthetic camera hits, exact recipients lost 25 HP each, bystander unchanged");

var detector = new BadgeDetector();
var frame = new byte[180*180];
for(int n = 0; n < 1024; n++)
{
    var key = n.ToString("x4") + "fedcba987654";
    ulong payload=Convert.ToUInt64(key,16);
    for(int y=0;y<180;y++)
    for(int x=0;x<180;x++)
        frame[(179-x)*180+y] = BadgeDetector.White(payload,x/15,y/15)?(byte)229:(byte)25;
    if (detector.Observe(frame,180,180,new[]{key},out var confidence) != key || confidence < 0.75f)
        throw new Exception("rotated badge " + n);
    if (detector.Observe(frame,180,180,Array.Empty<string>(),out _) != null)
        throw new Exception("unregistered marker accepted");
}
Console.WriteLine("PASS · all 1,024 synthetic rotated session badges and empty-roster rejection");
var mock=new SimulationDetector { Selection="0001fedcba987654" };
if(mock.Observe(null,0,0,new[]{mock.Selection},out _)!=mock.Selection ||
   mock.Observe(null,0,0,new[]{"notregistered"},out _)!=null ||
   detector.Observe(frame,180,180,new[]{"malformed",null},out _)!=null ||
   !ClientRules.ValidCode("ABC12345".Replace('1','Z')) || ClientRules.ValidCode("../admin") ||
   ClientRules.CanTag(false,mock.Selection,9) || ClientRules.CanTag(true,mock.Selection,0) ||
   !ClientRules.Gate(2,4,0).StartsWith("Switch"))throw new Exception("client policy");
Console.WriteLine("PASS · client gating, invalid markers and deterministic provider");
