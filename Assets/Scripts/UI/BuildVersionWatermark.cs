using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a clean technical build number watermark on the bottom-left of the screen
/// (e.g., PK_WIN_DEV_0.1.0_B261218), dynamically reading platform, build mode, and Application.version.
/// </summary>
public class BuildVersionWatermark : MonoBehaviour
{
    [Header("Build Tag Settings")]
    public string projectPrefix = "PK";
    public string buildCode = "B261218";
    public bool includeStudioTag = false;

    [Header("Appearance")]
    public Color textColor = new Color(0.86f, 0.88f, 0.92f, 0.72f);
    public int fontSize = 20;
    public Vector2 bottomLeftOffset = new Vector2(22f, 16f);

    public static void EnsureVisible()
    {
        if (FindFirstObjectByType<BuildVersionWatermark>() != null) return;

        GameObject go = new GameObject("BuildVersionWatermark");
        go.AddComponent<BuildVersionWatermark>();
    }

    private void Awake()
    {
        BuildWatermarkUI();
    }

    private void BuildWatermarkUI()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10000; // Renders above StudioIntroController (9999) and StartMenu UI

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject labelObj = new GameObject("BuildNumberText");
        labelObj.transform.SetParent(transform, false);

        RectTransform rt = labelObj.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = bottomLeftOffset;
        rt.sizeDelta = new Vector2(700f, 36f);

        Text txt = labelObj.AddComponent<Text>();
        txt.text = FormatBuildString();
        txt.font = GetDefaultFont();
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Normal;
        txt.alignment = TextAnchor.LowerLeft;
        txt.color = textColor;
        txt.raycastTarget = false;

        // Subtle shadow so it stays legible over both dark and light menu backgrounds
        Shadow shadow = labelObj.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.65f);
        shadow.effectDistance = new Vector2(1f, -1f);
    }

    public string FormatBuildString()
    {
        string platform = GetPlatformCode();
        string env = (Application.isEditor || Debug.isDebugBuild) ? "DEV" : "REL";
        string version = string.IsNullOrEmpty(Application.version) ? "0.1.0" : Application.version;

        string buildStr = $"{projectPrefix}_{platform}_{env}_{version}_{buildCode}";
        if (includeStudioTag)
        {
            buildStr += " | M.A.Z.E. STUDIO";
        }
        return buildStr;
    }

    private static string GetPlatformCode()
    {
#if UNITY_WEBGL
        return "WEB";
#elif UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
        return "MAC";
#elif UNITY_STANDALONE_LINUX || UNITY_EDITOR_LINUX
        return "LNX";
#elif UNITY_ANDROID
        return "AND";
#else
        return "WIN";
#endif
    }

    private static Font GetDefaultFont()
    {
        Font f = Resources.Load<Font>("Fonts/Rajdhani-SemiBold");
        if (f == null) f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }
}
