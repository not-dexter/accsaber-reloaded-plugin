using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;

namespace AccSaber.Utils
{
    public enum ReloadedDifficulty
    {
        EASY = 1, NORMAL = 3, HARD = 5, EXPERT = 7, EXPERT_PLUS = 9
    }

    public enum APCategory
    {
        True, Standard, Tech, Overall
    }

    public enum RelationType
    {
        follower, rival, blocked
    }

    public enum LeaderboardDisplayType
    {
        Global = 1, Country = 2, Followed = 4, Rivals = 8, Enemies = 16, Relations = Followed | Rivals | 32, Blocked = 64
    }

    public enum MapStatus
    {
        Queue, Qualified, Ranked
    }

    public enum BatchStatus
    {
        DRAFT, RELEASE_READY, RELEASED
    }

    // From: https://github.com/accsaber/accsaber-reloaded-backend/blob/main/src/main/java/com/accsaber/backend/model/entity/mission/MissionPool.java
    // (not exactly the same since "event" cannot be made an enum)
    public enum MissionPool
    {
        Daily, Weekly, Event, Community, Clan
    }

    // From: https://github.com/accsaber/accsaber-reloaded-backend/blob/main/src/main/java/com/accsaber/backend/model/entity/mission/MissionBand.java
    // added motd for motd
    public enum MissionBand
    {
        easy, medium, hard, extreme, motd
    }

    // From: https://github.com/accsaber/accsaber-reloaded-backend/blob/main/src/main/java/com/accsaber/backend/model/entity/mission/MissionType.java
    // Moved them around to group up specific types
    /// <summary>
    /// The mission types for the missions displayed in the main accsaber menu.
    /// </summary>
    public enum MissionType
    {
        /// <summary>
        /// The clan completes n maps.
        /// </summary>
        PLAY_N_MAPS,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        XP_IN_WINDOW,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        ACC_ON_MAP,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        AP_ON_MAP,

        /// <summary>
        /// Set a new PB on (most popular map of the week).
        /// <br/>Set a new PB on (least popular map of the week).
        /// </summary>
        PB_SPECIFIC_MAP,

        /// <summary>
        /// (Player of similar skill) passed you on (map) this week, take it back!
        /// </summary>
        SNIPE_PLAYER_ON_MAP,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        STREAK_ON_MAP,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        PB_ABOVE_THRESHOLD,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        STREAK_N_IN_CATEGORY,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        STREAK_SUM_N,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        COMEBACK_PB,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        SCORES_N,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        SNIPE_RIVAL_ANY_MAP,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        AP_GAIN_OVERALL,

        /// <summary>
        /// Complete n maps in Batch m.
        /// </summary>
        BATCH_PLAY_N,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        PB_RANKED_BEFORE_N,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        CAMPAIGN_COMPLETE_N,

        /// <summary>
        /// Legacy mission.
        /// </summary>
        MISSIONS_COMPLETE_N,

        /// <summary>
        /// Get n scores of (ap)+ AP on (category) maps where your last pb was more than (n time) ago.
        /// <br/>The clan gets n PBs on maps untouched for (time).
        /// </summary>
        STALE_PB_N,

        /// <summary>
        /// Get a score within (delta)% of your PB on (map).
        /// </summary>
        NEAR_PB_ON_MAP,

        /// <summary>
        /// Hit (n) 115s today/this week.
        /// </summary>
        CUTS_115_N,

        /// <summary>
        /// Complete n maps without pausing. [Rotates with easy-daily missions]
        /// </summary>
        NO_PAUSE_N,

        /// <summary>
        /// Pass (A player with similar skill as you) in n (category) maps.
        /// <br/>Beat (clanmate of similar skill) on n maps. [Rare]
        /// </summary>
        SNIPE_PLAYER_N_MAPS,

        /// <summary>
        /// Get a new top n play in (category).
        /// </summary>
        NEW_TOP_PLAY_N,

        /// <summary>
        /// Complete (map) with no cut below (number)
        /// <br/>Hit nothing below (note acc) on the worst section of (map). (which is between (time) and (time) on all
        /// players' averages).
        /// </summary>
        MIN_CUT_ON_MAP,

        /// <summary>
        /// Do not drop below (percentage) while playing (map) (counting from 8x Combo).
        /// </summary>
        ACC_FLOOR_ON_MAP,

        /// <summary>
        /// Score better on (one of the two halves) of (map).
        /// </summary>
        HALF_PB_ON_MAP,

        /// <summary>
        /// Improve a PB by (n)% accuracy this week.
        /// </summary>
        PB_ACC_GAIN,

