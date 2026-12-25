using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Relay.Protocol;
using Relay.Rooms;

namespace Relay.Service
{
    /// <param name="Proof">For the platform. With the stand-in just a name.</param>
    /// <param name="Rules"><see cref="GameVersion.RulesHash"/> in hexadecimal.</param>
    public sealed record SignInRequest(string Proof, int Protocol, uint Build, string Rules);

    /// <param name="Session">Goes into the header of every other request: <c>Authorization: Bearer ...</c></param>
    public sealed record SignInReply(string Session, long IdleMs, long LongestMs);

    public sealed record OpenRequest(Guid Id);

    public sealed record JoinRequest(Guid Id, string Code);

    /// <summary>Why a request was not even looked at.</summary>
    public sealed record Refusal(string Why);

    /// <summary>
    /// The rooms over HTTP (docs/design/SERVICE.md). It listens on this machine only, and there is no option for anything else: that needs certificates and real
    /// identities first.
    /// </summary>
    public sealed class ServiceHost : IAsyncDisposable
    {
        private const int MostBodyBytes = 2048, MostHeaderBytes = 8192, MostConnections = 2000;
        private const string PlayerKey = "relay.player", SignInPath = "/v1/sessions";
        private static readonly string[] OwnNames = { "127.0.0.1", "localhost" };

        /// <summary>Strict: what is not in the contract is refused, and so is a number where a name belongs.</summary>
        internal static readonly JsonSerializerOptions Json = Set(new JsonSerializerOptions(JsonSerializerDefaults.Web));

        private readonly WebApplication _app;
        private readonly Lobby _lobby;
        private readonly CancellationTokenSource _stop = new();
        private readonly ConcurrentDictionary<PlayerId, CancellationTokenSource> _waiting = new();
        private readonly ConcurrentDictionary<IPAddress, int> _connections = new();
        private readonly Action<string> _log;
        private readonly ServiceSettings _settings;
        private Task _ticking = Task.CompletedTask;

