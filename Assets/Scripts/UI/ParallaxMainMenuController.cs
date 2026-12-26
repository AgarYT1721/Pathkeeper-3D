using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Full animated, mouse-driven multi-depth Parallax Title Screen for Pathkeeper: Path of Demise.
/// Loads all 20 named layers from Assets/Resources/MainMenu/ (Left Weapons, Center Stone Pillar,
/// Right Treasures, Wind/Leaves/Sparkles/Bokeh, Title Logo, and Torn Stone Buttons) and animates
/// each element independently with depth parallax, floating bob, shimmer, and smooth UI interactions.
/// </summary>
public class ParallaxMainMenuController : MonoBehaviour
{
    private class ParallaxLayer
    {
        public RectTransform rect;
        public RawImage image;
        public Vector2 basePos;
        public Vector3 baseScale;
        public float parallaxDepth;   // Pixels shifted at screen edge
        public float bobAmpX;
        public float bobAmpY;
        public float bobFreq;
        public float phase;
        public float rotAmpDeg;
        public float alphaMin = 1f;
        public float alphaMax = 1f;
        public float alphaFreq = 0f;
        public float scaleBreathAmp = 0f;
        public Color baseColor = Color.white;
    }

    private readonly List<ParallaxLayer> layers = new List<ParallaxLayer>();
    private Vector2 smoothedCursor = Vector2.zero;
    private float menuElapsed = 0f;
    private bool isTransitioning = false;

    private StartMenu startMenu;
    private GameObject settingsModal;
    private RawImage fadeOverlay;
    private Font uiFont;

    private Text biomeValueText;
    private Text fullscreenValueText;
    private Slider volumeSlider;
    private Text volumeValueText;

    private static readonly string[] BiomeNames = { "Dark Dungeon", "Open Plains", "Molten Abyss" };

    public static void BuildMenu(StartMenu owner)
    {
        // Sweep any leftover preview or duplicate ParallaxMainMenuController (including HideFlags.DontSave objects whose scene is invalid!)
        ParallaxMainMenuController[] existingAll = Resources.FindObjectsOfTypeAll<ParallaxMainMenuController>();
        for (int i = 0; i < existingAll.Length; i++)
        {
            if (existingAll[i] != null && existingAll[i].gameObject != null)
            {
                DestroyImmediate(existingAll[i].gameObject);
            }
        }

        GameObject go = new GameObject("ParallaxMainMenu");
        ParallaxMainMenuController ctrl = go.AddComponent<ParallaxMainMenuController>();
        ctrl.startMenu = owner;
        ctrl.Initialize();
    }