        /// <summary>
        /// Be behind your PB at halftime on (map) and still beat it.
        /// </summary>
        TRAILING_PB_ON_MAP,

        /// <summary>
        /// Your (top row / bottom row / outer lanes / palm ups / inverts... etc) averages (note acc) on (map). <br/>
        /// Average at least (note acc) next completion.
        /// </summary>
        NOTE_GROUP_ACC_ON_MAP,

        /// <summary>
        /// Complete (n) maps in a row without restarting.
        /// </summary>
        NO_RESTART_STREAK_N,

        /// <summary>
        /// Play AccSaber for (n) minutes today/this week.
        /// <br/>The Clan plays AccSaber for n minutes.
        /// </summary>
        PLAYTIME_IN_WINDOW,

        /// <summary>
        /// Earn extra rewards for playing (map).
        /// </summary>
        PLAY_SPECIFIC_MAP,

        /// <summary>
        /// The clan sets scores on n different maps this week. (unplayed maps by player/clan on a certain time range
        /// would be required)
        /// </summary>
        DISTINCT_MAPS_N,

        /// <summary>
        /// The clan snipes each other on n occasions on (category) maps.
        /// </summary>
        SNIPE_CLANMATE_ANY_MAP,

        /// <summary>
        /// At least n members of the clan play the map of the day during a single day.
        /// </summary>
        MEMBERS_PLAY_MAP_N
    }

    [Flags]
    public enum GenericMissionType
    {
        /// <summary>
        /// Represents a mission that is not generic.
        /// </summary>
        NonGenericMission = 0,

        /// <summary>
        /// Mission can be defined with generic modifiers.
        /// </summary>
        GenericMission = 1,

        /// <summary>
        /// Mission requires player to play a specific song instead of choosing a song from a playlist.
        /// </summary>
        SongMission = 2,

        /// <summary>
        /// Mission requires player to target another player's score.
        /// </summary>
        TargetPlayer = 4,

        /// <summary>
        /// Mission requires player to play a specific category to accuracy (eg true, tech, etc)
        /// </summary>
        PlaylistCategory = 8,

        /// <summary>
        /// Mission requires player to play maps that based off of a condition with their ap.
        /// </summary>
        PlaylistAp = 16,

        /// <summary>
        /// Mission requires player to play maps based off the time at which they last played them.
        /// </summary>
        PlaylistLastPlayed = 32,

        /// <summary>
        /// Mission requires player to play maps based off the time at which they were ranked.
        /// </summary>
        PlaylistLastRanked = 64

    }

    // From: https://github.com/accsaber/accsaber-reloaded-backend/blob/main/src/main/java/com/accsaber/backend/model/entity/mission/MissionStatus.java
    public enum MissionStatus
    {
        active,
        completed,
        expired,
        voided
    }

    public enum ComparisonType
    {
        NONE = 0, NOT = 1, EQ = 2, NE = NOT | EQ, LT = 4, GT = 8, LTE = LT | EQ, GTE = GT | EQ, FLIP = EQ | LT | GT, ALL = NOT | EQ | LT | GT
    }

    public enum FunctionType
    {
        MIN, MAX, COUNT, COUNT_DISTINCT
    }

    public enum OperatorType
    {
        NONE = 0, NOT = 1, AND = 2, NAND = NOT | AND, OR = 4, NOR = NOT | OR, DEMORGAN_FLIP = NOT | AND | OR, XOR = 8, XNOR = NOT | XOR, ALL = NOT | AND | OR | XOR
    }

