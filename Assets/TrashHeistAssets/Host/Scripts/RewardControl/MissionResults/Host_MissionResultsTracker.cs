using System;
using System.Collections.Generic;
using Quantum;
using UnityEngine;
using Sirenix.OdinInspector;

public enum ScoreType
{
    MinorStar,
    DroppedStar,
    StolenStar,
    HeistFirstGrab,
    HeistNotCollectedPenalty,
    Minigame,
    Escaped
}

[Serializable]
public struct ScoreRule
{
    public ScoreType Type;
    public string DisplayName;
    public int Points; // positive or negative points == stars
}


public class Host_MissionResultsTracker : DevhouseMonoBehaviour
{
    public static Host_MissionResultsTracker Instance { get; private set; }

    [Header("Default Rules")]
    [SerializeField]
    private List<ScoreRule> defaultRules = new List<ScoreRule> {
    new ScoreRule { Type = ScoreType.MinorStar,             DisplayName = "Stars",            Points = 1  },
    new ScoreRule { Type = ScoreType.DroppedStar,           DisplayName = "Dropped Stars",   Points = 1  },
    new ScoreRule { Type = ScoreType.StolenStar,           DisplayName = "Stolen Stars",   Points = 1  },
    new ScoreRule { Type = ScoreType.HeistFirstGrab,        DisplayName = "Heist Item Bonus",       Points = 10 },
    new ScoreRule { Type = ScoreType.HeistNotCollectedPenalty, DisplayName = "Heist Item Not Collected", Points = -3 },
    new ScoreRule { Type = ScoreType.Minigame,              DisplayName = "Minigame Stars",         Points = 1  },
    new ScoreRule { Type = ScoreType.Escaped,              DisplayName = "Escaped",                 Points = 1  },
    };

    // points per player per type already multiplied by the rules points
    private readonly Dictionary<PlayerRef, Dictionary<ScoreType, int>> points = new();
    // rules map for quick lookup
    private readonly Dictionary<ScoreType, ScoreRule> rules = new();

    // heist state
    private bool heistCollected;
    private PlayerRef heistFirstCollector = PlayerRef.None;
    private readonly HashSet<PlayerRef> heistCollectors = new();

    public struct Award 
    { 
        public ScoreType Type; 
        public string Name; 
        public int Points; 
    }

    void Awake()
    {
        if (Instance != null && Instance != this) 
        { 
            Destroy(gameObject); 
            return; 
        }
        Instance = this;

        DontDestroyOnLoad(gameObject);

        rules.Clear();
        foreach (var r in defaultRules) rules[r.Type] = r;
    }

    // --- API ---

    public void RegisterOrOverrideRule(ScoreRule rule) => rules[rule.Type] = rule;

    public void Add(PlayerRef player, ScoreType type, int? overridePoints = null)
    {
        if (!rules.TryGetValue(type, out var rule)) return;
        int pts = overridePoints ?? rule.Points;
        if (pts == 0) return;

        if (!points.TryGetValue(player, out var byType))
        {
            byType = new Dictionary<ScoreType, int>();
            points[player] = byType;
        }
        byType.TryGetValue(type, out int cur);
        byType[type] = cur + pts;
    }

    public void MarkHeistFirstCollector(PlayerRef player)
    {
        if (player == PlayerRef.None) return;

        if (heistFirstCollector == PlayerRef.None)
            heistFirstCollector = player;

        heistCollected = true;

        // record all collectors, not just the first
        heistCollectors.Add(player);
    }

    public void ResetAll()
    {
        points.Clear();
        heistCollected = false;
        heistFirstCollector = PlayerRef.None;
        heistCollectors.Clear();
    }

    public Dictionary<PlayerRef, List<Award>> BuildAwardsForResults(Frame f, IReadOnlyList<PlayerRef> escapedPlayersInOrder)
    {
        var result = new Dictionary<PlayerRef, List<Award>>();
        var escapedSet = new HashSet<PlayerRef>(escapedPlayersInOrder);

        // seed from pickups recorded during play (coalesced view)
        foreach (var kv in points)
        {
            // only show pickups for players who escaped (bankable)
            if (!escapedSet.Contains(kv.Key))
                continue;

            var list = new List<Award>();
            var byType = kv.Value;

            int Get(ScoreType t) => byType.TryGetValue(t, out var v) ? v : 0;

            // collapse pickups: Minor + Stolen - Dropped into a single "Minor Stars" line
            int netCollected = Get(ScoreType.MinorStar) + Get(ScoreType.StolenStar) + Get(ScoreType.DroppedStar);

            if (netCollected != 0 && rules.TryGetValue(ScoreType.MinorStar, out var minorRule))
            {
                list.Add(new Award
                {
                    Type = ScoreType.MinorStar,
                    Name = minorRule.DisplayName, 
                    Points = netCollected
                });
            }

            // include any other pickup categories may track
            foreach (var kvType in byType)
            {
                var t = kvType.Key;
                if (t == ScoreType.MinorStar || t == ScoreType.StolenStar || t == ScoreType.DroppedStar)
                    continue;

                if (!rules.TryGetValue(t, out var rule)) continue;
                if (kvType.Value == 0) continue;

                list.Add(new Award { Type = t, Name = rule.DisplayName, Points = kvType.Value });
            }

            if (list.Count > 0)
                result[kv.Key] = list;
        }

        // heist outcome logic — heist counts only if extracted/first collector escaped
        bool anyCollectorEscaped = heistCollectors.Count > 0 && heistCollectors.Overlaps(escapedSet);

        if (anyCollectorEscaped)
        {
            // award the heist item bonus to each player who collected and escaped
            if (rules.TryGetValue(ScoreType.HeistFirstGrab, out var bonusRule))
            {
                foreach (var p in escapedPlayersInOrder)
                {
                    if (p == PlayerRef.None) continue;
                    if (!heistCollectors.Contains(p)) continue;

                    if (!result.TryGetValue(p, out var list))
                    {
                        list = new List<Award>();
                        result[p] = list;
                    }

                    list.Add(new Award
                    {
                        Type = ScoreType.HeistFirstGrab,
                        Name = bonusRule.DisplayName,
                        Points = bonusRule.Points
                    });
                }
            }
            // no penalties when any collector escaped.
        }
        else
        {
            // no collector escaped — apply the penalty to all escaped players
            if (rules.TryGetValue(ScoreType.HeistNotCollectedPenalty, out var penRule) && penRule.Points != 0)
            {
                foreach (var p in escapedPlayersInOrder)
                {
                    if (p == PlayerRef.None) continue;

                    if (!result.TryGetValue(p, out var list))
                    {
                        list = new List<Award>();
                        result[p] = list;
                    }

                    list.Add(new Award
                    {
                        Type = ScoreType.HeistNotCollectedPenalty,
                        Name = penRule.DisplayName,
                        Points = penRule.Points
                    });
                }
            }
        }

        return result;
    }

    public int SumForPlayer(PlayerRef p)
    {
        if (!points.TryGetValue(p, out var byType)) return 0;
        int sum = 0; foreach (var v in byType.Values) sum += v;
        return sum;
    }
}
