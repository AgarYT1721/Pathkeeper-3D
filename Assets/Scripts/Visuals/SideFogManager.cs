using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns and manages 3D Raymarched Volumetric Fog Volumes surrounding the entire 4-sided outer perimeter of the grid.
/// Configured with smooth inner edge fading near the base of the board.
/// </summary>
public class SideFogManager : MonoBehaviour
{
    public static SideFogManager Instance { get; private set; }

    [Header("Luminous Ambient Colors")]
    public Color deepCloudShadow = new Color(0.72f, 0.78f, 0.88f, 1.0f);
    public Color cloudBodyMidtone = new Color(0.88f, 0.92f, 0.98f, 1.0f);
    public Color cloudFluffHighlight = new Color(1.0f, 1.0f, 1.0f, 1.0f);

    [Header("3D Volumetric Settings")]
    [Range(8, 32)]
    public int raySteps = 18;
    public float puffScale3D = 0.22f;
    public float detailScale3D = 0.55f;
    [Range(0.6f, 2.5f)]
    public float fluffiness = 1.4f;
    public float puffMorphSpeed = 0.22f;
    [Range(0.5f, 4.0f)]
    public float volumetricDensity = 1.85f;
    [Range(0.1f, 2.0f)]
    public float lightAbsorption = 0.45f;

    [Header("Volume Height & Base Fade")]
    public float volumeMinY = -0.6f;
    public float volumeMaxY = 1.35f;

    [Tooltip("Distance from the board edge over which fog fades in from 0 to full density")]
    [Range(0.2f, 3.0f)]
    public float innerBaseFadeWidth = 1.35f;

    [Header("Perimeter Reach")]
    public float perimeterReach = 45.0f;

    [Header("Wind Drift")]
    public Vector3 windDrift = new Vector3(0.015f, 0.005f, 0.012f);

    private List<GameObject> activeFogObjects = new List<GameObject>();
    private List<Material> activeMaterials = new List<Material>();

    private Shader volumetricCloudShader;
    private GridManager gridManager;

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
        gridManager = FindFirstObjectByType<GridManager>();
        InitializeFog();
    }

    public void InitializeFog()
    {
        volumetricCloudShader = Shader.Find("Pathkeeper/RealisticSideFog");
        if (volumetricCloudShader == null) volumetricCloudShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (volumetricCloudShader == null) volumetricCloudShader = Shader.Find("Sprites/Default");

        ClearFogObjects();

        // Calculate exact outer half dimensions of the board
        float halfWidth = 7.5f;
        float halfDepth = 7.5f;

        if (gridManager != null)
        {
            float xOffset = (gridManager.width - 1) / 2f;
            float yOffset = (gridManager.height - 1) / 2f;
            halfWidth = (xOffset * gridManager.tileSpacing) + 0.50f;
            halfDepth = (yOffset * gridManager.tileSpacing) + 0.50f;
        }

        Vector2 boardHalfSize = new Vector2(halfWidth, halfDepth);
        float heightSpan = volumeMaxY - volumeMinY;
        float centerY = volumeMinY + (heightSpan * 0.5f);

        // One Unified Giant Volume surrounding the entire board with ZERO seams or boundary lines!
        float totalSpan = Mathf.Max(halfWidth, halfDepth) * 2f + (perimeterReach * 2f);
        Vector3 volumeSize = new Vector3(totalSpan, heightSpan, totalSpan);
        Vector3 volumeCenter = new Vector3(0f, centerY, 0f);

        GameObject volumeBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
        volumeBox.name = "Fog_UnifiedSurroundVolume";
        volumeBox.transform.SetParent(transform, false);
        volumeBox.transform.position = volumeCenter;
        volumeBox.transform.localScale = volumeSize;
        activeFogObjects.Add(volumeBox);

        // Strip collider so tile raycasts/interactions are never blocked
        Collider col = volumeBox.GetComponent<Collider>();
        if (col != null) Destroy(col);

        MeshRenderer mr = volumeBox.GetComponent<MeshRenderer>();
        Material mat = new Material(volumetricCloudShader);
        mat.name = "Fog_UnifiedSurround_Mat";

        // Assign Volumetric Properties
        mat.SetColor("_DeepColor", deepCloudShadow);
        mat.SetColor("_MistyColor", cloudBodyMidtone);
        mat.SetColor("_HighlightColor", cloudFluffHighlight);
        mat.SetFloat("_RaySteps", raySteps);
        mat.SetFloat("_PuffScale3D", puffScale3D);
        mat.SetFloat("_DetailScale3D", detailScale3D);
        mat.SetFloat("_Fluffiness", fluffiness);
        mat.SetFloat("_PuffMorphSpeed", puffMorphSpeed);
        mat.SetFloat("_FogDensity", volumetricDensity);
        mat.SetFloat("_Absorption", lightAbsorption);
        mat.SetFloat("_MinY", volumeMinY);
        mat.SetFloat("_MaxY", volumeMaxY);

        // Pass exact board exclusion bounds & volume bounds
        mat.SetVector("_BoardHalfSize", new Vector4(boardHalfSize.x, boardHalfSize.y, 0f, 0f));
        mat.SetVector("_VolumeMin", new Vector4(volumeCenter.x - volumeSize.x * 0.5f, volumeMinY, volumeCenter.z - volumeSize.z * 0.5f, 0f));
        mat.SetVector("_VolumeMax", new Vector4(volumeCenter.x + volumeSize.x * 0.5f, volumeMaxY, volumeCenter.z + volumeSize.z * 0.5f, 0f));
        mat.SetFloat("_InnerFadeWidth", innerBaseFadeWidth);

        mat.SetVector("_WindDrift3D", new Vector4(windDrift.x, windDrift.y, windDrift.z, 0f));

        mr.material = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        activeMaterials.Add(mat);
    }

    public void UpdateBoardBounds(float boardWidth, float boardDepth)
    {
        InitializeFog();
    }

    private void ClearFogObjects()
    {
        foreach (var obj in activeFogObjects)
        {
            if (obj != null) Destroy(obj);
        }
        activeFogObjects.Clear();

        foreach (var mat in activeMaterials)
        {
            if (mat != null) Destroy(mat);
        }
        activeMaterials.Clear();
    }

    private void OnDestroy()
    {
        ClearFogObjects();
    }
}
