using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.ServerSentEvents;
using System.Threading;
using System.Threading.Tasks;

namespace KlonsChatAdmin.classes
{
    /// <summary>
    /// Reads server signals over Server-Sent Events, as an alternative to the SignalR hub. Keeps one GET request open
    /// to {serverUrl}/signalsse with the JWT in the Authorization header. "ReceiveMessage" events go to
    /// MessageReceived; any other event (the server's "ping") only keeps the idle watchdog alive. After an error, a
    /// server close, or no data for IdleTimeout, it waits RetryDelay and reconnects; on 401/403 it stops, because the
    /// token has to be renewed by logging in again. The read loop runs on a pool thread, so handlers must switch to
    /// the UI thread themselves.
    /// </summary>
    public sealed class SseSignalClient : IDisposable
    {
        public const string DefaultPath = "/signalsse";
        public const string MessageEventName = "ReceiveMessage";
        public static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(60);
        public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

        // HttpClient's default 100 s timeout would cut the open stream, so it is turned off here;
        // dead connections are caught by the idle watchdog instead.
        static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

        readonly Uri Url;
        readonly string Token;
        CancellationTokenSource Cts;
        Task RunTask;

        /// <summary>Data of a "ReceiveMessage" event.</summary>
        public event Action<string> MessageReceived;

        /// <summary>Connection state text: Connected, Reconnecting, errors, Stopped.</summary>
        public event Action<string> StatusChanged;

        public SseSignalClient(string serverUrl, string token, string path = DefaultPath)
        {
            Url = new Uri(serverUrl.TrimEnd('/') + path);
            Token = token;
        }

        public bool IsRunning => RunTask != null && !RunTask.IsCompleted;

        public void Start()
        {
            if (IsRunning) return;
            Cts?.Dispose();
            Cts = new CancellationTokenSource();
            var ct = Cts.Token;
            RunTask = Task.Run(() => RunAsync(ct));
        }

        public async Task StopAsync()
        {
            if (Cts == null) return;
            Cts.Cancel();
            try { if (RunTask != null) await RunTask.ConfigureAwait(false); }
            catch { }
            Cts.Dispose();
            Cts = null;
            RunTask = null;
        }

        /// <summary>Cancels the read loop without waiting for it (for form closing).</summary>
        public void Dispose()
        {
            try { Cts?.Cancel(); } catch (ObjectDisposedException) { }
        }

        async Task RunAsync(CancellationToken ct)
        {
            bool connectedBefore = false;
            bool firstAttempt = true;
            while (!ct.IsCancellationRequested)
            {
                if (!firstAttempt)
                {
                    Status("Reconnecting");
                    try { await Task.Delay(RetryDelay, ct).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
                firstAttempt = false;

                try
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, Url);
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
                    req.Headers.Accept.ParseAdd("text/event-stream");
                    req.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };

                    using var resp = await Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct)
                        .ConfigureAwait(false);
                    if (resp.StatusCode == HttpStatusCode.Unauthorized || resp.StatusCode == HttpStatusCode.Forbidden)
                    {
                        Status($"Server refused the token ({(int)resp.StatusCode}), log in again");
                        break;
                    }
                    resp.EnsureSuccessStatusCode();

                    Status(connectedBefore ? "Reconnected" : "Connected");
                    connectedBefore = true;

                    using var idle = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    idle.CancelAfter(IdleTimeout);
                    using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                    await foreach (var item in SseParser.Create(stream).EnumerateAsync(idle.Token).ConfigureAwait(false))
                    {
                        idle.CancelAfter(IdleTimeout);
                        if (item.EventType == MessageEventName)
                            Raise(MessageReceived, item.Data);
                    }
                    Status("Closed by server");
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
                catch (OperationCanceledException) { Status("No data from server, connection lost"); }
                catch (Exception ex) { Status($"Error: {ex.Message}"); }
            }
            Status("Stopped");
        }

        void Status(string text) => Raise(StatusChanged, text);

        // A handler that throws (e.g. the form is already closed) must not break the read loop.
        static void Raise(Action<string> handler, string arg)
        {
            try { handler?.Invoke(arg); }
            catch { }
        }
    }
}
