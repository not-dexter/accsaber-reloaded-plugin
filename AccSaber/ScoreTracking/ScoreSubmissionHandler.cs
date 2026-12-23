// #define TEST_SUBMISSION

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AccSaber.API;
using AccSaber.Models.ScoreModels;
using AccSaber.Utils;
using IPA.Loader;
using Newtonsoft.Json;
using Zenject;

namespace AccSaber.ScoreTracking
{
    internal class ScoreSubmissionHandler : IInitializable, IDisposable
    {
        private static readonly TimeSpan WaitDelayThreshold =
            TimeSpan.FromMilliseconds(500);

#if TEST_SUBMISSION
        private static readonly TimeSpan LoopDelayThreshold =
            TimeSpan.FromMinutes(0.1);

        [Inject]
        private readonly Utils.Misc.SerializationHandler handler = null!;

        private Task testSubmissionTask = Task.CompletedTask;
#else
        private static readonly TimeSpan LoopDelayThreshold =
            TimeSpan.FromMinutes(5);
#endif

        [Inject] private readonly APIHandler api = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Throttler throttler = null!;

        private readonly Queue<AccSaberScore> scoresToSubmit = new();
        private readonly HashSet<Task> activeSubmissionTasks = [];

        private readonly object activeSubmissionTasksLock = new();
        private readonly object queueStateLock = new();

        private readonly TimeSpan writeDelay = TimeSpan.FromSeconds(5);

        private volatile SubmissionLoopState loopState =
            SubmissionLoopState.NotRunning;

        private volatile bool isDisposingOrDisposed;

        private readonly DateTime lastWrite = DateTime.MinValue;
        private DateTime lastChecked = DateTime.UtcNow;

        private CancellationTokenSource? loopCancelToken;
        private Task submissionsLoopTask = Task.CompletedTask;

        public SubmissionLoopState LoopState => loopState;

        public void Initialize()
        {
            if (isDisposingOrDisposed)
                return;

            CancellationTokenSource cts = new();
            loopCancelToken = cts;

            submissionsLoopTask = ClearFailedSubmissionsLoop(cts.Token);

#if TEST_SUBMISSION
            testSubmissionTask = TestSubmission(cts.Token);
#endif
        }

        public void Dispose()
        {
            CancellationTokenSource? cts;

            lock (activeSubmissionTasksLock)
            {
                if (isDisposingOrDisposed)
                    return;

                isDisposingOrDisposed = true;
                cts = Interlocked.Exchange(ref loopCancelToken, null);
            }

            if (cts is not null)
            {
                try
                {
                    cts.Cancel();

                    WaitForTaskDuringDisposal(
                        submissionsLoopTask,
                        cts,
                        "failed submissions loop");

#if TEST_SUBMISSION
                    WaitForTaskDuringDisposal(
                        testSubmissionTask,
                        cts,
                        "test submissions");
#endif
                }
                finally
                {
                    cts.Dispose();
                }
            }

            WaitForActiveSubmissions();

            // Persist the final queue after all tracked submissions have either
            // completed or requeued their scores.
            LogRemainingQueuedScores();
        }

        private static void WaitForTaskDuringDisposal(
            Task task,
            CancellationTokenSource cts,
            string operationName)
        {
            try
            {
                task.GetAwaiter().GetResult();
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                // Expected during disposal.
            }
            catch (Exception e)
            {
                Plugin.Log.Error(
                    $"There was an error while stopping the {operationName}!\n{e}");
            }
        }

        private void WaitForActiveSubmissions()
        {
            while (true)
            {
                Task[] tasks;

                lock (activeSubmissionTasksLock)
                    tasks = [.. activeSubmissionTasks];

                if (tasks.Length == 0)
                    return;

                try
                {
                    Task.WhenAll(tasks).GetAwaiter().GetResult();
                }
                catch (OperationCanceledException)
                {
                    // Cancellation is expected during disposal. The individual
                    // submission requeues its score before completing.
                }
                catch (Exception e)
                {
                    Plugin.Log.Error(
                        "There was an error while waiting for active score " +
                        "submissions to finish!\n" +
                        e);
                }
            }
        }

        /// <summary>
        /// Registers a submission before starting it. This closes the race where
        /// Dispose could otherwise observe no active tasks immediately before a
        /// submission began.
        /// </summary>
        private Task<bool> RunTrackedSubmission(
            AccSaberScore score,
            bool silent,
            CancellationToken ct)
        {
            TaskCompletionSource<bool>? completionSource = null;

            lock (activeSubmissionTasksLock)
            {
                if (!isDisposingOrDisposed)
                {
                    completionSource = new TaskCompletionSource<bool>(
                        TaskCreationOptions.RunContinuationsAsynchronously);

                    activeSubmissionTasks.Add(completionSource.Task);
                }
            }

            if (completionSource is null)
            {
                RequeueScore(score);
                return Task.FromResult(false);
            }

            return RunTrackedSubmissionCore(
                score,
                silent,
                ct,
                completionSource);
        }

