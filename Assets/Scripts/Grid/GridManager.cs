using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Master Grid, Tile Cap, Shifting Checkpoint, and Intelligent Path Engine in 3D space.
/// Uses an intelligent level generator that mathematically guarantees a 100% solvable path
/// through the Checkpoint to the Goal without obstacle obstruction.
/// </summary>
public class GridManager : MonoBehaviour
{
    [Header("Grid Dimensions (13x9 Widescreen)")]
    public GameObject tilePrefab;
    public int width = 13;
    public int height = 9;
    public float tileSpacing = 1.08f;

    [Header("Tile Cap Rules (GDD Specification)")]
    public int minPathLength = 6;
    public int maxPathLength = 50;

    [Header("Level Balance")]
    [Range(0f, 1f)]
    public float hazardChance = 0.20f;
    public int immutableObstacleCount = 5;

    public TileBlock[,] allTiles;
    public Vector2Int startCoords = new Vector2Int(0, 4);
    public Vector2Int endCoords = new Vector2Int(12, 4);
    public Vector2Int checkpointCoords;

    public List<Vector3> currentPathWorldPositions = new List<Vector3>();
    public List<TileBlock> currentPathTiles = new List<TileBlock>();
    public bool isPathValid { get; private set; } = false;
    public string pathValidationMessage { get; private set; } = "⚠ CONNECTING PATH...";

    private static Mesh cachedChevronMesh;
    private GameObject checkpointBeacon;
    private List<Vector2Int> lastGuaranteedPath = new List<Vector2Int>();
    private List<GameObject> obstaclePillars = new List<GameObject>();

    void Start()
    {
        allTiles = new TileBlock[width, height];

        GenerateIntelligentGrid();

        if (EconomyManager.Instance == null) { }
        if (TrapShopManager.Instance == null) { }

        if (GameStageManager.Instance == null)
        {
            GameObject stageObj = new GameObject("GameStageManager");
            stageObj.AddComponent<GameStageManager>();
        }

        if (WaveManager.Instance == null)
        {
            GameObject waveObj = new GameObject("WaveManager");
            waveObj.AddComponent<WaveManager>();
        }

        if (FindFirstObjectByType<InGameHUD>() == null)
        {
            GameObject hudObj = new GameObject("InGameHUD");
            hudObj.AddComponent<InGameHUD>();
        }

        if (FindFirstObjectByType<SideFogManager>() == null)
        {
            GameObject fogObj = new GameObject("SideFogManager");
            fogObj.AddComponent<SideFogManager>();
        }
    }