        private ServiceHost(ServiceSettings settings, IIdentityCheck identity, IMatchServers servers, Action<string> log, int port, TimeProvider? time)
        {
            (_settings, _log) = (settings, log);
            _lobby = new Lobby(settings, servers, log, time);

            // The empty builder reads no file and no variable, so nothing from outside can open another address.
            var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions());
            builder.WebHost.UseKestrelCore().ConfigureKestrel(kestrel =>
            {
                kestrel.AddServerHeader = false;
                kestrel.Limits.MaxRequestBodySize = MostBodyBytes;
                kestrel.Limits.MaxRequestHeadersTotalSize = MostHeaderBytes;
                kestrel.Limits.MaxConcurrentConnections = MostConnections;
                kestrel.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30); // between two requests
                kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(5);
                kestrel.Limits.MinRequestBodyDataRate = new MinDataRate(100, TimeSpan.FromSeconds(5));
                kestrel.Listen(IPAddress.Loopback, port, listen =>
                {
                    listen.Protocols = HttpProtocols.Http1;
                    listen.Use(LimitConnections);
                });
            });
            builder.Services.AddRoutingCore();
            builder.Services.ConfigureHttpJsonOptions(o => Set(o.SerializerOptions));
            builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);
            builder.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context => PlayerOf(context) is PlayerId player
                    ? Bucket($"player {player.Value}", settings.PlayerRate) : Bucket($"{(context.Request.Path == SignInPath ? "sign-in" : "address")} {AddressOf(context)}", settings.StrangerRate)); // apart, so that no flood of nonsense keeps others from signing in
            });

            _app = builder.Build();
            _app.Use(Guard);
            _app.UseRateLimiter();
            _app.UseRouting();
            Map(_app, identity);
        }

        /// <summary>Where it listens.</summary>
        public Uri Address { get; private set; } = null!;

        internal Lobby Lobby => _lobby;

        /// <param name="port">0 finds a free one.</param>
        /// <param name="program">The program that is started for each match, see <see cref="ServiceProgram"/>. Null: this one, without Steam.</param>
        public static Task<ServiceHost> StartAsync(ServiceSettings settings, IIdentityCheck identity, Action<string> log, int port = 0, System.Reflection.Assembly? program = null) =>
            StartAsync(settings, identity, new ProcessServers(program), log, port, null);

        internal static async Task<ServiceHost> StartAsync(ServiceSettings settings, IIdentityCheck identity, IMatchServers servers, Action<string> log, int port, TimeProvider? time)
        {
            var host = new ServiceHost(settings, identity, servers, log, port, time);
            await host._app.StartAsync();
            host.Address = new Uri(host._app.Urls.Single());
            host._ticking = host.TickAsync();
            return host;
        }

        private async Task TickAsync()
        {
            using var timer = new PeriodicTimer(_settings.TickEvery);
            try
            {
                while (await timer.WaitForNextTickAsync(_stop.Token))
                {
                    // One bad moment may not stop the clock for all rooms.
                    try { _lobby.Tick(); }
                    catch (Exception e) { _log($"INCIDENT in the clock: {Describe(e)}"); }
                }
            }
            catch (OperationCanceledException) { }
        }

        /// <summary>
        /// The kind end: refuses new rooms and matches, and is done when the last match has its result and there was time to fetch it. At once when none is played and none has just ended.
        /// Dispose it afterwards. A match has an end of its own (<see cref="RoomSettings.LongestMatchMs"/>), so this has one too.
        /// </summary>
        /// <param name="atOnce">Does not wait any longer.</param>
        public async Task EndAsync(CancellationToken atOnce)
        {
            _lobby.EndSoon();
            _log($"ending: no new rooms and matches. Matches that are played: {_lobby.Undecided}");
            try
            {
                while (!_lobby.IsDone) await Task.Delay(_settings.TickEvery, atOnce);
            }
            catch (OperationCanceledException) { _log($"ending at once. Matches that are void: {_lobby.Undecided}"); }
        }

        public async ValueTask DisposeAsync()
        {
            if (_stop.IsCancellationRequested) return;
            _stop.Cancel();
            await _ticking;
            _lobby.Dispose();
            // Who has not finished his request by then is cut off. Without this, one half a request would hold it open for half a minute.
            using var soon = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await _app.StopAsync(soon.Token);
            await _app.DisposeAsync();
        }

        // ---- what everybody goes through

        /// <summary>Counts the connections of an address, so that one cannot take all.</summary>
        private ConnectionDelegate LimitConnections(ConnectionDelegate next) => async connection =>
        {
            var address = (connection.RemoteEndPoint as IPEndPoint)?.Address ?? IPAddress.None;
            int count = _connections.AddOrUpdate(address, 1, (_, n) => n + 1);
            try
            {
                if (count <= _settings.ConnectionsPerAddress) await next(connection);
                else connection.Abort();
            }
            finally
            {
                if (_connections.AddOrUpdate(address, 0, (_, n) => n - 1) == 0) _connections.TryRemove(new(address, 0));
            }
        };

        private async Task Guard(HttpContext context, RequestDelegate next)
        {
            context.Response.Headers.CacheControl = "no-store";
            // A web page can make a browser send something to this machine under a name of its own. It never comes with ours, and never with JSON unasked.
            if (!OwnNames.Contains(context.Request.Host.Host))
            {
                await Refuse(context, StatusCodes.Status400BadRequest, "WrongHost");
                return;
            }
            string header = context.Request.Headers.Authorization.ToString();
            const string bearer = "Bearer ";
            if (header.StartsWith(bearer, StringComparison.Ordinal) && header.Length == bearer.Length + 2 * Secrets.Bytes)
                context.Items[PlayerKey] = _lobby.WhoHas(header[bearer.Length..]);
            try { await next(context); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
            catch (Exception e) when (e is not Microsoft.AspNetCore.Http.BadHttpRequestException)
            {
                _log($"INCIDENT in {context.Request.Method} {context.GetEndpoint()?.DisplayName}: {Describe(e)}");
                if (!context.Response.HasStarted) await Refuse(context, StatusCodes.Status500InternalServerError, "Broken");
            }
        }

        // Never the message of the exception: what a client has sent could be in it.
        private static string Describe(Exception e) => $"{e.GetType().Name} {e.StackTrace}";

        private static Task Refuse(HttpContext context, int status, string why)
        {
            context.Response.StatusCode = status;
            return context.Response.WriteAsJsonAsync(new Refusal(why), Json);
        }

        private static PlayerId? PlayerOf(HttpContext context) => context.Items.TryGetValue(PlayerKey, out object? player) ? (PlayerId?)player : null;

        private static string AddressOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "";

        private static RateLimitPartition<string> Bucket(string key, (int Burst, int PerSecond) rate) => RateLimitPartition.GetTokenBucketLimiter(key, _ => new TokenBucketRateLimiterOptions
        {
            TokenLimit = rate.Burst, TokensPerPeriod = rate.PerSecond, ReplenishmentPeriod = TimeSpan.FromSeconds(1), QueueLimit = 0, AutoReplenishment = true,
        });

        private static JsonSerializerOptions Set(JsonSerializerOptions json)
        {
            json.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
            json.RespectNullableAnnotations = true;
            json.RespectRequiredConstructorParameters = true;
            json.NumberHandling = JsonNumberHandling.Strict;
            json.MaxDepth = 8;
            json.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            json.Converters.Add(new BigNumbers());
            return json;
        }

        /// <summary>A match number as text. Many readers of JSON make a rounded number of one with 20 digits.</summary>
        private sealed class BigNumbers : JsonConverter<ulong>
        {
            public override ulong Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
                reader.TokenType == JsonTokenType.String && ulong.TryParse(reader.GetString(), out ulong value) ? value : throw new JsonException();

            public override void Write(Utf8JsonWriter writer, ulong value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
        }

        // ---- the operations

        private void Map(IEndpointRouteBuilder routes, IIdentityCheck identity)
        {
            var v1 = routes.MapGroup("/v1");
            routes.MapPost(SignInPath, async (SignInRequest request, HttpContext context) =>
            {
                if (request.Protocol != MessageCodec.ProtocolVersion || request.Build != GameVersion.Build || request.Rules != RulesText) return No(StatusCodes.Status409Conflict, "WrongVersion");
                return await identity.CheckAsync(request.Proof, context.RequestAborted) is Identity who
                    ? _lobby.SignIn(who, AddressOf(context)) is string session
                        ? Results.Ok(new SignInReply(session, (long)_settings.IdleSession.TotalMilliseconds, (long)_settings.LongestSession.TotalMilliseconds))
                        : No(StatusCodes.Status429TooManyRequests, "TooManyFromHere")
                    : No(StatusCodes.Status401Unauthorized, "WrongProof");
            });

            var signedIn = v1.MapGroup("");
            signedIn.AddEndpointFilter(async (context, next) => PlayerOf(context.HttpContext) == null ? No(StatusCodes.Status401Unauthorized, "SignInFirst") : await next(context));
            signedIn.MapPost("/rooms", (OpenRequest request, HttpContext context) =>
                _lobby.IsEnding ? Ending() : _lobby.Open(Me(context), request.Id) is RoomReply reply ? Results.Ok(reply) : No(StatusCodes.Status503ServiceUnavailable, "TooManyRooms"));
            signedIn.MapPost("/rooms/join", (JoinRequest request, HttpContext context) => Results.Ok(_lobby.Join(Me(context), request.Id, request.Code)));
            signedIn.MapPost("/room/action", (RoomRequest request, HttpContext context) =>
                request.Action == RoomAction.StartCheck && _lobby.IsEnding ? Ending() : Results.Ok(_lobby.Do(Me(context), request)));
            signedIn.MapGet("/room", (Delegate)Watch);
            signedIn.MapPost("/matches/{id}/connect", async (ulong id, HttpContext context) => Results.Ok(await _lobby.ConnectAsync(Me(context), id)));
            signedIn.MapGet("/matches/{id}/result", (ulong id, HttpContext context) =>
                _lobby.ResultOf(Me(context), id) is ResultReply reply ? Results.Ok(reply) : No(StatusCodes.Status404NotFound, "NoSuchMatch"));
        }

        internal static readonly string RulesText = GameVersion.RulesHash.ToString("x16");

        private static PlayerId Me(HttpContext context) => PlayerOf(context)!.Value;

        private static IResult Ending() => No(StatusCodes.Status503ServiceUnavailable, "ServiceIsEnding");

        private static IResult No(int status, string why) => Results.Json(new Refusal(why), statusCode: status);

        /// <summary>
        /// The room as it is now. Whoever says which one he has (<c>If-None-Match</c>) gets 304 when it is the same, and with <c>Prefer: wait=20</c> only after so
        /// many seconds in which nothing has changed. Both headers are standard (RFC 9110, RFC 7240).
        /// </summary>
        private async Task<IResult> Watch(HttpContext context)
        {
            var player = Me(context);
            string known = context.Request.Headers.IfNoneMatch.ToString();
            var until = DateTime.UtcNow + WaitOf(context.Request.Headers["Prefer"].ToString());
            // One question for each player. The one before was from a window that is gone, or from someone who tries to use up connections.
            using var mine = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, _stop.Token);
            var before = _waiting.TryGetValue(player, out var other) ? other : null;
            _waiting[player] = mine;
            try { before?.Cancel(); }
            catch (ObjectDisposedException) { }
            try
            {
                while (true)
                {
                    var (reply, news) = _lobby.LookAndWait(player);
                    string tag = $"\"{Secrets.HashOf(JsonSerializer.Serialize(reply with { NowMs = 0 }, Json))[..16]}\"";
                    if (tag != known)
                    {
                        context.Response.Headers.ETag = tag;
                        return Results.Ok(reply);
                    }
                    var left = until - DateTime.UtcNow;
                    if (left <= TimeSpan.Zero || mine.IsCancellationRequested) return Results.StatusCode(StatusCodes.Status304NotModified);
                    try { await news.WaitAsync(left, mine.Token); }
                    catch (Exception e) when (e is TimeoutException or OperationCanceledException) { }
                }
            }
            finally { _waiting.TryRemove(new(player, mine)); }
        }

        private TimeSpan WaitOf(string prefer)
        {
            const string wait = "wait=";
            if (!prefer.StartsWith(wait, StringComparison.Ordinal) || !int.TryParse(prefer[wait.Length..], out int seconds) || seconds <= 0) return TimeSpan.Zero;
            return seconds < _settings.LongestWait.TotalSeconds ? TimeSpan.FromSeconds(seconds) : _settings.LongestWait;
        }
    }
}
