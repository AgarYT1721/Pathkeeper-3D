using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the local in-game Leaderboard for Pathkeeper.
/// Saves all run scores and research telemetry locally in PlayerPrefs.
/// Computes run scores using the Thesis Composite Performance Score (Equation 4):
///   P_w = 0.50 * (HP_core / HP_max) + 0.30 * (TTK_target / TTK_avg) + 0.20 * (DP_end / DP_target)
/// </summary>
public class LeaderboardManager : MonoBehaviour
{
    private static LeaderboardManager _instance;
    public static LeaderboardManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<LeaderboardManager>();
                if (_instance == null)
                {
                    GameObject obj = new GameObject("LeaderboardManager");
                    _instance = obj.AddComponent<LeaderboardManager>();
                }
            }
            return _instance;
        }
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public string playerName = "DungeonMaster";
        public int score = 0;
        public string rankGrade = "S";
        public int wavesCleared = 5;
        public int coreHP = 10;
        public int maxCoreHP = 10;
        public int remainingDP = 100;
        public float avgTTK = 4.2f;
        public float compositePw = 1.0f;
        public string timestamp = "";
    }

    [Serializable]
    public class LeaderboardListWrapper
    {
        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();
    }

    [Header("Thesis Equation 4 Benchmark Targets")]
    public float targetTTK = 5.5f;
    public float targetDP = 150f;

    [Header("Live Run Telemetry")]
    public int enemiesDefeatedInRun = 0;
    public float totalTTKAccumulated = 0f;
    public bool hasSubmittedCurrentRun = false;

    [Header("Local Scores")]
    public List<LeaderboardEntry> localEntries = new List<LeaderboardEntry>();

    private const string LOCAL_LB_KEY = "Pathkeeper_LocalLeaderboard_v1";
    private const string PLAYER_NAME_KEY = "Pathkeeper_LastPlayerName_v1";

    public string currentPlayerName = "TowerMaster";

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadLocalLeaderboard();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    public void LoadLocalLeaderboard()
    {
        if (PlayerPrefs.HasKey(PLAYER_NAME_KEY))
        {
            currentPlayerName = PlayerPrefs.GetString(PLAYER_NAME_KEY, "TowerMaster");
        }

        if (PlayerPrefs.HasKey(LOCAL_LB_KEY))
        {
            try
            {
                string json = PlayerPrefs.GetString(LOCAL_LB_KEY, "");
                LeaderboardListWrapper wrapper = JsonUtility.FromJson<LeaderboardListWrapper>(json);
                if (wrapper != null && wrapper.entries != null)
                {
                    localEntries = wrapper.entries;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Leaderboard] Failed to parse local leaderboard: " + e.Message);
                localEntries = new List<LeaderboardEntry>();
            }
        }

        SortAndTrim(localEntries);
    }

    public void ResetRunTelemetry()
    {
        enemiesDefeatedInRun = 0;
        totalTTKAccumulated = 0f;
        hasSubmittedCurrentRun = false;
    }

    public void RecordEnemyKillTTK(float ttkSeconds)
    {
        enemiesDefeatedInRun++;
        totalTTKAccumulated += Mathf.Max(0.25f, ttkSeconds);
    }

    public float GetAverageTTK()
    {
        if (enemiesDefeatedInRun <= 0) return targetTTK;
        return Mathf.Round((totalTTKAccumulated / enemiesDefeatedInRun) * 100f) / 100f;
    }

    /// <summary>
    /// Computes the Composite Performance Score (P_w) from Thesis Equation 4:
    /// P_w = 0.50 * (HP_core / HP_max) + 0.30 * (TTK_target / TTK_avg) + 0.20 * (DP_end / DP_target)
    /// </summary>
    public float ComputeCompositePerformanceScore(int coreHP, int maxCoreHP, int remainingDP)
    {
        float hpRatio = maxCoreHP > 0 ? Mathf.Clamp01((float)coreHP / maxCoreHP) : 0f;
        float avgTtk = GetAverageTTK();
        float ttkRatio = avgTtk > 0.01f ? Mathf.Clamp(targetTTK / avgTtk, 0.25f, 2.0f) : 1.0f;
        float dpRatio = targetDP > 0f ? Mathf.Clamp(remainingDP / targetDP, 0f, 2.0f) : 1.0f;

        float pw = 0.50f * hpRatio + 0.30f * ttkRatio + 0.20f * dpRatio;
        return Mathf.Round(pw * 100f) / 100f;
    }

    public LeaderboardEntry BuildCurrentRunEntry(string playerName, bool isCampaignVictory)
    {
        int coreHP = WaveManager.Instance != null ? WaveManager.Instance.currentDungeonCoreHP : 10;
        int maxCoreHP = WaveManager.Instance != null ? WaveManager.Instance.maxDungeonCoreHP : 10;
        int currentWave = WaveManager.Instance != null ? WaveManager.Instance.currentWave : 1;
        int totalWaves = WaveManager.Instance != null ? WaveManager.Instance.totalWaves : 5;
        int dp = EconomyManager.Instance != null ? EconomyManager.Instance.GetCurrentDP() : 100;

        int wavesCleared = isCampaignVictory ? totalWaves : Mathf.Max(0, currentWave - 1);
        float avgTtk = GetAverageTTK();
        float pw = ComputeCompositePerformanceScore(coreHP, maxCoreHP, dp);

        // Total score combining campaign progress, kills, Core HP, DP efficiency, and P_w bonus
        int totalScore = (wavesCleared * 1000)
                       + (enemiesDefeatedInRun * 60)
                       + (coreHP * 300)
                       + (dp * 5)
                       + Mathf.RoundToInt(pw * 1000f);

        string grade = "C";
        if (isCampaignVictory && coreHP >= maxCoreHP) grade = "SSS";
        else if (isCampaignVictory && coreHP >= 7) grade = "S";
        else if (isCampaignVictory || wavesCleared >= 4) grade = "A";
        else if (wavesCleared >= 2) grade = "B";

        string cleanName = string.IsNullOrWhiteSpace(playerName) ? "TowerMaster" : playerName.Trim();
        if (cleanName.Length > 18) cleanName = cleanName.Substring(0, 18);

        return new LeaderboardEntry
        {
            playerName = cleanName,
            score = totalScore,
            rankGrade = grade,
            wavesCleared = wavesCleared,
            coreHP = coreHP,
            maxCoreHP = maxCoreHP,
            remainingDP = dp,
            avgTTK = avgTtk,
            compositePw = pw,
            timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };
    }

    public void SubmitCurrentRunScore(string playerName, bool isCampaignVictory)
    {
        if (hasSubmittedCurrentRun) return;

        LeaderboardEntry entry = BuildCurrentRunEntry(playerName, isCampaignVictory);
        currentPlayerName = entry.playerName;
        PlayerPrefs.SetString(PLAYER_NAME_KEY, currentPlayerName);

        localEntries.Add(entry);
        SortAndTrim(localEntries);
        SaveLocalLeaderboard();

        hasSubmittedCurrentRun = true;
    }

    public void ClearLocalLeaderboard()
    {
        localEntries.Clear();
        PlayerPrefs.DeleteKey(LOCAL_LB_KEY);
        PlayerPrefs.Save();
    }

    private void SaveLocalLeaderboard()
    {
        LeaderboardListWrapper wrapper = new LeaderboardListWrapper { entries = localEntries };
        string json = JsonUtility.ToJson(wrapper);
        PlayerPrefs.SetString(LOCAL_LB_KEY, json);
        PlayerPrefs.Save();
    }

    private void SortAndTrim(List<LeaderboardEntry> list)
    {
        list.Sort((a, b) => b.score.CompareTo(a.score));
        if (list.Count > 50)
        {
            list.RemoveRange(50, list.Count - 50);
        }
    }
}
