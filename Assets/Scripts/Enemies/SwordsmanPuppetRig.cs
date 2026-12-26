using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full 2D Hierarchical Puppet Rig for Pathkeeper Adventurer Enemies.
/// Supports:
/// - Swordsman (Red-Jacket Adventurer with Broadsword — Resources/AdventurerRigs/Swordsman/)
/// - Tanker    (Blue-Armored Shield Knight — Resources/SwordsmanRig/)
/// - Rogue     (Purple Hooded Masked Assassin — Resources/AdventurerRigs/Rogue/)
/// - Priest    (Blonde Cleric with Cross Staff — Resources/AdventurerRigs/Priest/)
/// Drives procedural Walking, Idle Breathing, Hit-Flinch Damage, and Death Collapse animations.
/// </summary>
public class SwordsmanPuppetRig : MonoBehaviour
{
    public bool isWalking = true;
    public float walkSpeedMultiplier = 1.0f;
    public Enemy.EnemyClass rigClass = Enemy.EnemyClass.Swordsman;

    // Rig Hierarchy Joints
    private Transform hipRoot;
    private Transform torsoJoint;
    private Transform headJoint;       // Optional (null for combined HeadTorso rigs like Rogue)
    private Transform frontLegJoint;
    private Transform backLegJoint;
    private Transform frontArmJoint;   // SwordArm (Swordsman), ShieldArm (Tanker), FrontArm (Rogue)
    private Transform backArmJoint;    // BackArm (Swordsman/Rogue), SwordArm (Tanker)
    private Transform shieldTransform; // Tanker tower shield only

    private readonly List<SpriteRenderer> allRenderers = new List<SpriteRenderer>();

    // Cached Sprites per Class
    private static bool spritesLoaded = false;
    private static Sprite sprSoftShadow;

    // Tanker (Blue Shield Knight)
    private static Sprite sprTankHead, sprTankTorso, sprTankFrontLeg, sprTankBackLeg, sprTankSwordArm, sprTankShieldArm, sprTankShield;

    // Swordsman (Red-Jacket Adventurer)
    private static Sprite sprSwHead, sprSwTorso, sprSwFrontLeg, sprSwBackLeg, sprSwFrontSwordArm, sprSwBackArm;

    // Rogue (Purple Hooded Assassin)
    private static Sprite sprRogHeadTorso, sprRogFrontLeg, sprRogBackLeg, sprRogFrontArm, sprRogBackArm;

    // Priest (Blonde Cleric with Cross Staff)
    private static Sprite sprPrHead, sprPrTorso, sprPrFrontLeg, sprPrBackLeg, sprPrBackStaffArm;

    public static bool HasPuppetRig(Enemy.EnemyClass cls)
    {
        return cls == Enemy.EnemyClass.Swordsman ||
               cls == Enemy.EnemyClass.Tanker ||
               cls == Enemy.EnemyClass.Rogue ||
               cls == Enemy.EnemyClass.Priest;
    }

    /// <summary>
    /// Creates a soft, feathered translucent oval ground shadow (replaces opaque black PrimitiveType.Quad).
    /// </summary>
    public static GameObject CreateSoftOvalShadow(Transform parent, float width = 0.68f, float depth = 0.36f)
    {
        if (sprSoftShadow == null)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 1.8f) * 0.48f;
                    pixels[y * size + x] = new Color(0f, 0f, 0f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            sprSoftShadow = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        GameObject shadow = new GameObject("SoftOvalShadow");
        shadow.transform.SetParent(parent, false);
        shadow.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        shadow.transform.localScale = new Vector3(width, depth, 1f);

        SpriteRenderer sr = shadow.AddComponent<SpriteRenderer>();
        sr.sprite = sprSoftShadow;
        sr.sortingOrder = 1;
        return shadow;
    }

    // Animation State
    private float walkCycle = 0f;
    private float idlePhase = 0f;
    private float damageAnimTimer = 0f;
    private const float DAMAGE_ANIM_DURATION = 0.28f;
    private bool isDead = false;
    private float deathTimer = 0f;
    private Vector3 lastWorldPos;
    private bool hasLastPos = false;
    private float facingSign = 1f; // +1 = facing right, -1 = facing left
    private Color baseTint = Color.white;
    private float baseHipY = 0.65f;

    private Enemy linkedEnemy;

