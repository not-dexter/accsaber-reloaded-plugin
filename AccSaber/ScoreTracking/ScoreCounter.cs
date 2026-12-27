using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AccSaber.Managers;
using AccSaber.Models;
using AccSaber.Models.ScoreModels;
using AccSaber.Patches;
using AccSaber.Utils;
using AccSaber.Utils.Misc;
using AccSaber.Utils.Misc.Interfaces;
using UnityEngine;
using Zenject;

namespace AccSaber.ScoreTracking
{
    internal class ScoreCounter : IInitializable, IDisposable
    {
        [Inject] private readonly IReadonlyBeatmapData beatmapData = null!;

        [Inject] private readonly GameplayModifiers? mods = null;
        [Inject] private readonly ScoreController sc = null!;
        [Inject] private readonly BeatmapObjectManager bomb = null!;
        [Inject] private readonly PlayerHeadAndObstacleInteraction wall = null!;
        [Inject] private readonly PauseController pause = null!;
        [Inject] private readonly AudioTimeSyncController audio = null!;
        [Inject] private readonly ScoreSubmissionHandler submission = null!;
        [Inject] private readonly ReplayRecorder replay = null!;

        [Inject] private readonly SerializationHandler serialHandler = null!;
        [Inject] private readonly AccSaberManager manager = null!;
        [Inject(Id = Consts.MiscConsts.ModId)] private readonly Configuration.PluginConfig config = null!;
        [Inject] private readonly ICampaignCounterInfo campaignVC = null!;
        [Inject] private readonly LazyInject<ILeaderboardCounterInfo> aslvc = null!;
        [Inject] private readonly IScoreCounterStore store = null!;

        private StandardLevelScenesTransitionSetupDataSO? transition;
        private GameEnergyCounter? energy = null;

        private static readonly HashSet<string> AllowedModes = [with(StringComparer.Ordinal), "Solo", "Multiplayer"];

        private AccSaberScore score = null!;
        private AccSaberBasicDifficulty? currentMap;
        private float? pausedAt;

        private Task initTask = null!;

        private int current115Streak, combo, notes, totalNotes;
        private readonly object submitLock = new();
        private bool transitionFinished, counterDisposed, scoreSubmitStarted, failed, disposing, subscribed;
        private string? gamemode = null;

        public event Action? OnMistake;

        private bool AtEndsOfMap => notes == 0 || notes == totalNotes;

        public void Initialize()
        {
            disposing = false;
            initTask = InitializeInternalSafe();
        }

        private async Task InitializeInternalSafe()
        {
            try
            {
                await InitializeInternal();
            }
            catch (Exception e)
            {
                Plugin.Log.Error("ScoreCounter initialization failed:\n" + e);
            }
        }

