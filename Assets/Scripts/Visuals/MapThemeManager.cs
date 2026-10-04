using UnityEngine;

/// <summary>
/// Master Biome & Environment Manager for 3 Distinct Map Themes:
/// 1. Dark Dungeon: Pitch dark interior, bare-minimum torchlight, flickering braziers, deep slate tiles, dark mist.
/// 2. Open Plains: Bright sunny daylight, warm golden sun, sky blue ambient, bright fluffy clouds, sandstone/moss tiles.
/// 3. Molten Abyss: Scorched basalt rock, volcanic fiery ember glow, dark ash & magma clouds.
/// </summary>
public class MapThemeManager : MonoBehaviour
{
    public static MapThemeManager Instance { get; private set; }

    public enum MapBiome
    {
        DarkDungeon, // Bare-minimum lighting, torchlit dark fantasy dungeon
        OpenPlains,  // Bright open-air daylight & sunny meadow
        MoltenAbyss  // Fiery volcanic magma caverns
    }

    [Header("Current Map Biome")]
    public MapBiome currentBiome = MapBiome.DarkDungeon;

    [Header("Lighting References")]
    public Light sunLight; // Main Directional Light

    private GameObject torchContainer;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (sunLight == null)
        {
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    sunLight = l;
                    break;
                }
            }
        }

        // Check if player selected a biome preference
        if (PlayerPrefs.HasKey("SelectedBiome"))
        {
            currentBiome = (MapBiome)PlayerPrefs.GetInt("SelectedBiome");
        }

        ApplyBiome(currentBiome);
    }

    public void CycleNextBiome()
    {
        int next = ((int)currentBiome + 1) % 3;
        SetBiome((MapBiome)next);
    }

    public void SetBiome(MapBiome biome)
    {
        currentBiome = biome;
        PlayerPrefs.SetInt("SelectedBiome", (int)biome);
        PlayerPrefs.Save();
        ApplyBiome(biome);
    }

    public void ApplyBiome(MapBiome biome)
    {
        switch (biome)
        {
            case MapBiome.DarkDungeon:
                ApplyDarkDungeon();
                break;
            case MapBiome.OpenPlains:
                ApplyOpenPlains();
                break;
            case MapBiome.MoltenAbyss:
                ApplyMoltenAbyss();
                break;
        }

        // Refresh all tile visuals on the board
        GridManager gm = FindFirstObjectByType<GridManager>();
        if (gm != null && gm.allTiles != null)
        {
            for (int x = 0; x < gm.width; x++)
            {
                for (int y = 0; y < gm.height; y++)
                {
                    TileBlock tb = gm.allTiles[x, y];
                    if (tb != null)
                    {
                        TileProperty tp = tb.GetComponent<TileProperty>();
                        if (tp != null) tp.RefreshVisuals(gm.currentPathTiles.Contains(tb));
                    }
                }
            }
        }
    }

    private void ApplyDarkDungeon()
    {
        // 1. Bare-minimum directional lighting (Deep dark dungeon interior)
        if (sunLight != null)
        {
            sunLight.color = new Color(0.35f, 0.40f, 0.55f); // Dim cool moonlight seepage
            sunLight.intensity = 0.15f; // Bare-minimum light!
            sunLight.shadowStrength = 0.95f;
            sunLight.transform.rotation = Quaternion.Euler(65f, -30f, 0f);
        }

        RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.09f); // Pitch dark dungeon ambient
        if (Camera.main != null)
        {
            Camera.main.backgroundColor = new Color(0.03f, 0.04f, 0.07f);
        }

        // 2. Spawn / Enable flickering dungeon torches around the perimeter and core
        SetupDungeonTorches(true, new Color(1.0f, 0.58f, 0.18f), 2.0f);

        // 3. Eerie, dark, creeping dungeon mist
        if (SideFogManager.Instance != null)
        {
            SideFogManager.Instance.deepCloudShadow = new Color(0.06f, 0.08f, 0.12f);
            SideFogManager.Instance.cloudBodyMidtone = new Color(0.14f, 0.18f, 0.25f);
            SideFogManager.Instance.cloudFluffHighlight = new Color(0.30f, 0.38f, 0.48f);
            SideFogManager.Instance.volumetricDensity = 2.2f;
            SideFogManager.Instance.InitializeFog();
        }
    }

    private void ApplyOpenPlains()
    {
        // 1. Bright, cheerful golden sunlight
        if (sunLight != null)
        {
            sunLight.color = new Color(1.0f, 0.96f, 0.88f);
            sunLight.intensity = 1.15f; // Bright daylight
            sunLight.shadowStrength = 0.65f;
            sunLight.transform.rotation = Quaternion.Euler(50f, -40f, 0f);
        }

        RenderSettings.ambientLight = new Color(0.45f, 0.52f, 0.62f);
        if (Camera.main != null)
        {
            Camera.main.backgroundColor = new Color(0.58f, 0.72f, 0.88f); // Bright blue sky
        }

        // 2. Disable dungeon torches in open daylight
        SetupDungeonTorches(false, Color.white, 0f);

        // 3. Bright fluffy white sky clouds
        if (SideFogManager.Instance != null)
        {
            SideFogManager.Instance.deepCloudShadow = new Color(0.72f, 0.78f, 0.88f);
            SideFogManager.Instance.cloudBodyMidtone = new Color(0.90f, 0.94f, 0.98f);
            SideFogManager.Instance.cloudFluffHighlight = new Color(1.0f, 1.0f, 1.0f);
            SideFogManager.Instance.volumetricDensity = 1.75f;
            SideFogManager.Instance.InitializeFog();
        }
    }

    private void ApplyMoltenAbyss()
    {
        // 1. Fiery volcanic magma glow
        if (sunLight != null)
        {
            sunLight.color = new Color(1.0f, 0.38f, 0.15f);
            sunLight.intensity = 0.45f;
            sunLight.shadowStrength = 0.85f;
            sunLight.transform.rotation = Quaternion.Euler(45f, 120f, 0f);
        }

        RenderSettings.ambientLight = new Color(0.18f, 0.06f, 0.04f);
        if (Camera.main != null)
        {
            Camera.main.backgroundColor = new Color(0.12f, 0.04f, 0.04f); // Volcanic ash sky
        }

        // 2. Fiery lava torches / thermal vents
        SetupDungeonTorches(true, new Color(1.0f, 0.25f, 0.05f), 2.4f);

        // 3. Volcanic ash & fiery smoke clouds
        if (SideFogManager.Instance != null)
        {
            SideFogManager.Instance.deepCloudShadow = new Color(0.15f, 0.05f, 0.04f);
            SideFogManager.Instance.cloudBodyMidtone = new Color(0.40f, 0.14f, 0.08f);
            SideFogManager.Instance.cloudFluffHighlight = new Color(0.95f, 0.45f, 0.15f);
            SideFogManager.Instance.volumetricDensity = 2.4f;
            SideFogManager.Instance.InitializeFog();
        }
    }

    private void SetupDungeonTorches(bool enable, Color torchColor, float torchIntensity)
    {
        if (torchContainer == null)
        {
            torchContainer = new GameObject("Biome_Torches");
            torchContainer.transform.SetParent(transform, false);

            GridManager gm = FindFirstObjectByType<GridManager>();
            float hw = 7.5f;
            float hd = 7.5f;
            if (gm != null)
            {
                hw = ((gm.width - 1) / 2f) * gm.tileSpacing + 0.6f;
                hd = ((gm.height - 1) / 2f) * gm.tileSpacing + 0.6f;
            }

            // Create 4 corner braziers + 2 flank torches
            Vector3[] torchPositions = new Vector3[]
            {
                new Vector3(-hw, 1.2f, -hd),
                new Vector3(hw, 1.2f, -hd),
                new Vector3(-hw, 1.2f, hd),
                new Vector3(hw, 1.2f, hd),
                new Vector3(0f, 1.2f, -hd - 1.2f),
                new Vector3(0f, 1.2f, hd + 1.2f)
            };

            for (int i = 0; i < torchPositions.Length; i++)
            {
                GameObject tObj = new GameObject($"Torch_{i}");
                tObj.transform.SetParent(torchContainer.transform, false);
                tObj.transform.position = torchPositions[i];

                Light pLight = tObj.AddComponent<Light>();
                pLight.type = LightType.Point;
                pLight.range = 10.0f;
                pLight.shadows = LightShadows.Soft;

                LightFlicker flicker = tObj.AddComponent<LightFlicker>();
                flicker.flickerSpeed = Random.Range(3.0f, 5.0f);
            }
        }

        torchContainer.SetActive(enable);

        if (enable)
        {
            Light[] lights = torchContainer.GetComponentsInChildren<Light>();
            foreach (Light l in lights)
            {
                l.color = torchColor;
                l.intensity = torchIntensity;
                LightFlicker f = l.GetComponent<LightFlicker>();
                if (f != null)
                {
                    f.minIntensity = torchIntensity * 0.75f;
                    f.maxIntensity = torchIntensity * 1.30f;
                }
            }
        }
    }

    public string GetBiomeDisplayName()
    {
        switch (currentBiome)
        {
            case MapBiome.DarkDungeon: return "🏰 Dark Dungeon";
            case MapBiome.OpenPlains:  return "🌿 Sunlit Plains";
            case MapBiome.MoltenAbyss: return "🌋 Molten Abyss";
            default: return "Dark Dungeon";
        }
    }
}
