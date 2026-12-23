using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Relay.Protocol;

namespace Relay.Client.Rooms
{
    /// <summary>What came back. Status 0: nothing did.</summary>
    internal sealed class Answer
    {
        public Answer(int status, byte[] body, string? tag, string fault) => (Status, Body, Tag, Fault) = (status, body, tag, fault);

        public static Answer None(string fault) => new Answer(0, Array.Empty<byte>(), null, fault);

        public int Status { get; }
        public byte[] Body { get; }
        public string? Tag { get; }

        /// <summary>For the log.</summary>
        public string Fault { get; }

        /// <summary>The reason of the service, when it refuses.</summary>
        public string? Why
        {
            get
            {
                try { return JsonNode.Parse(Body).TextOrNull("why"); }
                catch (FormatException) { return null; }
            }
        }
    }

    /// <summary>
    /// HTTP and nothing else. Every method is one request, and none ever fails: then there is an answer that says so. Of an exception only the kind goes on, because its text
    /// can hold what was sent.
    /// </summary>
    internal sealed class RoomLine : IDisposable
    {
        private const int MostAnswerBytes = 64 * 1024;

        private readonly HttpClient _http;

        public RoomLine(Uri service, HttpMessageHandler? handler)
        {
            if (!service.IsAbsoluteUri || service.Scheme != Uri.UriSchemeHttps && !(service.Scheme == Uri.UriSchemeHttp && service.IsLoopback))
                throw new ArgumentException("The room service needs https. Only on this machine http will do.", nameof(service));
            // Sent on to somewhere else, the session would go along. And nobody stands between a program and its own machine.
            handler ??= new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = !service.IsLoopback };
            _http = new HttpClient(handler) { BaseAddress = service, Timeout = Timeout.InfiniteTimeSpan, MaxResponseContentBufferSize = MostAnswerBytes };
        }

        public void Dispose() => _http.Dispose();

        public async Task<Answer> SignInAsync(Task<string> proof, CancellationToken stop)
        {
            const string path = "/v1/sessions";
            byte[] body;
            try
            {
                body = JsonNode.Write(("proof", await proof.ConfigureAwait(false)), ("protocol", (int)MessageCodec.ProtocolVersion), ("build", GameVersion.Build), ("rules", GameVersion.RulesHash.ToString("x16")));
            }
            catch (Exception e) { return Answer.None($"the proof: {e.GetType().Name}"); }
            return await SendAsync(path, body, null, null, 0, stop).ConfigureAwait(false);
        }

        public Task<Answer> AskAsync(string path, byte[]? body, string session, CancellationToken stop) => SendAsync(path, body, session, null, 0, stop);

        public Task<Answer> NewsAsync(string session, string? tag, int waitSeconds, CancellationToken stop) => SendAsync("/v1/room", null, session, tag, waitSeconds, stop);

        private async Task<Answer> SendAsync(string path, byte[]? body, string? session, string? tag, int waitSeconds, CancellationToken stop)
        {
            string what = $"{(body == null ? "GET" : "POST")} {path}";
            try
            {
                using var request = new HttpRequestMessage(body == null ? HttpMethod.Get : HttpMethod.Post, path);
                if (body != null)
                {
                    request.Content = new ByteArrayContent(body);
                    request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                }
                if (session != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session);
                if (tag != null) request.Headers.TryAddWithoutValidation("If-None-Match", tag);
                if (waitSeconds > 0) request.Headers.TryAddWithoutValidation("Prefer", $"wait={waitSeconds}");
                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseContentRead, stop).ConfigureAwait(false);
                int status = (int)response.StatusCode;
                return new Answer(status, await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false), response.Headers.ETag?.ToString(), $"{what}: {status}");
            }
            catch (Exception e) { return Answer.None($"{what}: {e.GetType().Name}"); }
        }
    }
}