        internal async Task InitializeInternal()
        {
            SubmissionPatch.EnableSubmissions();

            subscribed = false;
            transitionFinished = false;
            counterDisposed = false;
            scoreSubmitStarted = false;
            failed = false;
            currentMap = null;
            pausedAt = null;

            current115Streak = 0;
            combo = 0;
            totalNotes = 0;
            notes = 0;

            score = new();

            if (store is null || config is null)
            {
                Plugin.Log.Error("A built in dependency is not able to be resolved. There is a bug in the code, please report this.");
                return;
            }

            if (store.CurrentRankedMap is null && !campaignVC.MapStarted)
                return;

            transition ??= ResolveTransition();

            if (transition is null)
            {
                Plugin.Log.Critical("The level scenes transition is null!!! This should not be possible, stopping score submission.");
                return;
            }

            if (mods?.noFailOn0Energy == true)
                energy = Resources.FindObjectsOfTypeAll<GameEnergyCounter>().LastOrDefault(x => x.isActiveAndEnabled);

            if (transition.practiceSettings is not null)
            {
                SubmissionPatch.SetPracticeSubmission();
                Plugin.Log.Debug($"Practice mode: start time = {transition.practiceSettings.startSongTime}, speed mult = {transition.practiceSettings.songSpeedMul}");
            }

            // Plugin.Log.Info($"current map null? {store.CurrentRankedMap is null}");
            SubscribeToGameplayEvents();
            subscribed = true;

            currentMap = store.CurrentRankedMap ?? await store.GetCurrentMap();

            if (disposing)
                goto onDisposed;

            if (currentMap is null)
            {
                Plugin.Log.Warn("Somehow the current map is null after null checks happened. This is a bug.");
                Unsubscribe();
                return;
            }

            totalNotes = GetTotalNoteCount();
            score.TotalNotes = totalNotes;

            if (IsCurrentLevelInvalid(currentMap))
            {
                Plugin.Log.Critical("What?? The current map is not equal to the recorded map!!! Attempting to recorrect...");

#if NEW_VERSION
                Plugin.Log.Info($"transition level id = {transition.beatmapLevel?.levelID}, transition difficulty = {transition.beatmapKey.difficulty}");
#else
                Plugin.Log.Info($"transition level id = {transition.difficultyBeatmap?.level?.levelID}, transition difficulty = {transition.difficultyBeatmap?.difficulty}");
#endif

                Plugin.Log.Info($"current level id = {currentMap.ParentInfo?.Hash}, current difficulty = {currentMap.Difficulty}");

#if !NEW_VERSION
                if (transition.difficultyBeatmap is null)
                {
                    Plugin.Log.Info("The transition's difficulty beatmap is null, no way to identify the map to retry. Disabling score submission.");
                    currentMap = null;
                    Unsubscribe();
                    return;
                }
#endif

#if NEW_VERSION
                BeatmapKey key = transition.beatmapKey;
#else
                IDifficultyBeatmap key = transition.difficultyBeatmap;
#endif

                bool failed = true;

                if (serialHandler is not null && manager is not null)
                {
                    string? hash = manager.GetHash(key);

                    if (hash is not null)
                    {
                        Models.CacheModels.AccSaberBasicMap? map = await serialHandler.GetMapByHashAsync(hash);

                        if (disposing)
                            goto onDisposed;

                        if (map is not null)
                        {
                            if (currentMap is null)
                            {
                                BeatmapDifficulty diff = key.difficulty;
                                currentMap = map.Difficulties.FirstOrDefault(basicDiff => basicDiff.Difficulty == diff);
                            }
                            else if (currentMap.ParentInfo is null)
                            {
                                Plugin.Log.Warn("For some reason the difficulty was not linked to it's parent info, relinking.");
                                map.SetDiff(currentMap);
                            }

                            failed = false;
                        }
                    }

                    if (failed)
                    {
                        Plugin.Log.Warn("Failed to directly get map from cache, attempting to get it from the store.");

                        currentMap = store.CurrentRankedMap ?? await store.GetCurrentMap();

                        if (disposing)
                            goto onDisposed;
                    }
                }

                if (currentMap is null || IsCurrentLevelInvalid(currentMap))
                {
                    Plugin.Log.Critical("Current map was still not updated correctly, score submission disabled for this map.");
                    currentMap = null;
                    Unsubscribe();
                    return;
                }
                else
                    Plugin.Log.Warn("Current map was fixed.");
            }

            score.MapDifficultyId = currentMap.DifficultyId;
            score.Headset = (await store.GetCurrentUserAsync()).Headset;

            if (!disposing)
                return;

        onDisposed:
            Plugin.Log.Warn("Disposed before init task in score submission finished!");
            currentMap = null;
            return;
        }

        public async void Dispose()
        {
            disposing = true;

            if (subscribed)
                Unsubscribe();

            if (initTask is not null)
                await initTask;

            if (subscribed)
                Unsubscribe();

            if (currentMap is null)
                return;

            score.ModifierCodes = mods!.ToModCodes(failed);

            score.TimeSet = DateTime.UtcNow;

            score.Score = sc.multipliedScore >= 0 ? (uint)(sc.multipliedScore * score.ModifierCodes.ModCodesToMultiplier()) : 0;
            score.ScoreNoMods = sc.multipliedScore >= 0 ? (uint)sc.multipliedScore : 0;

            score.MaxCombo = Math.Max(score.MaxCombo, combo);
            score.Streak115 = Math.Max(score.Streak115, current115Streak);

            bool shouldSubmit;

            lock (submitLock)
            {
                counterDisposed = true;
                shouldSubmit = MarkSubmitIfReady();
            }

            if (shouldSubmit)
                _ = SubmitScore();
        }

        private void Unsubscribe()
        {
            transition?.didFinishEvent -= OnTransitionSetupOnDidFinishEvent;
            sc.scoringForNoteFinishedEvent -= NoteScoring;
            bomb.noteWasCutEvent -= OnBombHit;
            wall.headDidEnterObstacleEvent -= OnWallHit;
            pause.didPauseEvent -= OnPause;
            pause.didResumeEvent -= OnUnpause;
            energy?.gameEnergyDidReach0Event -= OnFail;

            replay.Stop();

            subscribed = false;
        }