    public static SwordsmanPuppetRig AttachTo(GameObject parent, Enemy.EnemyClass cls, bool walking, bool addBillboard = false, Color? tint = null)
    {
        GameObject rigObj = new GameObject($"{cls}PuppetRig");
        rigObj.transform.SetParent(parent.transform, false);
        rigObj.transform.localPosition = new Vector3(0f, 0.04f, 0f);

        float classScale = cls == Enemy.EnemyClass.Tanker ? 0.96f
                         : cls == Enemy.EnemyClass.Rogue  ? 0.88f
                         : 0.92f;
        rigObj.transform.localScale = Vector3.one * classScale;

        if (addBillboard)
        {
            rigObj.AddComponent<Billboard>();
        }

        SwordsmanPuppetRig rig = rigObj.AddComponent<SwordsmanPuppetRig>();
        rig.rigClass = cls;
        rig.isWalking = walking;
        rig.baseTint = tint ?? Color.white;
        rig.BuildRig();
        return rig;
    }

    // Backwards-compatible overload
    public static SwordsmanPuppetRig AttachTo(GameObject parent, bool walking, bool addBillboard = false, Color? tint = null)
    {
        return AttachTo(parent, Enemy.EnemyClass.Swordsman, walking, addBillboard, tint);
    }

    private void Awake()
    {
        idlePhase = Random.Range(0f, Mathf.PI * 2f);
        walkCycle = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Start()
    {
        linkedEnemy = GetComponentInParent<Enemy>();
        lastWorldPos = transform.position;
        hasLastPos = true;
    }

    public void BuildRig()
    {
        EnsureSpritesLoaded();

        baseHipY = rigClass == Enemy.EnemyClass.Rogue ? 0.68f : 0.65f;

        hipRoot = new GameObject("HipRoot").transform;
        hipRoot.SetParent(transform, false);
        hipRoot.localPosition = new Vector3(0f, baseHipY, 0f);

        if (rigClass == Enemy.EnemyClass.Tanker)
        {
            BuildTankerRig();
        }
        else if (rigClass == Enemy.EnemyClass.Rogue)
        {
            BuildRogueRig();
        }
        else if (rigClass == Enemy.EnemyClass.Priest)
        {
            BuildPriestRig();
        }
        else
        {
            BuildSwordsmanRig();
        }
    }

    private void BuildTankerRig()
    {
        // Blue-Armored Shield Knight
        backLegJoint   = CreatePart("BackLeg",   hipRoot, sprTankBackLeg,   new Vector3( 0.06f, 0.02f, 0f),  7);
        frontLegJoint  = CreatePart("FrontLeg",  hipRoot, sprTankFrontLeg,  new Vector3(-0.06f, 0.02f, 0f),  9);
        torsoJoint     = CreatePart("Torso",     hipRoot, sprTankTorso,     new Vector3( 0.00f, 0.00f, 0f), 10);
        backArmJoint   = CreatePart("SwordArm",  torsoJoint, sprTankSwordArm,  new Vector3( 0.14f, 0.35f, 0f),  6);
        headJoint      = CreatePart("Head",      torsoJoint, sprTankHead,      new Vector3( 0.00f, 0.44f, 0f), 14);
        frontArmJoint  = CreatePart("ShieldArm", torsoJoint, sprTankShieldArm, new Vector3(-0.16f, 0.34f, 0f), 12);
        shieldTransform = CreatePart("Shield",   frontArmJoint, sprTankShield, new Vector3(-0.08f, -0.35f, 0f), 16);
        shieldTransform.localScale = Vector3.one * 0.88f;
    }

    private void BuildSwordsmanRig()
    {
        // Red-Jacket Adventurer with Broadsword
        backLegJoint   = CreatePart("BackLeg",       hipRoot, sprSwBackLeg,       new Vector3( 0.07f, 0.03f, 0f),  7);
        frontLegJoint  = CreatePart("FrontLeg",      hipRoot, sprSwFrontLeg,      new Vector3(-0.07f, 0.03f, 0f),  9);
        torsoJoint     = CreatePart("Torso",         hipRoot, sprSwTorso,         new Vector3( 0.00f, 0.00f, 0f), 10);
        backArmJoint   = CreatePart("BackArm",       torsoJoint, sprSwBackArm,       new Vector3( 0.12f, 0.44f, 0f),  6);
        headJoint      = CreatePart("Head",          torsoJoint, sprSwHead,          new Vector3(-0.01f, 0.50f, 0f), 14);
        frontArmJoint  = CreatePart("FrontSwordArm", torsoJoint, sprSwFrontSwordArm, new Vector3(-0.13f, 0.44f, 0f), 12);
    }

    private void BuildRogueRig()
    {
        // Purple Hooded Masked Assassin (combined HeadTorso)
        backLegJoint   = CreatePart("BackLeg",   hipRoot, sprRogBackLeg,   new Vector3( 0.07f, 0.03f, 0f),  7);
        frontLegJoint  = CreatePart("FrontLeg",  hipRoot, sprRogFrontLeg,  new Vector3(-0.07f, 0.03f, 0f),  9);
        torsoJoint     = CreatePart("HeadTorso", hipRoot, sprRogHeadTorso, new Vector3( 0.00f, 0.00f, 0f), 10);
        backArmJoint   = CreatePart("BackArm",   torsoJoint, sprRogBackArm,  new Vector3( 0.13f, 0.45f, 0f),  6);
        frontArmJoint  = CreatePart("FrontArm",  torsoJoint, sprRogFrontArm, new Vector3(-0.14f, 0.44f, 0f), 12);
        headJoint      = null;
    }

    private void BuildPriestRig()
    {
        // Blonde Cleric with White & Gold Robe + Cross Staff
        backLegJoint   = CreatePart("BackLeg",      hipRoot, sprPrBackLeg,      new Vector3( 0.08f, 0.06f, 0f),  7);
        frontLegJoint  = CreatePart("FrontLeg",     hipRoot, sprPrFrontLeg,     new Vector3(-0.07f, 0.06f, 0f),  9);
        torsoJoint     = CreatePart("Torso",        hipRoot, sprPrTorso,        new Vector3( 0.00f, 0.00f, 0f), 10);
        backArmJoint   = CreatePart("BackStaffArm", torsoJoint, sprPrBackStaffArm, new Vector3( 0.12f, 0.46f, 0f),  6);
        headJoint      = CreatePart("Head",         torsoJoint, sprPrHead,         new Vector3( 0.01f, 0.50f, 0f), 14);
        frontArmJoint  = null;
    }

    public void PlayDamageAnimation()
    {
        if (isDead) return;
        damageAnimTimer = DAMAGE_ANIM_DURATION;
    }

    public void PlayDeathAnimation()
    {
        isDead = true;
        deathTimer = 0f;
    }

    public void SetTint(Color tint)
    {
        baseTint = tint;
    }

    private void Update()
    {
        if (hipRoot == null) return;

        float dt = Time.deltaTime;

        // 1. Death Collapse Animation
        if (isDead)
        {
            deathTimer += dt;
            float u = Mathf.Clamp01(deathTimer / 0.42f);
            float ease = u * u;
            hipRoot.localPosition = new Vector3(-0.18f * ease * facingSign, Mathf.Lerp(baseHipY, 0.14f, ease), 0f);
            hipRoot.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, 82f * facingSign, ease));

            Color fade = new Color(0.5f, 0.25f, 0.25f, 1f - u);
            ApplyRendererColor(fade);
            return;
        }

