using UnityEngine;

/// <summary>
/// Upgraded URP Hazard Surfaces & Procedural 3D Tile Effect Animations for Pathkeeper.
/// Gives every single hazard type (Spike, Burn, Poison, Freeze, Slow, Bleed, Curse, Static, Pitfall)
/// a distinct, lightweight, live animated 3D effect that scales visually with upgrade tier (Lv1-Lv3).
/// </summary>
public sealed class TeaserHazardVisuals : MonoBehaviour
{
    private static Material surfaceMat;
    private static Material metalMat;
    private static Material arcMat;
    private static Material particleSoftMat;
    private static Material arrowMat;
    private static Material iceMat;
    private static Material curseRingMat;
    private static Material bleedBladeMat;
    private static Material slowRingMat;
    private static Material pitRimMat;
    private static Mesh spikeMesh;
    private static Mesh ringMesh;

    private Renderer target;
    private GameObject effects;
    private LineRenderer[] arcs;
    private Vector3[][] arcPoints;
    private Transform[] animatedParts;

    private float nextArcTime;
    private float revealTime;
    private float phaseOffset;
    private int currentTier = 1;
    private TileProperty.TileType currentType = TileProperty.TileType.Normal;

    public void Apply(TileProperty.TileType type, int tier)
    {
        if (!target) target = GetComponent<Renderer>();
        if (effects)
        {
            effects.SetActive(false);
            Destroy(effects);
            effects = null;
        }

        arcs = null;
        arcPoints = null;
        animatedParts = null;
        currentType = type;
        currentTier = Mathf.Clamp(tier, 1, 3);
        revealTime = Time.time;
        phaseOffset = Mathf.Abs(transform.position.x * 1.73f + transform.position.z * 2.41f);

        if (!target) return;

        TileBlock block = GetComponent<TileBlock>();
        bool wall = block && block.isImmutable;

        if (!surfaceMat)
        {
            Shader shader = Resources.Load<Shader>("TeaserTileSurface");
            if (!shader) return;
            surfaceMat = new Material(shader);
        }

        target.sharedMaterial = surfaceMat;

        Transform arrow = transform.Find("Arrow");
        if (!arrow) arrow = transform.Find("Triangle");
        if (arrow)
        {
            Renderer marker = arrow.GetComponent<Renderer>();
            if (marker)
            {
                if (!arrowMat)
                {
                    arrowMat = CreateUnlitMat(new Color(0.75f, 0.80f, 0.86f, 1f));
                }
                marker.sharedMaterial = arrowMat;
            }
        }

        MaterialPropertyBlock props = new MaterialPropertyBlock();
        target.GetPropertyBlock(props);
        props.SetFloat("_Mode", wall ? 0f : (int)type);
        props.SetFloat("_Wall", wall ? 1f : 0f);
        props.SetFloat("_Seed", Mathf.Abs(transform.position.x * 13.7f + transform.position.z * 9.3f) % 100f);
        props.SetFloat("_Glow", 1.15f + currentTier * 0.28f);
        props.SetColor("_HazardColor", GetGlowColor(type));
        target.SetPropertyBlock(props);

        if (wall || type == TileProperty.TileType.Normal || type == TileProperty.TileType.Upgrade) return;

        effects = new GameObject("HazardEffects");
        effects.transform.SetParent(transform, false);
        // Compensate for tile Y scale (0.35) so 3D props keep crisp proportions
        float yScale = Mathf.Max(0.1f, transform.localScale.y);
        effects.transform.localScale = new Vector3(1f, 1f / yScale, 1f);
        effects.transform.localPosition = new Vector3(0f, 0.502f, 0f);

        switch (type)
        {
            case TileProperty.TileType.Spike:   BuildSpikes(); break;
            case TileProperty.TileType.Burn:    BuildBurn(); break;
            case TileProperty.TileType.Poison:  BuildPoison(); break;
            case TileProperty.TileType.Freeze:  BuildFreeze(); break;
            case TileProperty.TileType.Slow:    BuildSlow(); break;
            case TileProperty.TileType.Bleed:   BuildBleed(); break;
            case TileProperty.TileType.Curse:   BuildCurse(); break;
            case TileProperty.TileType.Static:  BuildStatic(); break;
            case TileProperty.TileType.Pitfall: BuildPitfall(); break;
        }
    }

