using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Strike.Mobile
{
    // All notifications resume on the caller's synchronization context.
    public sealed class Session : IDisposable
    {
        readonly Uri root, endpoint;
        readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        readonly SemaphoreSlim writes = new SemaphoreSlim(1);
        readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        ClientWebSocket socket;
        int sequence;
        string token, refresh, match;
        DateTime expires;
        public bool RenewalDue => Online && token!=null && DateTime.UtcNow.AddMinutes(2)>=expires;
        public string Id { get; private set; }
        public string Code { get; private set; }
        public bool Online => socket?.State == WebSocketState.Open;
        public JObject State { get; private set; }
        public event Action<JObject> Received;
        public event Action<string> Lost;

        public Session(string url, string socketUrl = null)
        {
            root = new Uri(url);
            endpoint = socketUrl == null ? new UriBuilder(root) { Scheme = root.Scheme == "https" ? "wss" : "ws", Path = "/ws/v1" }.Uri : new Uri(socketUrl);
            if (endpoint.Scheme != "wss" && !(endpoint.IsLoopback && endpoint.Scheme == "ws"))
                throw new ArgumentException("Use WSS for remote arenas.");
            if (root.Scheme != "https" && !(root.IsLoopback && root.Scheme == "http"))
                throw new ArgumentException("Use HTTPS for remote arenas.");
        }

        public async Task<JToken> Rest(string path, object data = null, string method = "GET")
        {
            using var req = new HttpRequestMessage(new HttpMethod(method), new Uri(root, "/api/v1/" + path));
            if (token != null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (data != null) req.Content = new StringContent(JsonConvert.SerializeObject(data), Encoding.UTF8, "application/json");
            using var response = await http.SendAsync(req, lifetime.Token);
            if(!response.IsSuccessStatusCode)
                throw new HttpRequestException((int)response.StatusCode switch {
                    401 => "Sign in again or check your credentials.",
                    400 => "Check your input and try again.",
                    409 => "That name is taken.",
                    429 => "Too many attempts. Wait a minute.",
                    _ => "Service unavailable. Please retry."
                });
            var text = await response.Content.ReadAsStringAsync();
            return text.Length == 0 ? JValue.CreateNull() : JToken.Parse(text);
        }

        public async Task Login(string mode, string username, string password)
        {
            var data = await Rest("auth/" + mode, new { username, password }, "POST");
            SetCredentials(data);
            await Connect();
        }

        void SetCredentials(JToken data)
        {
            token = (string)data["accessToken"];
            refresh = (string)data["refreshToken"];
            Id = (string)data["id"];
            expires = data["expires"].Value<DateTime>().ToUniversalTime();
        }

        public async Task Renew()
        {
            SetCredentials(await Rest("auth/refresh", new {refreshToken = refresh}, "POST"));
            await Send("AUTHENTICATE", new {token});
        }

        public async Task Reconnect()
        {
            SetCredentials(await Rest("auth/refresh", new { refreshToken = refresh }, "POST"));
            await Connect();
        }

        async Task Connect()
        {
            var old=socket;
            socket = new ClientWebSocket();
            old?.Dispose();
            using var deadline=Deadline(10);
            await socket.ConnectAsync(endpoint, deadline.Token);
            sequence = 0;
            _ = Read(socket);
            await Send("AUTHENTICATE", new { token });
        }

        CancellationTokenSource Deadline(int seconds)
        {
            var timeout=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
            return timeout;
        }
        public async Task Send(string type, object payload = null)
        {
            var current = socket;
            await writes.WaitAsync(lifetime.Token);
            try
            {
                if (current == null || current != socket || !Online) throw new InvalidOperationException("Offline");
                var obj = payload == null ? new JObject() : JObject.FromObject(payload);
                obj["version"] = 1;
                obj["type"] = type;
                obj["eventId"] = Guid.NewGuid().ToString("N");
                obj["seq"] = ++sequence;
                if (match != null) obj["matchId"] = match;
                var bytes = Encoding.UTF8.GetBytes(obj.ToString(Formatting.None));
                using var timeout=Deadline(5);
                await current.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, timeout.Token);
            }
            finally { writes.Release(); }
        }

        async Task Read(ClientWebSocket current)
        {
            var buffer = new byte[32768];
            try
            {
                while (current == socket && Online)
                {
                    using var timeout=Deadline(20);
                    int count = 0;
                    WebSocketReceiveResult part;
                    do
                    {
                        if (count == buffer.Length) throw new FormatException("State too large");
                        part = await current.ReceiveAsync(new ArraySegment<byte>(buffer, count, buffer.Length - count), timeout.Token);
                        if (part.MessageType == WebSocketMessageType.Close) throw new WebSocketException();
                        count += part.Count;
                    } while (!part.EndOfMessage);
                    if (current != socket) return;
                    var evt = JObject.Parse(Encoding.UTF8.GetString(buffer, 0, count));
                    if ((int)evt["version"] != 1) throw new FormatException("Update required");
                    var kind = (string)evt["type"];
                    if (evt["snapshot"] is JObject state)
                    {
                        match = (string)evt["matchId"];
                        State = state;
                        Code = (string)state["code"];
                    }
                    if (kind == "LOBBY_LEAVE") { Code = match = null; State = null; }
                    Received?.Invoke(evt);
                    if (kind == "AUTHENTICATE" && Code != null && current==socket) await Send("RECONNECT", new { code = Code });
                }
            }
            catch (Exception)
            {
                if (current != socket || lifetime.IsCancellationRequested) return;
                current.Abort();
                Lost?.Invoke("Connection lost. Reconnect or leave.");
            }
        }

        public void Dispose()
        {
            if(lifetime.IsCancellationRequested)return;
            Received=null; Lost=null;
            lifetime.Cancel();
            socket?.Dispose();
            socket=null; http.Dispose(); lifetime.Dispose();
        }
    }
}