        // 2. Auto-detect horizontal walking direction & actual speed from parent Enemy
        float effectiveSpeed = walkSpeedMultiplier;
        bool currentlyMoving = isWalking;

        if (linkedEnemy != null)
        {
            if (linkedEnemy.IsFrozen)
            {
                currentlyMoving = false;
            }
            else
            {
                effectiveSpeed = Mathf.Max(0.25f, linkedEnemy.EffectiveSpeedMultiplier);
            }

            if (hasLastPos)
            {
                Vector3 delta = transform.position - lastWorldPos;
                if (Mathf.Abs(delta.x) > 0.002f)
                {
                    facingSign = delta.x >= 0f ? 1f : -1f;
                }
            }
            lastWorldPos = transform.position;
            hasLastPos = true;
        }

        // Flip rig horizontally cleanly to face movement direction
        hipRoot.localScale = new Vector3(facingSign, 1f, 1f);

        // 3. Damage Hit-Flinch Overlay
        float flinch = 0f;
        if (damageAnimTimer > 0f)
        {
            damageAnimTimer = Mathf.Max(0f, damageAnimTimer - dt);
            float norm = damageAnimTimer / DAMAGE_ANIM_DURATION;
            flinch = Mathf.Sin(norm * Mathf.PI * 0.5f);
        }

        // 4. Compute Class-Tailored Joint Pose (Walking vs. Idle Breathing)
        float hipY = baseHipY;
        float hipX = -0.09f * flinch * facingSign;
        float torsoZ = 0f;
        float headZ = 0f;
        float frontLegZ = 0f;
        float backLegZ = 0f;
        float frontArmZ = 0f;
        float backArmZ = 0f;