        private async Task<bool> RunTrackedSubmissionCore(
            AccSaberScore score,
            bool silent,
            CancellationToken ct,
            TaskCompletionSource<bool> completionSource)
        {
            try
            {
                return await SubmitScore(score, silent, ct).ConfigureAwait(false);
            }
            finally
            {
                lock (activeSubmissionTasksLock)
                    activeSubmissionTasks.Remove(completionSource.Task);

                completionSource.TrySetResult(true);
            }
        }

        private void RequeueScore(AccSaberScore score)
        {
            lock (queueStateLock)
            {
                scoresToSubmit.Enqueue(score);
            }
        }

        private void LogRemainingQueuedScores()
        {
            AccSaberScore[] remainingScores;

            lock (queueStateLock)
                remainingScores = [.. scoresToSubmit];

            if (remainingScores.Length == 0)
                return;

            Plugin.Log.Warn(
                "There are still failed submissions left!!!\n" +
                "Please send this log to a developer to get these scores submitted.");

            foreach (AccSaberScore score in remainingScores)
                Plugin.Log.Debug(JsonConvert.SerializeObject(score));
        }

#if TEST_SUBMISSION
        private async Task TestSubmission(CancellationToken ct)
        {
            try
            {
                Task cancellationTask = Task.Delay(
                    Timeout.InfiniteTimeSpan,
                    ct);

                Task completedTask = await Task.WhenAny(
                        handler.InitTask,
                        cancellationTask)
                    .ConfigureAwait(false);

                if (completedTask == cancellationTask)
                    ct.ThrowIfCancellationRequested();

                await handler.InitTask.ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();

                Guid[] ids = handler.CachedDifficulties
                    .Select(difficulty => difficulty.DifficultyId)
                    .ToArray();

                if (ids.Length == 0)
                {
                    Plugin.Log.Warn(
                        "Could not create test submissions because no cached " +
                        "difficulties were available.");

                    return;
                }

                Random random = new();

                for (int i = 0; i < 10; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    AccSaberScore score = new()
                    {
                        MapDifficultyId = ids[random.Next(ids.Length)],
                        Headset = "Unknown"
                    };

                    await AttemptSubmitScore(score).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Expected during disposal.
            }
            catch (Exception e)
            {
                Plugin.Log.Error(
                    "There was an error while creating test submissions!\n" +
                    e);
            }
        }
#endif

        public static bool CheckFullSubmissionFailure(AccSaberScore score)
        {
            return (score.UncompletedMap ?? true)
            || !score.BeatPreviousScore
            || !PluginManager.EnabledPlugins.Any(
                plugin =>
                    string.Equals(
                        plugin.Id,
                        "BeatLeader",
                        StringComparison.Ordinal)
                    || string.Equals(
                        plugin.Id,
                        "ScoreSaber",
                        StringComparison.Ordinal));
        }

        public async Task<bool> AttemptSubmitScore(AccSaberScore score)
        {
            if (isDisposingOrDisposed)
            {
                RequeueScore(score);
                return false;
            }

            CancellationToken ct =
                loopCancelToken?.Token ?? CancellationToken.None;

            TimeSpan wait =
                throttler.EstimatedWaitTime(extraVirtualScores: 1);

#if TEST_SUBMISSION
            Plugin.Log.Info($"Current wait: {wait}");
#endif

            if (wait < WaitDelayThreshold)
            {
                bool submitted = await RunTrackedSubmission(
                        score,
                        silent: false,
                        ct)
                    .ConfigureAwait(false);

                return submitted;
            }

            Plugin.Log.Warn(
                $"The current score could not be submitted because the wait " +
                $"was longer than {WaitDelayThreshold.TotalMilliseconds:N0}ms.\n" +
                $"Estimated wait time: {wait}");

            RequeueScore(score);

            // This is not necessarily a server-side submission failure, but the
            // caller still needs to treat the score as not submitted.
            return false;
        }

        private async Task<bool> SubmitScore(
            AccSaberScore score,
            bool silent = true,
            CancellationToken ct = default)
        {
            try
            {
                ct.ThrowIfCancellationRequested();

                // Always regenerate the nonce, including retry submissions.
                score.Nonce = MiscUtils.GenerateNonce(64);

                string json = JsonConvert.SerializeObject(score);

                using HttpRequestMessage request = new(
                    HttpMethod.Post,
                    HelpfulPaths.APAPI_SCORE_SUBMIT)
                {
                    Content = new StringContent(
                        json,
                        System.Text.Encoding.UTF8,
                        "application/json")
                };

#if TEST_SUBMISSION
                await SubmitThrottler.Call(ct).ConfigureAwait(false);
                bool success = true;
#else
                (bool success, HttpResponseMessage? response) = await api.CallAPI_Response(
                        request,
                        throttler,
                        maxRetries: 1,
                        ct: ct)
                    .ConfigureAwait(false);

                if (success && response!.Headers.TryGetValues("X-AccSaber-Replay-For", out IEnumerable<string> endedAt))
                    _ = UploadReplay(score, endedAt.First(), ct);
#endif

                if (success)
                {
                    if (!silent)
                        Plugin.Log.Info("Score submitted!");

                    return true;
                }

                if (!silent)
                    Plugin.Log.Info("Score failed to submit.");

                if (ct.IsCancellationRequested)
                {
                    RequeueScore(score);
                    return false;
                }

                if (CheckFullSubmissionFailure(score))
                {
                    Plugin.Log.Warn(
                        "The score that failed to submit will not be submitted " +
                        "any other way. It has been queued for another attempt.");

                    RequeueScore(score);
                }
                else
                    _ = UploadReplay(score, score.TimeSet.ToString("O"), ct);

                return false;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                RequeueScore(score);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.Error(
                    "There was an error during score submission!\n" +
                    e);

                // An unexpected client exception does not establish that the
                // score is invalid. Preserve it rather than silently losing it.
                RequeueScore(score);
                return false;
            }
        }

        private async Task UploadReplay(AccSaberScore score, string endedAt, CancellationToken ct)
        {
            if (score.Replay is null)
                return;

            try
            {
                byte[] replay = await score.Replay.ConfigureAwait(false);

                while (true)
                {
                    using HttpRequestMessage request = new(HttpMethod.Put, string.Format(HelpfulPaths.APAPI_REPLAY, endedAt))
                    {
                        Content = new ByteArrayContent(replay)
                    };

                    request.Content.Headers.ContentType = new("application/octet-stream");

                    (bool success, HttpResponseMessage? response) = await api.CallAPI_Response(request, AccsaberAPI.Throttler, ct: ct).ConfigureAwait(false);

                    if (success)
                    {
                        Plugin.Log.Info("Replay uploaded!");
                        return;
                    }

                    if (response is not null && (int)response.StatusCode is >= 400 and < 500 and not (401 or 429))
                        return;

                    await Task.Delay(LoopDelayThreshold, ct).ConfigureAwait(false);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error uploading a replay!\n" + e);
            }
        }

        private async Task ClearFailedSubmissions(CancellationToken ct)
        {
            int scoresInThisBatch;

            lock (queueStateLock)
                scoresInThisBatch = scoresToSubmit.Count;

            if (scoresInThisBatch == 0)
            {
                lastChecked = DateTime.UtcNow;
                return;
            }

            Plugin.Log.Info(
                $"Attempting to submit {scoresInThisBatch} previously failed " +
                "score(s)...");

            Plugin.Log.Info(
                $"Current wait time to submit: " +
                $"{throttler.EstimatedWaitTime()}");

            // Only process the scores that were present at the beginning of this
            // batch. A score requeued during this pass must wait until the next
            // pass instead of creating an endless retry loop.
            for (int i = 0; i < scoresInThisBatch; i++)
            {
                ct.ThrowIfCancellationRequested();

                AccSaberScore? score;

                lock (queueStateLock)
                {
                    if (!scoresToSubmit.TryDequeue(out score))
                        break;
                }

                Plugin.Log.Debug(JsonConvert.SerializeObject(score));

                await RunTrackedSubmission(
                        score,
                        silent: false,
                        ct)
                    .ConfigureAwait(false);
            }

            lastChecked = DateTime.UtcNow;
        }

        private async Task ClearFailedSubmissionsLoop(
            CancellationToken ct)
        {
            try
            {
                while (true)
                {
                    ct.ThrowIfCancellationRequested();

                    TimeSpan timeSinceUpdate =
                        DateTime.UtcNow - lastChecked;

                    if (timeSinceUpdate < LoopDelayThreshold)
                    {
                        loopState = SubmissionLoopState.Waiting;

                        TimeSpan delay =
                            LoopDelayThreshold - timeSinceUpdate;

                        await Task.Delay(delay, ct).ConfigureAwait(false);
                    }

                    ct.ThrowIfCancellationRequested();

                    loopState = SubmissionLoopState.Submitting;

                    await ClearFailedSubmissions(ct).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Expected during disposal.
            }
            catch (Exception e)
            {
                Plugin.Log.Error(
                    "There was an error with the failed submissions loop!\n" +
                    e);
            }
            finally
            {
                loopState = SubmissionLoopState.NotRunning;
            }
        }

        public enum SubmissionLoopState
        {
            NotRunning,
            Waiting,
            Submitting
        }
    }
}