    private void Initialize()
    {
        HideLegacyStartMenuCanvas();
        EnsureEventSystem();

        uiFont = Resources.Load<Font>("Fonts/Rajdhani-SemiBold");
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Root Canvas (renders beneath StudioIntroController=9999 and BuildVersionWatermark=10000)
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        gameObject.AddComponent<GraphicRaycaster>();

        // Solid dark fallback backdrop behind all parallax edges
        CreateSolidPanel(transform, "VoidBackdrop", new Color(0.04f, 0.05f, 0.08f, 1f));

        // 1. PANEL BACKDROPS & AMBIENT EFFECTS
        AddFullLayer("Left_Backdrop",    depth: 7f,  scale: 1.05f);
        AddFullLayer("Left_WindStreaks", depth: 13f, scale: 1.06f, bobX: 10f, bobY: 8f,  freq: 1.25f, phase: 0.4f, aMin: 0.72f, aMax: 1.00f, aFreq: 1.6f);
        AddFullLayer("Left_Leaves",      depth: 20f, scale: 1.06f, bobX: 14f, bobY: 12f, freq: 0.95f, phase: 1.1f, rotDeg: 1.0f);

        AddFullLayer("Right_Backdrop",   depth: 7f,  scale: 1.05f);
        AddFullLayer("Right_Sparkles",   depth: 16f, scale: 1.06f, bobX: 5f,  bobY: 7f,  freq: 1.10f, phase: 0.7f, aMin: 0.60f, aMax: 1.00f, aFreq: 2.4f);
        AddFullLayer("Right_Bokeh",      depth: 22f, scale: 1.06f, bobX: 8f,  bobY: 12f, freq: 0.85f, phase: 2.0f, aMin: 0.72f, aMax: 1.00f, aFreq: 1.4f, breathAmp: 0.014f);

        // 2. MIDDLE STONE PILLAR & TORN SEAMS (Rendered BEHIND foreground weapons & treasures so cobwebs never overlap the Staff!)
        AddFullLayer("Mid_StoneBackdrop", depth: 8f,  scale: 1.05f);
        AddFullLayer("Mid_WebCracks",     depth: 11f, scale: 1.05f, aMin: 0.76f, aMax: 1.00f, aFreq: 1.15f);
        AddFullLayer("Stone_BorderGlow",  depth: 10f, scale: 1.05f, aMin: 0.62f, aMax: 1.00f, aFreq: 1.85f);
        AddFullLayer("Stone_Borders",     depth: 10f, scale: 1.05f);

        // 3. FOREGROUND PARALLAX WEAPONS (Left — each with smooth silhouette glow & safe edge margins)
        AddFullLayer("Weapon_Shield", depth: 26f, scale: 1.02f, bobX: 2f, bobY: 8f,  freq: 1.35f, phase: 0.0f, rotDeg: 1.0f);
        AddFullLayer("Weapon_Axe",    depth: 30f, scale: 1.04f, bobX: 3f, bobY: 9f,  freq: 1.65f, phase: 1.4f, rotDeg: 1.2f, baseOffset: new Vector2(0f, 14f));
        AddFullLayer("Weapon_Sword",  depth: 36f, scale: 1.02f, bobX: 4f, bobY: 11f, freq: 1.90f, phase: 2.7f, rotDeg: 1.4f);
        AddFullLayer("Weapon_Staff",  depth: 30f, scale: 1.02f, bobX: 3f, bobY: 10f, freq: 1.48f, phase: 3.9f, rotDeg: 1.1f);

        // 4. FOREGROUND PARALLAX TREASURES (Right — exact connected-component islands + safe edge bleed so Crystal/Chest/Ingot never show flat edges!)
        AddFullLayer("Treasure_Chest",   depth: 20f, scale: 1.05f, bobX: 2f, bobY: 5f,  freq: 1.20f, phase: 0.3f, rotDeg: 0.4f, baseOffset: new Vector2(14f, -26f));
        AddFullLayer("Treasure_Ingot",   depth: 26f, scale: 1.05f, bobX: 3f, bobY: 8f,  freq: 1.72f, phase: 1.8f, rotDeg: 1.1f, baseOffset: new Vector2(22f, 0f));
        AddFullLayer("Treasure_Crystal", depth: 30f, scale: 1.05f, bobX: 3f, bobY: 10f, freq: 1.45f, phase: 3.1f, rotDeg: 0.8f, breathAmp: 0.015f, baseOffset: new Vector2(0f, 28f));
        AddFullLayer("Treasure_Coins",   depth: 38f, scale: 1.02f, bobX: 4f, bobY: 10f, freq: 2.05f, phase: 4.5f, rotDeg: 1.3f);

        // 4. CENTER UI — Title Logo & Torn Stone Action Buttons
        BuildCenterTitleAndButtons();

        // 5. SETTINGS MODAL (Hidden until clicked)
        BuildSettingsModal();

        // 6. Smooth Scene Transition Fade Overlay
        fadeOverlay = CreateSolidPanel(transform, "SceneFadeOverlay", new Color(0f, 0f, 0f, 0f));
        fadeOverlay.raycastTarget = false;
    }

    private void HideLegacyStartMenuCanvas()
    {
        Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in allCanvases)
        {
            if (c == null || c.gameObject == gameObject) continue;
            if (c.GetComponent<StudioIntroController>() != null) continue;
            if (c.GetComponent<BuildVersionWatermark>() != null) continue;

            // Hide legacy plain StartMenu canvas so our parallax menu takes over cleanly
            c.gameObject.SetActive(false);
        }
    }

    private void EnsureEventSystem()
    {
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
        }

