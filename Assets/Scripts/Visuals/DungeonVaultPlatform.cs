using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full-height Low-Poly Rocky Treasure Vault Plateau along the right flank of the dungeon grid.
/// Uses custom flat-shaded faceted rock meshes (zero boxy cubes), faceted crystal gems,
/// beveled trapezoidal gold ingots, real scattered gold coin discs, and arched treasure chests.
/// </summary>
public class DungeonVaultPlatform : MonoBehaviour
{
    private static DungeonVaultPlatform _instance;
    public static DungeonVaultPlatform Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<DungeonVaultPlatform>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("DungeonVaultPlatform");
                    _instance = go.AddComponent<DungeonVaultPlatform>();
                }
            }
            return _instance;
        }
    }

    private GameObject vaultRoot;
    private Transform coreCrystalTransform;
    private Vector3 coreBasePos;
    private readonly List<Transform> floatingGems = new List<Transform>();

    private float platformWidth = 4.2f;
    private float platformDepth = 15.0f;
    private bool isBuilt = false;

    private static Material rockFloorMat;
    private static Material darkRockMat;
    private static Material midRockMat;
    private static Material goldMat;
    private static Material deepGoldMat;
    private static Material woodMat;
    private static Material ironMat;
    private static Material rubyMat;
    private static Material emeraldMat;
    private static Material sapphireMat;
    private static Material coreCrystalMat;
    private static Material sparkleMat;

    private static Mesh[] rockMeshes;
    private static Mesh crystalMesh;
    private static Mesh ingotMesh;
    private static Mesh coinDiscMesh;
    private static Mesh coinMoundMesh;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else if (_instance != this) Destroy(gameObject);
    }

    public void EnsureBuilt()
    {
        if (isBuilt) return;

        GridManager gm = FindFirstObjectByType<GridManager>();
        if (gm == null || gm.allTiles == null) return;

        TileBlock endTile = gm.allTiles[gm.endCoords.x, gm.endCoords.y];
        TileBlock bottomRight = gm.allTiles[gm.width - 1, 0];
        TileBlock topRight = gm.allTiles[gm.width - 1, gm.height - 1];
        if (endTile == null || bottomRight == null || topRight == null) return;

        Vector3 endPos = endTile.transform.position;
        float gridMinZ = Mathf.Min(bottomRight.transform.position.z, topRight.transform.position.z);
        float gridMaxZ = Mathf.Max(bottomRight.transform.position.z, topRight.transform.position.z);
        float gridCenterZ = (gridMinZ + gridMaxZ) * 0.5f;
        float fullGridDepth = (gridMaxZ - gridMinZ) + gm.tileSpacing;

        platformDepth = fullGridDepth + 0.6f;
        BuildVaultPlateau(endPos, gridCenterZ, gm.tileSpacing);
        isBuilt = true;
    }

    private void BuildVaultPlateau(Vector3 endTilePos, float gridCenterZ, float tileSpacing)
    {
        EnsureMaterials();
        EnsureProceduralMeshes();

        vaultRoot = new GameObject("DungeonTreasureVault");
        vaultRoot.transform.SetParent(transform, false);

        float bridgeGap = 0.95f;
        Vector3 platformCenter = new Vector3(
            endTilePos.x + (tileSpacing * 0.5f) + bridgeGap + (platformWidth * 0.5f) - 0.10f,
            0f,
            gridCenterZ
        );
        vaultRoot.transform.position = platformCenter;

        // 1. Tiled Cracked-Basalt Rock Floor matching the 15x15 dungeon grid
        int rockCols = Mathf.RoundToInt(platformWidth / tileSpacing);
        int rockRows = Mathf.RoundToInt(platformDepth / tileSpacing);
        float startX = -((rockCols - 1) * tileSpacing) * 0.5f;
        float startZ = -((rockRows - 1) * tileSpacing) * 0.5f;
        float halfW = (rockCols * tileSpacing) * 0.5f;
        float halfD = (rockRows * tileSpacing) * 0.5f;

        GameObject floorGroup = new GameObject("VaultRockTiles");
        floorGroup.transform.SetParent(vaultRoot.transform, false);

        for (int gx = 0; gx < rockCols; gx++)
        {
            for (int gz = 0; gz < rockRows; gz++)
            {
                float px = startX + gx * tileSpacing;
                float pz = startZ + gz * tileSpacing;
                GameObject slab = CreatePrimitivePart(
                    PrimitiveType.Cube,
                    $"VaultSlab_{gx}_{gz}",
                    floorGroup.transform,
                    new Vector3(px, Random.Range(-0.015f, 0.015f), pz),
                    new Vector3(tileSpacing * 1.02f, 0.36f, tileSpacing * 1.02f),
                    Vector3.zero,
                    rockFloorMat
                );
                ApplyRockSeed(slab, gx * 13.7f + gz * 21.1f + 50f);
            }
        }

        // 2. Natural Multi-Scale Cliff Rock Formations (Giant Outcroppings + Medium Boulders + Small Pebble Clusters)
        GameObject boulderGroup = new GameObject("NaturalCliffRocks");
        boulderGroup.transform.SetParent(vaultRoot.transform, false);
        PopulateNaturalCliffRocks(boulderGroup.transform, halfW, halfD, outerEdgeSign: +1f, seedBase: 301);

        // 3. Rocky Stone Causeway Bridge connecting the red End Tile to the Treasure Vault
        float bridgeLocalZ = endTilePos.z - platformCenter.z;
        float bridgeX = -halfW - (bridgeGap * 0.5f) + 0.05f;
        GameObject bridge = CreatePrimitivePart(
            PrimitiveType.Cube,
            "VaultBridge",
            vaultRoot.transform,
            new Vector3(bridgeX, 0f, bridgeLocalZ),
            new Vector3(bridgeGap + 0.35f, 0.34f, tileSpacing * 1.12f),
            Vector3.zero,
            rockFloorMat
        );
        ApplyRockSeed(bridge, 88.4f);

        // Safe interior bounds well inside the stone floor & surrounding cliff boulders
        float minSafeZ = -halfD + 1.15f;
        float maxSafeZ =  halfD - 1.15f;

        // Flanking natural rock clusters at the bridge entrance (clamped to stay on the cliff edge)
        SpawnRockCluster(boulderGroup.transform, new Vector3(-halfW + 0.10f, 0.20f, Mathf.Clamp(bridgeLocalZ + 1.05f, minSafeZ, maxSafeZ)), 1.05f, 41);
        SpawnRockCluster(boulderGroup.transform, new Vector3(-halfW + 0.10f, 0.20f, Mathf.Clamp(bridgeLocalZ - 1.05f, minSafeZ, maxSafeZ)), 1.00f, 57);

        // 4. Central Dungeon Core Crystal Shrine aligned with the End Tile bridge
        GameObject treasureGroup = new GameObject("TreasureHoard");
        treasureGroup.transform.SetParent(vaultRoot.transform, false);

        float shrineZ = Mathf.Clamp(bridgeLocalZ, minSafeZ + 0.20f, maxSafeZ - 0.20f);
        Vector3 shrinePos = new Vector3(-0.35f, 0.18f, shrineZ);
        BuildCoreShrine(treasureGroup.transform, shrinePos);

        // 5. Hand-Crafted Arched Treasure Chests (evenly distributed strictly inside the stone vault floor)
        float[] chestT = { 0.10f, 0.36f, 0.64f, 0.90f };
        float[] chestX = { -0.25f, 0.25f, -0.30f, 0.20f };
        float[] chestYaw = { 28f, -22f, 18f, -32f };
        for (int i = 0; i < chestT.Length; i++)
        {
            float cz = Mathf.Lerp(minSafeZ + 0.20f, maxSafeZ - 0.20f, chestT[i]);
            // Avoid overlapping the Dungeon Core Shrine
            if (Mathf.Abs(cz - shrineZ) < 1.25f)
            {
                cz = (cz >= shrineZ)
                    ? Mathf.Min(maxSafeZ - 0.15f, shrineZ + 1.35f)
                    : Mathf.Max(minSafeZ + 0.15f, shrineZ - 1.35f);
            }
            BuildTreasureChest(treasureGroup.transform, new Vector3(chestX[i], 0.18f, cz), chestYaw[i]);
        }

        // 6. Real Low-Poly Gold Coin Heaps, Stacked Trapezoidal Ingots & Pointed Crystal Gems (strictly bounded)
        int hoardCount = 7;
        for (int i = 0; i < hoardCount; i++)
        {
            float t = (i + 0.5f) / hoardCount;
            float hz = Mathf.Lerp(minSafeZ, maxSafeZ, t);
            float hx = (i % 2 == 0) ? -0.68f : 0.42f;
            if (Mathf.Abs(hz - shrineZ) < 1.15f && hx < 0f)
            {
                hx = 0.52f; // Tuck cleanly beside the shrine instead of clipping into it
            }
            BuildArtisanalGoldHoard(treasureGroup.transform, new Vector3(hx, 0.18f, hz), i);
        }

        // 7. Subtle Rising Golden Sparkle Motes
        CreateGoldSparkles(treasureGroup.transform, new Vector3(-0.15f, 0.35f, 0f), new Vector3(2.2f, 0.2f, Mathf.Max(2.0f, (maxSafeZ - minSafeZ))));
    }

    private void BuildCoreShrine(Transform parent, Vector3 pos)
    {
        GameObject shrine = new GameObject("DungeonCoreShrine");
        shrine.transform.SetParent(parent, false);
        shrine.transform.localPosition = pos;

        // Octagonal-feeling stepped stone & gold altar
        CreatePrimitivePart(PrimitiveType.Cylinder, "AltarBase", shrine.transform, new Vector3(0f, 0.08f, 0f), new Vector3(1.15f, 0.08f, 1.15f), Vector3.zero, darkRockMat);
        CreatePrimitivePart(PrimitiveType.Cylinder, "AltarRing", shrine.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.86f, 0.05f, 0.86f), Vector3.zero, deepGoldMat);

        // True faceted pointed crimson Dungeon Core Crystal
        GameObject crystal = CreateMeshPart("CoreCrystal", shrine.transform, crystalMesh, new Vector3(0f, 0.85f, 0f), new Vector3(0.42f, 0.68f, 0.42f), Vector3.zero, coreCrystalMat);
        coreCrystalTransform = crystal.transform;
        coreBasePos = crystal.transform.localPosition;
    }

    private void BuildTreasureChest(Transform parent, Vector3 pos, float yaw)
    {
        GameObject chest = new GameObject("TreasureChest");
        chest.transform.SetParent(parent, false);
        chest.transform.localPosition = pos;
        chest.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

        // Dark hardwood chest body
        CreatePrimitivePart(PrimitiveType.Cube, "ChestBase", chest.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.88f, 0.36f, 0.56f), Vector3.zero, woodMat);
        // Forged iron & gold bands
        CreatePrimitivePart(PrimitiveType.Cube, "BandL", chest.transform, new Vector3(-0.34f, 0.18f, 0f), new Vector3(0.08f, 0.38f, 0.59f), Vector3.zero, ironMat);
        CreatePrimitivePart(PrimitiveType.Cube, "BandR", chest.transform, new Vector3( 0.34f, 0.18f, 0f), new Vector3(0.08f, 0.38f, 0.59f), Vector3.zero, ironMat);
        CreatePrimitivePart(PrimitiveType.Cube, "TrimFront", chest.transform, new Vector3(0f, 0.34f, -0.28f), new Vector3(0.88f, 0.05f, 0.04f), Vector3.zero, goldMat);
        CreatePrimitivePart(PrimitiveType.Cube, "GoldLock", chest.transform, new Vector3(0f, 0.28f, -0.30f), new Vector3(0.14f, 0.14f, 0.05f), Vector3.zero, goldMat);

        // Real low-poly coin heap + individual spilled coins + faceted gem inside the open chest
        CreateMeshPart("ChestCoinMound", chest.transform, coinMoundMesh, new Vector3(0f, 0.35f, 0f), new Vector3(0.74f, 0.22f, 0.44f), Vector3.zero, deepGoldMat);
        for (int c = 0; c < 6; c++)
        {
            float cx = Random.Range(-0.28f, 0.28f);
            float cz = Random.Range(-0.14f, 0.14f);
            CreateMeshPart($"ChestCoin_{c}", chest.transform, coinDiscMesh, new Vector3(cx, 0.43f + Random.Range(0f, 0.04f), cz), new Vector3(0.14f, 0.03f, 0.14f), new Vector3(Random.Range(-18f, 18f), Random.Range(0f, 180f), Random.Range(-18f, 18f)), goldMat);
        }
        CreateMeshPart("ChestRuby", chest.transform, crystalMesh, new Vector3(0.12f, 0.48f, -0.02f), new Vector3(0.12f, 0.18f, 0.12f), new Vector3(15f, 35f, -10f), rubyMat);

        // Arched wooden chest lid propped open behind the treasure
        GameObject lidPivot = new GameObject("ChestLid");
        lidPivot.transform.SetParent(chest.transform, false);
        lidPivot.transform.localPosition = new Vector3(0f, 0.36f, 0.26f);
        lidPivot.transform.localEulerAngles = new Vector3(-48f, 0f, 0f);
        CreatePrimitivePart(PrimitiveType.Cylinder, "ArchedLidWood", lidPivot.transform, new Vector3(0f, 0.06f, -0.26f), new Vector3(0.54f, 0.44f, 0.54f), new Vector3(0f, 0f, 90f), woodMat);
        CreatePrimitivePart(PrimitiveType.Cylinder, "LidBandL", lidPivot.transform, new Vector3(-0.34f, 0.06f, -0.26f), new Vector3(0.57f, 0.04f, 0.57f), new Vector3(0f, 0f, 90f), ironMat);
        CreatePrimitivePart(PrimitiveType.Cylinder, "LidBandR", lidPivot.transform, new Vector3( 0.34f, 0.06f, -0.26f), new Vector3(0.57f, 0.04f, 0.57f), new Vector3(0f, 0f, 90f), ironMat);
    }

    private void BuildArtisanalGoldHoard(Transform parent, Vector3 pos, int seed)
    {
        GameObject pile = new GameObject($"GoldHoard_{seed}");
        pile.transform.SetParent(parent, false);
        pile.transform.localPosition = pos;
        pile.transform.localEulerAngles = new Vector3(0f, seed * 47f, 0f);

        // 1. Low-poly faceted conical gold coin mound (not a smooth sphere!)
        CreateMeshPart("CoinHeapBase", pile.transform, coinMoundMesh, new Vector3(0f, 0.01f, 0f), new Vector3(0.92f, 0.26f, 0.86f), Vector3.zero, deepGoldMat);

        // 2. Scattered individual flat gold coins resting on and around the mound
        for (int c = 0; c < 10; c++)
        {
            float angle = (c / 10f) * Mathf.PI * 2f + seed;
            float r = (c < 4) ? Random.Range(0.08f, 0.22f) : Random.Range(0.32f, 0.55f);
            float cy = (c < 4) ? Random.Range(0.14f, 0.22f) : 0.02f;
            CreateMeshPart(
                $"Coin_{c}",
                pile.transform,
                coinDiscMesh,
                new Vector3(Mathf.Cos(angle) * r, cy, Mathf.Sin(angle) * r),
                new Vector3(0.15f, 0.032f, 0.15f),
                new Vector3(Random.Range(-14f, 14f), Random.Range(0f, 180f), Random.Range(-14f, 14f)),
                (c % 2 == 0) ? goldMat : deepGoldMat
            );
        }

        // 3. Pyramid stack of 3 beveled trapezoidal gold bullion ingots
        CreateMeshPart("Ingot1", pile.transform, ingotMesh, new Vector3(-0.22f, 0.07f,  0.14f), new Vector3(0.36f, 0.12f, 0.17f), new Vector3(0f, 18f, 0f), goldMat);
        CreateMeshPart("Ingot2", pile.transform, ingotMesh, new Vector3(-0.08f, 0.07f,  0.30f), new Vector3(0.36f, 0.12f, 0.17f), new Vector3(0f, 14f, 0f), deepGoldMat);
        CreateMeshPart("Ingot3", pile.transform, ingotMesh, new Vector3(-0.15f, 0.18f,  0.22f), new Vector3(0.36f, 0.12f, 0.17f), new Vector3(0f, 16f, 0f), goldMat);

        // 4. Pointed faceted crystal gem jutting cleanly out of the hoard
        Material gemMat = (seed % 3 == 0) ? rubyMat : ((seed % 3 == 1) ? emeraldMat : sapphireMat);
        GameObject gem = CreateMeshPart("CrystalGem", pile.transform, crystalMesh, new Vector3(0.22f, 0.22f, -0.06f), new Vector3(0.16f, 0.26f, 0.16f), new Vector3(14f, seed * 35f, -12f), gemMat);
        floatingGems.Add(gem.transform);
    }

    private void CreateGoldSparkles(Transform parent, Vector3 center, Vector3 boxScale)
    {
        GameObject go = new GameObject("GoldSparkles");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.startLifetime = 1.5f;
        main.startSpeed = 0.20f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
        main.startColor = new Color(1.0f, 0.92f, 0.42f, 0.90f);
        main.maxParticles = 38;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxScale;

        var emission = ps.emission;
        emission.rateOverTime = 12f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.96f, 0.58f), 0f), new GradientColorKey(new Color(1f, 0.72f, 0.14f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.25f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = sparkleMat;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    private void Update()
    {
        float t = Time.time;
        if (coreCrystalTransform != null)
        {
            coreCrystalTransform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
            coreCrystalTransform.localPosition = coreBasePos + new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.07f, 0f);
        }
        for (int i = 0; i < floatingGems.Count; i++)
        {
            if (floatingGems[i] != null) floatingGems[i].Rotate(0f, 22f * Time.deltaTime, 0f, Space.World);
        }
    }

    // ---------------------------------------------------------
    // SHARED NATURAL CLIFF ROCK BUILDER (LARGE + MEDIUM + SMALL CLUSTERS)
    // ---------------------------------------------------------
    public static void PopulateNaturalCliffRocks(Transform parent, float halfW, float halfD, float outerEdgeSign, int seedBase)
    {
        EnsureMaterials();
        EnsureProceduralMeshes();

        System.Random rng = new System.Random(seedBase);
        float outerX = outerEdgeSign * (halfW - 0.10f);

        // 1. Continuous Overlapping Cliff Ridge along the entire outer edge (West on left plateau, East on right plateau)
        // Dense overlapping step (~1.05 units) with organic large/medium/small height variation eliminates all straight-edge gaps!
        int ridgeCount = Mathf.Max(14, Mathf.RoundToInt((halfD * 2f) / 1.05f));
        for (int i = 0; i <= ridgeCount; i++)
        {
            float frac = i / (float)ridgeCount;
            float z = Mathf.Lerp(-halfD + 0.05f, halfD - 0.05f, frac);

            // Organic wave of large & medium boulders so the ridge undulates naturally instead of looking uniform
            bool isPeak = (i == 0 || i == ridgeCount || i % 3 == 0);
            float mainScale = isPeak
                ? (float)(1.65 + rng.NextDouble() * 0.45)  // Large cliff crag (1.65 - 2.10)
                : (float)(1.18 + rng.NextDouble() * 0.36); // Medium filler boulder bridging every gap (1.18 - 1.54)

            float xOff = (float)(rng.NextDouble() * 0.22 - 0.10) * outerEdgeSign;
            Vector3 pos = new Vector3(outerX + xOff, 0.12f, z);

            float sx = mainScale * (float)(0.82 + rng.NextDouble() * 0.26);
            float sy = mainScale * (float)(0.58 + rng.NextDouble() * 0.34);
            float sz = mainScale * (float)(1.05 + rng.NextDouble() * 0.32); // Elongated along Z so neighbors overlap seamlessly!
            Material mat = (i % 2 == 0) ? darkRockMat : midRockMat;

            CreateMeshPart(
                $"RidgeRock_{seedBase}_{i}",
                parent,
                GetFacetedRockMesh((seedBase + i) % 3),
                pos + new Vector3(0f, sy * 0.22f, 0f),
                new Vector3(sx, sy, sz),
                new Vector3((float)(rng.NextDouble() * 12 - 6), (float)(rng.NextDouble() * 360), (float)(rng.NextDouble() * 12 - 6)),
                mat
            );

            // Add smaller grounded shoulder stones tucked inward on peak boulders for natural cliff depth
            if (isPeak)
            {
                float ms = mainScale * 0.48f;
                float inwardX = -outerEdgeSign * (mainScale * 0.26f);
                CreateMeshPart(
                    $"ShoulderRock_{seedBase}_{i}",
                    parent,
                    GetFacetedRockMesh((seedBase + i + 1) % 3),
                    pos + new Vector3(inwardX, ms * 0.18f, (float)(rng.NextDouble() * 0.4 - 0.2)),
                    new Vector3(ms * 1.1f, ms * 0.55f, ms * 1.0f),
                    new Vector3(0f, (float)(rng.NextDouble() * 360), 0f),
                    (i % 2 == 0) ? midRockMat : darkRockMat
                );
            }
        }

        // 2. Continuous Overlapping North & South Cliff Caps (zero gaps along top & bottom edges!)
        int capSteps = Mathf.Max(4, Mathf.RoundToInt((halfW * 2f) / 0.95f));
        for (int side = -1; side <= 1; side += 2)
        {
            float edgeZ = side * (halfD - 0.08f);
            for (int i = 0; i <= capSteps; i++)
            {
                float frac = i / (float)capSteps;
                float x = Mathf.Lerp(-halfW + 0.10f, halfW - 0.10f, frac);
                float scale = (i % 2 == 0)
                    ? (float)(1.35 + rng.NextDouble() * 0.35)
                    : (float)(1.05 + rng.NextDouble() * 0.28);

                float sx = scale * (float)(1.05 + rng.NextDouble() * 0.25); // Elongated along X so cap boulders overlap!
                float sy = scale * (float)(0.52 + rng.NextDouble() * 0.28);
                float sz = scale * (float)(0.82 + rng.NextDouble() * 0.24);

                CreateMeshPart(
                    $"CapRock_{seedBase}_{side}_{i}",
                    parent,
                    GetFacetedRockMesh((seedBase + i + side + 3) % 3),
                    new Vector3(x, sy * 0.22f + 0.10f, edgeZ + side * (float)(rng.NextDouble() * 0.14 - 0.07)),
                    new Vector3(sx, sy, sz),
                    new Vector3((float)(rng.NextDouble() * 10 - 5), (float)(rng.NextDouble() * 360), (float)(rng.NextDouble() * 10 - 5)),
                    ((i + side) % 2 == 0) ? darkRockMat : midRockMat
                );
            }
        }
    }

    public static void SpawnRockCluster(Transform parent, Vector3 center, float mainScale, int seed, float outerEdgeSign = 0f)
    {
        EnsureMaterials();
        EnsureProceduralMeshes();

        System.Random rng = new System.Random(seed);
        Material mainMat = (seed % 2 == 0) ? darkRockMat : midRockMat;

        // Primary boulder (grounded firmly on the stone edge)
        float sx = mainScale * (float)(0.78 + rng.NextDouble() * 0.28);
        float sy = mainScale * (float)(0.52 + rng.NextDouble() * 0.28);
        float sz = mainScale * (float)(0.92 + rng.NextDouble() * 0.36);
        CreateMeshPart(
            $"CliffBoulder_{seed}",
            parent,
            GetFacetedRockMesh(seed % 3),
            center + new Vector3(0f, sy * 0.24f, 0f),
            new Vector3(sx, sy, sz),
            new Vector3((float)(rng.NextDouble() * 10 - 5), (float)(rng.NextDouble() * 360), (float)(rng.NextDouble() * 10 - 5)),
            mainMat
        );

        // 1 Medium supporting rock tucked tightly against the boulder along the cliff line (never floating off-edge!)
        float zOff = (float)(rng.NextDouble() * 0.55 + 0.32) * (rng.Next(2) == 0 ? 1f : -1f) * mainScale * 0.55f;
        float inwardX = (outerEdgeSign != 0f) ? -outerEdgeSign * (mainScale * 0.22f) : 0f;
        float ms = mainScale * (float)(0.48 + rng.NextDouble() * 0.18);
        CreateMeshPart(
            $"MedRock_{seed}",
            parent,
            GetFacetedRockMesh((seed + 1) % 3),
            center + new Vector3(inwardX, ms * 0.22f, zOff),
            new Vector3(ms * 1.0f, ms * 0.62f, ms * 0.95f),
            new Vector3((float)(rng.NextDouble() * 12 - 6), (float)(rng.NextDouble() * 360), (float)(rng.NextDouble() * 12 - 6)),
            (seed % 2 == 0) ? midRockMat : darkRockMat
        );

        // 1-2 Small grounded pebbles tucked inward on the rock floor (never floating in empty air!)
        for (int s = 0; s < 2; s++)
        {
            float pInward = (outerEdgeSign != 0f) ? -outerEdgeSign * (mainScale * (0.28f + s * 0.14f)) : ((s == 0 ? 1f : -1f) * 0.35f);
            float pZ = (s == 0 ? 1f : -1f) * (mainScale * (0.34f + (float)rng.NextDouble() * 0.22f));
            float ss = (float)(0.26 + rng.NextDouble() * 0.18);
            CreateMeshPart(
                $"Pebble_{seed}_{s}",
                parent,
                GetFacetedRockMesh((seed + s + 2) % 3),
                center + new Vector3(pInward, ss * 0.18f, pZ),
                new Vector3(ss * 1.1f, ss * 0.50f, ss * 0.9f),
                new Vector3(0f, (float)(rng.NextDouble() * 360), 0f),
                midRockMat
            );
        }
    }

    // ---------------------------------------------------------
    // SHARED PROCEDURAL LOW-POLY MESH GENERATORS (FLAT-SHADED)
    // ---------------------------------------------------------
    public static Mesh GetFacetedRockMesh(int variant)
    {
        EnsureProceduralMeshes();
        return rockMeshes[Mathf.Abs(variant) % rockMeshes.Length];
    }

    private static void EnsureProceduralMeshes()
    {
        if (rockMeshes == null)
        {
            rockMeshes = new Mesh[3];
            rockMeshes[0] = BuildFacetedRockMesh(11.3f, 0.20f);
            rockMeshes[1] = BuildFacetedRockMesh(27.9f, 0.24f);
            rockMeshes[2] = BuildFacetedRockMesh(43.1f, 0.18f);
        }
        if (crystalMesh == null)   crystalMesh   = BuildFacetedCrystalMesh();
        if (ingotMesh == null)     ingotMesh     = BuildTrapezoidalIngotMesh();
        if (coinDiscMesh == null)  coinDiscMesh  = BuildCoinDiscMesh();
        if (coinMoundMesh == null) coinMoundMesh = BuildFacetedMoundMesh();
    }

    private static Mesh BuildFacetedRockMesh(float seed, float roughness)
    {
        // Level-1 Subdivided Icosphere (80 natural rock facets) with organic multi-frequency rock displacement
        float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
        List<Vector3> verts = new List<Vector3>
        {
            new Vector3(-1,  t,  0).normalized, new Vector3( 1,  t,  0).normalized,
            new Vector3(-1, -t,  0).normalized, new Vector3( 1, -t,  0).normalized,
            new Vector3( 0, -1,  t).normalized, new Vector3( 0,  1,  t).normalized,
            new Vector3( 0, -1, -t).normalized, new Vector3( 0,  1, -t).normalized,
            new Vector3( t,  0, -1).normalized, new Vector3( t,  0,  1).normalized,
            new Vector3(-t,  0, -1).normalized, new Vector3(-t,  0,  1).normalized
        };

        int[] baseFaces =
        {
            0,11,5,  0,5,1,   0,1,7,   0,7,10,  0,10,11,
            1,5,9,   5,11,4,  11,10,2, 10,7,6,  7,1,8,
            3,9,4,   3,4,2,   3,2,6,   3,6,8,   3,8,9,
            4,9,5,   2,4,11,  6,2,10,  8,6,7,   9,8,1
        };

        // Subdivide each triangle into 4 for 80 crisp, natural-looking rock facets
        List<int> subFaces = new List<int>(baseFaces.Length * 4);
        Dictionary<long, int> midCache = new Dictionary<long, int>();

        int GetMid(int a, int b)
        {
            long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
            if (midCache.TryGetValue(key, out int idx)) return idx;
            Vector3 mid = (verts[a] + verts[b]).normalized;
            idx = verts.Count;
            verts.Add(mid);
            midCache[key] = idx;
            return idx;
        }

        for (int i = 0; i < baseFaces.Length; i += 3)
        {
            int a = baseFaces[i], b = baseFaces[i + 1], c = baseFaces[i + 2];
            int ab = GetMid(a, b), bc = GetMid(b, c), ca = GetMid(c, a);
            subFaces.Add(a);  subFaces.Add(ab); subFaces.Add(ca);
            subFaces.Add(b);  subFaces.Add(bc); subFaces.Add(ab);
            subFaces.Add(c);  subFaces.Add(ca); subFaces.Add(bc);
            subFaces.Add(ab); subFaces.Add(bc); subFaces.Add(ca);
        }

        // Organic layered rock displacement + flattened natural base
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 v = verts[i];
            float n1 = Mathf.Sin(v.x * 2.9f + seed) * Mathf.Cos(v.y * 3.3f - seed) * Mathf.Sin(v.z * 2.7f + seed * 0.6f);
            float n2 = Mathf.Cos(v.x * 5.7f - seed * 1.2f) * Mathf.Sin(v.z * 5.1f + seed);
            float r = 0.50f + (n1 * 0.7f + n2 * 0.3f) * roughness;
            Vector3 p = v * r;
            if (p.y < -0.22f) p.y = Mathf.Lerp(p.y, -0.22f, 0.55f); // Flat grounded base
            verts[i] = p;
        }

        // Split vertices per triangle for crisp flat-shaded facets
        Vector3[] flatVerts = new Vector3[subFaces.Count];
        int[] tris = new int[subFaces.Count];
        for (int i = 0; i < subFaces.Count; i++)
        {
            flatVerts[i] = verts[subFaces[i]];
            tris[i] = i;
        }

        Mesh m = new Mesh();
        m.vertices = flatVerts;
        m.triangles = tris;
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildFacetedCrystalMesh()
    {
        // Classic 6-sided pointed crystal octahedron (top spire + mid hex ring + bottom point)
        int sides = 6;
        Vector3 top = new Vector3(0f, 0.58f, 0f);
        Vector3 bot = new Vector3(0f, -0.45f, 0f);
        Vector3[] ring = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            ring[i] = new Vector3(Mathf.Cos(a) * 0.38f, 0.08f, Mathf.Sin(a) * 0.38f);
        }

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            // Upper facet
            int b = verts.Count;
            verts.Add(top); verts.Add(ring[next]); verts.Add(ring[i]);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);

            // Lower facet
            b = verts.Count;
            verts.Add(bot); verts.Add(ring[i]); verts.Add(ring[next]);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        }

        Mesh m = new Mesh();
        m.vertices = verts.ToArray();
        m.triangles = tris.ToArray();
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildTrapezoidalIngotMesh()
    {
        // Sloped-side gold bullion bar (wider base, narrower beveled top)
        Vector3[] p =
        {
            new Vector3(-0.50f, -0.50f, -0.50f), new Vector3( 0.50f, -0.50f, -0.50f),
            new Vector3( 0.50f, -0.50f,  0.50f), new Vector3(-0.50f, -0.50f,  0.50f),
            new Vector3(-0.36f,  0.50f, -0.34f), new Vector3( 0.36f,  0.50f, -0.34f),
            new Vector3( 0.36f,  0.50f,  0.34f), new Vector3(-0.36f,  0.50f,  0.34f),
        };
        int[] f =
        {
            4,7,6, 4,6,5, // Top
            0,1,2, 0,2,3, // Bottom
            0,4,5, 0,5,1, // Front
            2,6,7, 2,7,3, // Back
            0,3,7, 0,7,4, // Left
            1,5,6, 1,6,2  // Right
        };
        Vector3[] verts = new Vector3[f.Length];
        int[] tris = new int[f.Length];
        for (int i = 0; i < f.Length; i++) { verts[i] = p[f[i]]; tris[i] = i; }
        Mesh m = new Mesh();
        m.vertices = verts;
        m.triangles = tris;
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildCoinDiscMesh()
    {
        int sides = 10;
        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        Vector3 topC = new Vector3(0f, 0.5f, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a0 = (i / (float)sides) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
            Vector3 t0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0.5f, Mathf.Sin(a0) * 0.5f);
            Vector3 t1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0.5f, Mathf.Sin(a1) * 0.5f);
            Vector3 b0 = new Vector3(t0.x, -0.5f, t0.z);
            Vector3 b1 = new Vector3(t1.x, -0.5f, t1.z);

            int idx = verts.Count;
            verts.Add(topC); verts.Add(t1); verts.Add(t0);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

            idx = verts.Count;
            verts.Add(t0); verts.Add(t1); verts.Add(b1); verts.Add(b0);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }
        Mesh m = new Mesh();
        m.vertices = verts.ToArray();
        m.triangles = tris.ToArray();
        m.RecalculateNormals();
        return m;
    }

    private static Mesh BuildFacetedMoundMesh()
    {
        // Irregular low-poly treasure heap cone with organic faceted bumps
        int sides = 10;
        Vector3 peak = new Vector3(0.04f, 0.95f, -0.03f);
        Vector3[] mid = new Vector3[sides];
        Vector3[] rim = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = (i / (float)sides) * Mathf.PI * 2f;
            float jitter = 0.85f + 0.18f * Mathf.Sin(i * 2.3f);
            mid[i] = new Vector3(Mathf.Cos(a) * 0.28f * jitter, 0.52f + 0.08f * Mathf.Cos(i * 3.1f), Mathf.Sin(a) * 0.28f * jitter);
            rim[i] = new Vector3(Mathf.Cos(a) * 0.52f * jitter, 0f, Mathf.Sin(a) * 0.52f * jitter);
        }

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            int idx = verts.Count;
            verts.Add(peak); verts.Add(mid[next]); verts.Add(mid[i]);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);

            idx = verts.Count;
            verts.Add(mid[i]); verts.Add(mid[next]); verts.Add(rim[next]); verts.Add(rim[i]);
            tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 3);
        }
        Mesh m = new Mesh();
        m.vertices = verts.ToArray();
        m.triangles = tris.ToArray();
        m.RecalculateNormals();
        return m;
    }

    private static void EnsureMaterials()
    {
        Shader tileShader = Resources.Load<Shader>("TeaserTileSurface");
        if (rockFloorMat == null)
        {
            if (tileShader != null)
            {
                rockFloorMat = new Material(tileShader);
                rockFloorMat.SetColor("_BaseColor", new Color(0.85f, 0.84f, 0.86f, 1f));
                rockFloorMat.SetFloat("_Mode", 0f);
                rockFloorMat.SetFloat("_Wall", 1f);
            }
            else rockFloorMat = CreateLitMat(new Color(0.24f, 0.25f, 0.28f), 0.1f, 0.25f);
        }

        if (darkRockMat == null) darkRockMat = CreateLitMat(new Color(0.22f, 0.23f, 0.26f), 0.05f, 0.18f);
        if (midRockMat == null)  midRockMat  = CreateLitMat(new Color(0.30f, 0.31f, 0.34f), 0.05f, 0.20f);

        if (goldMat == null)        goldMat        = CreateLitMat(new Color(0.95f, 0.76f, 0.18f), 0.85f, 0.72f);
        if (deepGoldMat == null)    deepGoldMat    = CreateLitMat(new Color(0.76f, 0.56f, 0.10f), 0.80f, 0.62f);
        if (woodMat == null)        woodMat        = CreateLitMat(new Color(0.28f, 0.16f, 0.08f), 0.05f, 0.22f);
        if (ironMat == null)        ironMat        = CreateLitMat(new Color(0.18f, 0.20f, 0.24f), 0.70f, 0.55f);
        if (rubyMat == null)        rubyMat        = CreateLitMat(new Color(0.95f, 0.14f, 0.24f), 0.25f, 0.90f);
        if (emeraldMat == null)     emeraldMat     = CreateLitMat(new Color(0.14f, 0.88f, 0.38f), 0.25f, 0.90f);
        if (sapphireMat == null)    sapphireMat    = CreateLitMat(new Color(0.18f, 0.58f, 0.98f), 0.25f, 0.90f);
        if (coreCrystalMat == null) coreCrystalMat = CreateUnlitMat(new Color(1.00f, 0.22f, 0.18f));

        if (sparkleMat == null)
        {
            Texture2D tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] px = new Color[1024];
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float r = new Vector2((x - 15.5f) / 15.5f, (y - 15.5f) / 15.5f).magnitude;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    px[y * 32 + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply();

            Shader s = Shader.Find("Sprites/Default");
            if (!s) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            sparkleMat = new Material(s);
            if (sparkleMat.HasProperty("_MainTex")) sparkleMat.SetTexture("_MainTex", tex);
            if (sparkleMat.HasProperty("_BaseMap")) sparkleMat.SetTexture("_BaseMap", tex);
            sparkleMat.renderQueue = 3050;
        }
    }

    private static void ApplyRockSeed(GameObject go, float seed)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r == null) return;
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        r.GetPropertyBlock(mpb);
        mpb.SetFloat("_Seed", seed % 100f);
        mpb.SetFloat("_Wall", 1f);
        mpb.SetFloat("_Mode", 0f);
        mpb.SetFloat("_PathHighlight", 0f);
        r.SetPropertyBlock(mpb);
    }

    private static GameObject CreateMeshPart(string name, Transform parent, Mesh mesh, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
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

    private static GameObject CreatePrimitivePart(PrimitiveType primitive, string name, Transform parent, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(primitive);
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

    private static Material CreateUnlitMat(Color color)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (!s) s = Shader.Find("Unlit/Color");
        Material m = new Material(s);
        m.color = color;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        return m;
    }
}