        if (currentlyMoving)
        {
            float strideFreq = rigClass == Enemy.EnemyClass.Rogue  ? 10.6f
                             : rigClass == Enemy.EnemyClass.Tanker ?  6.8f
                             : 8.2f;
            float legAmp     = rigClass == Enemy.EnemyClass.Rogue  ? 36f
                             : rigClass == Enemy.EnemyClass.Tanker ? 24f
                             : 30f;
            float forwardLean = rigClass == Enemy.EnemyClass.Rogue  ? -10.5f
                              : rigClass == Enemy.EnemyClass.Tanker ?  -4.0f
                              : -6.0f;

            walkCycle += dt * (strideFreq * effectiveSpeed);
            float s = Mathf.Sin(walkCycle);
            float c = Mathf.Cos(walkCycle);

            frontLegZ =  s * legAmp;
            backLegZ  = -s * legAmp;

            float bounceAmp = rigClass == Enemy.EnemyClass.Rogue ? 0.068f : 0.052f;
            hipY = baseHipY + Mathf.Abs(s) * bounceAmp;
            torsoZ = forwardLean + c * 3.0f;
            headZ = Mathf.Sin(walkCycle * 2f - 0.6f) * 3.8f;

            if (rigClass == Enemy.EnemyClass.Tanker)
            {
                // Heavy knight: steady shield arm in front, counter-swinging sword arm in back
                frontArmZ =  2f - s * 9f;
                backArmZ  = -6f + s * 18f;
            }
            else if (rigClass == Enemy.EnemyClass.Rogue)
            {
                // Agile assassin: quick counter-pumping arms
                frontArmZ = -12f - s * 28f;
                backArmZ  = -12f + s * 28f;
            }
            else if (rigClass == Enemy.EnemyClass.Priest)
            {
                // Graceful cleric stride with gentle staff sway
                frontArmZ = 0f;
                backArmZ  = -4f + s * 14f;
            }
            else
            {
                // Red-jacket Swordsman: carries sword forward at the ready, back arm counter-swings
                frontArmZ =  4f - s * 14f;
                backArmZ  = -4f + s * 24f;
            }
        }
        else
        {
            // Calm PvZ-style staging / idle breathing pose
            float t = Time.time;
            float breath = Mathf.Sin(t * 2.4f + idlePhase);

            hipY = baseHipY + breath * 0.015f;
            torsoZ = breath * 1.6f;
            headZ = Mathf.Sin(t * 1.7f + idlePhase) * 2.8f;
            frontArmZ = 2f + Mathf.Cos(t * 1.9f + idlePhase) * 3.0f;
            backArmZ  = -6f + Mathf.Sin(t * 2.1f + idlePhase) * 3.5f;
            frontLegZ = 0f;
            backLegZ = 0f;
        }

        // Apply Damage Recoil Flinch on top of current pose
        if (flinch > 0.001f)
        {
            torsoZ    += 16f * flinch;
            headZ     += 20f * flinch;
            frontArmZ += 22f * flinch;
            backArmZ  -= 24f * flinch;
            hipY      += 0.03f * flinch;
        }

        // Apply all joint transforms
        hipRoot.localPosition = new Vector3(hipX, hipY, 0f);
        if (torsoJoint    != null) torsoJoint.localEulerAngles    = new Vector3(0f, 0f, torsoZ);
        if (headJoint     != null) headJoint.localEulerAngles     = new Vector3(0f, 0f, headZ);
        if (frontLegJoint != null) frontLegJoint.localEulerAngles = new Vector3(0f, 0f, frontLegZ);
        if (backLegJoint  != null) backLegJoint.localEulerAngles  = new Vector3(0f, 0f, backLegZ);
        if (frontArmJoint != null) frontArmJoint.localEulerAngles = new Vector3(0f, 0f, frontArmZ);
        if (backArmJoint  != null) backArmJoint.localEulerAngles  = new Vector3(0f, 0f, backArmZ);

        // Apply damage flash color blended with freeze tint
        Color targetCol = baseTint;
        if (linkedEnemy != null && linkedEnemy.IsFrozen)
        {
            targetCol = new Color(0.55f, 0.88f, 1.0f, 1f);
        }

        if (flinch > 0.001f)
        {
            Color hitColor = new Color(1.0f, 0.28f, 0.26f, 1f);
            targetCol = Color.Lerp(targetCol, hitColor, flinch * 0.88f);
        }