#if ENABLE_INPUT_SYSTEM
        // Upgrade legacy StandaloneInputModule on StartMenu.unity's EventSystem so UI buttons respond under New Input System!
        StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
        if (legacy != null)
        {
            Destroy(legacy);
        }
        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
        {
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
#else
        if (es.GetComponent<StandaloneInputModule>() == null)
        {
            es.gameObject.AddComponent<StandaloneInputModule>();
        }
#endif
    }

    private void AddFullLayer(
        string resourceName,
        float depth = 10f,
        float scale = 1.04f,
        float bobX = 0f,
        float bobY = 0f,
        float freq = 1f,
        float phase = 0f,
        float rotDeg = 0f,
        float aMin = 1f,
        float aMax = 1f,
        float aFreq = 0f,
        float breathAmp = 0f,
        Vector2? baseOffset = null)
    {
        Texture2D tex = Resources.Load<Texture2D>($"MainMenu/{resourceName}");
        if (tex == null) return;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Vector2 startPos = baseOffset ?? Vector2.zero;

        GameObject go = new GameObject(resourceName);
        go.transform.SetParent(transform, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1920f, 1080f);
        rt.anchoredPosition = startPos;
        rt.localScale = Vector3.one * scale;

        RawImage img = go.AddComponent<RawImage>();
        img.texture = tex;
        img.raycastTarget = false;

        layers.Add(new ParallaxLayer
        {
            rect = rt,
            image = img,
            basePos = startPos,
            baseScale = Vector3.one * scale,
            parallaxDepth = depth,
            bobAmpX = bobX,
            bobAmpY = bobY,
            bobFreq = freq,
            phase = phase,
            rotAmpDeg = rotDeg,
            alphaMin = aMin,
            alphaMax = aMax,
            alphaFreq = aFreq,
            scaleBreathAmp = breathAmp,
            baseColor = Color.white
        });
    }

    private void BuildCenterTitleAndButtons()
    {
        // Title Logo ("PATHKEEPER: PATH OF DEMISE")
        Texture2D titleTex = Resources.Load<Texture2D>("MainMenu/Title_Logo");
        if (titleTex != null)
        {
            titleTex.filterMode = FilterMode.Bilinear;
            GameObject titleObj = new GameObject("TitleLogo");
            titleObj.transform.SetParent(transform, false);

            RectTransform trt = titleObj.AddComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 0.5f);
            trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(760f, 205f);
            trt.anchoredPosition = new Vector2(0f, 245f);

            RawImage tImg = titleObj.AddComponent<RawImage>();
            tImg.texture = titleTex;
            tImg.raycastTarget = false;

            layers.Add(new ParallaxLayer
            {
                rect = trt,
                image = tImg,
                basePos = new Vector2(0f, 245f),
                baseScale = Vector3.one,
                parallaxDepth = 16f,
                bobAmpY = 5f,
                bobFreq = 1.4f,
                phase = 0.5f,
                scaleBreathAmp = 0.016f,
                baseColor = Color.white
            });
        }

        // Torn Stone Buttons ("START", "SETTINGS", and compact "QUIT")
        Texture2D plateTex = Resources.Load<Texture2D>("MainMenu/Button_StonePlate");
        CreateStoneButton("StartButton",    "START",    plateTex, new Vector2(0f,   20f), new Vector2(390f, 102f), 44, OnStartClicked);
        CreateStoneButton("SettingsButton", "SETTINGS", plateTex, new Vector2(0f, -110f), new Vector2(390f, 102f), 42, OnSettingsClicked);
        CreateStoneButton("QuitButton",     "QUIT",     plateTex, new Vector2(0f, -230f), new Vector2(270f,  74f), 30, OnQuitClicked);
    }

    private void CreateStoneButton(string name, string label, Texture2D plateTex, Vector2 pos, Vector2 size, int fontSize, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(transform, false);

        RectTransform rt = btnObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        RawImage bg = btnObj.AddComponent<RawImage>();
        bg.texture = plateTex;
        bg.color = Color.white;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.onClick.AddListener(onClick);

        // Label Text
        GameObject txtObj = new GameObject("Label");
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform trt = txtObj.AddComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;

        Text txt = txtObj.AddComponent<Text>();
        txt.text = label;
        txt.font = uiFont;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.raycastTarget = false;

        Shadow sh = txtObj.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sh.effectDistance = new Vector2(2f, -2f);

        // Smooth hover/press juice component
        MenuButtonJuice juice = btnObj.AddComponent<MenuButtonJuice>();
        juice.labelText = txt;
        juice.plateImage = bg;

        // Subtle center parallax so buttons float naturally with the stone pillar
        layers.Add(new ParallaxLayer
        {
            rect = rt,
            image = null, // Managed by MenuButtonJuice
            basePos = pos,
            baseScale = Vector3.one,
            parallaxDepth = 14f
        });
    }

    private void BuildSettingsModal()
    {
        settingsModal = new GameObject("SettingsModal");
        settingsModal.transform.SetParent(transform, false);

        RectTransform rootRt = settingsModal.AddComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Dim backdrop
        RawImage dim = settingsModal.AddComponent<RawImage>();
        dim.color = new Color(0.03f, 0.04f, 0.07f, 0.82f);

        // Modal Card
        GameObject card = new GameObject("SettingsCard");
        card.transform.SetParent(settingsModal.transform, false);
        RectTransform crt = card.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(620f, 440f);

        RawImage cardBg = card.AddComponent<RawImage>();
        cardBg.color = new Color(0.08f, 0.10f, 0.15f, 0.97f);

        Outline cardOutline = card.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.95f, 0.72f, 0.25f, 0.75f);
        cardOutline.effectDistance = new Vector2(2f, -2f);

        // Header
        CreateModalText(card.transform, "Header", "SETTINGS", new Vector2(0f, 168f), new Vector2(540f, 54f), 36, new Color(0.96f, 0.78f, 0.30f));

        // 1. Master Volume Row
        float savedVol = PlayerPrefs.GetFloat("MasterVolume", 1.0f);
        AudioListener.volume = savedVol;
        CreateModalText(card.transform, "VolLabel", "MASTER VOLUME", new Vector2(-150f, 75f), new Vector2(220f, 40f), 22, Color.white, TextAnchor.MiddleLeft);
        volumeValueText = CreateModalText(card.transform, "VolVal", $"{Mathf.RoundToInt(savedVol * 100)}%", new Vector2(220f, 75f), new Vector2(90f, 40f), 22, new Color(0.65f, 0.90f, 1f), TextAnchor.MiddleRight);
        volumeSlider = CreateVolumeSlider(card.transform, new Vector2(50f, 75f), savedVol);

        // 2. Default Biome Row
        int savedBiome = Mathf.Clamp(PlayerPrefs.GetInt("SelectedBiome", 0), 0, BiomeNames.Length - 1);
        CreateModalText(card.transform, "BiomeLabel", "DEFAULT ARENA BIOME", new Vector2(-130f, -5f), new Vector2(260f, 40f), 22, Color.white, TextAnchor.MiddleLeft);
        biomeValueText = CreateModalCycleButton(card.transform, "BiomeBtn", BiomeNames[savedBiome], new Vector2(145f, -5f), new Vector2(220f, 46f), CycleDefaultBiome);

        // 3. Fullscreen Toggle Row
        CreateModalText(card.transform, "FsLabel", "DISPLAY MODE", new Vector2(-130f, -80f), new Vector2(260f, 40f), 22, Color.white, TextAnchor.MiddleLeft);
        fullscreenValueText = CreateModalCycleButton(card.transform, "FsBtn", Screen.fullScreen ? "FULLSCREEN" : "WINDOWED", new Vector2(145f, -80f), new Vector2(220f, 46f), ToggleFullscreen);

        // Close Button
        Texture2D plateTex = Resources.Load<Texture2D>("MainMenu/Button_StonePlate");
        GameObject closeObj = new GameObject("CloseSettingsBtn");
        closeObj.transform.SetParent(card.transform, false);
        RectTransform clRt = closeObj.AddComponent<RectTransform>();
        clRt.anchorMin = new Vector2(0.5f, 0.5f);
        clRt.anchorMax = new Vector2(0.5f, 0.5f);
        clRt.anchoredPosition = new Vector2(0f, -165f);
        clRt.sizeDelta = new Vector2(240f, 66f);

        RawImage clBg = closeObj.AddComponent<RawImage>();
        clBg.texture = plateTex;
        Button clBtn = closeObj.AddComponent<Button>();
        clBtn.targetGraphic = clBg;
        clBtn.onClick.AddListener(() => settingsModal.SetActive(false));

        Text clTxt = CreateModalText(closeObj.transform, "CloseTxt", "CLOSE", Vector2.zero, new Vector2(220f, 54f), 28, Color.white);
        MenuButtonJuice juice = closeObj.AddComponent<MenuButtonJuice>();
        juice.labelText = clTxt;
        juice.plateImage = clBg;

        settingsModal.SetActive(false);
    }

    private Slider CreateVolumeSlider(Transform parent, Vector2 pos, float initialVal)
    {
        GameObject sObj = new GameObject("VolumeSlider");
        sObj.transform.SetParent(parent, false);
        RectTransform rt = sObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(200f, 26f);

        // Track
        GameObject bg = new GameObject("Track");
        bg.transform.SetParent(sObj.transform, false);
        RectTransform bRt = bg.AddComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0f, 0.35f);
        bRt.anchorMax = new Vector2(1f, 0.65f);
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;
        RawImage bImg = bg.AddComponent<RawImage>();
        bImg.color = new Color(0.22f, 0.26f, 0.34f, 1f);

        // Fill
        GameObject fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(sObj.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.35f);
        faRt.anchorMax = new Vector2(1f, 0.65f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fRt = fill.AddComponent<RectTransform>();
        fRt.sizeDelta = Vector2.zero;
        RawImage fImg = fill.AddComponent<RawImage>();
        fImg.color = new Color(0.25f, 0.78f, 0.98f, 1f);

        // Handle
        GameObject handleArea = new GameObject("HandleArea");
        handleArea.transform.SetParent(sObj.transform, false);
        RectTransform haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = Vector2.zero;
        haRt.offsetMax = Vector2.zero;

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform hRt = handle.AddComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(20f, 26f);
        RawImage hImg = handle.AddComponent<RawImage>();
        hImg.color = new Color(0.96f, 0.78f, 0.30f, 1f);

        Slider slider = sObj.AddComponent<Slider>();
        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = initialVal;
        slider.onValueChanged.AddListener(v =>
        {
            AudioListener.volume = v;
            PlayerPrefs.SetFloat("MasterVolume", v);
            PlayerPrefs.Save();
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(v * 100)}%";
        });

        return slider;
    }

    private Text CreateModalCycleButton(Transform parent, string name, string initialText, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        RawImage bg = obj.AddComponent<RawImage>();
        bg.color = new Color(0.16f, 0.20f, 0.29f, 1f);
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.onClick.AddListener(onClick);

        return CreateModalText(obj.transform, "Value", initialText, Vector2.zero, size, 20, new Color(0.95f, 0.85f, 0.45f));
    }

    private Text CreateModalText(Transform parent, string name, string content, Vector2 pos, Vector2 size, int fontSize, Color col, TextAnchor align = TextAnchor.MiddleCenter)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text txt = obj.AddComponent<Text>();
        txt.text = content;
        txt.font = uiFont;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = align;
        txt.color = col;
        txt.raycastTarget = false;
        return txt;
    }

    private RawImage CreateSolidPanel(Transform parent, string name, Color col)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        RawImage img = obj.AddComponent<RawImage>();
        img.color = col;
        return img;
    }

    private void CycleDefaultBiome()
    {
        int cur = PlayerPrefs.GetInt("SelectedBiome", 0);
        int next = (cur + 1) % BiomeNames.Length;
        PlayerPrefs.SetInt("SelectedBiome", next);
        PlayerPrefs.Save();
        if (biomeValueText != null) biomeValueText.text = BiomeNames[next];
    }

    private void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        if (fullscreenValueText != null) fullscreenValueText.text = Screen.fullScreen ? "FULLSCREEN" : "WINDOWED";
    }

    private void OnStartClicked()
    {
        if (isTransitioning) return;
        isTransitioning = true;
        StartCoroutine(FadeAndLaunchRoutine());
    }

    private IEnumerator FadeAndLaunchRoutine()
    {
        fadeOverlay.raycastTarget = true;
        float dur = 0.28f;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / dur);
            fadeOverlay.color = new Color(0f, 0f, 0f, u * u);
            yield return null;
        }

        if (startMenu != null)
        {
            startMenu.PlayGame();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("SampleScene");
        }
    }

    private void OnSettingsClicked()
    {
        if (settingsModal != null)
        {
            settingsModal.SetActive(!settingsModal.activeSelf);
        }
    }

    private void OnQuitClicked()
    {
        if (startMenu != null) startMenu.QuitGame();
        else Application.Quit();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) dt = 0.016f;
        menuElapsed += dt;

        // Read mouse position normalized to [-1, +1] safely via InputHelper (New Input System + Legacy safe)
        Vector2 mousePos = InputHelper.GetMousePosition();
        float nx = Screen.width  > 0 ? Mathf.Clamp((mousePos.x / Screen.width)  * 2f - 1f, -1f, 1f) : 0f;
        float ny = Screen.height > 0 ? Mathf.Clamp((mousePos.y / Screen.height) * 2f - 1f, -1f, 1f) : 0f;

        float smooth = 1f - Mathf.Exp(-dt * 5.2f);
        smoothedCursor = Vector2.Lerp(smoothedCursor, new Vector2(nx, ny), smooth);

        for (int i = 0; i < layers.Count; i++)
        {
            ParallaxLayer L = layers[i];
            if (L.rect == null) continue;

            // 1. Multi-depth mouse parallax (invert X/Y slightly for authentic 3D window depth)
            Vector2 pOffset = -smoothedCursor * L.parallaxDepth;

            // 2. Organic idle floating bob
            float bx = L.bobAmpX > 0f ? Mathf.Cos(menuElapsed * L.bobFreq * 0.85f + L.phase) * L.bobAmpX : 0f;
            float by = L.bobAmpY > 0f ? Mathf.Sin(menuElapsed * L.bobFreq + L.phase) * L.bobAmpY : 0f;

            L.rect.anchoredPosition = L.basePos + pOffset + new Vector2(bx, by);

            // 3. Subtle floating sway rotation
            if (L.rotAmpDeg > 0f)
            {
                float rz = Mathf.Sin(menuElapsed * L.bobFreq * 0.72f + L.phase) * L.rotAmpDeg;
                L.rect.localEulerAngles = new Vector3(0f, 0f, rz);
            }

            // 4. Optional breathing scale (Crystal, Bokeh, Title Logo)
            if (L.scaleBreathAmp > 0f)
            {
                float s = 1f + Mathf.Sin(menuElapsed * L.bobFreq + L.phase) * L.scaleBreathAmp;
                L.rect.localScale = L.baseScale * s;
            }

            // 5. Optional pulsing shimmer opacity (Sparkles, Wind Streaks, Border Glow, Web Cracks)
            if (L.image != null && L.alphaFreq > 0f)
            {
                float u = 0.5f + 0.5f * Mathf.Sin(menuElapsed * L.alphaFreq + L.phase);
                Color c = L.baseColor;
                c.a = Mathf.Lerp(L.alphaMin, L.alphaMax, u);
                L.image.color = c;
            }
        }
    }

}

/// <summary>
/// Smooth hover scale-up, luminous tint highlight, and press recoil for torn-stone menu buttons.
/// </summary>
public class MenuButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public Text labelText;
    public RawImage plateImage;

    private bool isHovered = false;
    private bool isPressed = false;
    private float currentScale = 1f;

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
    public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
    public void OnPointerDown(PointerEventData eventData) => isPressed = true;
    public void OnPointerUp(PointerEventData eventData) => isPressed = false;

    private void Update()
    {
        float targetScale = isPressed ? 0.96f : (isHovered ? 1.075f : 1.00f);
        currentScale = Mathf.Lerp(currentScale, targetScale, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
        transform.localScale = Vector3.one * currentScale;

        if (labelText != null)
        {
            Color targetText = isHovered ? new Color(0.75f, 0.94f, 1.0f, 1f) : Color.white;
            labelText.color = Color.Lerp(labelText.color, targetText, Time.unscaledDeltaTime * 12f);
        }

        if (plateImage != null)
        {
            Color targetPlate = isHovered ? new Color(1.18f, 1.24f, 1.32f, 1f) : Color.white;
            plateImage.color = Color.Lerp(plateImage.color, targetPlate, Time.unscaledDeltaTime * 12f);
        }
    }
}
