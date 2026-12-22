using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Full-screen cinematic Studio Intro overlay for M.A.Z.E. Studio.
/// Automatically plays once when the StartMenu scene launches, fades smoothly into the title screen,
/// and supports skipping at any moment via Left Click, Space, Enter, or Escape.
/// </summary>
public class StudioIntroController : MonoBehaviour
{
    private static bool hasPlayedThisSession = false;

    [Header("Studio Assets")]
    [Tooltip("Optional override texture. If left empty, loads Assets/Resources/MazeStudioLogo.png automatically.")]
    public Texture2D studioLogoOverride;
    public string subtitleText = "P R E S E N T S";

    [Header("Timing (Seconds)")]
    public float fadeInFromBlackDuration = 0.45f;
    public float logoRevealDuration = 0.95f;
    public float holdDuration = 1.65f;
    public float fadeToBlackDuration = 0.55f;
    public float revealMenuDuration = 0.55f;
    public bool allowSkip = false;

    [Header("Visuals & Audio")]
    public Color studioBackdropColor = new Color(0.055f, 0.06f, 0.085f, 1f); // Deep obsidian dark mode backdrop
    public Color accentInkColor = new Color(0.92f, 0.93f, 0.97f, 1f);        // Crisp silver-white accent & text
    public bool playProceduralChime = true;
    [Range(0f, 1f)] public float chimeVolume = 0.28f;

    private Canvas introCanvas;
    private CanvasGroup rootGroup;
    private RawImage logoImage;
    private RectTransform logoRect;
    private RectTransform dividerRect;
    private Image dividerImage;
    private Text presentsText;
    private Text skipHintText;
    private Image blackCurtain;
    private AudioSource audioSource;
    private Texture2D vignetteTexture;

    private bool isSkipping = false;
    private float elapsedTotal = 0f;

    /// <summary>
    /// Spawns and plays the studio intro once per application session.
    /// </summary>
    public static void TryPlayIntro()
    {
        if (hasPlayedThisSession) return;

        StudioIntroController existing = FindFirstObjectByType<StudioIntroController>();
        if (existing != null) return;

        GameObject go = new GameObject("StudioIntroController");
        go.AddComponent<StudioIntroController>();
    }

    /// <summary>
    /// Resets the session flag (useful for testing in Editor).
    /// </summary>
    public static void ResetSessionFlag()
    {
        hasPlayedThisSession = false;
    }

    private void Awake()
    {
        if (hasPlayedThisSession)
        {
            Destroy(gameObject);
            return;
        }

        hasPlayedThisSession = true;
        BuildIntroUI();
    }

    private void Start()
    {
        if (playProceduralChime)
        {
            PlayAmbientChime();
        }
        StartCoroutine(PlayIntroSequence());
    }

    private void Update()
    {
        elapsedTotal += Time.unscaledDeltaTime;

        if (allowSkip && !isSkipping && elapsedTotal >= 0.35f)
        {
            if (InputHelper.GetLeftMouseDown() || InputHelper.GetSpaceKeyDown() || InputHelper.GetEscapeKeyDown())
            {
                isSkipping = true;
            }
        }
    }

    private void BuildIntroUI()
    {
        // Root Canvas (renders above everything, blocks clicks to StartMenu underneath)
        introCanvas = gameObject.AddComponent<Canvas>();
        introCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        introCanvas.sortingOrder = 9999;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        rootGroup = gameObject.AddComponent<CanvasGroup>();
        rootGroup.blocksRaycasts = true;
        rootGroup.interactable = true;

        // 1. Studio Backdrop Panel
        GameObject bgObj = CreateUIObject("Backdrop", transform);
        StretchFull(bgObj.GetComponent<RectTransform>());
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = studioBackdropColor;

        // 2. Subtle Radial Vignette Overlay (gives gallery-grade studio depth)
        GameObject vigObj = CreateUIObject("Vignette", transform);
        StretchFull(vigObj.GetComponent<RectTransform>());
        RawImage vigImg = vigObj.AddComponent<RawImage>();
        vignetteTexture = GenerateRadialVignette(256);
        vigImg.texture = vignetteTexture;
        vigImg.color = new Color(0f, 0f, 0f, 0.52f);
        vigImg.raycastTarget = false;

        // 3. M.A.Z.E. Studio Logo
        Texture2D logoTex = studioLogoOverride != null ? studioLogoOverride : Resources.Load<Texture2D>("MazeStudioLogo");
        GameObject logoObj = CreateUIObject("MazeStudioLogo", transform);
        logoRect = logoObj.GetComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0.5f, 0.5f);
        logoRect.anchorMax = new Vector2(0.5f, 0.5f);
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.anchoredPosition = new Vector2(0f, 45f);

