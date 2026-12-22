using UnityEngine;
using System.Collections;

/// <summary>
/// Controls a single 3D Tile Block with smooth animations:
/// Snappy arrow rotation with ease-out bounce, lift-and-glide tile swapping, and click recoil.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class TileBlock : MonoBehaviour
{
    public enum Direction { Up, Right, Down, Left }
    public Direction currentDirection;

    [HideInInspector] public int gridX;
    [HideInInspector] public int gridY;

    [Header("Tile Restrictions & Roles")]
    public bool isImmutable = false;      // Fixed obstacle block; cannot be rotated or swapped
    public bool isCheckpoint = false;     // Mandatory waypoint required for path validity
    public bool isStartTile = false;
    public bool isEndTile = false;

    [Header("Visual References")]
    public Transform directionalArrow;    // Top-face chevron arrow
    public GameObject hoverIndicator;     // Rotating hover circle icon

    private GridManager gridManager;
    private BoxCollider boxCollider;
    private Coroutine rotateRoutine;
    private Coroutine swapRoutine;

    void Awake()
    {
        boxCollider = GetComponent<BoxCollider>();
        if (boxCollider == null)
        {
            boxCollider = gameObject.AddComponent<BoxCollider>();
        }
        boxCollider.size = new Vector3(1f, 0.4f, 1f);
        boxCollider.center = new Vector3(0f, 0.2f, 0f);

        if (directionalArrow == null)
        {
            Transform t = transform.Find("Arrow");
            if (t == null) t = transform.Find("Triangle");
            directionalArrow = t;
        }

        if (hoverIndicator == null)
        {
            Transform h = transform.Find("HoverIndicator");
            if (h == null) h = transform.Find("HoverSymbol");
            if (h != null) hoverIndicator = h.gameObject;
        }

        if (hoverIndicator != null)
        {
            hoverIndicator.SetActive(false);
        }
    }

    void Start()
    {
        gridManager = FindFirstObjectByType<GridManager>();
        SnapDirection(currentDirection);
    }

    public void SetHover(bool isHovered)
    {
        if (GameStageManager.Instance != null && (GameStageManager.Instance.currentStage != GameStageManager.Stage.Edit2D || GameStageManager.Instance.isTransitioning))
        {
            if (hoverIndicator != null && hoverIndicator.activeSelf) hoverIndicator.SetActive(false);
            return;
        }

        if (isImmutable)
        {
            if (hoverIndicator != null && hoverIndicator.activeSelf) hoverIndicator.SetActive(false);
            return;
        }

        if (hoverIndicator != null)
        {
            hoverIndicator.SetActive(isHovered);
        }
    }

    public void SetImmutableState(bool immutable)
    {
        isImmutable = immutable;
        if (directionalArrow == null)
        {
            Transform t = transform.Find("Arrow");
            if (t == null) t = transform.Find("Triangle");
            directionalArrow = t;
        }

        if (directionalArrow != null)
        {
            directionalArrow.gameObject.SetActive(!immutable);
        }

        if (hoverIndicator != null && immutable)
        {
            hoverIndicator.SetActive(false);
        }

        // Extrude the tile itself as a tall, unmistakable fortified stone monolith
        if (immutable)
        {
            transform.localScale = new Vector3(1.0f, 1.85f, 1.0f);
            Vector3 p = transform.position;
            p.y = 0.75f;
            transform.position = p;
            EnsureWallVisualCap(true);
        }
        else
        {
            transform.localScale = new Vector3(1.0f, 0.35f, 1.0f);
            Vector3 p = transform.position;
            p.y = 0f;
            transform.position = p;
            EnsureWallVisualCap(false);
        }
        TileProperty properties = GetComponent<TileProperty>();
        if (properties != null) properties.ApplyHazardVisuals();
    }

    private static Material cachedWallPlateMat;
    private static Material cachedWallRimMat;

    private void EnsureWallVisualCap(bool visible)
    {
        Transform existing = transform.Find("WallVisualCap");
        if (!visible)
        {
            if (existing != null) existing.gameObject.SetActive(false);
            return;
        }

        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            return;
        }

        if (cachedWallPlateMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            cachedWallPlateMat = new Material(s);
            Color basalt = new Color(0.11f, 0.125f, 0.16f, 1f); // Sculpted dark obsidian basalt
            cachedWallPlateMat.color = basalt;
            if (cachedWallPlateMat.HasProperty("_BaseColor")) cachedWallPlateMat.SetColor("_BaseColor", basalt);
            if (cachedWallPlateMat.HasProperty("_Metallic")) cachedWallPlateMat.SetFloat("_Metallic", 0.15f);
            if (cachedWallPlateMat.HasProperty("_Smoothness")) cachedWallPlateMat.SetFloat("_Smoothness", 0.35f);
        }

        if (cachedWallRimMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            cachedWallRimMat = new Material(s);
            Color trimStone = new Color(0.28f, 0.31f, 0.37f, 1f); // Forged iron-slate battlement trim
            cachedWallRimMat.color = trimStone;
            if (cachedWallRimMat.HasProperty("_BaseColor")) cachedWallRimMat.SetColor("_BaseColor", trimStone);
            if (cachedWallRimMat.HasProperty("_Metallic")) cachedWallRimMat.SetFloat("_Metallic", 0.45f);
            if (cachedWallRimMat.HasProperty("_Smoothness")) cachedWallRimMat.SetFloat("_Smoothness", 0.55f);
        }

        // Parent container sitting flush on top of the extruded stone monolith
        GameObject capRoot = new GameObject("WallVisualCap");
        capRoot.transform.SetParent(transform, false);
        capRoot.transform.localPosition = new Vector3(0f, 0.501f, 0f);
        capRoot.transform.localRotation = Quaternion.identity;
        capRoot.transform.localScale = new Vector3(1f, 1f / 1.85f, 1f);

        // 1. Stepped Dark Basalt Plinth Cap (catches directional light & casts crisp bevel shadow)
        CreateWallPart(capRoot.transform, "BasaltPlinth", new Vector3(0f, 0.04f, 0f), new Vector3(0.92f, 0.08f, 0.92f), Vector3.zero, cachedWallPlateMat);
        CreateWallPart(capRoot.transform, "InnerCrown",   new Vector3(0f, 0.095f, 0f), new Vector3(0.68f, 0.05f, 0.68f), Vector3.zero, cachedWallRimMat);

        // 2. 4 Sculpted Corner Battlements (medieval stone fortress merlons—reads unmistakably as a solid wall)
        float cornerOff = 0.37f;
        Vector3 merlonScale = new Vector3(0.22f, 0.18f, 0.22f);
        CreateWallPart(capRoot.transform, "BattlementNW", new Vector3(-cornerOff, 0.13f,  cornerOff), merlonScale, Vector3.zero, cachedWallRimMat);
        CreateWallPart(capRoot.transform, "BattlementNE", new Vector3( cornerOff, 0.13f,  cornerOff), merlonScale, Vector3.zero, cachedWallRimMat);
        CreateWallPart(capRoot.transform, "BattlementSW", new Vector3(-cornerOff, 0.13f, -cornerOff), merlonScale, Vector3.zero, cachedWallRimMat);
        CreateWallPart(capRoot.transform, "BattlementSE", new Vector3( cornerOff, 0.13f, -cornerOff), merlonScale, Vector3.zero, cachedWallRimMat);
    }

    private static void CreateWallPart(Transform parent, string name, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localEulerAngles = localEuler;

        Collider col = part.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = part.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    public void SetDirection(Direction newDir)
    {
        SnapDirection(newDir);
    }

    public void SnapDirection(Direction newDir)
    {
        currentDirection = newDir;
        float angle = (int)newDir * 90f;
        if (directionalArrow != null)
        {
            directionalArrow.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
    }

    public void SetDirectionAnimated(Direction newDir)
    {
        currentDirection = newDir;
        float targetAngle = (int)newDir * 90f;

        if (rotateRoutine != null) StopCoroutine(rotateRoutine);
        if (gameObject.activeInHierarchy)
        {
            rotateRoutine = StartCoroutine(SmoothRotateArrowRoutine(targetAngle));
        }
        else
        {
            SnapDirection(newDir);
        }
    }

    private IEnumerator SmoothRotateArrowRoutine(float targetY)
    {
        if (directionalArrow == null) yield break;

        Quaternion startRot = directionalArrow.localRotation;
        Quaternion targetRot = Quaternion.Euler(0f, targetY, 0f);

        float duration = 0.16f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            // Snappy ease-out cubic
            float easeT = 1f - Mathf.Pow(1f - t, 3);
            directionalArrow.localRotation = Quaternion.Slerp(startRot, targetRot, easeT);
            yield return null;
        }

        directionalArrow.localRotation = targetRot;
    }

    void Update()
    {
        if (GameStageManager.Instance != null && GameStageManager.Instance.currentStage != GameStageManager.Stage.Edit2D)
        {
            if (hoverIndicator != null && hoverIndicator.activeSelf)
            {
                hoverIndicator.SetActive(false);
            }
            return;
        }

        if (hoverIndicator != null && hoverIndicator.activeSelf)
        {
            hoverIndicator.transform.Rotate(0, 0, -160f * Time.deltaTime);
        }
    }

    public void RotateTile()
    {
        if (GameStageManager.Instance != null && (GameStageManager.Instance.currentStage != GameStageManager.Stage.Edit2D || GameStageManager.Instance.isTransitioning))
        {
            return;
        }

        if (WaveManager.Instance != null && WaveManager.Instance.currentState != WaveManager.WaveState.PreWavePlanning)
        {
            return;
        }

        if (isImmutable || isStartTile || isEndTile || isCheckpoint)
        {
            return;
        }

        StartCoroutine(ClickBounceRoutine());

        // Cycle directions: Up -> Right -> Down -> Left
        if (currentDirection == Direction.Left)
            currentDirection = Direction.Up;
        else
            currentDirection++;

        SetDirectionAnimated(currentDirection);

        if (gridManager == null) gridManager = FindFirstObjectByType<GridManager>();
        if (gridManager != null) gridManager.TracePath();
    }

    public void AnimateSwapTo(Vector3 targetWorldPos)
    {
        if (swapRoutine != null) StopCoroutine(swapRoutine);
        swapRoutine = StartCoroutine(SwapGlideRoutine(targetWorldPos));
    }

    private IEnumerator SwapGlideRoutine(Vector3 targetPos)
    {
        Vector3 startPos = transform.position;
        float duration = 0.24f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float ease = Mathf.SmoothStep(0f, 1f, t);

            // Parabolic arc (lift up and glide)
            float arcHeight = Mathf.Sin(t * Mathf.PI) * 0.45f;
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, ease);
            currentPos.y += arcHeight;

            transform.position = currentPos;
            yield return null;
        }

        transform.position = targetPos;
        StartCoroutine(LandingThumpRoutine());
    }

    private IEnumerator ClickBounceRoutine()
    {
        Vector3 originalScale = new Vector3(1f, 0.35f, 1f);
        transform.localScale = new Vector3(0.92f, 0.28f, 0.92f); // Slight squash
        yield return new WaitForSeconds(0.06f);
        transform.localScale = new Vector3(1.04f, 0.38f, 1.04f); // Stretch
        yield return new WaitForSeconds(0.06f);
        transform.localScale = originalScale;
    }

    private IEnumerator LandingThumpRoutine()
    {
        Vector3 originalScale = isImmutable ? new Vector3(1f, 1.4f, 1f) : new Vector3(1f, 0.35f, 1f);
        transform.localScale = new Vector3(originalScale.x * 1.05f, originalScale.y * 0.92f, originalScale.z * 1.05f); // Landing squash
        yield return new WaitForSeconds(0.06f);
        transform.localScale = originalScale;
    }

    public void AnimateScramble(float delay, Direction newTargetDir)
    {
        currentDirection = newTargetDir;
        StartCoroutine(ScrambleRoutine(delay, newTargetDir));
    }

    private IEnumerator ScrambleRoutine(float delay, Direction newTargetDir)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        Vector3 originalPos = transform.position;
        float baseY = isImmutable ? 0.525f : 0f;
        originalPos.y = baseY;
        Vector3 origScale = isImmutable ? new Vector3(1.0f, 1.4f, 1.0f) : new Vector3(1.0f, 0.35f, 1.0f);

        float duration = 0.36f;
        float elapsed = 0f;

        float targetYAngle = (int)newTargetDir * 90f;
        Quaternion targetRot = Quaternion.Euler(0f, targetYAngle, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            // 1. Smooth parabolic jump pop
            float hopY = Mathf.Sin(t * Mathf.PI) * (isImmutable ? 0.18f : 0.35f);
            transform.position = new Vector3(originalPos.x, baseY + hopY, originalPos.z);

            // 2. Energetic 360 arrow spin (normal tiles only)
            if (directionalArrow != null && !isImmutable)
            {
                directionalArrow.localRotation = Quaternion.Euler(0f, targetYAngle + (360f * (1f - t)), 0f);
            }

            // 3. Squash and stretch
            float stretch = 1f + (Mathf.Sin(t * Mathf.PI) * 0.14f);
            transform.localScale = new Vector3(origScale.x / Mathf.Sqrt(stretch), origScale.y * stretch, origScale.z / Mathf.Sqrt(stretch));

            yield return null;
        }

        transform.position = originalPos;
        transform.localScale = origScale;
        if (directionalArrow != null && !isImmutable)
        {
            directionalArrow.localRotation = targetRot;
        }

        StartCoroutine(LandingThumpRoutine());
    }
}
