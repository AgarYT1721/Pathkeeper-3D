using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tactical Arknights-Grade In-Game HUD for the Tower Master:
/// • Top Command Bar: DP, Core HP, Wave Tracker with dots, Path status.
/// • Bottom Command Tray: Trap buttons with hotkeys [1-9], [Space] deploy.
/// • Fast-Forward Speed Toggle: [1X] [2X] [3X] battle speed (Hotkey: F).
/// • Tactical Unit Inspector: Hover over marching adventurers to view Live HP, Armor %, and Abilities.
/// • Trap Tile Inspector: Hover over placed traps to view Tier, Damage, and Upgrade stats.
/// • Victory & Defeat Modals with After-Action Report (AAR) ratings.
/// </summary>
public class InGameHUD : MonoBehaviour
{
    private GridManager gridManager;

    // Speed multiplier state
    public float currentSpeedMult = 1.0f;
    private int speedIndex = 0;
    private readonly float[] speedOptions = new float[] { 1.0f, 2.0f, 3.0f };

    // Leaderboard UI state
    private bool showLeaderboardModal = false;
    private string playerNameInput = "TowerMaster";
    private Vector2 leaderboardScrollPos = Vector2.zero;

    // After-Action Report (AAR) Combat Analytics UI state
    public enum AARTab { Summary, DamageBreakdown, CombatLog }
    public AARTab activeAARTab = AARTab.Summary;
    private Vector2 aarScrollPos = Vector2.zero;

    private GUIStyle headerStyle;
    private GUIStyle dpStyle;
    private GUIStyle coreHpStyle;
    private GUIStyle waveStyle;
    private GUIStyle statusStyle;
    private GUIStyle buttonStyle;
    private GUIStyle activeTrapBtnStyle;
    private GUIStyle inactiveTrapBtnStyle;
    private GUIStyle speedBtnStyle;
    private GUIStyle tipsStyle;
    private GUIStyle modalStyle;
    private GUIStyle modalTitleStyle;
    private GUIStyle inspectorCardStyle;
    private GUIStyle inspectorHeaderStyle;
    private GUIStyle inspectorBodyStyle;

    private Texture2D panelTex;
    private Texture2D btnTexNormal;
    private Texture2D btnTexHover;
    private Texture2D btnTexActive;
    private Texture2D modalTex;
    private Texture2D cardTex;
    private Texture2D darkBadgeTex;
    private Texture2D selectedBorderTex;
    private Texture2D stoneDockVerticalTex;
    private Dictionary<TileProperty.TileType, Texture2D> trapIcons;
    private GUIStyle hotkeyBadgeStyle;
    private GUIStyle slotLabelStyle;
    private GUIStyle slotCostStyle;
    private GUIStyle slotFallbackIconStyle;
    private GUIStyle arsenalTitleStyle;

    void Start()
    {
        gridManager = FindFirstObjectByType<GridManager>();
        if (TrapShopManager.Instance == null)
        {
            GameObject shopObj = new GameObject("TrapShopManager");
            shopObj.AddComponent<TrapShopManager>();
        }
        if (MapThemeManager.Instance == null)
        {
            GameObject themeObj = new GameObject("MapThemeManager");
            themeObj.AddComponent<MapThemeManager>();
        }
        if (LeaderboardManager.Instance != null)
        {
            playerNameInput = LeaderboardManager.Instance.currentPlayerName;
        }
        SetBattleSpeed(1.0f);
    }