        private void NoteScoring(ScoringElement scoringElement)
        {
            if (disposing)
                return;

            NoteData currentNote = scoringElement.noteData;

            if (currentNote.gameplayType == NoteData.GameplayType.Bomb)
                return;

#if !DEBUG
            score.NoteInfo.Add(new(scoringElement));
#endif

            if (currentNote.gameplayType == NoteData.GameplayType.BurstSliderElement)
                return; // do not count burst slider elements as notes, they are not counted in the total notes either.

            NoteData.ScoringType st = currentNote.scoringType;

            if (st == NoteData.ScoringType.Ignore)
                return;

            notes++;

            if (st == NoteData.ScoringType.NoScore)
                return; // NoScore only appears on bombs, but this check is just to be on the safe side.

            bool miss = false;

            if (scoringElement is MissScoringElement)
            {
                score.Misses++;
                miss = true;
            }
            else if (scoringElement is BadCutScoringElement)
            {
                score.BadCuts++;
                miss = true;
            }

            if (miss)
            {
                ResetCombo();

                OnMistake?.Invoke();
                return;
            }
            else
                combo++;

            if (scoringElement.cutScore != 115)
                ResetStreak();
            else
                current115Streak++;
        }

        private void OnBombHit(NoteController nc, in NoteCutInfo nci)
        {
            if (disposing || nc.noteData.gameplayType != NoteData.GameplayType.Bomb || AtEndsOfMap)
                return;

#if !DEBUG
            score.NoteInfo.Add(new(nc));
#endif

            ResetCombo();
            score.BombHits++;

            OnMistake?.Invoke();
        }

        private void OnWallHit(ObstacleController oc)
        {
            if (disposing || AtEndsOfMap)
                return;

            ResetCombo();
            score.WallHits++;
            score.WallInfo.Add(new(oc.obstacleData, audio.songTime));

            OnMistake?.Invoke();
        }

        private void OnPause()
        {
            if (disposing || AtEndsOfMap)
                return;

            pausedAt ??= Time.realtimeSinceStartup;
        }

        private void OnUnpause()
        {
            if (disposing || AtEndsOfMap)
                return;

            score.Pauses++;

            if (pausedAt is not null)
            {
                score.PauseInfo.Add(new(audio.songTime, Time.realtimeSinceStartup - pausedAt.Value));
                pausedAt = null;
            }
            else
            {
                Plugin.Log.Warn("There was no pause recorded on resume, something may be wrong.");
            }
        }

        private void OnFail() => failed = true;

        private void OnTransitionSetupOnDidFinishEvent(StandardLevelScenesTransitionSetupDataSO data, LevelCompletionResults results)
        {
            score.UncompletedMap = results.levelEndAction != LevelCompletionResults.LevelEndAction.None || results.levelEndStateType != LevelCompletionResults.LevelEndStateType.Cleared;

            gamemode = data.gameMode;

            score.End = results.levelEndAction switch
            {
                LevelCompletionResults.LevelEndAction.Restart => AccSaberScore.EndType.Restart,
                LevelCompletionResults.LevelEndAction.Quit => AccSaberScore.EndType.Quit,
                LevelCompletionResults.LevelEndAction.None when results.levelEndStateType == LevelCompletionResults.LevelEndStateType.Failed => AccSaberScore.EndType.Failed,
                _ => AccSaberScore.EndType.Completed
            };

            score.FinishedTime = (uint)Math.Round(results.endSongTime);

            bool shouldSubmit;

            lock (submitLock)
            {
                transitionFinished = true;
                shouldSubmit = MarkSubmitIfReady();
            }

            if (shouldSubmit)
                _ = SubmitScore();
        }

        private void ResetCombo()
        {
            score.MaxCombo = Math.Max(score.MaxCombo, combo);
            combo = 0;

            ResetStreak();
        }

        private void ResetStreak()
        {
            if (current115Streak > 0)
                score.Streak115 = Math.Max(current115Streak, score.Streak115);

            current115Streak = 0;
        }

        protected virtual StandardLevelScenesTransitionSetupDataSO? ResolveTransition() => Resources.FindObjectsOfTypeAll<StandardLevelScenesTransitionSetupDataSO>().FirstOrDefault();

        protected virtual void SubscribeToGameplayEvents()
        {
            transition!.didFinishEvent += OnTransitionSetupOnDidFinishEvent;
            sc.scoringForNoteFinishedEvent += NoteScoring;
            bomb.noteWasCutEvent += OnBombHit;
            wall.headDidEnterObstacleEvent += OnWallHit;
            pause.didPauseEvent += OnPause;
            pause.didResumeEvent += OnUnpause;
            energy?.gameEnergyDidReach0Event += OnFail;

            replay.Start();
        }

