using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using AccSaber.Utils.Misc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Zenject;

namespace AccSaber.API
{
    /// <summary>Provides shared HTTP helpers for sending requests to AccSaber services.</summary>
    internal class APIHandler
    {
        [Inject] private readonly PlayerSocialLife playerInfo = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler throttler = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly JsonSerializerSettings serializerSettings = null!;

        private readonly TimeSpan badHealthTimeout = TimeSpan.FromMinutes(10);
        private readonly ConcurrentDictionary<string, (DateTime lastFailedCheck, bool isHealthy)> serverHealthCache = [];
        private readonly AsyncLock serverHealthLock = new();
        private readonly HashSet<string> blockedEndpoints401 = [];
        private bool hasAuth = false;

        internal TimeSpan ClientTimeout
        {
            get => client.Timeout; set => client.Timeout = value;
        }

        private HttpClient client = new()
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        // Allows the test assembly to exercise the real request/retry code without network access.
        internal void SetHttpMessageHandlerForTests(HttpMessageHandler handler)
        {
            client.Dispose();
            client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(5)
            };
        }

        public event Action<string, bool>? OnHealthUpdated;

        /// <summary>
        /// Configures the shared HTTP client with authentication headers using the provided access and refresh tokens.
        /// </summary>
        /// <remarks>Sets the Authorization header to a Bearer token and adds a Cookie header containing
        /// accessToken and refreshToken. Mutates the shared  HttpClient's DefaultRequestHeaders; calling
        /// repeatedly may append duplicate Cookie headers.</remarks>
        /// <param name="authInfo">Authentication information containing AccessToken and RefreshToken used to set the Authorization and Cookie
        /// headers.</param>
        internal void SetAuthForClient(AccsaberAPI.AuthInfo authInfo)
        {
            client.DefaultRequestHeaders.Add("Cookie", $"accessToken={authInfo.AccessToken}; refreshToken={authInfo.RefreshToken}");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authInfo.AccessToken);
            hasAuth = true;
        }

        /// <summary>
        /// Sends the given <see cref="HttpRequestMessage"/> using the shared HTTP client with built-in
        /// throttling, retry and timeout handling.
        /// </summary>
        /// <remarks>
        /// Behaviour details:
        /// - If a <see cref="Throttler"/> is provided it will be awaited before each request attempt.
        /// - Respects the provided <paramref name="ct"/> (<see cref="CancellationToken"/>); if cancelled the
        ///   call returns immediately with failure.
        /// - HTTP 4xx responses are considered client errors and will not be retried (the method will return failure).
        /// - On <see cref="TaskCanceledException"/> (typically a request timeout) the method will attempt to
        ///   recover by forcing the connection to close on the next attempt (by setting the request header
        ///   <c>Connection: close</c>) and adjusting the retry counter to allow an additional attempt.
        /// - For other transient exceptions the method will perform exponential backoff retries. The initial
        ///   retry delay is 500 ms and doubles for each subsequent retry.
        /// - Logging is performed through <c>Plugin.Log</c>. Set <paramref name="quiet"/> to true to suppress
        ///   non-critical logs (info/error/debug messages will be minimized).
        /// </remarks>
        /// <param name="request">The prepared <see cref="HttpRequestMessage"/> to send. Must be    non-null.</param>
        /// <param name="throttler">Optional throttler used to rate-limit API calls. If provided, <c>Call()</c> is awaited before sending.</param>
        /// <param name="quiet">When true, reduce logging output (useful for bulk or background requests).</param>
        /// <param name="maxRetries">Maximum number of attempts (including the initial attempt). Defaults to 3.</param>
        /// <param name="ct">Cancellation token used to cancel the operation.</param>
        /// <returns>
        /// A tuple where <c>Success</c> is true when a successful HTTP response was received and <c>Content</c>
        /// contains the response content. On failure <c>Success</c> is false and <c>Content</c> is null.
        /// </returns>
        private async Task<(bool success, HttpResponseMessage? response)> CallAPI_Internal(HttpRequestMessage request, Throttler? throttler, bool quiet = false, int maxRetries = 3, CancellationToken ct = default)
        {
            const int initialRetryDelayMs = 500;
            bool closeRequest = false;
            string endpoint = request.RequestUri.AbsolutePath;

            if (ct.IsCancellationRequested)
            {
                Plugin.Log?.Warn("API call skipped due to CancellationToken.");
                return (false, null);
            }

            {
                int questionMarkIndex = endpoint.IndexOf('?');
                if (questionMarkIndex >= 0)
                    endpoint = endpoint[..questionMarkIndex];
            }

            if (blockedEndpoints401.Contains(endpoint))
            {
                if (hasAuth)
                {
                    Plugin.Log?.Info("Auth has been restored, clearing blocked endpoints.");
                    blockedEndpoints401.Clear();
                }
                else
                {
                    Plugin.Log?.Warn($"API call to {endpoint} skipped since the endpoint is currently blocked due to previous failures.");
                    return (false, null);
                }
            }

            HttpRequestMessage Clone()
            {
                return new(request.Method, request.RequestUri)
                {
                    Content = request.Content
                };
            }

            HttpResponseMessage? response = null;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    if (throttler is not null)
                        await throttler.Call();

                    Plugin.Log?.Debug("API Call: " + request.RequestUri);

                    if (closeRequest)
                    {
                        HttpRequestMessage requestClone = Clone();
                        requestClone.Headers.ConnectionClose = true;
                        response = await client.SendAsync(requestClone, ct).ConfigureAwait(false);
                        closeRequest = false;
                    }
                    else response = await client.SendAsync(Clone(), ct).ConfigureAwait(false);

                    int status = (int)response.StatusCode;
                    if (status is >= 400 and < 500)
                    {
                        if (!quiet)
                        {
                            Plugin.Log?.Error("API request failed, skipping retries due to error code (" + status + ").\nPath: " + request.RequestUri);

                            string errorContentStr = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                            if (!string.IsNullOrEmpty(errorContentStr))
                            {
                                JObject errorContent = JObject.Parse(errorContentStr);

                                Plugin.Log?.Debug($"API failure reason: {errorContent["message"]}");
                            }
                        }

                        if (status == 401)
                        {
                            await playerInfo.LoadTask;

                            if (playerInfo.AuthInfo is not null && playerInfo.AuthInfo.ExpirationDate > DateTime.UtcNow)
                                continue;

                            Plugin.Log?.Warn("API request failed with 401 Unauthorized. This may indicate that the access token has expired or is invalid, attempting a re-authentication.");
                            hasAuth = false;

                            await playerInfo.SetLoadInitTask();
                            await playerInfo.LoadTask;

                            if (playerInfo.AuthInfo is not null)
                            {
                                Plugin.Log?.Info("Re-authentication successful, continuing original request and clearing blocked endpoints.");
                                blockedEndpoints401.Clear();
                            }
                            else
                            {
                                Plugin.Log?.Critical("Authentication Failed! Blocking endpoint until auth is back.");
                                blockedEndpoints401.Add(endpoint);
                                break;
                            }
                        }
                        else break;
                    }

                    response.EnsureSuccessStatusCode();

                    return (true, response);
                }
                catch (Exception e)
                {
                    if (e is TaskCanceledException)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            Plugin.Log?.Warn("API call has been canceled through cancel token.");
                            break;
                        }

                        if (!quiet)
                        {
                            Plugin.Log?.Error($"API request failed with a TaskCanceledException, meaning the request almost certainly timed out. Clearing pool and retrying one more time.");
                            Plugin.Log?.Debug(e);
                        }

                        if (closeRequest)
                            continue;

                        attempt = Math.Max(maxRetries - 2, 0);
                        closeRequest = true;
                        continue;
                    }

                    if (!quiet)
                    {
                        Plugin.Log?.Error($"API request failed (attempt {attempt}/{maxRetries})\nPath: {request.RequestUri}\nError: {e.Message}");
                        Plugin.Log?.Debug(e);
                    }

                    if (attempt < maxRetries)
                    {
                        // Exponential backoff delay
                        int delay = initialRetryDelayMs * (int)Math.Pow(2, attempt - 1);
                        if (!quiet) Plugin.Log?.Info($"Retrying in {delay} ms...");
                        await Task.Delay(delay).ConfigureAwait(false);
                    }
                    else
                    {
                        if (!quiet)
                            Plugin.Log?.Error($"API request failed after {maxRetries} attempts. Returning failure.");
                        return (false, response);
                    }
                }
            }

            return (false, response);
        }

        /// <summary>
        /// Sends the given <see cref="HttpRequestMessage"/> using the shared HTTP client with built-in
        /// throttling, retry and timeout handling.
        /// </summary>
        /// <remarks>
        /// Behaviour details:
        /// - If a <see cref="Throttler"/> is provided it will be awaited before each request attempt.
        /// - Respects the provided <paramref name="ct"/> (<see cref="CancellationToken"/>); if cancelled the
        ///   call returns immediately with failure.
        /// - HTTP 4xx responses are considered client errors and will not be retried (the method will return failure).
        /// - On <see cref="TaskCanceledException"/> (typically a request timeout) the method will attempt to
        ///   recover by forcing the connection to close on the next attempt (by setting the request header
        ///   <c>Connection: close</c>) and adjusting the retry counter to allow an additional attempt.
        /// - For other transient exceptions the method will perform exponential backoff retries. The initial
        ///   retry delay is 500 ms and doubles for each subsequent retry.
        /// - Logging is performed through <c>Plugin.Log</c>. Set <paramref name="quiet"/> to true to suppress
        ///   non-critical logs (info/error/debug messages will be minimized).
        /// </remarks>
        /// <param name="request">The prepared <see cref="HttpRequestMessage"/> to send. Must be    non-null.</param>
        /// <param name="throttler">Optional throttler used to rate-limit API calls. If provided, <c>Call()</c> is awaited before sending.</param>
        /// <param name="quiet">When true, reduce logging output (useful for bulk or background requests).</param>
        /// <param name="maxRetries">Maximum number of attempts (including the initial attempt). Defaults to 3.</param>
        /// <param name="ct">Cancellation token used to cancel the operation.</param>
        /// <returns>
        /// A tuple where <c>Success</c> is true when a successful HTTP response was received and <c>Content</c>
        /// contains the response content. On failure <c>Success</c> is false and <c>Content</c> is null.
        /// </returns>
        public async Task<(bool Success, HttpContent? Content)> CallAPI(HttpRequestMessage request, Throttler? throttler, bool quiet = false, int maxRetries = 3, CancellationToken ct = default, bool waitForHealthyServer = false)
        {
            (bool success, HttpResponseMessage? response) = await CallAPI_Response(request, throttler, quiet, maxRetries, ct, waitForHealthyServer);
            return (success, success ? response!.Content : null);
        }

        public async Task<(bool Success, HttpResponseMessage? Response)> CallAPI_Response(HttpRequestMessage request, Throttler? throttler, bool quiet = false, int maxRetries = 3, CancellationToken ct = default, bool waitForHealthyServer = false)
        {
            string domain = request.RequestUri.Host;

            try
            {
                while (!await CheckDomain(domain, ct))
                {
                    if (!waitForHealthyServer)
                    {
                        Plugin.Log?.Warn(
                            $"Aborting API call to {request.RequestUri} since the server is currently unhealthy.");
                        return (false, null);
                    }

                    // Wait for the remaining cooldown, not a fresh 10 minutes.
                    // Another caller may have updated the cache since CheckDomain returned.
                    if (serverHealthCache.TryGetValue(domain, out (DateTime lastFailedCheck, bool isHealthy) health) && !health.isHealthy)
                    {
                        TimeSpan delay = health.lastFailedCheck + badHealthTimeout - DateTime.UtcNow;

                        if (delay > TimeSpan.Zero)
                            await Task.Delay(delay, ct);
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return (false, null);
            }

            return await CallAPI_Internal(request, throttler, quiet, maxRetries, ct);
        }

        public async Task<(bool Success, HttpContent? Content)> CallAPI(string path, Throttler? throttler, bool quiet = false, int maxRetries = 3, CancellationToken ct = default, bool waitForHealthyServer = false)
        {
            HttpRequestMessage request = new(HttpMethod.Get, new Uri(path));
            return await CallAPI(request, throttler, quiet, maxRetries, ct, waitForHealthyServer);
        }

        public async Task<string?> CallAPI_String(string path, Throttler? t, bool quiet = false, int maxRetries = 3, CancellationToken ct = default, bool waitForHealthyServer = false)
        {
            (bool Success, HttpContent? Content) = await CallAPI(path, t, quiet, maxRetries, ct, waitForHealthyServer).ConfigureAwait(false);
            if (!Success) return null;
            return await Content!.ReadAsStringAsync().ConfigureAwait(false);
        }

        public async Task<(byte[]? data, HttpContentHeaders? headers)> CallAPI_Bytes(string path, Throttler? t, bool quiet = false, int maxRetries = 3, CancellationToken ct = default, bool waitForHealthyServer = false)
        {
            (bool Success, HttpContent? Content) = await CallAPI(path, t, quiet, maxRetries, ct, waitForHealthyServer).ConfigureAwait(false);
            if (!Success) return (null, null);
            return (await Content!.ReadAsByteArrayAsync().ConfigureAwait(false), Content.Headers);
        }

        public async Task<T?> CallAPI_Json<T>(string path, Throttler? t, bool quiet = false, int maxRetries = 3, CancellationToken ct = default, bool waitForHealthyServer = false)
        {
            string? dataStr = await CallAPI_String(path, t, quiet, maxRetries, ct, waitForHealthyServer).ConfigureAwait(false);

            if (string.IsNullOrEmpty(dataStr))
                return default;

            try
            {
                return JsonConvert.DeserializeObject<T>(dataStr!, serializerSettings);
            }
            catch (Exception ex)
            {
                Plugin.Log?.Error("There was an issue parsing the json into the provided object:\n" + ex);
                return default;
            }
        }

        private async Task<bool> CheckServerHealth(string domain, CancellationToken ct)
        {
            using (await serverHealthLock.LockAsync(ct))
            {
                ct.ThrowIfCancellationRequested();

                // Another caller may have completed the probe while we waited for the lock.
                if (serverHealthCache.TryGetValue(domain, out (DateTime lastFailedCheck, bool isHealthy) health)
                    && (health.isHealthy || DateTime.UtcNow < health.lastFailedCheck + badHealthTimeout))
                {
                    return health.isHealthy;
                }

                // Keep the existing policy of treating unknown domains as healthy.
                bool isHealthy = !domain.Equals(
                    HelpfulPaths.APAPI_DOMAIN, StringComparison.OrdinalIgnoreCase)
                    || await ProbeApiHealth(ct).ConfigureAwait(false);

                ct.ThrowIfCancellationRequested();
                serverHealthCache[domain] = (DateTime.UtcNow, isHealthy);

                if (!isHealthy)
                    Plugin.Log?.Critical($"Server {domain} is currently unhealthy. API calls will be blocked.");

                return isHealthy;
            }
        }

        private async Task<bool> ProbeApiHealth(CancellationToken ct)
        {
            const int maxAttempts = 2;
            TimeSpan retryDelay = TimeSpan.FromSeconds(10);

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();

                // Throttler.Call() has no cancellation parameter in the supplied code.
                await throttler.Call();
                ct.ThrowIfCancellationRequested();

                try
                {
                    using HttpResponseMessage response = await client
                        .GetAsync(HelpfulPaths.APAPI_TEST, ct)
                        .ConfigureAwait(false);

                    // If the server answered, use that result without retrying.
                    return response.IsSuccessStatusCode;
                }
                catch (HttpRequestException)
                {
                    // No usable response; retry once.
                }
                catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                {
                    // HttpClient timed out; retry once.
                }

                if (attempt < maxAttempts)
                    await Task.Delay(retryDelay, ct).ConfigureAwait(false);
            }

            return false;
        }

        public async Task<bool> CheckDomain(string domain, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            bool isHealthy;
            if (serverHealthCache.TryGetValue(domain, out (DateTime lastFailedCheck, bool isHealthy) health)
                && (health.isHealthy || DateTime.UtcNow < health.lastFailedCheck + badHealthTimeout))
            {
                isHealthy = health.isHealthy;
            }
            else
            {
                isHealthy = await CheckServerHealth(domain, ct).ConfigureAwait(false);
            }

            OnHealthUpdated?.Invoke(domain, isHealthy);
            return isHealthy;
        }
    }
}
