using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full-height Rocky Staging Plateau along the entire left flank of the dungeon grid (Plants vs. Zombies style).
/// Uses the same cracked basalt rock shader (TeaserTileSurface) as the dungeon tiles, framed with sculpted
/// jagged rock clusters and boulders, connected to the Start Tile by a stone causeway bridge.
/// </summary>
public class EnemyStagingPlatform : MonoBehaviour
{
    private static EnemyStagingPlatform _instance;
    public static EnemyStagingPlatform Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<EnemyStagingPlatform>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("EnemyStagingPlatform");
                    _instance = go.AddComponent<EnemyStagingPlatform>();
                }
            }
            return _instance;
        }
    }

    private GameObject platformRoot;
    private GameObject previewContainer;
    private readonly List<StagedUnit> stagedUnits = new List<StagedUnit>();

    private Vector3 platformCenter;
    private float platformWidth = 4.2f;
    private float platformDepth = 15.0f;
    private bool isBuilt = false;

    private static Material rockFloorMat;
    private static Material darkBoulderMat;
    private static Material trimBoulderMat;

    private class StagedUnit
    {
        public GameObject root;
        public Transform spriteTransform;
        public Vector3 basePos;
        public float phase;
        public float bobAmp;
        public float bobSpeed;
    }

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this) Destroy(gameObject);
    }

    /// <summary>
    /// Builds (if needed) the full-height rocky plateau along the entire left side of the grid
    /// and populates it with the upcoming wave's adventurer roster.
    /// </summary>
    public void PopulateForWave(List<Enemy.EnemyClass> roster)
    {
        GridManager gm = FindFirstObjectByType<GridManager>();
        if (gm == null || gm.allTiles == null) return;

        TileBlock startTile = gm.allTiles[gm.startCoords.x, gm.startCoords.y];
        TileBlock bottomLeftTile = gm.allTiles[0, 0];
        TileBlock topLeftTile = gm.allTiles[0, gm.height - 1];
        if (startTile == null || bottomLeftTile == null || topLeftTile == null) return;

        Vector3 startPos = startTile.transform.position;
        float gridMinZ = Mathf.Min(bottomLeftTile.transform.position.z, topLeftTile.transform.position.z);
        float gridMaxZ = Mathf.Max(bottomLeftTile.transform.position.z, topLeftTile.transform.position.z);
        float gridCenterZ = (gridMinZ + gridMaxZ) * 0.5f;
        float fullGridDepth = (gridMaxZ - gridMinZ) + gm.tileSpacing;

        if (!isBuilt)
        {
            platformDepth = fullGridDepth + 0.6f;
            BuildRockyPlateau(startPos, gridCenterZ, gm.tileSpacing);
            isBuilt = true;
        }

        ClearStagedUnits();

        if (roster == null || roster.Count == 0) return;

        if (previewContainer == null)
        {
            previewContainer = new GameObject("StagedAdventurers");
            previewContainer.transform.SetParent(platformRoot.transform, false);
        }

        // Arrange adventurers cleanly inside the clear walkable corridor (safely clear of West/North/South cliff boulders)
        int count = roster.Count;
        int cols = Mathf.Clamp(Mathf.CeilToInt(count / 3f), 2, 3);
        int rows = Mathf.CeilToInt((float)count / cols);

        float minSafeX = -0.35f; // Safely right of West cliff boulders
        float maxSafeX = (platformWidth * 0.5f) - 0.80f; // Safely left of East bridge cairns
        float usableD = Mathf.Min(platformDepth - 4.4f, 9.6f);
        float bridgeLocalZ = startPos.z - platformCenter.z;

        for (int i = 0; i < count; i++)
        {
            Enemy.EnemyClass cls = roster[i];
            int col = i / rows; // Front-most column (closest to the entrance bridge) deploys first
            int row = i % rows;

            float xFrac = (cols <= 1) ? 0.5f : 1f - (col / (float)(cols - 1));
            float zFrac = (rows <= 1) ? 0.5f : (row / (float)(rows - 1));

            float localX = Mathf.Lerp(minSafeX, maxSafeX, xFrac) + Random.Range(-0.14f, 0.14f);
            float localZ = Mathf.Lerp(-usableD * 0.46f, usableD * 0.46f, zFrac) + Random.Range(-0.20f, 0.20f);

            // Place Paladin Boss prominently right near the entrance bridge
            if (cls == Enemy.EnemyClass.Paladin)
            {
                localX = maxSafeX - 0.10f;
                localZ = Mathf.Clamp(bridgeLocalZ, -usableD * 0.4f, usableD * 0.4f);
            }

            Vector3 localPos = new Vector3(localX, 0.22f, localZ);
            SpawnStagedUnit(cls, localPos, i);
        }
    }

    public void ConsumeNextStagedEnemy()
    {
        if (stagedUnits.Count == 0) return;

        StagedUnit unit = stagedUnits[0];
        stagedUnits.RemoveAt(0);
        if (unit != null && unit.root != null)
        {
            Destroy(unit.root);
        }
    }

    public void ClearStagedUnits()
    {
        for (int i = 0; i < stagedUnits.Count; i++)
        {
            if (stagedUnits[i] != null && stagedUnits[i].root != null)
            {
                Destroy(stagedUnits[i].root);
            }
        }
        stagedUnits.Clear();
    }

    private void BuildRockyPlateau(Vector3 startTilePos, float gridCenterZ, float tileSpacing)
    {
        EnsureRockMaterials();

        platformRoot = new GameObject("RockyStagingPlateau");
        platformRoot.transform.SetParent(transform, false);

        float bridgeGap = 0.95f;
        platformCenter = new Vector3(
            startTilePos.x - (tileSpacing * 0.5f) - bridgeGap - (platformWidth * 0.5f) + 0.10f,
            0f,
            gridCenterZ
        );
        platformRoot.transform.position = platformCenter;

        // 1. Tiled Cracked-Basalt Rock Floor (built from matching stone tiles so the Voronoi rock crack scale matches the 15x15 board!)
        int rockCols = Mathf.RoundToInt(platformWidth / tileSpacing);
        int rockRows = Mathf.RoundToInt(platformDepth / tileSpacing);
        float startX = -((rockCols - 1) * tileSpacing) * 0.5f;
        float startZ = -((rockRows - 1) * tileSpacing) * 0.5f;

        GameObject floorGroup = new GameObject("RockTiles");
        floorGroup.transform.SetParent(platformRoot.transform, false);

        for (int gx = 0; gx < rockCols; gx++)
        {
            for (int gz = 0; gz < rockRows; gz++)
            {
                float px = startX + gx * tileSpacing;
                float pz = startZ + gz * tileSpacing;
                float yJitter = Random.Range(-0.025f, 0.025f);

                GameObject slab = CreateRockCube(
                    $"RockSlab_{gx}_{gz}",
                    floorGroup.transform,
                    new Vector3(px, yJitter, pz),
                    new Vector3(tileSpacing * 1.02f, 0.36f, tileSpacing * 1.02f),
                    Vector3.zero,
                    rockFloorMat
                );
                ApplyRockSeed(slab, gx * 17.3f + gz * 9.1f, isWall: true);
            }
        }

        // Deep cliff under-slab so the plateau looks like a thick rocky cliffside from 2.5D angle
        GameObject cliffUnder = CreateRockCube(
            "CliffUnderbody",
            platformRoot.transform,
            new Vector3(-0.08f, -0.58f, 0f),
            new Vector3(platformWidth - 0.15f, 0.85f, platformDepth - 0.15f),
            Vector3.zero,
            darkBoulderMat
        );

        // 2. Natural Multi-Scale Cliff Rock Formations (Giant Outcroppings + Medium Boulders + Small Pebbles)
        GameObject boulderGroup = new GameObject("NaturalCliffRocks");
        boulderGroup.transform.SetParent(platformRoot.transform, false);

        float halfW = (rockCols * tileSpacing) * 0.5f;
        float halfD = (rockRows * tileSpacing) * 0.5f;

        DungeonVaultPlatform.PopulateNaturalCliffRocks(boulderGroup.transform, halfW, halfD, outerEdgeSign: -1f, seedBase: 109);

        // 3. Rocky Stone Causeway Bridge aligned directly with the Start Tile
        float bridgeLocalZ = startTilePos.z - platformCenter.z;
        float bridgeX = halfW + (bridgeGap * 0.5f) - 0.05f;
        GameObject bridge = CreateRockCube(
            "RockyEntranceBridge",
            platformRoot.transform,
            new Vector3(bridgeX, 0f, bridgeLocalZ),
            new Vector3(bridgeGap + 0.35f, 0.34f, tileSpacing * 1.15f),
            Vector3.zero,
            rockFloorMat
        );
        ApplyRockSeed(bridge, 42.7f, isWall: true);

        // Flanking natural rock clusters at the bridge entrance
        DungeonVaultPlatform.SpawnRockCluster(boulderGroup.transform, new Vector3(halfW - 0.10f, 0.20f, bridgeLocalZ + 1.05f), 1.05f, 23);
        DungeonVaultPlatform.SpawnRockCluster(boulderGroup.transform, new Vector3(halfW - 0.10f, 0.20f, bridgeLocalZ - 1.05f), 1.00f, 37);
    }

    private void SpawnStagedUnit(Enemy.EnemyClass enemyClass, Vector3 localPos, int index)
    {
        GameObject unitObj = new GameObject($"Staged_{enemyClass}_{index}");
        unitObj.transform.SetParent(previewContainer.transform, false);
        unitObj.transform.localPosition = localPos;

        Transform animTarget;
        if (SwordsmanPuppetRig.HasPuppetRig(enemyClass))
        {
            SwordsmanPuppetRig rig = SwordsmanPuppetRig.AttachTo(unitObj, enemyClass, walking: false, addBillboard: true);
            animTarget = rig.transform;
        }
        else
        {
            GameObject spriteObj = new GameObject("Sprite");
            spriteObj.transform.SetParent(unitObj.transform, false);
            float scale = (enemyClass == Enemy.EnemyClass.Paladin) ? 1.85f : (enemyClass == Enemy.EnemyClass.Tanker ? 1.62f : 1.48f);
            spriteObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            spriteObj.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = spriteObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            sr.sprite = EnemySpawner.GenerateChibiSprite(enemyClass);
            spriteObj.AddComponent<Billboard>();
            animTarget = spriteObj.transform;
        }

        // Soft Feathered Oval Ground Shadow
        SwordsmanPuppetRig.CreateSoftOvalShadow(unitObj.transform, 0.68f, 0.36f);

        stagedUnits.Add(new StagedUnit
        {
            root = unitObj,
            spriteTransform = animTarget,
            basePos = animTarget.localPosition,
            phase = index * 0.85f + Random.Range(0f, 1.5f),
            bobAmp = (enemyClass == Enemy.EnemyClass.Swordsman) ? 0.0f : ((enemyClass == Enemy.EnemyClass.Rogue) ? 0.075f : 0.045f),
            bobSpeed = (enemyClass == Enemy.EnemyClass.Rogue) ? 4.8f : 3.0f
        });
    }

    private void Update()
    {
        if (stagedUnits.Count == 0) return;

        float t = Time.time;
        for (int i = 0; i < stagedUnits.Count; i++)
        {
            StagedUnit u = stagedUnits[i];
            if (u == null || u.spriteTransform == null) continue;

            float bounce = Mathf.Abs(Mathf.Sin(t * u.bobSpeed + u.phase)) * u.bobAmp;
            float sway = Mathf.Sin(t * (u.bobSpeed * 0.5f) + u.phase) * 0.025f;
            u.spriteTransform.localPosition = new Vector3(u.basePos.x + sway, u.basePos.y + bounce, u.basePos.z);
        }
    }

    private static void EnsureRockMaterials()
    {
        Shader tileShader = Resources.Load<Shader>("TeaserTileSurface");
        if (rockFloorMat == null)
        {
            if (tileShader != null)
            {
                rockFloorMat = new Material(tileShader);
                rockFloorMat.SetColor("_BaseColor", new Color(0.85f, 0.85f, 0.88f, 1f));
                rockFloorMat.SetFloat("_Mode", 0f);
                rockFloorMat.SetFloat("_Wall", 1f);
            }
            else
            {
                rockFloorMat = CreateLitMat(new Color(0.24f, 0.25f, 0.28f), 0.1f, 0.25f);
            }
        }

        if (darkBoulderMat == null) darkBoulderMat = CreateLitMat(new Color(0.22f, 0.23f, 0.26f), 0.05f, 0.18f);
        if (trimBoulderMat == null) trimBoulderMat = CreateLitMat(new Color(0.30f, 0.31f, 0.34f), 0.05f, 0.20f);
    }

    private static GameObject CreateFacetedRock(string name, Transform parent, Mesh mesh, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localEulerAngles = localEuler;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go;
    }

    private static void ApplyRockSeed(GameObject go, float seed, bool isWall)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r == null) return;
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetFloat("_Seed", seed % 100f);
        mpb.SetFloat("_Wall", isWall ? 1f : 0f);
        mpb.SetFloat("_Mode", 0f);
        mpb.SetFloat("_PathHighlight", 0f);
        r.SetPropertyBlock(mpb);
    }

    private static GameObject CreateRockCube(string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        go.transform.localEulerAngles = localEuler;

        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);

        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        return go;
    }

    private static Material CreateLitMat(Color color, float metallic, float smoothness)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (!s) s = Shader.Find("Standard");
        Material m = new Material(s);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }
}