        ApplyRendererColor(targetCol);
    }

    private void ApplyRendererColor(Color c)
    {
        for (int i = 0; i < allRenderers.Count; i++)
        {
            if (allRenderers[i] != null) allRenderers[i].color = c;
        }
    }

    private Transform CreatePart(string name, Transform parent, Sprite sprite, Vector3 localPos, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        sr.color = baseTint;
        allRenderers.Add(sr);

        return go.transform;
    }

    private static void EnsureSpritesLoaded()
    {
        if (spritesLoaded) return;

        // 1. Tanker (Blue-Armored Shield Knight)
        const float tankPpu = 265f;
        sprTankHead      = LoadPartSprite("SwordsmanRig/Head",      new Vector2(0.73f, 0.14f), tankPpu);
        sprTankTorso     = LoadPartSprite("SwordsmanRig/Torso",     new Vector2(0.50f, 0.18f), tankPpu);
        sprTankFrontLeg  = LoadPartSprite("SwordsmanRig/FrontLeg",  new Vector2(0.58f, 0.88f), tankPpu);
        sprTankBackLeg   = LoadPartSprite("SwordsmanRig/BackLeg",   new Vector2(0.38f, 0.88f), tankPpu);
        sprTankSwordArm  = LoadPartSprite("SwordsmanRig/SwordArm",  new Vector2(0.08f, 0.84f), tankPpu);
        sprTankShieldArm = LoadPartSprite("SwordsmanRig/ShieldArm", new Vector2(0.62f, 0.86f), tankPpu);
        sprTankShield    = LoadPartSprite("SwordsmanRig/Shield",    new Vector2(0.50f, 0.50f), tankPpu);

        // 2. Swordsman (Red-Jacket Adventurer with Broadsword)
        const float swPpu = 370f;
        sprSwHead          = LoadPartSprite("AdventurerRigs/Swordsman/Head",          new Vector2(0.51f, 0.12f), swPpu);
        sprSwTorso         = LoadPartSprite("AdventurerRigs/Swordsman/Torso",         new Vector2(0.51f, 0.14f), swPpu);
        sprSwFrontLeg      = LoadPartSprite("AdventurerRigs/Swordsman/FrontLeg",      new Vector2(0.62f, 0.88f), swPpu);
        sprSwBackLeg       = LoadPartSprite("AdventurerRigs/Swordsman/BackLeg",       new Vector2(0.29f, 0.88f), swPpu);
        sprSwFrontSwordArm = LoadPartSprite("AdventurerRigs/Swordsman/FrontSwordArm", new Vector2(0.36f, 0.88f), swPpu);
        sprSwBackArm       = LoadPartSprite("AdventurerRigs/Swordsman/BackArm",       new Vector2(0.23f, 0.88f), swPpu);

        // 3. Rogue (Purple Hooded Masked Assassin)
        const float rogPpu = 375f;
        sprRogHeadTorso = LoadPartSprite("AdventurerRigs/Rogue/HeadTorso", new Vector2(0.65f, 0.12f), rogPpu);
        sprRogFrontLeg  = LoadPartSprite("AdventurerRigs/Rogue/FrontLeg",  new Vector2(0.62f, 0.88f), rogPpu);
        sprRogBackLeg   = LoadPartSprite("AdventurerRigs/Rogue/BackLeg",   new Vector2(0.28f, 0.88f), rogPpu);
        sprRogFrontArm  = LoadPartSprite("AdventurerRigs/Rogue/FrontArm",  new Vector2(0.70f, 0.86f), rogPpu);
        sprRogBackArm   = LoadPartSprite("AdventurerRigs/Rogue/BackArm",   new Vector2(0.35f, 0.86f), rogPpu);

        // 4. Priest (Blonde Cleric with Cross Staff)
        const float prPpu = 345f;
        sprPrHead         = LoadPartSprite("AdventurerRigs/Priest/Head",         new Vector2(0.51f, 0.24f), prPpu);
        sprPrTorso        = LoadPartSprite("AdventurerRigs/Priest/Torso",        new Vector2(0.55f, 0.16f), prPpu);
        sprPrFrontLeg     = LoadPartSprite("AdventurerRigs/Priest/FrontLeg",     new Vector2(0.48f, 0.88f), prPpu);
        sprPrBackLeg      = LoadPartSprite("AdventurerRigs/Priest/BackLeg",      new Vector2(0.32f, 0.88f), prPpu);
        sprPrBackStaffArm = LoadPartSprite("AdventurerRigs/Priest/BackStaffArm", new Vector2(0.09f, 0.66f), prPpu);

        spritesLoaded = true;
    }

    private static Sprite LoadPartSprite(string resourcePath, Vector2 pivot, float ppu)
    {
        Texture2D tex = Resources.Load<Texture2D>(resourcePath);
        if (tex == null) return null;
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu);
    }
}