        float targetHeight = 470f;
        float aspect = (logoTex != null && logoTex.height > 0) ? (float)logoTex.width / logoTex.height : 1f;
        logoRect.sizeDelta = new Vector2(targetHeight * aspect, targetHeight);
        logoRect.localScale = Vector3.one * 0.90f;

        logoImage = logoObj.AddComponent<RawImage>();
        logoImage.texture = logoTex;
        logoImage.color = new Color(1f, 1f, 1f, 0f);
        logoImage.raycastTarget = false;

        // 4. Thin Horizontal Accent Divider
        GameObject divObj = CreateUIObject("AccentDivider", transform);
        dividerRect = divObj.GetComponent<RectTransform>();
        dividerRect.anchorMin = new Vector2(0.5f, 0.5f);
        dividerRect.anchorMax = new Vector2(0.5f, 0.5f);
        dividerRect.pivot = new Vector2(0.5f, 0.5f);
        dividerRect.anchoredPosition = new Vector2(0f, -225f);
        dividerRect.sizeDelta = new Vector2(0f, 3f);

        dividerImage = divObj.AddComponent<Image>();
        dividerImage.color = new Color(accentInkColor.r, accentInkColor.g, accentInkColor.b, 0f);
        dividerImage.raycastTarget = false;

        // 5. "P R E S E N T S" Subtitle
        Font uiFont = GetDefaultFont();
        GameObject subObj = CreateUIObject("PresentsLabel", transform);
        RectTransform subRect = subObj.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0.5f, 0.5f);
        subRect.anchorMax = new Vector2(0.5f, 0.5f);
        subRect.pivot = new Vector2(0.5f, 0.5f);
        subRect.anchoredPosition = new Vector2(0f, -268f);
        subRect.sizeDelta = new Vector2(600f, 50f);

        presentsText = subObj.AddComponent<Text>();
        presentsText.text = subtitleText;
        presentsText.font = uiFont;
        presentsText.fontSize = 24;
        presentsText.fontStyle = FontStyle.Bold;
        presentsText.alignment = TextAnchor.MiddleCenter;
        presentsText.color = new Color(accentInkColor.r, accentInkColor.g, accentInkColor.b, 0f);
        presentsText.raycastTarget = false;

        // 6. Subtle Skip Hint (bottom-right corner)
        GameObject skipObj = CreateUIObject("SkipHint", transform);
        RectTransform skipRect = skipObj.GetComponent<RectTransform>();
        skipRect.anchorMin = new Vector2(1f, 0f);
        skipRect.anchorMax = new Vector2(1f, 0f);
        skipRect.pivot = new Vector2(1f, 0f);
        skipRect.anchoredPosition = new Vector2(-36f, 26f);
        skipRect.sizeDelta = new Vector2(400f, 36f);

        skipHintText = skipObj.AddComponent<Text>();
        skipHintText.text = "Click or press Space to skip";
        skipHintText.font = uiFont;
        skipHintText.fontSize = 18;
        skipHintText.alignment = TextAnchor.LowerRight;
        skipHintText.color = new Color(accentInkColor.r, accentInkColor.g, accentInkColor.b, 0f);
        skipHintText.raycastTarget = false;

        // 7. Full-Screen Black Curtain (topmost for smooth fade in / fade out)
        GameObject curtainObj = CreateUIObject("BlackCurtain", transform);
        StretchFull(curtainObj.GetComponent<RectTransform>());
        blackCurtain = curtainObj.AddComponent<Image>();
        blackCurtain.color = new Color(0.03f, 0.03f, 0.05f, 1f);
        blackCurtain.raycastTarget = false;
    }

    private IEnumerator PlayIntroSequence()
    {
        // Phase 1: Fade in from black into the studio backdrop
        float t = 0f;
        while (t < fadeInFromBlackDuration && !isSkipping)
        {
            t += Time.unscaledDeltaTime;
            float u = SmoothStep(Mathf.Clamp01(t / fadeInFromBlackDuration));
            SetAlpha(blackCurtain, 1f - u);
            yield return null;
        }
        SetAlpha(blackCurtain, 0f);

        // Phase 2: Logo fades in with smooth zoom + expanding accent line
        t = 0f;
        while (t < logoRevealDuration && !isSkipping)
        {
            t += Time.unscaledDeltaTime;
            float u = SmoothStep(Mathf.Clamp01(t / logoRevealDuration));

            SetAlpha(logoImage, u);
            logoRect.localScale = Vector3.one * Mathf.Lerp(0.90f, 1.00f, u);

            // Divider expands smoothly after 30%
            float divU = SmoothStep(Mathf.Clamp01((t - logoRevealDuration * 0.25f) / (logoRevealDuration * 0.75f)));
            dividerRect.sizeDelta = new Vector2(Mathf.Lerp(0f, 260f, divU), 3f);
            SetAlpha(dividerImage, divU * 0.85f);

            // "PRESENTS" fades in after 50%
            float subU = SmoothStep(Mathf.Clamp01((t - logoRevealDuration * 0.45f) / (logoRevealDuration * 0.55f)));
            SetAlpha(presentsText, subU * 0.85f);

            yield return null;
        }

        if (!isSkipping)
        {
            SetAlpha(logoImage, 1f);
            dividerRect.sizeDelta = new Vector2(260f, 3f);
            SetAlpha(dividerImage, 0.85f);
            SetAlpha(presentsText, 0.85f);
        }

        // Phase 3: Cinematic Hold with gentle slow zoom & skip hint
        t = 0f;
        while (t < holdDuration && !isSkipping)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / holdDuration);
            logoRect.localScale = Vector3.one * Mathf.Lerp(1.00f, 1.035f, u);

            if (allowSkip)
            {
                float hintAlpha = Mathf.Clamp01(t / 0.45f) * 0.42f;
                SetAlpha(skipHintText, hintAlpha);
            }
            yield return null;
        }

        // Phase 4: Smooth fade to black (faster if skipped)
        float outDur = isSkipping ? 0.22f : fadeToBlackDuration;
        t = 0f;
        float startCurtainAlpha = blackCurtain.color.a;
        float startVol = audioSource != null ? audioSource.volume : 0f;
        while (t < outDur)
        {
            t += Time.unscaledDeltaTime;
            float u = SmoothStep(Mathf.Clamp01(t / outDur));
            SetAlpha(blackCurtain, Mathf.Lerp(startCurtainAlpha, 1f, u));
            if (audioSource != null) audioSource.volume = Mathf.Lerp(startVol, 0f, u);
            yield return null;
        }
        SetAlpha(blackCurtain, 1f);

        // Hide the white backdrop & logo behind the black curtain so we reveal StartMenu cleanly
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.gameObject != blackCurtain.gameObject)
            {
                child.gameObject.SetActive(false);
            }
        }

        // Allow clicks to pass through as the black curtain lifts
        rootGroup.blocksRaycasts = false;
        rootGroup.interactable = false;

        // Phase 5: Lift the black curtain to reveal the Start Menu
        float liftDur = isSkipping ? 0.25f : revealMenuDuration;
        t = 0f;
        while (t < liftDur)
        {
            t += Time.unscaledDeltaTime;
            float u = SmoothStep(Mathf.Clamp01(t / liftDur));
            SetAlpha(blackCurtain, 1f - u);
            yield return null;
        }

        if (vignetteTexture != null) Destroy(vignetteTexture);
        Destroy(gameObject);
    }

    private void PlayAmbientChime()
    {
        try
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.volume = chimeVolume;

            int sampleRate = 44100;
            float duration = 3.2f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];

            // Warm atmospheric D-add9 studio chord (D3, A3, E4, F#4)
            float[] freqs = { 146.83f, 220.00f, 329.63f, 369.99f };
            float[] weights = { 0.40f, 0.30f, 0.18f, 0.12f };

            for (int i = 0; i < sampleCount; i++)
            {
                float time = (float)i / sampleRate;
                float attack = Mathf.Clamp01(time / 0.45f);
                float release = Mathf.Exp(-1.35f * Mathf.Max(0f, time - 0.35f));
                float env = attack * release;

                float val = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    val += Mathf.Sin(2f * Mathf.PI * freqs[f] * time) * weights[f];
                }
                samples[i] = val * env * 0.65f;
            }

            AudioClip clip = AudioClip.Create("MazeStudioIntroChime", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            audioSource.clip = clip;
            audioSource.Play();
        }
        catch
        {
            // Silently ignore if audio device is unavailable (e.g. headless test)
        }
    }

    private static Texture2D GenerateRadialVignette(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((dist - 0.55f) / 0.85f);
                alpha = alpha * alpha;
                pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static Font GetDefaultFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        Color c = g.color;
        c.a = a;
        g.color = c;
    }

    private static float SmoothStep(float u)
    {
        return u * u * (3f - 2f * u);
    }
}
