using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Master Combat Analytics and Game Behavior Analytics (GBA) Telemetry Engine for Pathkeeper:
/// • Aggregates total damage dealt across all hazard categories (Physical, Burn, Poison, Bleed, Static).
/// • Tracks armor mitigation absorbed (Thesis Eq. 12: D_mitigated = D_incoming * alpha_armor).
/// • Records enemy casualties by class (Swordsman, Tanker, Rogue, Priest, Supporter, Paladin).
/// • Tracks player spatial operations: tile rotations, swaps, morphs, and deployed path length.
/// • Tracks economic efficiency: DP earned, DP spent, and DP unspent reserves.
/// • Maintains a timestamped Combat Event Log for the After-Action Report (AAR).
/// • Automatically exports anonymized session telemetry to local CSV on Campaign End / Game Over.
/// </summary>
public class CombatAnalyticsManager : MonoBehaviour
{
    private static CombatAnalyticsManager _instance;
    public static CombatAnalyticsManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<CombatAnalyticsManager>();
                if (_instance == null)
                {
                    GameObject obj = new GameObject("CombatAnalyticsManager");
                    _instance = obj.AddComponent<CombatAnalyticsManager>();
                }
            }
            return _instance;
        }
    }

    [Header("Damage Breakdown")]
    public float damagePhysical = 0f;
    public float damageBurn = 0f;
    public float damagePoison = 0f;
    public float damageBleed = 0f;
    public float damageStatic = 0f;
    public float damageMitigatedByArmor = 0f;
    public float totalDamageDealt = 0f;

    [Header("Casualties by Class")]
    public int killsSwordsman = 0;
    public int killsTanker = 0;
    public int killsRogue = 0;
    public int killsPriest = 0;
    public int killsSupporter = 0;
    public int killsPaladin = 0;
    public int totalKills = 0;
    public int coreDamageTaken = 0;

    [Header("Spatial & Path Construction Telemetry")]
    public int tileRotations = 0;
    public int tileSwaps = 0;
    public int tileMorphs = 0;
    public int lastDeployedPathLength = 0;

    [Header("Economy Telemetry")]
    public int totalDPEarned = 0;
    public int totalDPSpent = 0;

    [Header("Combat Event Log")]
    public List<string> combatLogs = new List<string>();
    private const int MAX_LOGS = 120;

    private float runStartTime = 0f;
    private string lastExportedCSVPath = "";

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            runStartTime = Time.time;
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    public void ResetCombatAnalytics()
    {
        damagePhysical = 0f;
        damageBurn = 0f;
        damagePoison = 0f;
        damageBleed = 0f;
        damageStatic = 0f;
        damageMitigatedByArmor = 0f;
        totalDamageDealt = 0f;

        killsSwordsman = 0;
        killsTanker = 0;
        killsRogue = 0;
        killsPriest = 0;
        killsSupporter = 0;
        killsPaladin = 0;
        totalKills = 0;
        coreDamageTaken = 0;

        tileRotations = 0;
        tileSwaps = 0;
        tileMorphs = 0;
        lastDeployedPathLength = 0;

        totalDPEarned = 0;
        totalDPSpent = 0;

        combatLogs.Clear();
        runStartTime = Time.time;

        LogEvent("⚔️ Combat tracking & GBA telemetry initialized for new campaign run.");
    }

    // --- Spatial / Path Actions ---
    public void RecordTileRotation()
    {
        tileRotations++;
    }

    public void RecordTileSwap()
    {
        tileSwaps++;
        LogEvent($"🔄 Spatial Swap executed ({tileSwaps} total swaps)");
    }

    public void RecordTileMorph(string hazardName)
    {
        tileMorphs++;
        LogEvent($"🛠️ Morphed floor tile into {hazardName} ({tileMorphs} total traps)");
    }

    public void RecordPathDeployed(int pathLength)
    {
        lastDeployedPathLength = pathLength;
        LogEvent($"📍 Valid route deployed: {pathLength} tiles (15 <= |P| <= 50)");
    }

    // --- Economy Actions ---
    public void RecordDPEarned(int amount)
    {
        totalDPEarned += amount;
    }

    public void RecordDPSpent(int amount)
    {
        totalDPSpent += amount;
    }

    // --- Combat Actions ---
    public void RecordDamage(FloatingTextManager.TextType type, float dealtDamage, float mitigatedArmor, Enemy.EnemyClass enemyClass)
    {
        if (dealtDamage <= 0f) return;

        totalDamageDealt += dealtDamage;
        damageMitigatedByArmor += mitigatedArmor;

        string typeIcon = "🗡️";
        switch (type)
        {
            case FloatingTextManager.TextType.Physical:
                damagePhysical += dealtDamage;
                typeIcon = "🗡️ Physical";
                break;
            case FloatingTextManager.TextType.Burn:
                damageBurn += dealtDamage;
                typeIcon = "🔥 Burn";
                break;
            case FloatingTextManager.TextType.Poison:
                damagePoison += dealtDamage;
                typeIcon = "☠️ Poison";
                break;
            case FloatingTextManager.TextType.Bleed:
                damageBleed += dealtDamage;
                typeIcon = "🩸 Kinetic Bleed";
                break;
            case FloatingTextManager.TextType.Static:
                damageStatic += dealtDamage;
                typeIcon = "⚡ Static";
                break;
            default:
                damagePhysical += dealtDamage;
                break;
        }

        if (dealtDamage >= 18f || mitigatedArmor >= 15f)
        {
            string armorNote = mitigatedArmor > 0.5f ? $" (-{Mathf.RoundToInt(mitigatedArmor)} absorbed by armor)" : "";
            LogEvent($"{typeIcon}: {enemyClass} took {Mathf.RoundToInt(dealtDamage)} dmg{armorNote}");
        }
    }

    public void RecordEnemyKill(Enemy.EnemyClass enemyClass, float ttk)
    {
        totalKills++;
        switch (enemyClass)
        {
            case Enemy.EnemyClass.Swordsman: killsSwordsman++; break;
            case Enemy.EnemyClass.Tanker: killsTanker++; break;
            case Enemy.EnemyClass.Rogue: killsRogue++; break;
            case Enemy.EnemyClass.Priest: killsPriest++; break;
            case Enemy.EnemyClass.Supporter: killsSupporter++; break;
            case Enemy.EnemyClass.Paladin: killsPaladin++; break;
        }

        string classTag = enemyClass == Enemy.EnemyClass.Paladin ? "👑 PALADIN CHAMPION (BOSS)" : enemyClass.ToString();
        LogEvent($"💀 Slayed {classTag}! (TTK: {ttk:0.00}s)");
    }

    public void RecordCoreDamage(int dmg, int remainingCoreHP)
    {
        coreDamageTaken += dmg;
        LogEvent($"⚠️ DUNGEON CORE BREACHED! Took -{dmg} HP! (Core HP: {remainingCoreHP})");
    }

    public void RecordSpecialAbility(string text)
    {
        LogEvent(text);
    }

    public void LogEvent(string msg)
    {
        float elapsed = Time.time - runStartTime;
        int minutes = Mathf.FloorToInt(elapsed / 60f);
        int seconds = Mathf.FloorToInt(elapsed % 60f);
        int wave = WaveManager.Instance != null ? WaveManager.Instance.currentWave : 1;

        string entry = $"[W{wave} {minutes:00}:{seconds:00}] {msg}";
        combatLogs.Add(entry);

        if (combatLogs.Count > MAX_LOGS)
        {
            combatLogs.RemoveAt(0);
        }
    }

    /// <summary>
    /// Exports complete quantitative session telemetry to a CSV spreadsheet in Application.persistentDataPath/TelemetryLogs/
    /// Enables researchers to import empirical gameplay data directly into Excel / SPSS for Chapter 4 statistical analysis.
    /// </summary>
    public string ExportTelemetryToCSV(string outcome = "Run Finished")
    {
        try
        {
            string dir = Path.Combine(Application.persistentDataPath, "TelemetryLogs");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string fileName = $"Pathkeeper_Telemetry_{timestamp}.csv";
            string fullPath = Path.Combine(dir, fileName);

            int currentWave = WaveManager.Instance != null ? WaveManager.Instance.currentWave : 1;
            int coreHP = WaveManager.Instance != null ? WaveManager.Instance.currentDungeonCoreHP : 10;
            int unspentDP = EconomyManager.Instance != null ? EconomyManager.Instance.GetCurrentDP() : 0;
            float sessionSeconds = Time.time - runStartTime;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Metric,Value,Units / Description");
            sb.AppendLine($"Session Timestamp,{DateTime.Now:yyyy-MM-dd HH:mm:ss},Local System Time");
            sb.AppendLine($"Wave Reached,{currentWave},Campaign Wave Index");
            sb.AppendLine($"Run Outcome,{outcome},Victory or Defeat State");
            sb.AppendLine($"Session Duration,{sessionSeconds:0.0},Seconds");
            sb.AppendLine($"Dungeon Core Remaining HP,{coreHP},Out of 10 Maximum Core HP");
            sb.AppendLine($"Core Damage Sustained,{coreDamageTaken},Cumulative Core Damage");
            sb.AppendLine($"Total Kills,{totalKills},Defeated Adventurers");
            sb.AppendLine($"Swordsman Kills,{killsSwordsman},Vanguard Unit");
            sb.AppendLine($"Tanker Kills,{killsTanker},Armored Tank");
            sb.AppendLine($"Rogue Kills,{killsRogue},Fast Evasion Unit");
            sb.AppendLine($"Priest Kills,{killsPriest},Healer / Cleanse");
            sb.AppendLine($"Supporter Kills,{killsSupporter},Bard Buffer");
            sb.AppendLine($"Paladin Kills,{killsPaladin},Boss Champion");
            sb.AppendLine($"Total Damage Dealt,{totalDamageDealt:0.0},All Damage Types");
            sb.AppendLine($"Physical Damage,{damagePhysical:0.0},Direct Hazard Damage");
            sb.AppendLine($"Burn Damage,{damageBurn:0.0},Fire DoT");
            sb.AppendLine($"Poison Damage,{damagePoison:0.0},Poison DoT");
            sb.AppendLine($"Kinetic Bleed Damage,{damageBleed:0.0},Distance Traversal DoT");
            sb.AppendLine($"Static Shock Damage,{damageStatic:0.0},Lightning Slow");
            sb.AppendLine($"Armor Mitigation Absorbed,{damageMitigatedByArmor:0.0},Mitigated via alpha_armor");
            sb.AppendLine($"Tile Rotations Executed,{tileRotations},Spatial Orientation Taps");
            sb.AppendLine($"Tile Swaps Executed,{tileSwaps},10 DP Swap Actions");
            sb.AppendLine($"Tile Morphs Executed,{tileMorphs},Floor-to-Hazard Morphs");
            sb.AppendLine($"Last Path Length,{lastDeployedPathLength},Tiles (15 <= |P| <= 50)");
            sb.AppendLine($"Total DP Earned,{totalDPEarned},Dungeon Points from Kills");
            sb.AppendLine($"Total DP Spent,{totalDPSpent},Dungeon Points for Building");
            sb.AppendLine($"Unspent DP Reserve,{unspentDP},Remaining Currency");

            sb.AppendLine("\n--- RECENT COMBAT EVENT LOGS ---");
            sb.AppendLine("Timestamp,Event Description");
            foreach (var log in combatLogs)
            {
                sb.AppendLine($"\"{log}\"");
            }

            File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);
            lastExportedCSVPath = fullPath;
            Debug.Log($"<color=#10B981><b>[GBA Telemetry]</b> Successfully exported session telemetry CSV to: {fullPath}</color>");
            return fullPath;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GBA Telemetry] Failed to export CSV: {ex.Message}");
            return "";
        }
    }
}
