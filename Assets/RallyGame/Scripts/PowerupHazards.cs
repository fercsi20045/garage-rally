using UnityEngine;

// Pályára lerakható 3D fegyverek/csapdák:
// - MushroomTrap: Varázsgomba (10mp fordított képernyő + lebegő hallucinációk)
// - JointTrap: Füstös cigi (10mp sűrű füstfelhő a képernyőn)
public class MushroomTrap : MonoBehaviour
{
    CarPowerups owner;
    float graceTimer = 0.90f;
    float lifeTimer = 50f;
    SphereCollider trig;
    Transform capVisual;
    Vector3 basePos;
    float phase;

    static Material stemMat, capRedMat, spotMat, glowRingMat;

    public static MushroomTrap Spawn(Vector3 groundPos, CarPowerups ownerCar)
    {
        EnsureMaterials();
        var root = new GameObject("MagicMushroomTrap");
        root.transform.position = groundPos;

        var vis = new GameObject("Visual").transform;
        vis.SetParent(root.transform, false);

        Part(PrimitiveType.Cylinder, vis, new Vector3(0f, 0.34f, 0f), new Vector3(0.32f, 0.34f, 0.32f), stemMat);
        Part(PrimitiveType.Cylinder, vis, new Vector3(0f, 0.44f, 0f), new Vector3(0.42f, 0.05f, 0.42f), spotMat);
        Part(PrimitiveType.Sphere, vis, new Vector3(0f, 0.68f, 0f), new Vector3(1.18f, 0.62f, 1.18f), capRedMat);

        // Jellegzetes fehér/világító varázspöttyök a kalapon
        Vector3[] spots =
        {
            new Vector3(0f, 0.96f, 0f), new Vector3(0.38f, 0.80f, 0.16f), new Vector3(-0.36f, 0.80f, -0.18f),
            new Vector3(0.18f, 0.80f, -0.38f), new Vector3(-0.20f, 0.80f, 0.36f),
            new Vector3(0.46f, 0.68f, -0.22f), new Vector3(-0.46f, 0.68f, 0.22f),
        };
        foreach (var sp in spots)
            Part(PrimitiveType.Sphere, vis, sp, new Vector3(0.22f, 0.16f, 0.22f), spotMat);

        // Lila-cián varázsaura gyűrű a talajon, hogy jól látszódjon az aszfalton
        Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.45f, 0.02f, 1.45f), glowRingMat);

        var trap = root.AddComponent<MushroomTrap>();
        trap.owner = ownerCar;
        trap.capVisual = vis;
        trap.basePos = groundPos;
        trap.trig = root.AddComponent<SphereCollider>();
        trap.trig.isTrigger = true;
        trap.trig.radius = 1.35f;
        trap.trig.center = new Vector3(0f, 0.5f, 0f);
        return trap;
    }

    static void EnsureMaterials()
    {
        if (stemMat != null) return;
        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Resources.Load<Material>("ShaderRefs/StylizedPropMat")?.shader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

        stemMat = new Material(lit) { color = new Color(0.95f, 0.90f, 0.78f) };
        if (stemMat.HasProperty("_BaseColor")) stemMat.SetColor("_BaseColor", new Color(0.95f, 0.90f, 0.78f));

        capRedMat = new Material(lit) { color = new Color(0.92f, 0.10f, 0.42f) };
        if (capRedMat.HasProperty("_BaseColor")) capRedMat.SetColor("_BaseColor", new Color(0.92f, 0.10f, 0.42f));

        spotMat = new Material(unlit) { color = new Color(1.0f, 0.98f, 0.85f) };
        if (spotMat.HasProperty("_BaseColor")) spotMat.SetColor("_BaseColor", new Color(1.0f, 0.98f, 0.85f));

        glowRingMat = new Material(unlit) { color = new Color(0.84f, 0.20f, 1.0f) };
        if (glowRingMat.HasProperty("_BaseColor")) glowRingMat.SetColor("_BaseColor", new Color(0.84f, 0.20f, 1.0f));
    }

    static GameObject Part(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var col = g.GetComponent<Collider>();
        if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (graceTimer > 0f) graceTimer -= dt;
        lifeTimer -= dt;
        if (lifeTimer <= 0f) { Destroy(gameObject); return; }

        phase += dt;
        if (capVisual != null)
        {
            capVisual.localPosition = new Vector3(0f, Mathf.Sin(phase * 4.5f) * 0.08f, 0f);
            capVisual.localRotation = Quaternion.Euler(0f, phase * 95f, Mathf.Sin(phase * 3.2f) * 6f);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var pu = other.GetComponentInParent<CarPowerups>();
        if (pu == null)
        {
            var rc = other.GetComponentInParent<RaceCar>();
            if (rc == null) return;
            pu = rc.gameObject.AddComponent<CarPowerups>();
        }
        if (graceTimer > 0f && pu == owner) return;

        pu.ApplyMagicMushroom(10.0f);
        Destroy(gameObject);
    }
}

public class JointTrap : MonoBehaviour
{
    CarPowerups owner;
    float graceTimer = 0.90f;
    float lifeTimer = 50f;
    Transform jointVis;
    float phase;

    static Material paperMat, filterMat, emberMat, glowRingMat, smokeMat;