    public void GenerateIntelligentGrid()
    {
        int randomStartY = Random.Range(1, height - 1);
        int randomEndY = Random.Range(1, height - 1);
        int randomCpX = Random.Range(4, width - 4);
        int randomCpY = Random.Range(1, height - 1);

        startCoords = new Vector2Int(0, randomStartY);
        endCoords = new Vector2Int(width - 1, randomEndY);
        checkpointCoords = new Vector2Int(randomCpX, randomCpY);

        // 1. Generate a mathematically guaranteed self-avoiding path: Start -> Checkpoint -> Goal
        lastGuaranteedPath = GenerateGuaranteedPath(startCoords, checkpointCoords, endCoords);

        float xOffset = (width - 1) / 2f;
        float zOffset = (height - 1) / 2f;

        Dictionary<Vector2Int, TileBlock.Direction> solutionDirections = new Dictionary<Vector2Int, TileBlock.Direction>();
        for (int i = 0; i < lastGuaranteedPath.Count; i++)
        {
            if (i < lastGuaranteedPath.Count - 1)
            {
                solutionDirections[lastGuaranteedPath[i]] = GetDirectionFromTo(lastGuaranteedPath[i], lastGuaranteedPath[i + 1]);
            }
            else
            {
                solutionDirections[lastGuaranteedPath[i]] = TileBlock.Direction.Right;
            }
        }

        // 2. Instantiate 3D Tiles
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3 spawnPos = new Vector3((x - xOffset) * tileSpacing, 0f, (y - zOffset) * tileSpacing);
                GameObject newTile = null;

                if (tilePrefab != null)
                {
                    newTile = Instantiate(tilePrefab, spawnPos, Quaternion.identity);
                }
                else
                {
                    newTile = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    newTile.name = $"Tile_{x}_{y}";
                    newTile.transform.position = spawnPos;
                    newTile.transform.localScale = new Vector3(1.0f, 0.35f, 1.0f);

                    Renderer r = newTile.GetComponent<Renderer>();
                    if (r != null)
                    {
                        Material blockMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        if (blockMat.shader == null) blockMat = new Material(Shader.Find("Standard"));
                        blockMat.color = new Color(0.82f, 0.84f, 0.88f);
                        r.material = blockMat;
                    }

                    // Chevron Direction Arrow
                    GameObject arrowObj = new GameObject("Arrow");
                    arrowObj.transform.SetParent(newTile.transform, false);
                    arrowObj.transform.localPosition = new Vector3(0f, 0.51f, 0f);

                    MeshFilter arrowFilter = arrowObj.AddComponent<MeshFilter>();
                    arrowFilter.sharedMesh = GetOrCreateChevronMesh();

                    MeshRenderer arrowRenderer = arrowObj.AddComponent<MeshRenderer>();
                    Material arrowMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    if (arrowMat.shader == null) arrowMat = new Material(Shader.Find("Unlit/Color"));
                    arrowMat.color = new Color(0.12f, 0.14f, 0.18f, 0.95f);
                    arrowRenderer.material = arrowMat;
                }

                TileBlock tileComp = newTile.GetComponent<TileBlock>();
                if (tileComp == null) tileComp = newTile.AddComponent<TileBlock>();

                TileProperty propComp = newTile.GetComponent<TileProperty>();
                if (propComp == null) propComp = newTile.AddComponent<TileProperty>();

                TileTrigger trigComp = newTile.GetComponent<TileTrigger>();
                if (trigComp == null) trigComp = newTile.AddComponent<TileTrigger>();

                tileComp.gridX = x;
                tileComp.gridY = y;
                allTiles[x, y] = tileComp;

                Vector2Int pos = new Vector2Int(x, y);

                // Configure Start / End roles
                if (pos == startCoords)
                {
                    tileComp.isStartTile = true;
                    tileComp.SetDirection(solutionDirections.ContainsKey(pos) ? solutionDirections[pos] : TileBlock.Direction.Right);
                    propComp.SetType(TileProperty.TileType.Normal);
                    CreateStartBeacon(newTile.transform);
                }
                else if (pos == endCoords)
                {
                    tileComp.isEndTile = true;
                    tileComp.SetDirection(TileBlock.Direction.Right);
                    propComp.SetType(TileProperty.TileType.Normal);
                    CreateGoalBeacon(newTile.transform);
                }
                else
                {
                    tileComp.SetDirection((TileBlock.Direction)Random.Range(0, 4));

                    if (Random.value < hazardChance)
                    {
                        TileProperty.TileType randomHazard = (TileProperty.TileType)Random.Range(1, 10);
                        propComp.SetType(randomHazard);
                    }
                    else
                    {
                        propComp.SetType(TileProperty.TileType.Normal);
                    }
                }
            }
        }

        // 3. Mark Checkpoint Tile
        TileBlock cpTile = allTiles[checkpointCoords.x, checkpointCoords.y];
        if (cpTile != null)
        {
            cpTile.isCheckpoint = true;
            CreateCheckpointBeacon(cpTile.transform);
        }

        // 4. Place Immutable Obstacles strictly OUTSIDE the guaranteed path corridor
        PlaceSafeImmutableObstacles(lastGuaranteedPath);

        // 5. Play initial ripple scramble animation across the grid
        PlayGridScrambleAnimation(checkpointCoords);

        if (SideFogManager.Instance != null)
        {
            SideFogManager.Instance.UpdateBoardBounds(width * tileSpacing, height * tileSpacing);
        }

        TracePath();
    }

    private List<Vector2Int> GenerateGuaranteedPath(Vector2Int start, Vector2Int checkpoint, Vector2Int goal)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            List<Vector2Int> leg1 = BuildRandomWindingLeg(start, checkpoint, visited);
            if (leg1 == null) continue;

            foreach (var p in leg1) visited.Add(p);
            visited.Remove(checkpoint);

            List<Vector2Int> leg2 = BuildRandomWindingLeg(checkpoint, goal, visited);
            if (leg2 == null) continue;

            List<Vector2Int> full = new List<Vector2Int>(leg1);
            for (int i = 1; i < leg2.Count; i++) full.Add(leg2[i]);

            if (full.Count >= minPathLength && full.Count <= maxPathLength)
            {
                return full;
            }
        }

        return BuildManhattanPath(start, checkpoint, goal);
    }

    private List<Vector2Int> BuildRandomWindingLeg(Vector2Int from, Vector2Int to, HashSet<Vector2Int> blocked)
    {
        List<Vector2Int> path = new List<Vector2Int> { from };
        HashSet<Vector2Int> currentVisited = new HashSet<Vector2Int>(blocked) { from };
        Vector2Int curr = from;

        int stepLimit = 50;
        int steps = 0;

        while (curr != to && steps < stepLimit)
        {
            steps++;
            List<Vector2Int> neighbors = new List<Vector2Int>
            {
                new Vector2Int(curr.x + 1, curr.y),
                new Vector2Int(curr.x - 1, curr.y),
                new Vector2Int(curr.x, curr.y + 1),
                new Vector2Int(curr.x, curr.y - 1)
            };

            List<Vector2Int> valid = new List<Vector2Int>();
            foreach (var n in neighbors)
            {
                if (n.x >= 0 && n.x < width && n.y >= 0 && n.y < height && !currentVisited.Contains(n))
                {
                    valid.Add(n);
                }
            }

            if (valid.Count == 0) return null;

            // Sort with preference toward target + slight winding randomness
            valid.Sort((a, b) =>
            {
                float distA = Vector2Int.Distance(a, to) + Random.Range(-0.8f, 0.8f);
                float distB = Vector2Int.Distance(b, to) + Random.Range(-0.8f, 0.8f);
                return distA.CompareTo(distB);
            });

            curr = valid[0];
            path.Add(curr);
            currentVisited.Add(curr);
        }

        return curr == to ? path : null;
    }

    private List<Vector2Int> BuildManhattanPath(Vector2Int start, Vector2Int checkpoint, Vector2Int goal)
    {
        List<Vector2Int> p = new List<Vector2Int>();
        Vector2Int curr = start;
        p.Add(curr);

        while (curr.x != checkpoint.x) { curr.x += (checkpoint.x > curr.x ? 1 : -1); p.Add(curr); }
        while (curr.y != checkpoint.y) { curr.y += (checkpoint.y > curr.y ? 1 : -1); p.Add(curr); }

        while (curr.x != goal.x) { curr.x += (goal.x > curr.x ? 1 : -1); p.Add(curr); }
        while (curr.y != goal.y) { curr.y += (goal.y > curr.y ? 1 : -1); p.Add(curr); }

        return p;
    }

    private TileBlock.Direction GetDirectionFromTo(Vector2Int from, Vector2Int to)
    {
        if (to.x > from.x) return TileBlock.Direction.Right;
        if (to.x < from.x) return TileBlock.Direction.Left;
        if (to.y > from.y) return TileBlock.Direction.Up;
        return TileBlock.Direction.Down;
    }

    private void PlaceSafeImmutableObstacles(List<Vector2Int> path)
    {
        HashSet<Vector2Int> reserved = new HashSet<Vector2Int>(path);
        reserved.Add(startCoords);
        reserved.Add(startCoords + Vector2Int.right);
        reserved.Add(endCoords);
        reserved.Add(endCoords + Vector2Int.left);
        reserved.Add(checkpointCoords);

        // Reset previous immutable tiles
        if (allTiles != null)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (allTiles[x, y] != null && allTiles[x, y].isImmutable)
                    {
                        allTiles[x, y].SetImmutableState(false);
                        TileProperty oldTp = allTiles[x, y].GetComponent<TileProperty>();
                        if (oldTp != null)
                        {
                            oldTp.SetType(TileProperty.TileType.Normal);
                            oldTp.SetTileColor(oldTp.GetBaseTypeColor());
                        }
                    }
                }
            }
        }

        int placed = 0;
        int attempts = 0;

        while (placed < immutableObstacleCount && attempts < 150)
        {
            attempts++;
            int rx = Random.Range(2, width - 2);
            int ry = Random.Range(0, height);
            Vector2Int pos = new Vector2Int(rx, ry);

            if (!reserved.Contains(pos))
            {
                TileBlock t = allTiles[rx, ry];
                if (t != null && !t.isImmutable)
                {
                    t.SetImmutableState(true);
                    TileProperty tp = t.GetComponent<TileProperty>();
                    if (tp != null)
                    {
                        tp.SetType(TileProperty.TileType.Normal); // Strictly clear any trap/hazard properties
                        tp.SetTileColor(new Color(0.18f, 0.20f, 0.24f)); // Solid monolithic bedrock granite
                    }

                    placed++;
                    reserved.Add(pos);
                }
            }
        }
    }

    private void ScramblePuzzleTiles(List<Vector2Int> path, int scrambleCount)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int i = 1; i < path.Count - 1; i++)
        {
            if (path[i] != checkpointCoords) candidates.Add(path[i]);
        }

        int scrambled = 0;
        while (scrambled < scrambleCount && candidates.Count > 0)
        {
            int idx = Random.Range(0, candidates.Count);
            Vector2Int pos = candidates[idx];
            candidates.RemoveAt(idx);

            TileBlock t = allTiles[pos.x, pos.y];
            if (t != null)
            {
                // Rotate 90 or 180 degrees away from solution
                t.SetDirection((TileBlock.Direction)(((int)t.currentDirection + Random.Range(1, 4)) % 4));
                scrambled++;
            }
        }
    }

    public void ShiftCheckpoint()
    {
        ReshuffleEntireBoard();
    }

    public void ReshuffleEntireBoard()
    {
        if (allTiles == null) return;

        // 1. Clear old checkpoint flag
        if (checkpointCoords.x >= 0 && checkpointCoords.x < width && checkpointCoords.y >= 0 && checkpointCoords.y < height)
        {
            TileBlock old = allTiles[checkpointCoords.x, checkpointCoords.y];
            if (old != null) old.isCheckpoint = false;
        }

        // 2. Pick a new valid checkpoint coordinate
        int cx = Random.Range(3, width - 3);
        int cy = Random.Range(1, height - 1);
        checkpointCoords = new Vector2Int(cx, cy);

        TileBlock cpTile = allTiles[checkpointCoords.x, checkpointCoords.y];
        if (cpTile != null)
        {
            cpTile.isCheckpoint = true;
            if (cpTile.isImmutable) cpTile.isImmutable = false; // Checkpoint cannot be an obstacle
            CreateCheckpointBeacon(cpTile.transform);
        }

        // 3. Generate a safe corridor for the new wave and relocate bedrock obstacles safely
        lastGuaranteedPath = GenerateGuaranteedPath(startCoords, checkpointCoords, endCoords);
        PlaceSafeImmutableObstacles(lastGuaranteedPath);

        // 4. Completely randomize ALL arrow directions and POWER / HAZARD tile types across the entire grid
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileBlock t = allTiles[x, y];
                if (t != null && !t.isStartTile && !t.isEndTile && !t.isImmutable)
                {
                    // Randomize Arrow Direction
                    TileBlock.Direction randomDir = (TileBlock.Direction)Random.Range(0, 4);
                    t.currentDirection = randomDir;

                    // Randomize Power / Hazard Trap Properties
                    TileProperty prop = t.GetComponent<TileProperty>();
                    if (prop != null)
                    {
                        if (Random.value < hazardChance)
                        {
                            TileProperty.TileType randomHazard = (TileProperty.TileType)Random.Range(1, 10);
                            prop.SetType(randomHazard);
                        }
                        else
                        {
                            prop.SetType(TileProperty.TileType.Normal);
                        }
                    }
                }
            }
        }

        // 5. Play juicy cascading scramble animation across the entire grid
        PlayGridScrambleAnimation(checkpointCoords);

        if (SideFogManager.Instance != null)
        {
            SideFogManager.Instance.UpdateBoardBounds(width * tileSpacing, height * tileSpacing);
        }

        TracePath();
    }

    public void PlayGridScrambleAnimation(Vector2Int centerOrigin)
    {
        if (allTiles == null) return;

        float maxDist = Vector2.Distance(Vector2.zero, new Vector2(width, height));

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileBlock t = allTiles[x, y];
                if (t != null)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(centerOrigin.x, centerOrigin.y));
                    float delay = (dist / maxDist) * 0.38f; // Cascading ripple wave

                    t.AnimateScramble(delay, t.currentDirection);
                }
            }
        }
    }

    private void CreateCheckpointBeacon(Transform parent)
    {
        if (checkpointBeacon != null) Destroy(checkpointBeacon);

        checkpointBeacon = new GameObject("CheckpointBeacon");
        checkpointBeacon.transform.SetParent(parent, false);
        checkpointBeacon.transform.localPosition = new Vector3(0f, 0.65f, 0f);

        GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        crystal.name = "RuneCrystal";
        Destroy(crystal.GetComponent<Collider>());
        crystal.transform.SetParent(checkpointBeacon.transform, false);
        crystal.transform.localPosition = Vector3.zero;
        crystal.transform.localScale = new Vector3(0.45f, 0.15f, 0.45f);

        crystal.AddComponent<BeaconAnimator>();

        Renderer cr = crystal.GetComponent<Renderer>();
        if (cr != null)
        {
            Material cMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (cMat.shader == null) cMat = new Material(Shader.Find("Unlit/Color"));
            cMat.color = new Color(0.15f, 0.90f, 1f, 0.95f);
            cr.material = cMat;
        }

        Light cpLight = checkpointBeacon.AddComponent<Light>();
        cpLight.type = LightType.Point;
        cpLight.color = new Color(0.2f, 0.85f, 1f);
        cpLight.range = 3.5f;
        cpLight.intensity = 1.8f;
    }

    public void TracePath()
    {
        List<TileBlock> pathList = new List<TileBlock>();
        currentPathWorldPositions.Clear();
        Vector2Int currentPos = startCoords;
        bool goalReached = false;
        bool checkpointVisited = false;
        bool hitObstacle = false;

        for (int i = 0; i < (width * height); i++)
        {
            if (currentPos.x < 0 || currentPos.x >= width || currentPos.y < 0 || currentPos.y >= height)
            {
                break;
            }

            TileBlock currentTile = allTiles[currentPos.x, currentPos.y];
            if (currentTile == null || pathList.Contains(currentTile))
            {
                break;
            }

            // Obstacles are impassable solid stone monoliths
            if (currentTile.isImmutable)
            {
                hitObstacle = true;
                break;
            }

            pathList.Add(currentTile);

            Vector3 tileCenter = GetGridWorldPosition(currentPos.x, currentPos.y);
            currentPathWorldPositions.Add(tileCenter);

            if (currentPos == checkpointCoords)
            {
                checkpointVisited = true;
            }

            if (currentPos == endCoords)
            {
                goalReached = true;
                break;
            }

            currentPos = GetNextCoords(currentPos, currentTile.currentDirection);
        }

        currentPathTiles = new List<TileBlock>(pathList);

        // Validate GDD Constraints
        if (hitObstacle)
        {
            isPathValid = false;
            pathValidationMessage = "⚠ PATH BLOCKED BY OBSTACLE 🗿";
        }
        else if (!goalReached)
        {
            isPathValid = false;
            pathValidationMessage = "⚠ CONNECT TO RED CORE";
        }
        else if (!checkpointVisited)
        {
            isPathValid = false;
            pathValidationMessage = "⚠ MUST PASS CHECKPOINT 📍";
        }
        else if (pathList.Count < minPathLength)
        {
            isPathValid = false;
            pathValidationMessage = $"⚠ PATH TOO SHORT ({pathList.Count}/{minPathLength})";
        }
        else if (pathList.Count > maxPathLength)
        {
            isPathValid = false;
            pathValidationMessage = $"⚠ PATH TOO LONG ({pathList.Count}/{maxPathLength})";
        }
        else
        {
            isPathValid = true;
            pathValidationMessage = $"● PATH READY ({pathList.Count} TILES)";
        }

        // Highlight active path tiles
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileBlock t = allTiles[x, y];
                if (t != null)
                {
                    TileProperty prop = t.GetComponent<TileProperty>();
                    if (prop != null)
                    {
                        prop.RefreshVisuals(pathList.Contains(t));
                    }
                }
            }
        }
    }

    private Vector2Int GetNextCoords(Vector2Int pos, TileBlock.Direction dir)
    {
        switch (dir)
        {
            case TileBlock.Direction.Up: return new Vector2Int(pos.x, pos.y + 1);
            case TileBlock.Direction.Down: return new Vector2Int(pos.x, pos.y - 1);
            case TileBlock.Direction.Left: return new Vector2Int(pos.x - 1, pos.y);
            case TileBlock.Direction.Right: return new Vector2Int(pos.x + 1, pos.y);
            default: return pos;
        }
    }

    public Vector3 GetGridWorldPosition(int x, int y)
    {
        float xOffset = (width - 1) / 2f;
        float zOffset = (height - 1) / 2f;
        return new Vector3((x - xOffset) * tileSpacing, 0.22f, (y - zOffset) * tileSpacing);
    }

    public void SwapTiles(TileBlock tileA, TileBlock tileB)
    {
        if (tileA == null || tileB == null || tileA == tileB) return;
        if (tileA.isImmutable || tileB.isImmutable) return;
        if (tileA.isStartTile || tileB.isStartTile || tileA.isEndTile || tileB.isEndTile) return;
        if (tileA.isCheckpoint || tileB.isCheckpoint) return;

        int ax = tileA.gridX; int ay = tileA.gridY;
        int bx = tileB.gridX; int by = tileB.gridY;

        Vector3 posA = GetGridWorldPosition(ax, ay);
        posA.y = 0f;
        Vector3 posB = GetGridWorldPosition(bx, by);
        posB.y = 0f;

        tileA.AnimateSwapTo(posB);
        tileB.AnimateSwapTo(posA);

        tileA.gridX = bx; tileA.gridY = by;
        tileB.gridX = ax; tileB.gridY = ay;

        allTiles[bx, by] = tileA;
        allTiles[ax, ay] = tileB;

        TracePath();
    }

    void CreateStartBeacon(Transform parent)
    {
        GameObject beacon = new GameObject("StartBeacon");
        beacon.transform.SetParent(parent, false);
        beacon.transform.localPosition = new Vector3(0f, 0.6f, 0f);

        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "PortalRing";
        Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(beacon.transform, false);
        ring.transform.localPosition = Vector3.zero;
        ring.transform.localScale = new Vector3(0.55f, 0.1f, 0.55f);

        ring.AddComponent<BeaconAnimator>();

        Renderer r = ring.GetComponent<Renderer>();
        if (r != null)
        {
            Material rMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (rMat.shader == null) rMat = new Material(Shader.Find("Unlit/Color"));
            rMat.color = new Color(0.2f, 0.95f, 0.4f, 0.9f);
            r.material = rMat;
        }

        Light ptLight = beacon.AddComponent<Light>();
        ptLight.type = LightType.Point;
        ptLight.color = new Color(0.2f, 1f, 0.4f);
        ptLight.range = 3.5f;
        ptLight.intensity = 1.8f;
    }

    void CreateGoalBeacon(Transform parent)
    {
        GameObject beacon = new GameObject("GoalBeacon");
        beacon.transform.SetParent(parent, false);
        beacon.transform.localPosition = new Vector3(0f, 0.7f, 0f);

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cube);
        core.name = "CoreDiamond";
        Destroy(core.GetComponent<Collider>());
        core.transform.SetParent(beacon.transform, false);
        core.transform.localPosition = Vector3.zero;
        core.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
        core.transform.localScale = Vector3.one * 0.35f;

        core.AddComponent<BeaconAnimator>();

        Renderer r = core.GetComponent<Renderer>();
        if (r != null)
        {
            Material rMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (rMat.shader == null) rMat = new Material(Shader.Find("Unlit/Color"));
            rMat.color = new Color(1f, 0.2f, 0.3f, 0.95f);
            r.material = rMat;
        }

        Light ptLight = beacon.AddComponent<Light>();
        ptLight.type = LightType.Point;
        ptLight.color = new Color(1f, 0.25f, 0.35f);
        ptLight.range = 3.5f;
        ptLight.intensity = 1.8f;
    }

    public static Mesh GetOrCreateChevronMesh()
    {
        if (cachedChevronMesh != null) return cachedChevronMesh;

        Mesh m = new Mesh();
        m.name = "DirectionalChevron";

        Vector3[] vertices = new Vector3[6]
        {
            new Vector3(0f, 0.01f, 0.32f),
            new Vector3(0.24f, 0.01f, 0.08f),
            new Vector3(0.12f, 0.01f, 0.08f),
            new Vector3(0f, 0.01f, 0.20f),
            new Vector3(-0.12f, 0.01f, 0.08f),
            new Vector3(-0.24f, 0.01f, 0.08f)
        };

        int[] triangles = new int[12]
        {
            0, 1, 2,
            0, 2, 3,
            0, 3, 4,
            0, 4, 5
        };

        Vector2[] uvs = new Vector2[6]
        {
            new Vector2(0.5f, 1f),
            new Vector2(1f, 0.5f),
            new Vector2(0.75f, 0.5f),
            new Vector2(0.5f, 0.75f),
            new Vector2(0.25f, 0.5f),
            new Vector2(0f, 0.5f)
        };

        m.vertices = vertices;
        m.triangles = triangles;
        m.uv = uvs;
        m.RecalculateNormals();
        m.RecalculateBounds();

        cachedChevronMesh = m;
        return cachedChevronMesh;
    }
}