    // ---------------------------------------------------------
    // 1. SPIKE: Steel base plate + 9 rhythmically thrusting spikes
    // ---------------------------------------------------------
    private void BuildSpikes()
    {
        GameObject plate = CreateCleanCube("SpikePlate", effects.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.84f, 0.02f, 0.84f), GetMetalMat());
        EnsureSpikeMesh();

        animatedParts = new Transform[9];
        int idx = 0;
        for (int x = -1; x <= 1; x++)
        {
            for (int z = -1; z <= 1; z++)
            {
                GameObject spike = new GameObject("RisingSpike");
                spike.transform.SetParent(effects.transform, false);
                spike.transform.localPosition = new Vector3(x * 0.25f, 0.015f, z * 0.25f);
                spike.AddComponent<MeshFilter>().sharedMesh = spikeMesh;
                MeshRenderer mr = spike.AddComponent<MeshRenderer>();
                mr.sharedMaterial = GetMetalMat();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                animatedParts[idx++] = spike.transform;
            }
        }
    }

    // ---------------------------------------------------------
    // 2. BURN: Glowing magma aura + vivid rising flames & hot sparks
    // ---------------------------------------------------------
    private void BuildBurn()
    {
        BuildGroundGlow(new Color(1.0f, 0.38f, 0.05f, 0.55f), 0.92f);

        CreateParticleEmitter(
            "BurnFlames",
            new Color(1.0f, 0.55f, 0.10f, 0.95f),
            new Color(1.0f, 0.18f, 0.02f, 0.0f),
            lifetime: 0.85f,
            speed: 0.55f + currentTier * 0.10f,
            sizeMin: 0.24f,
            sizeMax: 0.44f,
            rate: 14f + currentTier * 5f,
            boxScale: new Vector3(0.66f, 0.02f, 0.66f)
        );

        CreateParticleEmitter(
            "BurnEmbers",
            new Color(1.0f, 0.95f, 0.45f, 1.0f),
            new Color(1.0f, 0.45f, 0.05f, 0.0f),
            lifetime: 1.25f,
            speed: 0.85f,
            sizeMin: 0.06f,
            sizeMax: 0.12f,
            rate: 10f + currentTier * 4f,
            boxScale: new Vector3(0.72f, 0.02f, 0.72f)
        );
    }

    // ---------------------------------------------------------
    // 3. POISON: Glowing toxic pool + swirling vapor mist + rising acid bubbles
    // ---------------------------------------------------------
    private void BuildPoison()
    {
        BuildGroundGlow(new Color(0.28f, 0.95f, 0.10f, 0.42f), 0.90f);

        CreateParticleEmitter(
            "PoisonMist",
            new Color(0.35f, 0.96f, 0.14f, 0.58f),
            new Color(0.14f, 0.62f, 0.05f, 0.0f),
            lifetime: 1.9f,
            speed: 0.22f,
            sizeMin: 0.38f,
            sizeMax: 0.64f,
            rate: 8f + currentTier * 3f,
            boxScale: new Vector3(0.68f, 0.02f, 0.68f)
        );

        CreateParticleEmitter(
            "PoisonBubbles",
            new Color(0.72f, 1.0f, 0.30f, 0.98f),
            new Color(0.30f, 0.90f, 0.10f, 0.0f),
            lifetime: 0.85f,
            speed: 0.34f,
            sizeMin: 0.09f,
            sizeMax: 0.17f,
            rate: 8f + currentTier * 3f,
            boxScale: new Vector3(0.64f, 0.02f, 0.64f)
        );
    }

    // ---------------------------------------------------------
    // 4. FREEZE: Frost aura + floating rotating ice shards + sparkling snow motes
    // ---------------------------------------------------------
    private void BuildFreeze()
    {
        BuildGroundGlow(new Color(0.32f, 0.86f, 1.0f, 0.45f), 0.90f);
        if (!iceMat) iceMat = CreateUnlitMat(new Color(0.65f, 0.95f, 1.0f, 0.92f));

        int crystalCount = 3 + currentTier; // 4 to 6 crystals
        animatedParts = new Transform[crystalCount];
        for (int i = 0; i < crystalCount; i++)
        {
            float angle = (i / (float)crystalCount) * Mathf.PI * 2f;
            float radius = 0.26f;
            GameObject shard = CreateCleanCube(
                "FrostCrystal",
                effects.transform,
                new Vector3(Mathf.Cos(angle) * radius, 0.14f, Mathf.Sin(angle) * radius),
                new Vector3(0.085f, 0.22f, 0.085f),
                iceMat
            );
            shard.transform.localEulerAngles = new Vector3(20f, angle * Mathf.Rad2Deg, 24f);
            animatedParts[i] = shard.transform;
        }

        CreateParticleEmitter(
            "FrostMotes",
            new Color(0.78f, 0.98f, 1.0f, 0.95f),
            new Color(0.40f, 0.85f, 1.0f, 0.0f),
            lifetime: 1.4f,
            speed: 0.20f,
            sizeMin: 0.08f,
            sizeMax: 0.16f,
            rate: 9f + currentTier * 3f,
            boxScale: new Vector3(0.72f, 0.05f, 0.72f)
        );
    }

    // ---------------------------------------------------------
    // 5. SLOW: Concentric pulsing viscous mud/web ripple rings
    // ---------------------------------------------------------
    private void BuildSlow()
    {
        if (!slowRingMat) slowRingMat = CreateUnlitMat(new Color(0.72f, 0.58f, 0.86f, 0.85f));
        EnsureRingMesh();

        animatedParts = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject ring = new GameObject("SlowRipple");
            ring.transform.SetParent(effects.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.015f + i * 0.004f, 0f);
            ring.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            MeshRenderer mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = slowRingMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            animatedParts[i] = ring.transform;
        }
    }

    // ---------------------------------------------------------
    // 6. BLEED: Crimson aura + orbiting jagged steel thorns + blood sparks
    // ---------------------------------------------------------
    private void BuildBleed()
    {
        BuildGroundGlow(new Color(0.90f, 0.06f, 0.10f, 0.45f), 0.88f);
        if (!bleedBladeMat) bleedBladeMat = CreateUnlitMat(new Color(0.96f, 0.10f, 0.15f, 1f));
        EnsureSpikeMesh();
        EnsureRingMesh();

        GameObject spinner = new GameObject("BleedSpinner");
        spinner.transform.SetParent(effects.transform, false);
        spinner.transform.localPosition = new Vector3(0f, 0.03f, 0f);

        // Glowing crimson ring + 4 angled razor thorns pointing outward
        GameObject ring = new GameObject("BleedRing");
        ring.transform.SetParent(spinner.transform, false);
        ring.transform.localScale = Vector3.one * 0.68f;
        ring.AddComponent<MeshFilter>().sharedMesh = ringMesh;
        MeshRenderer rmr = ring.AddComponent<MeshRenderer>();
        rmr.sharedMaterial = bleedBladeMat;
        rmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * Mathf.Deg2Rad;
            GameObject thorn = new GameObject("CrimsonThorn");
            thorn.transform.SetParent(spinner.transform, false);
            thorn.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.24f, 0.01f, Mathf.Sin(a) * 0.24f);
            thorn.transform.localEulerAngles = new Vector3(28f, -i * 90f + 90f, 0f);
            thorn.transform.localScale = new Vector3(1.1f, 0.24f, 1.1f);
            thorn.AddComponent<MeshFilter>().sharedMesh = spikeMesh;
            MeshRenderer tmr = thorn.AddComponent<MeshRenderer>();
            tmr.sharedMaterial = bleedBladeMat;
            tmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        animatedParts = new Transform[] { spinner.transform };

        CreateParticleEmitter(
            "BleedDrops",
            new Color(1.0f, 0.12f, 0.16f, 0.95f),
            new Color(0.55f, 0.02f, 0.06f, 0.0f),
            lifetime: 0.95f,
            speed: 0.34f,
            sizeMin: 0.09f,
            sizeMax: 0.17f,
            rate: 9f + currentTier * 3f,
            boxScale: new Vector3(0.62f, 0.02f, 0.62f)
        );
    }

    // ---------------------------------------------------------
    // 7. CURSE: Violet aura + dual counter-rotating arcane rune rings + void wisps
    // ---------------------------------------------------------
    private void BuildCurse()
    {
        BuildGroundGlow(new Color(0.68f, 0.16f, 1.0f, 0.48f), 0.92f);
        if (!curseRingMat) curseRingMat = CreateUnlitMat(new Color(0.82f, 0.32f, 1.0f, 0.95f));
        EnsureRingMesh();

        GameObject outerRing = new GameObject("CurseOuterRing");
        outerRing.transform.SetParent(effects.transform, false);
        outerRing.transform.localPosition = new Vector3(0f, 0.07f, 0f);
        outerRing.transform.localScale = Vector3.one * 0.86f;
        outerRing.AddComponent<MeshFilter>().sharedMesh = ringMesh;
        MeshRenderer omr = outerRing.AddComponent<MeshRenderer>();
        omr.sharedMaterial = curseRingMat;
        omr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        GameObject innerRing = new GameObject("CurseInnerRing");
        innerRing.transform.SetParent(effects.transform, false);
        innerRing.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        innerRing.transform.localScale = Vector3.one * 0.50f;
        innerRing.AddComponent<MeshFilter>().sharedMesh = ringMesh;
        MeshRenderer imr = innerRing.AddComponent<MeshRenderer>();
        imr.sharedMaterial = curseRingMat;
        imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        animatedParts = new Transform[] { outerRing.transform, innerRing.transform };

        CreateParticleEmitter(
            "CurseWisps",
            new Color(0.82f, 0.28f, 1.0f, 0.85f),
            new Color(0.35f, 0.06f, 0.65f, 0.0f),
            lifetime: 1.6f,
            speed: 0.30f,
            sizeMin: 0.16f,
            sizeMax: 0.32f,
            rate: 8f + currentTier * 3f,
            boxScale: new Vector3(0.64f, 0.04f, 0.64f)
        );
    }

    // ---------------------------------------------------------
    // 8. STATIC: Corner Tesla pins + crackling multi-branch lightning arcs
    // ---------------------------------------------------------
    private void BuildStatic()
    {
        if (!arcMat) arcMat = CreateUnlitMat(new Color(0.55f, 0.88f, 1.0f, 1f));

        // 2 small corner Tesla pylons
        CreateCleanCube("TeslaPinA", effects.transform, new Vector3(-0.34f, 0.08f, -0.34f), new Vector3(0.07f, 0.16f, 0.07f), GetMetalMat());
        CreateCleanCube("TeslaPinB", effects.transform, new Vector3(0.34f, 0.08f, 0.34f), new Vector3(0.07f, 0.16f, 0.07f), GetMetalMat());

        int arcCount = 2 + currentTier; // 3 to 5 arcs
        arcs = new LineRenderer[arcCount];
        arcPoints = new Vector3[arcCount][];
        for (int i = 0; i < arcCount; i++)
        {
            GameObject go = new GameObject("ElectricArc");
            go.transform.SetParent(effects.transform, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 9;
            line.widthMultiplier = 0.018f + currentTier * 0.004f;
            line.sharedMaterial = arcMat;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            arcs[i] = line;
            arcPoints[i] = new Vector3[9];
        }
    }

    // ---------------------------------------------------------
    // 9. PITFALL: Rotating dark abyssal rim + downward void motes
    // ---------------------------------------------------------
    private void BuildPitfall()
    {
        if (!pitRimMat) pitRimMat = CreateUnlitMat(new Color(0.32f, 0.34f, 0.42f, 0.85f));
        EnsureRingMesh();

        GameObject rim = new GameObject("PitfallVortexRim");
        rim.transform.SetParent(effects.transform, false);
        rim.transform.localPosition = new Vector3(0f, 0.015f, 0f);
        rim.transform.localScale = Vector3.one * 0.86f;
        rim.AddComponent<MeshFilter>().sharedMesh = ringMesh;
        MeshRenderer mr = rim.AddComponent<MeshRenderer>();
        mr.sharedMaterial = pitRimMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        animatedParts = new Transform[] { rim.transform };

        CreateParticleEmitter(
            "PitVoidMotes",
            new Color(0.45f, 0.48f, 0.62f, 0.55f),
            new Color(0.05f, 0.05f, 0.08f, 0.0f),
            lifetime: 1.2f,
            speed: -0.18f,
            sizeMin: 0.07f,
            sizeMax: 0.15f,
            rate: 6f,
            boxScale: new Vector3(0.62f, 0.04f, 0.62f)
        );
    }

    // ---------------------------------------------------------
    // LIVE PER-FRAME ANIMATION LOOP
    // ---------------------------------------------------------
    private void Update()
    {
        if (!effects) return;

        float t = Time.time;
        float revealU = Mathf.Clamp01((t - revealTime) / 0.38f);
        float revealEase = revealU * revealU * (3f - 2f * revealU);

        // 1. SPIKE: Smooth rhythmic thrust & retract cycle
        if (currentType == TileProperty.TileType.Spike && animatedParts != null)
        {
            float cycle = Mathf.Repeat((t * (1.25f + currentTier * 0.15f)) + phaseOffset, 2.2f);
            float thrust;
            if (cycle < 0.20f)       thrust = cycle / 0.20f;                    // Fast snap up
            else if (cycle < 0.85f)  thrust = 1.0f;                             // Brief deadly hold
            else if (cycle < 1.35f)  thrust = 1.0f - ((cycle - 0.85f) / 0.50f); // Smooth retract
            else                     thrust = 0.18f;                            // Armed low tip

            float finalH = Mathf.Max(0.05f, thrust * revealEase * (0.28f + currentTier * 0.05f));
            for (int i = 0; i < animatedParts.Length; i++)
            {
                if (!animatedParts[i]) continue;
                animatedParts[i].localScale = new Vector3(1f, finalH, 1f);
            }
        }
        // 2. FREEZE: Bobbing & spinning translucent ice shards
        else if (currentType == TileProperty.TileType.Freeze && animatedParts != null)
        {
            for (int i = 0; i < animatedParts.Length; i++)
            {
                Transform shard = animatedParts[i];
                if (!shard) continue;
                Vector3 pos = shard.localPosition;
                pos.y = 0.12f + Mathf.Sin(t * 2.4f + phaseOffset + i * 1.3f) * 0.045f;
                shard.localPosition = pos;
                shard.Rotate(0f, (42f + currentTier * 15f) * Time.deltaTime, 0f, Space.Self);
            }
        }
        // 3. SLOW: Concentric expanding viscous ripples
        else if (currentType == TileProperty.TileType.Slow && animatedParts != null)
        {
            for (int i = 0; i < animatedParts.Length; i++)
            {
                Transform ring = animatedParts[i];
                if (!ring) continue;
                float u = Mathf.Repeat(t * 0.55f + phaseOffset * 0.3f + i * 0.5f, 1.0f);
                float scale = Mathf.Lerp(0.22f, 0.88f, u) * revealEase;
                ring.localScale = new Vector3(scale, 1f, scale);
            }
        }
        // 4. BLEED: Spinning razor cross-blades
        else if (currentType == TileProperty.TileType.Bleed && animatedParts != null && animatedParts.Length > 0 && animatedParts[0])
        {
            float spinSpeed = 125f + currentTier * 45f;
            animatedParts[0].Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
            float pulse = (0.92f + 0.08f * Mathf.Sin(t * 5f + phaseOffset)) * revealEase;
            animatedParts[0].localScale = Vector3.one * pulse;
        }
        // 5. CURSE: Dual counter-rotating arcane rune rings
        else if (currentType == TileProperty.TileType.Curse && animatedParts != null && animatedParts.Length >= 2)
        {
            if (animatedParts[0])
            {
                animatedParts[0].Rotate(0f, (38f + currentTier * 14f) * Time.deltaTime, 0f, Space.Self);
                Vector3 p = animatedParts[0].localPosition;
                p.y = 0.07f + Mathf.Sin(t * 2.2f + phaseOffset) * 0.025f;
                animatedParts[0].localPosition = p;
            }
            if (animatedParts[1])
            {
                animatedParts[1].Rotate(0f, -(62f + currentTier * 18f) * Time.deltaTime, 0f, Space.Self);
                Vector3 p2 = animatedParts[1].localPosition;
                p2.y = 0.12f + Mathf.Cos(t * 2.8f + phaseOffset) * 0.03f;
                animatedParts[1].localPosition = p2;
            }
        }
        // 6. PITFALL: Slow ominous vortex rotation
        else if (currentType == TileProperty.TileType.Pitfall && animatedParts != null && animatedParts.Length > 0 && animatedParts[0])
        {
            Transform rim = animatedParts[0];
            rim.Rotate(0f, -24f * Time.deltaTime, 0f, Space.Self);
            float breathe = 0.84f + 0.04f * Mathf.Sin(t * 1.8f + phaseOffset);
            rim.localScale = new Vector3(breathe, 1f, breathe);
        }

        // 7. STATIC: Crackling lightning arcs
        if (arcs != null && arcPoints != null && t >= nextArcTime)
        {
            nextArcTime = t + 0.075f;
            for (int i = 0; i < arcs.Length; i++)
            {
                if (!arcs[i] || i >= arcPoints.Length || arcPoints[i] == null) continue;
                Vector3[] pts = arcPoints[i];
                for (int j = 0; j < pts.Length; j++)
                {
                    float frac = j / (float)(pts.Length - 1);
                    float x = Mathf.Lerp(-0.34f, 0.34f, frac);
                    float z = Mathf.Lerp(-0.34f, 0.34f, frac);
                    float jitter = (j == 0 || j == pts.Length - 1) ? 0f : 0.14f;
                    pts[j] = new Vector3(
                        x + Random.Range(-jitter, jitter),
                        0.12f + Random.Range(0f, 0.06f),
                        z + Random.Range(-jitter, jitter)
                    );
                }
                arcs[i].SetPositions(pts);
                arcs[i].enabled = Random.value > 0.18f;
            }
        }
    }

    // ---------------------------------------------------------
    // HELPERS & PROCEDURAL MESHES / MATERIALS
    // ---------------------------------------------------------
    private void BuildGroundGlow(Color tint, float size)
    {
        EnsureSoftParticleMat();
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "GroundGlowAura";
        quad.transform.SetParent(effects.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0.008f, 0f);
        quad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(size, size, 1f);

        Collider c = quad.GetComponent<Collider>();
        if (c != null) Destroy(c);

        Renderer r = quad.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = particleSoftMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", tint);
            mpb.SetColor("_Color", tint);
            r.SetPropertyBlock(mpb);
        }
    }

    private void CreateParticleEmitter(string name, Color startColor, Color endColor, float lifetime, float speed, float sizeMin, float sizeMax, float rate, Vector3 boxScale)
    {
        EnsureSoftParticleMat();
        GameObject go = new GameObject(name);
        go.transform.SetParent(effects.transform, false);
        go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        go.transform.localEulerAngles = new Vector3(-90f, 0f, 0f); // Emit upward (+Y in world)

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = startColor;
        main.maxParticles = 36;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxScale;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(startColor, 0f), new GradientColorKey(endColor, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(startColor.a, 0.18f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = grad;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.30f, 1.0f), new Keyframe(1f, 0.15f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = particleSoftMat;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    private static GameObject CreateCleanCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;

        Collider c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);

        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go;
    }

    private static Material CreateUnlitMat(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Unlit");
        if (!s) s = Shader.Find("Unlit/Color");
        if (!s) s = Shader.Find("Standard");
        Material m = new Material(s);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
    }

    private static Material GetMetalMat()
    {
        if (!metalMat)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (!s) s = Shader.Find("Standard");
            metalMat = new Material(s);
            metalMat.SetColor("_BaseColor", new Color(0.62f, 0.68f, 0.76f));
            if (metalMat.HasProperty("_Metallic")) metalMat.SetFloat("_Metallic", 0.85f);
            if (metalMat.HasProperty("_Smoothness")) metalMat.SetFloat("_Smoothness", 0.72f);
        }
        return metalMat;
    }

    private static void EnsureSoftParticleMat()
    {
        if (particleSoftMat != null) return;
        Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[4096];
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float r = new Vector2((x - 31.5f) / 31.5f, (y - 31.5f) / 31.5f).magnitude;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - r), 2.1f);
                pixels[y * 64 + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        Shader s = Shader.Find("Sprites/Default");
        if (!s) s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!s) s = Shader.Find("Particles/Standard Unlit");
        particleSoftMat = new Material(s);
        if (particleSoftMat.HasProperty("_MainTex")) particleSoftMat.SetTexture("_MainTex", tex);
        if (particleSoftMat.HasProperty("_BaseMap")) particleSoftMat.SetTexture("_BaseMap", tex);
        if (particleSoftMat.HasProperty("_Surface")) particleSoftMat.SetFloat("_Surface", 1f);
        if (particleSoftMat.HasProperty("_Blend")) particleSoftMat.SetFloat("_Blend", 2f); // Additive glow
        if (particleSoftMat.HasProperty("_SrcBlend")) particleSoftMat.SetFloat("_SrcBlend", 5f);
        if (particleSoftMat.HasProperty("_DstBlend")) particleSoftMat.SetFloat("_DstBlend", 1f);
        if (particleSoftMat.HasProperty("_ZWrite")) particleSoftMat.SetFloat("_ZWrite", 0f);
        particleSoftMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        particleSoftMat.renderQueue = 3050;
    }

    private static void EnsureSpikeMesh()
    {
        if (spikeMesh != null) return;
        spikeMesh = new Mesh();
        Vector3[] vertices = new Vector3[24];
        int[] triangles = new int[24];
        for (int j = 0; j < 8; j++)
        {
            float a = j * Mathf.PI / 4f;
            float b = (j + 1) * Mathf.PI / 4f;
            vertices[j * 3] = new Vector3(Mathf.Cos(a) * 0.065f, 0f, Mathf.Sin(a) * 0.065f);
            vertices[j * 3 + 1] = Vector3.up * 0.95f;
            vertices[j * 3 + 2] = new Vector3(Mathf.Cos(b) * 0.065f, 0f, Mathf.Sin(b) * 0.065f);
            triangles[j * 3] = j * 3;
            triangles[j * 3 + 1] = j * 3 + 1;
            triangles[j * 3 + 2] = j * 3 + 2;
        }
        spikeMesh.vertices = vertices;
        spikeMesh.triangles = triangles;
        spikeMesh.RecalculateNormals();
    }

    private static void EnsureRingMesh()
    {
        if (ringMesh != null) return;
        ringMesh = new Mesh();
        int segs = 24;
        float innerR = 0.36f;
        float outerR = 0.44f;
        Vector3[] verts = new Vector3[segs * 2];
        int[] tris = new int[segs * 6];

        for (int i = 0; i < segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float ca = Mathf.Cos(a);
            float sa = Mathf.Sin(a);
            verts[i * 2] = new Vector3(ca * innerR, 0f, sa * innerR);
            verts[i * 2 + 1] = new Vector3(ca * outerR, 0f, sa * outerR);

            int next = (i + 1) % segs;
            int t = i * 6;
            tris[t]     = i * 2;
            tris[t + 1] = next * 2 + 1;
            tris[t + 2] = i * 2 + 1;
            tris[t + 3] = i * 2;
            tris[t + 4] = next * 2;
            tris[t + 5] = next * 2 + 1;
        }

        ringMesh.vertices = verts;
        ringMesh.triangles = tris;
        ringMesh.RecalculateNormals();
    }

    private static Color GetGlowColor(TileProperty.TileType t)
    {
        switch (t)
        {
            case TileProperty.TileType.Burn:    return new Color(1.0f, 0.32f, 0.04f);
            case TileProperty.TileType.Freeze:  return new Color(0.28f, 0.80f, 1.0f);
            case TileProperty.TileType.Poison:  return new Color(0.30f, 0.90f, 0.08f);
            case TileProperty.TileType.Static:  return new Color(0.45f, 0.78f, 1.0f);
            case TileProperty.TileType.Curse:   return new Color(0.65f, 0.16f, 0.95f);
            case TileProperty.TileType.Bleed:   return new Color(0.88f, 0.06f, 0.09f);
            case TileProperty.TileType.Slow:    return new Color(0.62f, 0.50f, 0.75f);
            default:                            return new Color(0.35f, 0.85f, 0.55f);
        }
    }
}