        protected virtual int GetTotalNoteCount()
        {
            int noteCount = beatmapData.cuttableNotesCount;
            return noteCount != 0 ? noteCount : beatmapData.GetBeatmapDataItems<NoteData>(0).Count(noteData => noteData.gameplayType != NoteData.GameplayType.Bomb);
        }

        protected virtual bool IsCurrentLevelInvalid(AccSaberBasicDifficulty map)
        {
#if NEW_VERSION
            if (transition!.beatmapLevel is null)
                return true;
            string currentHash = transition.beatmapLevel.levelID.ToLowerInvariant();
            if (currentHash.StartsWith(AccSaberManager.CUSTOM_LEVEL_HASH))
                currentHash = currentHash[AccSaberManager.CUSTOM_LEVEL_HASH.Length..];
            return !currentHash.Equals(map.ParentInfo?.Hash, StringComparison.OrdinalIgnoreCase) || transition.beatmapKey.difficulty != map.Difficulty;
#else
            if (transition!.difficultyBeatmap is null)
                return true;
            string currentHash = transition.difficultyBeatmap.level.levelID.ToLowerInvariant();
            if (currentHash.StartsWith(AccSaberManager.CUSTOM_LEVEL_HASH))
                currentHash = currentHash[AccSaberManager.CUSTOM_LEVEL_HASH.Length..];
            return !currentHash.Equals(map.ParentInfo?.Hash, StringComparison.OrdinalIgnoreCase) || transition.difficultyBeatmap.difficulty != map.Difficulty;
#endif
        }

        private bool MarkSubmitIfReady()
        {
            if (!scoreSubmitStarted && counterDisposed && transitionFinished)
            {
                scoreSubmitStarted = true;
                return true;
            }

            return false;
        }

        private async Task SubmitScore()
        {
            try
            {
                const float completionPercent = 0.75f;
                const int minNotesInMap = 115;

                bool mapIncomplete = score.UncompletedMap!.Value;

                if ((!config.SubmitOnIncompletePlay || campaignVC.CampaignSubmission) && mapIncomplete)
                {
                    Plugin.Log.Info("No score submit: Incomplete score submission has been disabled.");
                    campaignVC.CampaignSubmission = false;
                    return;
                }

                campaignVC.CampaignSubmission = false;

                if (totalNotes < minNotesInMap || notes > totalNotes)
                {
                    Plugin.Log.Critical("There is an issue with this map and score submission! The note amounts do not align with expected bounds.");
                    return;
                }

                float completion = (float)notes / totalNotes;

                Plugin.Log.Debug($"{notes} / {totalNotes} note(s) handled. Player completed {completion * 100f:N2}% of the map.");

#if DEBUG
                Plugin.Log.Debug(Newtonsoft.Json.JsonConvert.SerializeObject(score));
#endif

                if (completion < completionPercent)
                {
                    score.UncompletedMap = true;
                    if (!config.SubmitOnIncompletePlay || campaignVC.CampaignSubmission)
                        return;
                }

                if (gamemode is null || !AllowedModes.Contains(gamemode))
                {
                    Plugin.Log.Debug($"The gamemode played is not an allowed mode (mode = {gamemode ?? "null"})");
                    return;
                }

                if (!SubmissionPatch.Submit)
                {
                    Plugin.Log.Debug("No score submit: " + SubmissionPatch.GetSubmitReason());
                    return;
                }

                if (currentMap is null)
                {
                    Plugin.Log.Critical("There is an issue with this map and score submission! The current map is null.");
                    return;
                }

                if (score.Score == 0)
                {
                    Plugin.Log.Debug("No score submit: The score was 0.");
                    return;
                }

                bool scoreBeaten = false;

                if (!mapIncomplete)
                    scoreBeaten = aslvc.Value.LoadUntilNextRefreshIfScoreBeaten((int)score.Score, overridePlayerScore: true, TimeSpan.FromSeconds(7));

                score.BeatPreviousScore = scoreBeaten;

                score.Replay = replay.Encode();

                bool submitted = await submission.AttemptSubmitScore(score);
                SerializationHandler.LastScoreTime = DateTime.UtcNow;

                store.RaiseScoreSubmitCall(new(score, scoreBeaten, submitted));

                if (!submitted && ScoreSubmissionHandler.CheckFullSubmissionFailure(score))
                    aslvc.Value.RaiseForceShowFlag();
            }
            catch (Exception e)
            {
                Plugin.Log.Error("There was an error submitting a score!!!\n" + e);
            }
        }
    }
}