    public static class EnumUtils
    {
        public static GenericMissionType Convert(this MissionType type) => type switch
        {
            MissionType.XP_IN_WINDOW or MissionType.STREAK_SUM_N or MissionType.AP_GAIN_OVERALL or
            MissionType.SNIPE_RIVAL_ANY_MAP or MissionType.CUTS_115_N or MissionType.NO_PAUSE_N or
            MissionType.NO_RESTART_STREAK_N or MissionType.PLAYTIME_IN_WINDOW or MissionType.DISTINCT_MAPS_N => GenericMissionType.GenericMission,

            MissionType.PLAY_N_MAPS or MissionType.SCORES_N or MissionType.STREAK_N_IN_CATEGORY or
            MissionType.NEW_TOP_PLAY_N => GenericMissionType.GenericMission | GenericMissionType.PlaylistCategory,

            MissionType.ACC_ON_MAP or MissionType.AP_ON_MAP or MissionType.PB_SPECIFIC_MAP or
            MissionType.SNIPE_PLAYER_ON_MAP or MissionType.STREAK_ON_MAP or MissionType.COMEBACK_PB =>
            GenericMissionType.GenericMission | GenericMissionType.SongMission | GenericMissionType.TargetPlayer,

            MissionType.PB_ABOVE_THRESHOLD => GenericMissionType.GenericMission | GenericMissionType.PlaylistAp,

            MissionType.STALE_PB_N or MissionType.PB_ACC_GAIN => GenericMissionType.GenericMission | GenericMissionType.PlaylistCategory | GenericMissionType.PlaylistLastPlayed,

            MissionType.NEAR_PB_ON_MAP or MissionType.MIN_CUT_ON_MAP or MissionType.ACC_FLOOR_ON_MAP or
            MissionType.HALF_PB_ON_MAP or MissionType.TRAILING_PB_ON_MAP or MissionType.NOTE_GROUP_ACC_ON_MAP or
            MissionType.PLAY_SPECIFIC_MAP or MissionType.MEMBERS_PLAY_MAP_N => GenericMissionType.GenericMission | GenericMissionType.SongMission,

            MissionType.SNIPE_PLAYER_N_MAPS or MissionType.SNIPE_CLANMATE_ANY_MAP =>
            GenericMissionType.GenericMission | GenericMissionType.TargetPlayer | GenericMissionType.PlaylistCategory,

            MissionType.PB_RANKED_BEFORE_N => GenericMissionType.GenericMission | GenericMissionType.PlaylistLastRanked,

            // 14, 16, 17
            _ => GenericMissionType.NonGenericMission
        };

        public static ReloadedDifficulty DiffToReloadedDiff(BeatmapDifficulty diff) => (ReloadedDifficulty)FromDiff(diff);

        public static BeatmapDifficulty ReloadedDiffToDiff(ReloadedDifficulty? diff) => diff is null ? default : ToDiff((int)diff);

        public static string? EnumToRankedStatus(MapStatus status) => status switch
        {
            MapStatus.Qualified => "QUALIFIED",
            MapStatus.Ranked => "RANKED",
            MapStatus.Queue => "QUEUE",
            _ => null
        };

        public static MapStatus? RankedStatusToEnum(string status) => status switch
        {
            "QUALIFIED" => MapStatus.Qualified,
            "RANKED" => MapStatus.Ranked,
            "QUEUE" => MapStatus.Queue,
            _ => null
        };

        public static int FromDiff(BeatmapDifficulty diff) => ((int)diff * 2) + 1;

        public static BeatmapDifficulty ToDiff(int diffNum) => (BeatmapDifficulty)((diffNum - 1) / 2);

        internal static APCategory? ConvertToCategory(this string str, CategoryUtils utils) => utils.ReloadedCategoryToCategory(str);

        public static LeaderboardDisplayType Convert(this RelationType rt) => (LeaderboardDisplayType)BitOperations.Pow2((int)rt + 2);

        public static RelationType Convert(this LeaderboardDisplayType ldt)
        {
            RelationType outp = (RelationType)(BitOperations.Log2((uint)ldt) - 2);

            if (outp is < RelationType.follower or > RelationType.blocked)
                throw new ArgumentException("The given display type must be able to be converted to RelationType");

            return outp;
        }

        public static SpecifiedComparer<T> ToComparison<T>(this ComparisonType compType) where T : IComparable<T>
        {
            return compType switch
            {
                ComparisonType.EQ => (a, b) => a.CompareTo(b) == 0,
                ComparisonType.NE => (a, b) => a.CompareTo(b) != 0,
                ComparisonType.GT => (a, b) => a.CompareTo(b) > 0,
                ComparisonType.LT => (a, b) => a.CompareTo(b) < 0,
                ComparisonType.GTE => (a, b) => a.CompareTo(b) >= 0,
                ComparisonType.LTE => (a, b) => a.CompareTo(b) <= 0,
                _ => throw new ArgumentException($"The given ComparisonType must be a valid type (comType = {compType}).")
            };
        }

        public static SpecifiedComparer ToComparison(this ComparisonType compType)
        {
            return compType switch
            {
                ComparisonType.EQ => (a, b) => a.CompareTo(b) == 0,
                ComparisonType.NE => (a, b) => a.CompareTo(b) != 0,
                ComparisonType.GT => (a, b) => a.CompareTo(b) > 0,
                ComparisonType.LT => (a, b) => a.CompareTo(b) < 0,
                ComparisonType.GTE => (a, b) => a.CompareTo(b) >= 0,
                ComparisonType.LTE => (a, b) => a.CompareTo(b) <= 0,
                _ => throw new ArgumentException($"The given ComparisonType must be a valid type (comType = {compType}).")
            };
        }