    void Update()
    {
        // Speed Toggle Hotkey [F]
        if (InputHelper.GetFKeyDown())
        {
            CycleBattleSpeed();
        }

        // Map Biome Cycle Hotkey [M]
        if (Input.GetKeyDown(KeyCode.M) && GUIUtility.keyboardControl == 0)
        {
            if (MapThemeManager.Instance != null)
            {
                MapThemeManager.Instance.CycleNextBiome();
            }
        }

        // Leaderboard Toggle Hotkey [L]
        if (Input.GetKeyDown(KeyCode.L) && GUIUtility.keyboardControl == 0)
        {
            showLeaderboardModal = !showLeaderboardModal;
        }

        // Trap Placement Hotkeys [1 - 9, 0, -] in Edit Stage
        if (GameStageManager.Instance != null && GameStageManager.Instance.currentStage == GameStageManager.Stage.Edit2D)
        {
            if (TrapShopManager.Instance != null)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Normal;
                else if (Input.GetKeyDown(KeyCode.Alpha2)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Upgrade;
                else if (Input.GetKeyDown(KeyCode.Alpha3)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Spike;
                else if (Input.GetKeyDown(KeyCode.Alpha4)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Burn;
                else if (Input.GetKeyDown(KeyCode.Alpha5)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Poison;
                else if (Input.GetKeyDown(KeyCode.Alpha6)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Freeze;
                else if (Input.GetKeyDown(KeyCode.Alpha7)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Slow;
                else if (Input.GetKeyDown(KeyCode.Alpha8)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Bleed;
                else if (Input.GetKeyDown(KeyCode.Alpha9)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Curse;
                else if (Input.GetKeyDown(KeyCode.Alpha0)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Static;
                else if (Input.GetKeyDown(KeyCode.Minus)) TrapShopManager.Instance.activePlacingTrap = TileProperty.TileType.Pitfall;
            }
        }
        else
        {
            // In Play Mode, ensure timescale is applied
            Time.timeScale = currentSpeedMult;
        }
    }

    public void CycleBattleSpeed()
    {
        speedIndex = (speedIndex + 1) % speedOptions.Length;
        SetBattleSpeed(speedOptions[speedIndex]);
    }

    public void SetBattleSpeed(float speed)
    {
        currentSpeedMult = speed;
        Time.timeScale = currentSpeedMult;
    }

    void InitStyles()
    {
        if (headerStyle != null) return;

        panelTex = MakeTex(2, 2, new Color(0.08f, 0.10f, 0.15f, 0.94f));
        modalTex = MakeTex(2, 2, new Color(0.06f, 0.08f, 0.12f, 0.97f));
        cardTex = MakeTex(2, 2, new Color(0.09f, 0.12f, 0.18f, 0.95f));
        btnTexNormal = MakeTex(2, 2, new Color(0.15f, 0.48f, 0.88f, 0.95f));
        btnTexHover = MakeTex(2, 2, new Color(0.22f, 0.60f, 0.98f, 1f));
        btnTexActive = MakeTex(2, 2, new Color(0.95f, 0.72f, 0.15f, 1f));

        headerStyle = new GUIStyle(GUI.skin.box);
        headerStyle.normal.background = panelTex;
        headerStyle.normal.textColor = Color.white;
        headerStyle.fontSize = 12;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.alignment = TextAnchor.MiddleCenter;

        dpStyle = new GUIStyle(GUI.skin.box);
        dpStyle.normal.background = panelTex;
        dpStyle.normal.textColor = new Color(0.78f, 0.48f, 1f); // Mystic Violet DP
        dpStyle.fontSize = 13;
        dpStyle.fontStyle = FontStyle.Bold;
        dpStyle.alignment = TextAnchor.MiddleCenter;

        coreHpStyle = new GUIStyle(GUI.skin.box);
        coreHpStyle.normal.background = panelTex;
        coreHpStyle.normal.textColor = new Color(1f, 0.32f, 0.38f); // Crimson Core HP
        coreHpStyle.fontSize = 13;
        coreHpStyle.fontStyle = FontStyle.Bold;
        coreHpStyle.alignment = TextAnchor.MiddleCenter;

        waveStyle = new GUIStyle(GUI.skin.box);
        waveStyle.normal.background = panelTex;
        waveStyle.normal.textColor = new Color(1f, 0.88f, 0.35f); // Golden Wave
        waveStyle.fontSize = 12;
        waveStyle.fontStyle = FontStyle.Bold;
        waveStyle.alignment = TextAnchor.MiddleCenter;

        statusStyle = new GUIStyle(GUI.skin.box);
        statusStyle.normal.background = panelTex;
        statusStyle.fontSize = 12;
        statusStyle.fontStyle = FontStyle.Bold;
        statusStyle.alignment = TextAnchor.MiddleCenter;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.normal.background = btnTexNormal;
        buttonStyle.hover.background = btnTexHover;
        buttonStyle.normal.textColor = Color.white;
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.fontSize = 13;
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.alignment = TextAnchor.MiddleCenter;

        speedBtnStyle = new GUIStyle(GUI.skin.button);
        speedBtnStyle.normal.background = panelTex;
        speedBtnStyle.hover.background = btnTexHover;
        speedBtnStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        speedBtnStyle.fontSize = 12;
        speedBtnStyle.fontStyle = FontStyle.Bold;
        speedBtnStyle.alignment = TextAnchor.MiddleCenter;

        inactiveTrapBtnStyle = new GUIStyle(GUI.skin.button);
        inactiveTrapBtnStyle.normal.background = panelTex;
        inactiveTrapBtnStyle.hover.background = btnTexHover;
        inactiveTrapBtnStyle.normal.textColor = new Color(0.85f, 0.88f, 0.95f);
        inactiveTrapBtnStyle.hover.textColor = Color.white;
        inactiveTrapBtnStyle.fontSize = 10;
        inactiveTrapBtnStyle.fontStyle = FontStyle.Bold;
        inactiveTrapBtnStyle.alignment = TextAnchor.MiddleCenter;

        activeTrapBtnStyle = new GUIStyle(GUI.skin.button);
        activeTrapBtnStyle.normal.background = btnTexActive;
        activeTrapBtnStyle.hover.background = btnTexActive;
        activeTrapBtnStyle.normal.textColor = new Color(0.1f, 0.1f, 0.15f);
        activeTrapBtnStyle.hover.textColor = Color.black;
        activeTrapBtnStyle.fontSize = 10;
        activeTrapBtnStyle.fontStyle = FontStyle.Bold;
        activeTrapBtnStyle.alignment = TextAnchor.MiddleCenter;

        tipsStyle = new GUIStyle(GUI.skin.label);
        tipsStyle.normal.textColor = new Color(0.80f, 0.85f, 0.92f, 0.92f);
        tipsStyle.fontSize = 11;
        tipsStyle.fontStyle = FontStyle.Bold;
        tipsStyle.alignment = TextAnchor.MiddleLeft;

        modalStyle = new GUIStyle(GUI.skin.box);
        modalStyle.normal.background = modalTex;
        modalStyle.alignment = TextAnchor.MiddleCenter;

        modalTitleStyle = new GUIStyle(GUI.skin.label);
        modalTitleStyle.fontSize = 24;
        modalTitleStyle.fontStyle = FontStyle.Bold;
        modalTitleStyle.alignment = TextAnchor.MiddleCenter;

        inspectorCardStyle = new GUIStyle(GUI.skin.box);
        inspectorCardStyle.normal.background = cardTex;
        inspectorCardStyle.alignment = TextAnchor.UpperLeft;

        inspectorHeaderStyle = new GUIStyle(GUI.skin.label);
        inspectorHeaderStyle.fontSize = 13;
        inspectorHeaderStyle.fontStyle = FontStyle.Bold;
        inspectorHeaderStyle.normal.textColor = new Color(1f, 0.88f, 0.35f);

        inspectorBodyStyle = new GUIStyle(GUI.skin.label);
        inspectorBodyStyle.fontSize = 11;
        inspectorBodyStyle.normal.textColor = new Color(0.85f, 0.88f, 0.95f);
    }

    private void OnGUI()
    {
        InitStyles();

        int padding = 12;
        if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();

        int currentDP = EconomyManager.Instance != null ? EconomyManager.Instance.GetCurrentDP() : 100;
        int coreHP = WaveManager.Instance != null ? WaveManager.Instance.currentDungeonCoreHP : 10;
        int maxCoreHP = WaveManager.Instance != null ? WaveManager.Instance.maxDungeonCoreHP : 10;
        int currentWave = WaveManager.Instance != null ? WaveManager.Instance.currentWave : 1;
        int totalWaves = WaveManager.Instance != null ? WaveManager.Instance.totalWaves : 5;
        int enemiesRemaining = WaveManager.Instance != null ? WaveManager.Instance.enemiesRemainingInWave : 0;
        WaveManager.WaveState waveState = WaveManager.Instance != null ? WaveManager.Instance.currentState : WaveManager.WaveState.PreWavePlanning;

        GameStageManager.Stage stage = GameStageManager.Instance != null ? GameStageManager.Instance.currentStage : GameStageManager.Stage.Edit2D;
        bool isTransitioning = GameStageManager.Instance != null && GameStageManager.Instance.isTransitioning;

        // 1. TOP-LEFT: Stage Mode Badge
        string modeText = stage == GameStageManager.Stage.Edit2D
            ? "TOWER MASTER: 2D EDIT"
            : "DUNGEON INVASION: 2.5D ACTION";
        GUI.Box(new Rect(padding, padding, 210, 34), modeText, headerStyle);

        // 1.5. TOP-LEFT: Map Theme Switcher [M]
        string mapLabel = MapThemeManager.Instance != null ? MapThemeManager.Instance.GetBiomeDisplayName() + " [M]" : "🗺️ Map [M]";
        if (GUI.Button(new Rect(padding + 218, padding, 175, 34), mapLabel, speedBtnStyle))
        {
            if (MapThemeManager.Instance != null)
            {
                MapThemeManager.Instance.CycleNextBiome();
            }
        }

        // 1.6. TOP-LEFT: In-Game Leaderboard Toggle [L]
        if (GUI.Button(new Rect(padding + 399, padding, 150, 34), "🏆 LEADERBOARD [L]", speedBtnStyle))
        {
            showLeaderboardModal = !showLeaderboardModal;
        }

        // 2. TOP-RIGHT 1: Battle Speed Toggle [1X / 2X / 3X]
        string speedLabel = $"▶▶ {currentSpeedMult:0.#}X [F]";
        if (GUI.Button(new Rect(Screen.width - 450 - padding, padding, 95, 34), speedLabel, speedBtnStyle))
        {
            CycleBattleSpeed();
        }

        // 3. TOP-RIGHT 2: Dungeon Core HP
        GUI.Box(new Rect(Screen.width - 340 - padding, padding, 160, 34), $"❤️ CORE: {coreHP}/{maxCoreHP}", coreHpStyle);

        // 4. TOP-RIGHT 3: Dungeon Points (DP)
        GUI.Box(new Rect(Screen.width - 165 - padding, padding, 165, 34), $"🔮 DP: {currentDP}", dpStyle);

        // 5. TOP-CENTER 1: Wave Incursion Tracker
        string waveText = stage == GameStageManager.Stage.Edit2D
            ? $"🚩 WAVE {currentWave}/{totalWaves} (PLANNING)"
            : $"🚩 WAVE {currentWave}/{totalWaves} (INVADERS: {enemiesRemaining})";
        GUI.Box(new Rect(Screen.width / 2 - 250, padding, 210, 34), waveText, waveStyle);

        // 6. TOP-CENTER 2: Path Validation & Checkpoint Status
        bool pathValid = gridManager != null && gridManager.isPathValid;
        string pathMsg = gridManager != null ? gridManager.pathValidationMessage : "● PATH READY";

        statusStyle.normal.textColor = pathValid ? new Color(0.25f, 0.95f, 0.45f) : new Color(0.98f, 0.35f, 0.35f);
        GUI.Box(new Rect(Screen.width / 2 - 30, padding, 280, 34), pathMsg, statusStyle);

        // 7. BOTTOM: Trap Toolbar & Control Tips
        if (stage == GameStageManager.Stage.Edit2D)
        {
            RenderTrapPlacementToolbar();

            string tips = "[1-9] Hotkeys   [L-Click] Morph/Rotate   [R-Click] Swap (10 DP)   [Space] Deploy   |   📍 Checkpoint";
            GUI.Label(new Rect(padding, Screen.height - 24, 900, 20), tips, tipsStyle);
        }
        else
        {
            string tips = "⚔️ WAVE IN PROGRESS   |   [F] Fast-Forward Speed   |   🔒 Editing Locked In Play Mode";
            GUI.Label(new Rect(padding, Screen.height - 24, 700, 20), tips, tipsStyle);
        }

        // 8. BOTTOM-RIGHT: Action Deploy Button
        int btnW = 210;
        int btnH = 42;
        float btnX = Screen.width - btnW - padding;
        float btnY = Screen.height - btnH - padding;

        if (stage == GameStageManager.Stage.Edit2D)
        {
            string btnText = pathValid ? "▶ START WAVE (SPACE)" : "⚠ INVALID PATH";
            GUI.enabled = pathValid && !isTransitioning;
            if (GUI.Button(new Rect(btnX, btnY, btnW, btnH), btnText, buttonStyle))
            {
                if (GameStageManager.Instance != null) GameStageManager.Instance.SetStage(GameStageManager.Stage.Action25D);
            }
            GUI.enabled = true;
        }

        // 9. TACTICAL INSPECTORS (Unit Hover & Trap Hover)
        if (stage == GameStageManager.Stage.Action25D)
        {
            RenderUnitInspector();
        }
        else if (stage == GameStageManager.Stage.Edit2D)
        {
            RenderTileInspector();
        }

        // 10. MODALS: Leaderboard / Victory / Defeat Overlays
        if (showLeaderboardModal)
        {
            RenderLeaderboardModal();
        }
        else if (waveState == WaveManager.WaveState.GameOverDefeat)
        {
            RenderDefeatModal();
        }
        else if (waveState == WaveManager.WaveState.CampaignComplete)
        {
            RenderCampaignVictoryModal();
        }
        else if (waveState == WaveManager.WaveState.WaveVictory)
        {
            RenderWaveClearedBanner();
        }
    }

    private void EnsureTrapIconsLoaded()
    {
        if (trapIcons != null) return;

        trapIcons = new Dictionary<TileProperty.TileType, Texture2D>();
        TryLoadTrapIcon(TileProperty.TileType.Normal, "TrapIcons/Rotate");
        TryLoadTrapIcon(TileProperty.TileType.Upgrade, "TrapIcons/Upgrade");
        TryLoadTrapIcon(TileProperty.TileType.Burn, "TrapIcons/Burn");
        TryLoadTrapIcon(TileProperty.TileType.Poison, "TrapIcons/Poison");
        TryLoadTrapIcon(TileProperty.TileType.Freeze, "TrapIcons/Freeze");
        TryLoadTrapIcon(TileProperty.TileType.Bleed, "TrapIcons/Bleed");
        TryLoadTrapIcon(TileProperty.TileType.Curse, "TrapIcons/Curse");
        TryLoadTrapIcon(TileProperty.TileType.Static, "TrapIcons/Static");
        TryLoadTrapIcon(TileProperty.TileType.Pitfall, "TrapIcons/Pitfall");

        darkBadgeTex = MakeTex(2, 2, new Color(0.05f, 0.06f, 0.09f, 0.86f));
        selectedBorderTex = MakeTex(2, 2, new Color(0.96f, 0.72f, 0.16f, 1f));
        stoneDockVerticalTex = Resources.Load<Texture2D>("UI/StoneDockVertical");

        arsenalTitleStyle = new GUIStyle(GUI.skin.label);
        arsenalTitleStyle.fontSize = 12;
        arsenalTitleStyle.fontStyle = FontStyle.Bold;
        arsenalTitleStyle.alignment = TextAnchor.MiddleCenter;
        arsenalTitleStyle.normal.textColor = new Color(0.95f, 0.82f, 0.38f);

        hotkeyBadgeStyle = new GUIStyle(GUI.skin.label);
        hotkeyBadgeStyle.fontSize = 10;
        hotkeyBadgeStyle.fontStyle = FontStyle.Bold;
        hotkeyBadgeStyle.alignment = TextAnchor.MiddleCenter;
        hotkeyBadgeStyle.normal.textColor = new Color(0.95f, 0.96f, 1f);
        hotkeyBadgeStyle.normal.background = darkBadgeTex;

        slotLabelStyle = new GUIStyle(GUI.skin.label);
        slotLabelStyle.fontSize = 9;
        slotLabelStyle.fontStyle = FontStyle.Bold;
        slotLabelStyle.alignment = TextAnchor.MiddleCenter;
        slotLabelStyle.normal.textColor = Color.white;

        slotCostStyle = new GUIStyle(GUI.skin.label);
        slotCostStyle.fontSize = 9;
        slotCostStyle.fontStyle = FontStyle.Bold;
        slotCostStyle.alignment = TextAnchor.MiddleCenter;
        slotCostStyle.normal.textColor = new Color(0.75f, 0.88f, 1f);

        slotFallbackIconStyle = new GUIStyle(GUI.skin.label);
        slotFallbackIconStyle.fontSize = 20;
        slotFallbackIconStyle.alignment = TextAnchor.MiddleCenter;
        slotFallbackIconStyle.normal.textColor = Color.white;
    }

    private void TryLoadTrapIcon(TileProperty.TileType type, string resourcePath)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex != null)
        {
            trapIcons[type] = tex;
        }
    }

    private void RenderTrapPlacementToolbar()
    {
        if (TrapShopManager.Instance == null) return;
        EnsureTrapIconsLoaded();

        TileProperty.TileType active = TrapShopManager.Instance.activePlacingTrap;

        (string hotkey, string name, string cost, string fallbackGlyph, TileProperty.TileType type)[] traps = new[]
        {
            ("1", "ROTATE",  "FREE",    "🔄", TileProperty.TileType.Normal),
            ("2", "UPGRADE", "25-40DP", "⭐", TileProperty.TileType.Upgrade),
            ("3", "SPIKE",   "20 DP",   "🗡️", TileProperty.TileType.Spike),
            ("4", "BURN",    "25 DP",   "🔥", TileProperty.TileType.Burn),
            ("5", "POISON",  "25 DP",   "☠️", TileProperty.TileType.Poison),
            ("6", "FREEZE",  "30 DP",   "❄️", TileProperty.TileType.Freeze),
            ("7", "SLOW",    "20 DP",   "🕸️", TileProperty.TileType.Slow),
            ("8", "BLEED",   "25 DP",   "🩸", TileProperty.TileType.Bleed),
            ("9", "CURSE",   "35 DP",   "🔮", TileProperty.TileType.Curse),
            ("0", "STATIC",  "20 DP",   "⚡", TileProperty.TileType.Static),
            ("-", "PITFALL", "50 DP",   "🕳️", TileProperty.TileType.Pitfall)
        };

        // Right-side Stone Command Panel (sized so title & all 11 cards sit strictly inside the dark obsidian interior)
        int cols = 3;
        float slotW = 58f;
        float slotH = 68f;
        float gapX = 5f;
        float gapY = 6f;

        float gridW = cols * slotW + (cols - 1) * gapX; // 184px (comfortably inside ~198px dark interior)
        float panelW = 286f;
        float panelH = 448f;
        float panelX = Screen.width - panelW - 8f;
        float panelY = Mathf.Clamp((Screen.height - panelH) * 0.5f - 12f, 48f, Screen.height - panelH - 64f);

        Rect panelRect = new Rect(panelX, panelY, panelW, panelH);

        // Draw hand-drawn cracked stone container frame
        if (stoneDockVerticalTex != null)
        {
            GUI.DrawTexture(panelRect, stoneDockVerticalTex, ScaleMode.StretchToFill);
        }
        else
        {
            GUI.Box(panelRect, "", inspectorCardStyle);
        }

        // Panel Header strictly inside the dark obsidian interior (below top rocky border)
        GUI.Label(new Rect(panelRect.x + 48f, panelRect.y + 52f, panelRect.width - 96f, 20f), "⚒  TRAP ARSENAL", arsenalTitleStyle);

        float gridStartX = panelRect.x + (panelRect.width - gridW) * 0.5f;
        float gridStartY = panelRect.y + 78f;

        int totalRows = Mathf.CeilToInt((float)traps.Length / cols);

        for (int i = 0; i < traps.Length; i++)
        {
            var item = traps[i];
            int row = i / cols;
            int col = i % cols;

            // Center the final row nicely if it has fewer than 3 items (e.g. Static & Pitfall)
            int itemsInThisRow = (row == totalRows - 1) ? (traps.Length - row * cols) : cols;
            float rowOffsetX = (itemsInThisRow < cols)
                ? (gridW - (itemsInThisRow * slotW + (itemsInThisRow - 1) * gapX)) * 0.5f
                : 0f;

            float sx = gridStartX + rowOffsetX + col * (slotW + gapX);
            float sy = gridStartY + row * (slotH + gapY);

            bool isSelected = (active == item.type);
            Rect slotRect = new Rect(sx, sy, slotW, slotH);

            // Outer selection highlight frame
            if (isSelected)
            {
                GUI.DrawTexture(new Rect(slotRect.x - 2f, slotRect.y - 2f, slotRect.width + 4f, slotRect.height + 4f), selectedBorderTex);
            }

            // Clickable slot background
            GUIStyle bgStyle = isSelected ? activeTrapBtnStyle : inactiveTrapBtnStyle;
            if (GUI.Button(slotRect, "", bgStyle))
            {
                TrapShopManager.Instance.activePlacingTrap = item.type;
            }

            // Icon area (top 39px, cleanly above the 24px footer)
            Rect iconRect = new Rect(slotRect.x + 3f, slotRect.y + 3f, slotRect.width - 6f, 39f);
            if (trapIcons.TryGetValue(item.type, out Texture2D iconTex) && iconTex != null)
            {
                GUI.DrawTexture(iconRect, iconTex, ScaleMode.ScaleAndCrop);
            }
            else
            {
                GUI.Label(iconRect, item.fallbackGlyph, slotFallbackIconStyle);
            }

            // Hotkey pill in top-left corner
            Rect badgeRect = new Rect(slotRect.x + 3f, slotRect.y + 3f, 17f, 15f);
            GUI.Label(badgeRect, item.hotkey, hotkeyBadgeStyle);

            // Bottom dark footer strip for Name & DP Cost (always legible)
            Rect footerRect = new Rect(slotRect.x + 2f, slotRect.y + slotRect.height - 24f, slotRect.width - 4f, 22f);
            GUI.DrawTexture(footerRect, darkBadgeTex);

            slotLabelStyle.normal.textColor = isSelected ? new Color(1f, 0.88f, 0.35f) : Color.white;
            GUI.Label(new Rect(footerRect.x, footerRect.y, footerRect.width, 12f), item.name, slotLabelStyle);
            GUI.Label(new Rect(footerRect.x, footerRect.y + 10f, footerRect.width, 12f), item.cost, slotCostStyle);
        }
    }

    private void RenderUnitInspector()
    {
        if (Camera.main == null) return;
        Ray ray = Camera.main.ScreenPointToRay(InputHelper.GetMousePosition());
        if (Physics.Raycast(ray, out RaycastHit hit, 500f))
        {
            Enemy enemy = hit.collider.GetComponent<Enemy>();
            if (enemy == null) enemy = hit.collider.GetComponentInParent<Enemy>();

            if (enemy != null)
            {
                float cw = 280;
                float ch = 110;
                float cx = 12;
                float cy = 54;

                GUI.Box(new Rect(cx, cy, cw, ch), "", inspectorCardStyle);

                string title = $"⚔️ {enemy.currentClass.ToString().ToUpper()}";
                if (enemy.currentClass == Enemy.EnemyClass.Paladin) title = "👑 PALADIN CHAMPION (BOSS)";
                GUI.Label(new Rect(cx + 10, cy + 8, cw - 20, 22), title, inspectorHeaderStyle);

                string stats = $"HP: {Mathf.RoundToInt(enemy.currentHP)} / {Mathf.RoundToInt(enemy.maxHP)}   |   🛡️ ARMOR: {Mathf.RoundToInt(enemy.armorPercent * 100)}%";
                GUI.Label(new Rect(cx + 10, cy + 30, cw - 20, 20), stats, inspectorBodyStyle);

                string trait = "";
                switch (enemy.currentClass)
                {
                    case Enemy.EnemyClass.Swordsman: trait = "Standard human vanguard adventurer."; break;
                    case Enemy.EnemyClass.Tanker: trait = "Heavy iron plating absorbs 50% physical dmg."; break;
                    case Enemy.EnemyClass.Rogue: trait = "High speed runner (1.8x). Vulnerable to Bleed."; break;
                    case Enemy.EnemyClass.Priest: trait = "Cleansing Aura: Purges debuffs & heals ally."; break;
                    case Enemy.EnemyClass.Supporter: trait = "Inspirational Buff: Casts Group Haste/Armor/Heal."; break;
                    case Enemy.EnemyClass.Paladin: trait = "Lay on Hands: Full 350 HP heal + Cleanse at <50% HP."; break;
                }
                GUI.Label(new Rect(cx + 10, cy + 52, cw - 20, 48), trait, inspectorBodyStyle);
            }
        }
    }

    private void RenderTileInspector()
    {
        if (Camera.main == null) return;
        Ray ray = Camera.main.ScreenPointToRay(InputHelper.GetMousePosition());
        if (Physics.Raycast(ray, out RaycastHit hit, 500f))
        {
            TileProperty prop = hit.collider.GetComponent<TileProperty>();
            if (prop == null) prop = hit.collider.GetComponentInParent<TileProperty>();

            if (prop != null && prop.type != TileProperty.TileType.Normal)
            {
                float cw = 290;
                float ch = 90;
                float cx = 12;
                float cy = 54;

                GUI.Box(new Rect(cx, cy, cw, ch), "", inspectorCardStyle);

                string stars = prop.upgradeLevel == 1 ? "TIER 1" : (prop.upgradeLevel == 2 ? "TIER 2 ★" : "TIER 3 ★★ (MAX)");
                GUI.Label(new Rect(cx + 10, cy + 8, cw - 20, 22), $"{prop.type.ToString().ToUpper()} TRAP ({stars})", inspectorHeaderStyle);

                string stats = $"Damage: {prop.currentData.damage:0}   DoT: {prop.currentData.dotDamage:0}/s   Slow: {(1f - prop.currentData.speedMult) * 100:0}%";
                GUI.Label(new Rect(cx + 10, cy + 30, cw - 20, 20), stats, inspectorBodyStyle);

                string upg = prop.CanUpgrade() ? $"Upgrade Cost: {prop.GetUpgradeCost()} DP ([⭐ UPGRADE] tool)" : "Max Upgrade Tier Reached";
                GUI.Label(new Rect(cx + 10, cy + 52, cw - 20, 20), upg, inspectorBodyStyle);
            }
        }
    }

    private void RenderWaveClearedBanner()
    {
        float mw = 440;
        float mh = 110;
        float mx = (Screen.width - mw) / 2f;
        float my = (Screen.height - mh) / 2f - 40f;

        GUI.Box(new Rect(mx, my, mw, mh), "", modalStyle);

        modalTitleStyle.normal.textColor = new Color(0.3f, 0.95f, 0.5f);
        GUI.Label(new Rect(mx, my + 15, mw, 40), "✨ WAVE CLEARED! ✨", modalTitleStyle);

        GUIStyle sub = new GUIStyle(GUI.skin.label);
        sub.alignment = TextAnchor.MiddleCenter;
        sub.fontSize = 14;
        sub.normal.textColor = new Color(1f, 0.88f, 0.35f);
        GUI.Label(new Rect(mx, my + 60, mw, 30), "+50 DP Reward! Relocating Checkpoint 📍...", sub);
    }

    private void RenderCampaignVictoryModal()
    {
        RenderAfterActionReportModal(true);
    }

    private void RenderDefeatModal()
    {
        RenderAfterActionReportModal(false);
    }

    private void RenderAfterActionReportModal(bool isVictory)
    {
        float mw = 760;
        float mh = 480;
        float mx = (Screen.width - mw) / 2f;
        float my = (Screen.height - mh) / 2f;

        GUI.Box(new Rect(mx, my, mw, mh), "", modalStyle);

        string title = isVictory ? "👑 AFTER-ACTION REPORT: DUNGEON DEFENDED! 👑" : "💀 AFTER-ACTION REPORT: DUNGEON BREACHED! 💀";
        modalTitleStyle.normal.textColor = isVictory ? new Color(1f, 0.88f, 0.25f) : new Color(1f, 0.28f, 0.28f);
        GUI.Label(new Rect(mx, my + 12, mw, 34), title, modalTitleStyle);

        // Three Navigation Tabs
        GUIStyle tabSummary = (activeAARTab == AARTab.Summary) ? activeTrapBtnStyle : inactiveTrapBtnStyle;
        GUIStyle tabDamage = (activeAARTab == AARTab.DamageBreakdown) ? activeTrapBtnStyle : inactiveTrapBtnStyle;
        GUIStyle tabLog = (activeAARTab == AARTab.CombatLog) ? activeTrapBtnStyle : inactiveTrapBtnStyle;

        if (GUI.Button(new Rect(mx + 28, my + 52, 220, 32), "⭐ SUMMARY & RATING", tabSummary)) activeAARTab = AARTab.Summary;
        if (GUI.Button(new Rect(mx + 258, my + 52, 230, 32), "💥 DAMAGE BREAKDOWN", tabDamage)) activeAARTab = AARTab.DamageBreakdown;
        if (GUI.Button(new Rect(mx + 498, my + 52, 234, 32), "📜 COMBAT LOG & EVENTS", tabLog)) activeAARTab = AARTab.CombatLog;

        LeaderboardManager.LeaderboardEntry preview = LeaderboardManager.Instance != null
            ? LeaderboardManager.Instance.BuildCurrentRunEntry(playerNameInput, isVictory)
            : new LeaderboardManager.LeaderboardEntry { score = isVictory ? 9800 : 2100, rankGrade = isVictory ? "SSS" : "C", wavesCleared = isVictory ? 5 : 2, coreHP = isVictory ? 10 : 0, maxCoreHP = 10, remainingDP = 120, avgTTK = 3.9f, compositePw = 1.1f };

        // TAB 1: SUMMARY & SCORE
        if (activeAARTab == AARTab.Summary)
        {
            GUI.Box(new Rect(mx + 28, my + 94, mw - 56, 140), "", inspectorCardStyle);

            GUIStyle scoreHdr = new GUIStyle(GUI.skin.label);
            scoreHdr.fontSize = 20;
            scoreHdr.fontStyle = FontStyle.Bold;
            scoreHdr.normal.textColor = new Color(1f, 0.88f, 0.35f);
            scoreHdr.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(mx + 30, my + 104, mw - 60, 28), $"TOTAL SCORE: {preview.score:N0}   |   GRADE: ⭐ {preview.rankGrade}", scoreHdr);

            GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
            infoStyle.fontSize = 12;
            infoStyle.normal.textColor = new Color(0.85f, 0.90f, 0.98f);
            infoStyle.alignment = TextAnchor.MiddleCenter;

            int kills = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.totalKills : preview.wavesCleared * 6;
            GUI.Label(new Rect(mx + 30, my + 138, mw - 60, 22), $"Waves Cleared: {preview.wavesCleared}/5   •   Dungeon Core HP: {preview.coreHP}/{preview.maxCoreHP}   •   Unspent DP: {preview.remainingDP}", infoStyle);
            GUI.Label(new Rect(mx + 30, my + 160, mw - 60, 22), $"Avg Time-to-Kill (TTK): {preview.avgTTK:0.00}s   •   Total Adventurers Slayed: {kills}", infoStyle);

            GUIStyle ddaStyle = new GUIStyle(GUI.skin.label);
            ddaStyle.fontSize = 12;
            ddaStyle.fontStyle = FontStyle.Bold;
            ddaStyle.normal.textColor = new Color(0.40f, 0.90f, 1f);
            ddaStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(mx + 30, my + 188, mw - 60, 22), $"DDA Composite Performance Score (P_w, Eq. 4): {preview.compositePw:0.00}", ddaStyle);

            GUIStyle gbaStyle = new GUIStyle(GUI.skin.label);
            gbaStyle.fontSize = 11;
            gbaStyle.fontStyle = FontStyle.Italic;
            gbaStyle.normal.textColor = new Color(0.60f, 0.95f, 0.70f);
            gbaStyle.alignment = TextAnchor.MiddleCenter;
            int swaps = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.tileSwaps : 0;
            int morphs = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.tileMorphs : 0;
            GUI.Label(new Rect(mx + 30, my + 214, mw - 60, 20), $"📊 GBA Telemetry: {swaps} Tile Swaps • {morphs} Trap Morphs • Session Telemetry CSV Auto-Saved", gbaStyle);

            RenderScoreSubmissionSection(mx, my + 246, mw, isVictory);
        }
        // TAB 2: DAMAGE BREAKDOWN
        else if (activeAARTab == AARTab.DamageBreakdown)
        {
            float totDmg = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.totalDamageDealt : 3400f;
            float physDmg = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.damagePhysical : 1200f;
            float burnDmg = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.damageBurn : 850f;
            float poisDmg = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.damagePoison : 550f;
            float bleedDmg = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.damageBleed : 480f;
            float staticDmg = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.damageStatic : 320f;
            float mitigated = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.damageMitigatedByArmor : 650f;

            if (totDmg <= 0.1f) totDmg = 1f;

            // Overview Header
            GUI.Box(new Rect(mx + 28, my + 94, mw - 56, 54), "", inspectorCardStyle);
            GUIStyle ovHdr = new GUIStyle(GUI.skin.label);
            ovHdr.fontSize = 13;
            ovHdr.fontStyle = FontStyle.Bold;
            ovHdr.normal.textColor = new Color(1f, 0.88f, 0.35f);
            ovHdr.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(mx + 30, my + 100, mw - 60, 22), $"TOTAL DAMAGE INFLICTED: {totDmg:N0} HP", ovHdr);

            GUIStyle mitLbl = new GUIStyle(GUI.skin.label);
            mitLbl.fontSize = 11;
            mitLbl.normal.textColor = new Color(0.85f, 0.85f, 0.95f);
            mitLbl.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(mx + 30, my + 122, mw - 60, 20), $"🛡️ Damage Absorbed by Enemy Armor (Eq. 12): {mitigated:N0} HP mitigated", mitLbl);

            // Left Box: Hazard Types
            GUI.Box(new Rect(mx + 28, my + 156, (mw - 64) / 2f, 246), "", inspectorCardStyle);
            GUIStyle colTitle = new GUIStyle(GUI.skin.label);
            colTitle.fontSize = 12;
            colTitle.fontStyle = FontStyle.Bold;
            colTitle.normal.textColor = new Color(0.95f, 0.75f, 0.3f);
            GUI.Label(new Rect(mx + 40, my + 164, 250, 22), "💥 Damage by Trap / Hazard Type:", colTitle);

            (string label, float dmg, Color col)[] rows = new[]
            {
                ("🗡️ Physical (Spikes/Pitfall)", physDmg, new Color(0.9f, 0.9f, 0.9f)),
                ("🔥 Burn & Magma", burnDmg, new Color(1f, 0.45f, 0.25f)),
                ("☠️ Poison DoT", poisDmg, new Color(0.4f, 0.95f, 0.4f)),
                ("🩸 Kinetic Bleed (Eq. 13-14)", bleedDmg, new Color(1f, 0.25f, 0.35f)),
                ("⚡ Static Shock", staticDmg, new Color(0.35f, 0.85f, 1f))
            };

            GUIStyle rowLbl = new GUIStyle(GUI.skin.label);
            rowLbl.fontSize = 11;

            for (int i = 0; i < rows.Length; i++)
            {
                float ry = my + 192 + (i * 38);
                float pct = (rows[i].dmg / totDmg) * 100f;
                rowLbl.normal.textColor = rows[i].col;
                GUI.Label(new Rect(mx + 40, ry, 220, 18), rows[i].label, rowLbl);
                GUI.Label(new Rect(mx + 260, ry, 110, 18), $"{rows[i].dmg:N0} ({pct:0.0}%)", rowLbl);

                // Mini Progress Bar
                GUI.Box(new Rect(mx + 40, ry + 18, 280, 6), "", headerStyle);
                float fillW = Mathf.Clamp(pct / 100f * 280f, 2f, 280f);
                GUI.Box(new Rect(mx + 40, ry + 18, fillW, 6), "", activeTrapBtnStyle);
            }

            // Right Box: Casualties by Class
            float rightX = mx + 32 + (mw - 64) / 2f;
            float rightW = (mw - 64) / 2f;
            GUI.Box(new Rect(rightX, my + 156, rightW, 246), "", inspectorCardStyle);
            GUI.Label(new Rect(rightX + 14, my + 164, 250, 22), "💀 Adventurer Casualties by Class:", colTitle);

            var ca = CombatAnalyticsManager.Instance;
            (string cName, int cKills, string desc)[] classes = new[]
            {
                ("🗡️ Swordsman (Vanguard)", ca != null ? ca.killsSwordsman : 0, "100 HP, 0% Armor"),
                ("🛡️ Tanker (Tank Wall)", ca != null ? ca.killsTanker : 0, "200 HP, 50% Armor"),
                ("⚡ Rogue (Thief)", ca != null ? ca.killsRogue : 0, "60 HP, 1.8x Speed"),
                ("✝ Priest (Utility)", ca != null ? ca.killsPriest : 0, "75 HP, Cleansing Aura"),
                ("🎵 Supporter (Bard)", ca != null ? ca.killsSupporter : 0, "80 HP, Inspirational Buff"),
                ("👑 Paladin Champion", ca != null ? ca.killsPaladin : 0, "350 HP, Lay on Hands Boss")
            };

            for (int i = 0; i < classes.Length; i++)
            {
                float ry = my + 194 + (i * 32);
                rowLbl.normal.textColor = (i == 5 && classes[i].cKills > 0) ? new Color(1f, 0.85f, 0.25f) : new Color(0.85f, 0.90f, 0.98f);
                GUI.Label(new Rect(rightX + 14, ry, 220, 18), classes[i].cName, rowLbl);
                GUI.Label(new Rect(rightX + 240, ry, 80, 18), $"x{classes[i].cKills} slain", rowLbl);
            }
        }
        // TAB 3: COMBAT EVENT LOG
        else if (activeAARTab == AARTab.CombatLog)
        {
            var logs = CombatAnalyticsManager.Instance != null ? CombatAnalyticsManager.Instance.combatLogs : null;
            float logAreaY = my + 94;
            float logAreaH = 308;
            float logAreaW = mw - 56;

            GUI.Box(new Rect(mx + 28, logAreaY, logAreaW, logAreaH), "", inspectorCardStyle);

            if (logs == null || logs.Count == 0)
            {
                GUIStyle emptyStyle = new GUIStyle(GUI.skin.label);
                emptyStyle.alignment = TextAnchor.MiddleCenter;
                emptyStyle.fontSize = 13;
                emptyStyle.normal.textColor = new Color(0.75f, 0.80f, 0.90f);
                GUI.Label(new Rect(mx + 28, logAreaY + 120, logAreaW, 40), "No combat events recorded yet.", emptyStyle);
            }
            else
            {
                float rowH = 22f;
                Rect viewRect = new Rect(0, 0, logAreaW - 20, Mathf.Max(logAreaH - 6, logs.Count * rowH));
                aarScrollPos = GUI.BeginScrollView(new Rect(mx + 28, logAreaY, logAreaW, logAreaH), aarScrollPos, viewRect);

                GUIStyle logItemStyle = new GUIStyle(GUI.skin.label);
                logItemStyle.fontSize = 11;
                logItemStyle.alignment = TextAnchor.MiddleLeft;

                for (int i = 0; i < logs.Count; i++)
                {
                    string txt = logs[i];
                    if (txt.Contains("LAY ON HANDS") || txt.Contains("👑")) logItemStyle.normal.textColor = new Color(1f, 0.88f, 0.25f);
                    else if (txt.Contains("BREACHED") || txt.Contains("❤️")) logItemStyle.normal.textColor = new Color(1f, 0.35f, 0.35f);
                    else if (txt.Contains("Slayed") || txt.Contains("💀")) logItemStyle.normal.textColor = new Color(0.35f, 0.95f, 0.55f);
                    else if (txt.Contains("CLEANSING") || txt.Contains("BUFF")) logItemStyle.normal.textColor = new Color(0.40f, 0.85f, 1f);
                    else logItemStyle.normal.textColor = new Color(0.85f, 0.88f, 0.95f);

                    GUI.Label(new Rect(10, i * rowH + 2, logAreaW - 30, 20), txt, logItemStyle);
                }

                GUI.EndScrollView();
            }
        }

        // Bottom Navigation Buttons
        float bY = my + mh - 58;
        string retryText = isVictory ? "▶ PLAY AGAIN" : "↺ RETRY DUNGEON";
        if (GUI.Button(new Rect(mx + 60, bY, 240, 42), retryText, buttonStyle))
        {
            if (WaveManager.Instance != null) WaveManager.Instance.RestartCampaign();
        }

        if (GUI.Button(new Rect(mx + mw - 300, bY, 240, 42), "🏆 VIEW LEADERBOARD", speedBtnStyle))
        {
            showLeaderboardModal = true;
        }
    }

    private void RenderScoreSubmissionSection(float mx, float startY, float mw, bool isVictory)
    {
        if (LeaderboardManager.Instance == null) return;

        GUI.Box(new Rect(mx + 28, startY, mw - 56, 96), "", inspectorCardStyle);

        GUIStyle lbl = new GUIStyle(GUI.skin.label);
        lbl.fontSize = 12;
        lbl.fontStyle = FontStyle.Bold;
        lbl.normal.textColor = new Color(0.85f, 0.90f, 1f);
        GUI.Label(new Rect(mx + 46, startY + 14, 165, 26), "Dungeon Master Name:", lbl);

        GUIStyle tfStyle = new GUIStyle(GUI.skin.textField);
        tfStyle.fontSize = 13;
        tfStyle.alignment = TextAnchor.MiddleLeft;
        playerNameInput = GUI.TextField(new Rect(mx + 215, startY + 12, 190, 28), playerNameInput, 18, tfStyle);

        bool alreadySubmitted = LeaderboardManager.Instance.hasSubmittedCurrentRun;

        GUI.enabled = !alreadySubmitted;
        string submitLabel = alreadySubmitted ? "✓ SAVED" : "💾 SAVE SCORE";
        if (GUI.Button(new Rect(mx + 420, startY + 10, 150, 32), submitLabel, activeTrapBtnStyle))
        {
            LeaderboardManager.Instance.SubmitCurrentRunScore(playerNameInput, isVictory);
        }
        GUI.enabled = true;

        GUIStyle statusLbl = new GUIStyle(GUI.skin.label);
        statusLbl.fontSize = 11;
        statusLbl.alignment = TextAnchor.MiddleCenter;
        statusLbl.normal.textColor = alreadySubmitted ? new Color(0.35f, 0.98f, 0.55f) : new Color(0.75f, 0.82f, 0.95f);
        string statusMsg = alreadySubmitted ? "✓ Score saved to local leaderboard! View it anytime with [L]." : "Enter your name and save your run score to the local rankings.";
        GUI.Label(new Rect(mx + 45, startY + 54, mw - 90, 24), statusMsg, statusLbl);
    }

    private void RenderLeaderboardModal()
    {
        float mw = 760;
        float mh = 430;
        float mx = (Screen.width - mw) / 2f;
        float my = (Screen.height - mh) / 2f;

        GUI.Box(new Rect(mx, my, mw, mh), "", modalStyle);

        modalTitleStyle.normal.textColor = new Color(1f, 0.88f, 0.25f);
        GUI.Label(new Rect(mx, my + 14, mw, 34), "🏆 PATHKEEPER: LEADERBOARD 🏆", modalTitleStyle);

        // Close [X] button
        if (GUI.Button(new Rect(mx + mw - 46, my + 12, 34, 30), "✕", buttonStyle))
        {
            showLeaderboardModal = false;
        }

        // Subtitle & Refresh
        GUIStyle subTitle = new GUIStyle(GUI.skin.label);
        subTitle.fontSize = 12;
        subTitle.fontStyle = FontStyle.Bold;
        subTitle.normal.textColor = new Color(0.75f, 0.82f, 0.95f);
        subTitle.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(mx + 28, my + 54, 400, 26), "💻 Local Hall of Fame • Ranked by Composite Performance Score", subTitle);

        if (GUI.Button(new Rect(mx + mw - 180, my + 50, 150, 30), "🗑️ CLEAR RECORDS", speedBtnStyle))
        {
            if (LeaderboardManager.Instance != null)
            {
                LeaderboardManager.Instance.ClearLocalLeaderboard();
            }
        }

        // Table Header
        float tableX = mx + 24;
        float tableY = my + 88;
        float tableW = mw - 48;
        GUI.Box(new Rect(tableX, tableY, tableW, 28), "", headerStyle);

        GUIStyle colHdr = new GUIStyle(GUI.skin.label);
        colHdr.fontSize = 11;
        colHdr.fontStyle = FontStyle.Bold;
        colHdr.normal.textColor = new Color(1f, 0.88f, 0.35f);
        colHdr.alignment = TextAnchor.MiddleLeft;

        GUI.Label(new Rect(tableX + 10, tableY + 3, 55, 22), "RANK", colHdr);
        GUI.Label(new Rect(tableX + 70, tableY + 3, 165, 22), "DUNGEON MASTER", colHdr);
        GUI.Label(new Rect(tableX + 240, tableY + 3, 90, 22), "SCORE", colHdr);
        GUI.Label(new Rect(tableX + 335, tableY + 3, 65, 22), "GRADE", colHdr);
        GUI.Label(new Rect(tableX + 405, tableY + 3, 70, 22), "WAVES", colHdr);
        GUI.Label(new Rect(tableX + 480, tableY + 3, 75, 22), "CORE HP", colHdr);
        GUI.Label(new Rect(tableX + 560, tableY + 3, 75, 22), "AVG TTK", colHdr);
        GUI.Label(new Rect(tableX + 640, tableY + 3, 70, 22), "DDA P_w", colHdr);

        // Rows ScrollView
        var list = (LeaderboardManager.Instance != null) ? LeaderboardManager.Instance.localEntries : null;

        float listAreaY = tableY + 32;
        float listAreaH = 250;
        GUI.Box(new Rect(tableX, listAreaY, tableW, listAreaH), "", inspectorCardStyle);

        if (list == null || list.Count == 0)
        {
            GUIStyle emptyStyle = new GUIStyle(GUI.skin.label);
            emptyStyle.alignment = TextAnchor.MiddleCenter;
            emptyStyle.fontSize = 13;
            emptyStyle.normal.textColor = new Color(0.75f, 0.80f, 0.90f);
            GUI.Label(new Rect(tableX, listAreaY + 100, tableW, 40), "No local records yet. Finish a wave or campaign and click [SAVE SCORE]!", emptyStyle);
        }
        else
        {
            float rowH = 28f;
            Rect viewRect = new Rect(0, 0, tableW - 20, Mathf.Max(listAreaH - 6, list.Count * rowH));
            leaderboardScrollPos = GUI.BeginScrollView(new Rect(tableX, listAreaY, tableW, listAreaH), leaderboardScrollPos, viewRect);

            GUIStyle rowStyle = new GUIStyle(GUI.skin.label);
            rowStyle.fontSize = 12;
            rowStyle.alignment = TextAnchor.MiddleLeft;

            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                float ry = i * rowH + 3;

                if (i == 0) rowStyle.normal.textColor = new Color(1f, 0.88f, 0.25f); // Gold #1
                else if (i == 1) rowStyle.normal.textColor = new Color(0.85f, 0.90f, 0.98f); // Silver #2
                else if (i == 2) rowStyle.normal.textColor = new Color(0.95f, 0.65f, 0.35f); // Bronze #3
                else rowStyle.normal.textColor = new Color(0.78f, 0.83f, 0.92f);

                string medal = i == 0 ? "🥇 #1" : (i == 1 ? "🥈 #2" : (i == 2 ? "🥉 #3" : $"#{i + 1}"));

                GUI.Label(new Rect(10, ry, 55, 24), medal, rowStyle);
                GUI.Label(new Rect(70, ry, 165, 24), e.playerName, rowStyle);
                GUI.Label(new Rect(240, ry, 90, 24), e.score.ToString("N0"), rowStyle);
                GUI.Label(new Rect(335, ry, 65, 24), e.rankGrade, rowStyle);
                GUI.Label(new Rect(405, ry, 70, 24), $"{e.wavesCleared}/5", rowStyle);
                GUI.Label(new Rect(480, ry, 75, 24), $"{e.coreHP}/{e.maxCoreHP}", rowStyle);
                GUI.Label(new Rect(560, ry, 75, 24), $"{e.avgTTK:0.00}s", rowStyle);
                GUI.Label(new Rect(640, ry, 70, 24), $"{e.compositePw:0.00}", rowStyle);
            }

            GUI.EndScrollView();
        }

        // Bottom Footer Bar
        float footerY = my + mh - 50;
        int count = list != null ? list.Count : 0;
        GUI.Label(new Rect(tableX + 4, footerY + 8, 300, 24), $"Total Recorded Runs: {count}   (Press [L] or [✕] to close)", tipsStyle);

        if (GUI.Button(new Rect(mx + mw - 150, footerY + 4, 126, 32), "✕ CLOSE", buttonStyle))
        {
            showLeaderboardModal = false;
        }
    }

    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; ++i)
        {
            pix[i] = col;
        }
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }
}