    public static JointTrap Spawn(Vector3 groundPos, CarPowerups ownerCar)
    {
        EnsureMaterials();
        var root = new GameObject("SmokeJointTrap");
        root.transform.position = groundPos;

        var vis = new GameObject("Visual").transform;
        vis.SetParent(root.transform, false);
        vis.localPosition = new Vector3(0f, 0.36f, 0f);

        // Kúp alakú tekert "cigi / joint" + barna szűrő + izzó parázs hegy
        Vector3[] conePts = { new Vector3(-0.62f, -0.06f, 0f), new Vector3(0f, 0.04f, 0f), new Vector3(0.62f, 0.14f, 0f) };
        var bodyMesh = ProceduralCarMesh.BuildTubeChain("JointConeMesh", conePts, new[] { 0.07f, 0.11f, 0.145f }, new[] { 0.07f, 0.11f, 0.145f }, 12);
        var coneGo = new GameObject("JointCone");
        coneGo.transform.SetParent(vis, false);
        coneGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
        coneGo.AddComponent<MeshRenderer>().sharedMaterial = paperMat;

        var filter = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var colF = filter.GetComponent<Collider>();
        if (colF != null) { if (Application.isPlaying) Destroy(colF); else DestroyImmediate(colF); }
        filter.transform.SetParent(vis, false);
        filter.transform.localPosition = new Vector3(-0.70f, -0.07f, 0f);
        filter.transform.localRotation = Quaternion.Euler(0f, 0f, -81f);
        filter.transform.localScale = new Vector3(0.14f, 0.14f, 0.14f);
        filter.GetComponent<MeshRenderer>().sharedMaterial = filterMat;

        var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var colE = ember.GetComponent<Collider>();
        if (colE != null) { if (Application.isPlaying) Destroy(colE); else DestroyImmediate(colE); }
        ember.transform.SetParent(vis, false);
        ember.transform.localPosition = new Vector3(0.65f, 0.145f, 0f);
        ember.transform.localScale = new Vector3(0.24f, 0.24f, 0.24f);
        ember.GetComponent<MeshRenderer>().sharedMaterial = emberMat;

        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var colR = ring.GetComponent<Collider>();
        if (colR != null) { if (Application.isPlaying) Destroy(colR); else DestroyImmediate(colR); }
        ring.transform.SetParent(root.transform, false);
        ring.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        ring.transform.localScale = new Vector3(1.55f, 0.02f, 1.55f);
        ring.GetComponent<MeshRenderer>().sharedMaterial = glowRingMat;

        // Szálló füstcsóva a cigi végéből
        var psGo = new GameObject("JointSmokePlume");
        psGo.transform.SetParent(ember.transform, false);
        var ps = psGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startSpeed = 1.6f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 1.35f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
        main.startColor = new Color(0.88f, 0.90f, 0.92f, 0.55f);
        var em = ps.emission; em.rateOverTime = 16f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.12f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(0.85f, 0.86f, 0.88f), 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;
        var rend = psGo.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = smokeMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();

        var trap = root.AddComponent<JointTrap>();
        trap.owner = ownerCar;
        trap.jointVis = vis;
        var sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 1.40f;
        sc.center = new Vector3(0f, 0.45f, 0f);
        return trap;
    }

    static void EnsureMaterials()
    {
        if (paperMat != null) return;
        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Resources.Load<Material>("ShaderRefs/StylizedPropMat")?.shader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

        paperMat = new Material(lit) { color = new Color(0.92f, 0.88f, 0.78f) };
        if (paperMat.HasProperty("_BaseColor")) paperMat.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.78f));

        filterMat = new Material(lit) { color = new Color(0.46f, 0.30f, 0.16f) };
        if (filterMat.HasProperty("_BaseColor")) filterMat.SetColor("_BaseColor", new Color(0.46f, 0.30f, 0.16f));

        emberMat = new Material(unlit) { color = new Color(1.0f, 0.36f, 0.05f) };
        if (emberMat.HasProperty("_BaseColor")) emberMat.SetColor("_BaseColor", new Color(1.0f, 0.36f, 0.05f));

        glowRingMat = new Material(unlit) { color = new Color(0.28f, 0.86f, 0.38f) };
        if (glowRingMat.HasProperty("_BaseColor")) glowRingMat.SetColor("_BaseColor", new Color(0.28f, 0.86f, 0.38f));

        Shader sp = Shader.Find("Sprites/Default") ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader ?? unlit;
        smokeMat = new Material(sp) { mainTexture = ProceduralTextures.SmokeCloud(), color = new Color(0.9f, 0.92f, 0.94f, 0.65f) };
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (graceTimer > 0f) graceTimer -= dt;
        lifeTimer -= dt;
        if (lifeTimer <= 0f) { Destroy(gameObject); return; }

        phase += dt;
        if (jointVis)
            jointVis.localRotation = Quaternion.Euler(0f, phase * 75f, Mathf.Sin(phase * 3f) * 6f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var pu = other.GetComponentInParent<CarPowerups>();
        if (pu == null)
        {
            var rc = other.GetComponentInParent<RaceCar>();
            if (rc == null) return;
            pu = rc.gameObject.AddComponent<CarPowerups>();
        }
        if (graceTimer > 0f && pu == owner) return;

        pu.ApplySmokeJoint(10.0f);
        Destroy(gameObject);
    }
}