        public static bool Compare<T>(this ComparisonType compType, T x, T y) where T : IComparable<T> => compType.ToComparison<T>()(x, y);

        public static bool Compare<T1, T2>(this ComparisonType compType, T1 x, T2 y) where T1 : IComparable where T2 : IComparable => compType.ToComparison()(x, y);

        public static string ToComparisonString(this ComparisonType compType)
        {
            string outp = string.Empty;

            if (compType >= ComparisonType.LT && (compType & ComparisonType.NOT) > 0)
                compType = compType.Invert();

            if ((compType & ComparisonType.NOT) > 0)
                outp += '!';
            if ((compType & ComparisonType.EQ) > 0)
                outp += '=';
            if ((compType & ComparisonType.LT) > 0)
                outp += '<';
            if ((compType & ComparisonType.GT) > 0)
                outp += '>';

            return outp;
        }

        public static ComparisonType FromComparisonString(this string str)
        {
            ComparisonType outp = ComparisonType.NONE;

            if (str.IndexOf('!') != -1)
                outp |= ComparisonType.NOT;
            if (str.IndexOf('=') != -1)
                outp |= ComparisonType.EQ;
            if (str.IndexOf('<') != -1)
                outp |= ComparisonType.LT;
            if (str.IndexOf('>') != -1)
                outp |= ComparisonType.GT;

            return outp;
        }

        public static ComparisonType Invert(this ComparisonType compType) => compType >= ComparisonType.LT ? compType ^ ComparisonType.ALL : compType;

        public static ComparisonType Flip(this ComparisonType compType) => compType >= ComparisonType.LT ? compType ^ ComparisonType.FLIP : compType ^ ComparisonType.NOT;

        public static BooleanCombiner ToCombiner(this OperatorType opType) => opType switch
        {
            OperatorType.AND => (a, b) => a && b,
            OperatorType.NAND => (a, b) => !(a && b),
            OperatorType.OR => (a, b) => a || b,
            OperatorType.NOR => (a, b) => !(a || b),
            OperatorType.XOR => (a, b) => a ^ b,
            OperatorType.XNOR => (a, b) => !(a ^ b),
            _ => throw new ArgumentException("The given operator type is not supported")
        };

        public static bool Evaluate<T>(this OperatorType opType, ComparisonType compType, T x, T y, bool? current = null) where T : IComparable<T>
        {
            bool comp = compType.Compare(x, y);

            return opType.Combine(comp, current);
        }

        public static bool Evaluate<T1, T2>(this OperatorType opType, ComparisonType compType, T1 x, T2 y, bool? current = null) where T1 : IComparable where T2 : IComparable
        {
            bool comp = compType.Compare(x, y);

            return opType.Combine(comp, current);
        }

        public static bool Combine(this OperatorType opType, bool incoming, bool? current = null)
        {
            if (current is null)
                return incoming;

            return opType.ToCombiner()(current.Value, incoming);
        }

        public static OperatorType Invert(this OperatorType opType) => opType ^ OperatorType.NOT;

        public static OperatorType Flip(this OperatorType opType)
        {
            if ((opType & OperatorType.XOR) != 0)
                return opType.Invert();

            return opType ^ OperatorType.DEMORGAN_FLIP;
        }

        public static bool Execute(this FunctionType funcType, string column, float targetValue, JObject score)
        {
            return funcType switch
            {
                FunctionType.MIN => score[column] is IComparable comp && comp.CompareTo(targetValue) >= 0,
                FunctionType.MAX => score[column] is IComparable comp && comp.CompareTo(targetValue) <= 0,
                _ => false
            };
        }

        public static IEnumerable<IComparable> Execute<T>(this FunctionType funcType, string column, IEnumerable<T> input, float targetValue = default) where T : notnull
        {
            IEnumerable<IComparable> arr = input.Select(item => (JObject.FromObject(item)[column] as IComparable)!).Where(item => item is not null);

            return funcType switch
            {
                FunctionType.MIN => arr.Where(comp => comp.CompareTo(targetValue) >= 0),
                FunctionType.MAX => arr.Where(comp => comp.CompareTo(targetValue) <= 0),
                FunctionType.COUNT => [arr.Count()],
                FunctionType.COUNT_DISTINCT => [arr.Distinct().Count()],
                _ => throw new ArgumentException("The given function type cannot be executed with the given arguments")
            };
        }
    }
}
