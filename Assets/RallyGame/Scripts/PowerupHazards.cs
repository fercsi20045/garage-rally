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
        if (pu.ShieldActive) { Destroy(gameObject); return; }

        pu.ApplySmokeJoint(10.0f);
        Destroy(gameObject);
    }
}

// Pénisz alakú rakéta lövedék (3 db tárgy): egyenesen repül 5 mp-ig a kocsi orra irányában, találatnál 20 HP sebzés!
public class PenisRocketProjectile : MonoBehaviour
{
    CarPowerups owner;
    Vector3 dir;
    float speed = 83.2f; // +30% gyorsabb rakéta!
    float lifeTimer = 5.0f;
    static readonly RaycastHit[] gHits = new RaycastHit[16];

    public static PenisRocketProjectile Spawn(Vector3 muzzlePos, Vector3 forwardDir, CarPowerups ownerCar)
    {
        var root = new GameObject("PenisRocketProjectile");
        Vector3 d = forwardDir; d.y = 0f;
        if (d.sqrMagnitude < 0.001f) d = Vector3.forward;
        d.Normalize();
        root.transform.SetPositionAndRotation(muzzlePos, Quaternion.LookRotation(d, Vector3.up));
        root.transform.localScale = Vector3.one * 2.0f; // 2x nagyobb rakéta!

        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;
        Material skinMat = new Material(lit) { color = new Color(0.99f, 0.72f, 0.74f) };
        Material tipMat = new Material(lit) { color = new Color(0.96f, 0.44f, 0.60f) };
        Material flameMat = new Material(unlit) { color = new Color(1.0f, 0.62f, 0.10f) };
        if (skinMat.HasProperty("_BaseColor")) skinMat.SetColor("_BaseColor", new Color(0.99f, 0.72f, 0.74f));
        if (tipMat.HasProperty("_BaseColor")) tipMat.SetColor("_BaseColor", new Color(0.96f, 0.44f, 0.60f));
        if (flameMat.HasProperty("_BaseColor")) flameMat.SetColor("_BaseColor", new Color(1.0f, 0.62f, 0.10f));

        // Test (előrefelé +Z irányban)
        PartR(PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.32f, 0.56f, 0.32f), Quaternion.Euler(90f, 0f, 0f), skinMat);
        PartR(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0.58f), new Vector3(0.36f, 0.36f, 0.42f), Quaternion.identity, tipMat);
        PartR(PrimitiveType.Sphere, root.transform, new Vector3(-0.22f, -0.04f, -0.46f), new Vector3(0.32f, 0.32f, 0.32f), Quaternion.identity, skinMat);
        PartR(PrimitiveType.Sphere, root.transform, new Vector3( 0.22f, -0.04f, -0.46f), new Vector3(0.32f, 0.32f, 0.32f), Quaternion.identity, skinMat);
        PartR(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, -0.78f), new Vector3(0.28f, 0.28f, 0.52f), Quaternion.identity, flameMat);

        var col = root.AddComponent<BoxCollider>();
        col.isTrigger = true;
        col.center = new Vector3(0f, -0.01f, 0.085f);
        col.size = new Vector3(0.76f, 0.38f, 1.41f); // Pont akkora hitbox, mint a rakéta!

        var pr = root.AddComponent<PenisRocketProjectile>();
        pr.owner = ownerCar;
        pr.dir = d;
        return pr;
    }

    static void PartR(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Quaternion rot, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        lifeTimer -= dt;
        if (lifeTimer <= 0f) { Destroy(gameObject); return; }

        Vector3 prev = transform.position;
        Vector3 next = prev + dir * (speed * dt);

        // Követi a terepet és a hidakat: felmegy a rámpán/hídon és le is jön róla!
        int n = Physics.RaycastNonAlloc(new Vector3(next.x, prev.y + 4.0f, next.z), Vector3.down, gHits, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float bestY = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            var h = gHits[i];
            if (h.collider == null || h.collider.isTrigger || h.rigidbody != null) continue;
            if (h.normal.y < 0.35f) continue;
            if (h.point.y > prev.y + 3.2f) continue;
            if (h.point.y > bestY) bestY = h.point.y;
        }
        if (!float.IsNegativeInfinity(bestY))
        {
            float targetY = bestY + 1.15f;
            next.y = Mathf.Lerp(prev.y, targetY, Mathf.Clamp01(24f * dt));
        }

        transform.position = next;
        Vector3 move = next - prev;
        if (move.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(move.normalized, Vector3.up);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        if (owner != null && car.gameObject == owner.gameObject) return;
        if (car.ShieldProtected) { Destroy(gameObject); return; }
        car.TakeDamageDirect(20f, transform.position);
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayImpact(0.95f);
        Destroy(gameObject);
    }
}

// Mosolygós közlekedési bója csapda: áthajtáskor 2 méterre feldobja a kocsit és előre szaltóztatja!
public class TrafficConeTrap : MonoBehaviour
{
    CarPowerups owner;
    float graceTimer = 0.90f;
    float lifeTimer = 50f;

    public static TrafficConeTrap Spawn(Vector3 groundPos, CarPowerups ownerCar)
    {
        var root = new GameObject("SmilingTrafficCone");
        root.transform.position = groundPos;

        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material orange = new Material(lit) { color = new Color(0.98f, 0.40f, 0.05f) };
        Material white = new Material(lit) { color = Color.white };
        Material black = new Material(lit) { color = new Color(0.06f, 0.06f, 0.08f) };
        if (orange.HasProperty("_BaseColor")) orange.SetColor("_BaseColor", new Color(0.98f, 0.40f, 0.05f));
        if (white.HasProperty("_BaseColor")) white.SetColor("_BaseColor", Color.white);
        if (black.HasProperty("_BaseColor")) black.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.08f));

        // Talp + narancssárga-fehér csíkos kúp (jól látható méretben)
        ConePart(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.06f, 0f), new Vector3(1.15f, 0.12f, 1.15f), orange);
        ConePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.84f, 0.22f, 0.84f), orange);
        ConePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.66f, 0.12f, 0.66f), white);
        ConePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.82f, 0f), new Vector3(0.50f, 0.18f, 0.50f), orange);
        ConePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 1.06f, 0f), new Vector3(0.34f, 0.10f, 0.34f), white);
        ConePart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 1.22f, 0f), new Vector3(0.24f, 0.24f, 0.24f), orange);

        // Mosolygó szemek és száj mindkét oldalon!
        foreach (float sz in new[] { -1f, 1f })
        {
            ConePart(PrimitiveType.Sphere, root.transform, new Vector3(-0.11f, 0.84f, sz * 0.25f), Vector3.one * 0.10f, black);
            ConePart(PrimitiveType.Sphere, root.transform, new Vector3( 0.11f, 0.84f, sz * 0.25f), Vector3.one * 0.10f, black);
            var smile = ConePart(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.66f, sz * 0.31f), new Vector3(0.26f, 0.055f, 0.05f), black);
            smile.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            ConePart(PrimitiveType.Cube, root.transform, new Vector3(-0.14f, 0.69f, sz * 0.30f), new Vector3(0.06f, 0.05f, 0.05f), black).transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            ConePart(PrimitiveType.Cube, root.transform, new Vector3( 0.14f, 0.69f, sz * 0.30f), new Vector3(0.06f, 0.05f, 0.05f), black).transform.localRotation = Quaternion.Euler(0f, 0f,  35f);
        }

        var trap = root.AddComponent<TrafficConeTrap>();
        trap.owner = ownerCar;
        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.radius = 1.25f;
        trig.center = new Vector3(0f, 0.55f, 0f);
        return trap;
    }

    static GameObject ConePart(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    void Update()
    {
        if (graceTimer > 0f) graceTimer -= Time.deltaTime;
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        var pu = car.GetComponent<CarPowerups>();
        if (graceTimer > 0f && owner != null && pu == owner) return;
        if (!car.ShieldProtected) car.TriggerConeFrontFlip();
        Destroy(gameObject);
    }
}

// Olajos hordó csapda: ráhajtáskor 10 mp-ig erősen csúszik az autó!
public class OilBarrelTrap : MonoBehaviour
{
    CarPowerups owner;
    float graceTimer = 0.90f;
    float lifeTimer = 50f;

    public static OilBarrelTrap Spawn(Vector3 groundPos, CarPowerups ownerCar)
    {
        var root = new GameObject("OilBarrelTrap");
        root.transform.position = groundPos;

        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material black = new Material(lit) { color = new Color(0.08f, 0.09f, 0.11f) };
        Material yellow = new Material(lit) { color = new Color(0.98f, 0.80f, 0.10f) };
        Material slick = new Material(lit) { color = new Color(0.04f, 0.05f, 0.08f) };
        if (black.HasProperty("_BaseColor")) black.SetColor("_BaseColor", new Color(0.08f, 0.09f, 0.11f));
        if (yellow.HasProperty("_BaseColor")) yellow.SetColor("_BaseColor", new Color(0.98f, 0.80f, 0.10f));
        if (slick.HasProperty("_BaseColor")) slick.SetColor("_BaseColor", new Color(0.04f, 0.05f, 0.08f));
        if (slick.HasProperty("_Smoothness")) slick.SetFloat("_Smoothness", 0.95f);

        PartO(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.03f, 0f), new Vector3(3.2f, 0.02f, 3.2f), slick);
        PartO(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.92f, 0.62f, 0.92f), black);
        PartO(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.95f, 0.18f, 0.95f), yellow);

        var trap = root.AddComponent<OilBarrelTrap>();
        trap.owner = ownerCar;
        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.radius = 1.65f;
        trig.center = new Vector3(0f, 0.45f, 0f);
        return trap;
    }

    static GameObject PartO(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    void Update()
    {
        if (graceTimer > 0f) graceTimer -= Time.deltaTime;
        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        var pu = car.GetComponent<CarPowerups>();
        if (graceTimer > 0f && owner != null && pu == owner) return;
        car.ApplyOilSlip(10.0f);
        Destroy(gameObject);
    }
}

// Követő rakéta (a feltöltött 3. kép alapján): legközelebbi ellenséges járművet követ, 3 m hatósugár, 30 HP AoE sebzés!
public class HomingMissileProjectile : MonoBehaviour
{
    CarPowerups owner;
    RaceCar targetCar;
    TrackPath trackPath;
    int pathIdx;
    Vector3 vel;
    float speed = 56f;
    bool exploded;

    public static HomingMissileProjectile Spawn(Vector3 muzzlePos, Vector3 forwardDir, CarPowerups ownerCar)
    {
        var root = new GameObject("HomingMissile");
        Vector3 d = forwardDir; d.y = 0f;
        if (d.sqrMagnitude < 0.001f) d = Vector3.forward;
        d.Normalize();
        root.transform.SetPositionAndRotation(muzzlePos, Quaternion.LookRotation(d, Vector3.up));
        root.transform.localScale = Vector3.one * 2.0f; // 2x nagyobb követő rakéta!

        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? lit;
        Material red = new Material(lit) { color = new Color(0.88f, 0.10f, 0.08f) };
        Material brown = new Material(lit) { color = new Color(0.58f, 0.26f, 0.14f) };
        Material yellow = new Material(lit) { color = new Color(0.98f, 0.78f, 0.10f) };
        Material navy = new Material(lit) { color = new Color(0.16f, 0.22f, 0.36f) };
        Material white = new Material(unlit) { color = Color.white };
        Material black = new Material(unlit) { color = new Color(0.06f, 0.06f, 0.08f) };
        Material flame = new Material(unlit) { color = new Color(1.0f, 0.56f, 0.08f) };
        if (red.HasProperty("_BaseColor")) red.SetColor("_BaseColor", new Color(0.88f, 0.10f, 0.08f));
        if (brown.HasProperty("_BaseColor")) brown.SetColor("_BaseColor", new Color(0.58f, 0.26f, 0.14f));
        if (yellow.HasProperty("_BaseColor")) yellow.SetColor("_BaseColor", new Color(0.98f, 0.78f, 0.10f));
        if (navy.HasProperty("_BaseColor")) navy.SetColor("_BaseColor", new Color(0.16f, 0.22f, 0.36f));

        // 3D piros játék-rakéta (előre +Z irányban):
        PartM(PrimitiveType.Capsule, root.transform, Vector3.zero, new Vector3(0.56f, 0.62f, 0.56f), Quaternion.Euler(90f, 0f, 0f), red);
        PartM(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, 0.68f), new Vector3(0.46f, 0.46f, 0.26f), Quaternion.identity, brown);
        PartM(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0f, -0.52f), new Vector3(0.62f, 0.18f, 0.62f), Quaternion.Euler(90f, 0f, 0f), navy);
        PartM(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0f, -0.52f), new Vector3(0.65f, 0.04f, 0.65f), Quaternion.Euler(90f, 0f, 0f), yellow);
        // 4 piros-sárga farokuszony + dühös rajzfilmszem
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f + 45f;
            var fin = PartM(PrimitiveType.Cube, root.transform, Quaternion.Euler(0f, 0f, ang) * new Vector3(0f, 0.38f, -0.34f), new Vector3(0.08f, 0.34f, 0.36f), Quaternion.Euler(0f, 0f, ang), yellow);
            PartM(PrimitiveType.Cube, fin.transform, new Vector3(0f, 0.22f, 0.05f), new Vector3(1.1f, 0.55f, 0.9f), Quaternion.identity, red);
        }
        foreach (float sx in new[] { -0.18f, 0.18f })
        {
            PartM(PrimitiveType.Sphere, root.transform, new Vector3(sx, 0.16f, 0.26f), new Vector3(0.16f, 0.16f, 0.10f), Quaternion.identity, white);
            PartM(PrimitiveType.Sphere, root.transform, new Vector3(sx * 0.9f, 0.14f, 0.31f), new Vector3(0.08f, 0.08f, 0.06f), Quaternion.identity, black);
        }
        PartM(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0f, -0.82f), new Vector3(0.32f, 0.32f, 0.50f), Quaternion.identity, flame);

        var hm = root.AddComponent<HomingMissileProjectile>();
        hm.owner = ownerCar;
        hm.vel = d * hm.speed;
        hm.trackPath = FindAnyObjectByType<TrackPath>();
        if (hm.trackPath != null) hm.pathIdx = hm.trackPath.FindNearest(muzzlePos, -1);
        hm.targetCar = hm.FindClosestEnemy();
        return hm;
    }

    static GameObject PartM(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Quaternion rot, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    RaceCar FindClosestEnemy()
    {
        RaceCar best = null;
        float bestD2 = float.MaxValue;
        RaceCar fallback = null;
        float fallbackD2 = float.MaxValue;
        foreach (var rc in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
        {
            if (rc == null) continue;
            if (owner != null && rc.gameObject == owner.gameObject) continue;
            float d2 = (rc.transform.position - transform.position).sqrMagnitude;
            if (d2 < fallbackD2) { fallbackD2 = d2; fallback = rc; }
            if (rc.Car != null && rc.Car.controlsEnabled && d2 < bestD2) { bestD2 = d2; best = rc; }
        }
        return best ?? fallback;
    }

    void Update()
    {
        if (exploded) return;
        float dt = Time.deltaTime;

        if (targetCar == null || targetCar.Car == null || !targetCar.Car.controlsEnabled)
            targetCar = FindClosestEnemy();
        if (targetCar == null) { Destroy(gameObject); return; }

        Vector3 aimCenter = targetCar.transform.position + Vector3.up * 1.25f;
        Vector3 toTarget = aimCenter - transform.position;
        float dist = toTarget.magnitude;
        if (dist < 2.6f && targetCar.Car != null && targetCar.Car.controlsEnabled) { Explode(); return; }

        Vector3 aimPos = aimCenter;
        if (trackPath != null && dist > 14f)
        {
            // Követi a pálya vonalát előre kanyarokban és hidakon!
            pathIdx = trackPath.FindNearest(transform.position, pathIdx);
            int tIdx = trackPath.FindNearest(targetCar.transform.position, -1);
            int n = trackPath.Count;
            int fwdDiff = (tIdx - pathIdx + n) % n;
            int step = fwdDiff <= n / 2 ? 7 : -7;
            aimPos = trackPath.Point(trackPath.Wrap(pathIdx + step)) + Vector3.up * 1.35f;
        }
        Vector3 desired = aimPos - transform.position;
        if (desired.sqrMagnitude > 0.01f)
            vel = Vector3.RotateTowards(vel, desired.normalized * speed, 8.8f * dt, 0f);
        transform.position += vel * dt;
        if (vel.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
    }

    void Explode()
    {
        if (exploded) return;
        exploded = true;
        const float radius = 3.0f;
        foreach (var rc in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
        {
            if (rc == null) continue;
            if (owner != null && rc.gameObject == owner.gameObject) continue;
            if (Vector3.Distance(rc.transform.position, transform.position) <= radius && !rc.Car.ShieldProtected)
            {
                rc.Car.TakeDamageDirect(30f, transform.position);
                rc.Car.HitBananaSlip();
            }
        }
        // Látvány robbanásgömb
        var boom = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(boom.GetComponent<Collider>());
        boom.transform.position = transform.position;
        boom.transform.localScale = Vector3.one * (radius * 2.0f);
        var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        boom.GetComponent<MeshRenderer>().sharedMaterial = new Material(sh) { color = new Color(1f, 0.45f, 0.08f, 0.72f) };
        Destroy(boom, 0.35f);

        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayImpact(1.0f);
        Destroy(gameObject);
    }
}

// Koccintós 2L PET kannás bor (csövesek dobálják a Tata Öreg-tó pályán): felcseréli a jobbra/balra irányítást 10 mp-ig!
public class KoccintosBottleHazard : MonoBehaviour
{
    Vector3 startPos, endPos;
    float elapsed, dur = 0.7f;
    bool landed;
    float lifeTimer = 22f;
    Collider trig;

    public static GameObject SpawnThrown(Vector3 fromPos, Vector3 toPos, bool redWine)
    {
        var root = new GameObject("KoccintosBottle");
        root.transform.position = fromPos;
        root.transform.localScale = Vector3.one * 4.0f; // 2x nagyobb mint v1.0.9 (4x az alap)!
        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material wine = new Material(lit) { color = redWine ? new Color(0.28f, 0.03f, 0.08f) : new Color(0.88f, 0.78f, 0.36f) };
        Material label = new Material(lit) { color = redWine ? new Color(0.76f, 0.14f, 0.10f) : new Color(0.18f, 0.56f, 0.24f) };
        Material cap = new Material(lit) { color = Color.white };
        if (wine.HasProperty("_BaseColor")) wine.SetColor("_BaseColor", wine.color);
        if (label.HasProperty("_BaseColor")) label.SetColor("_BaseColor", label.color);

        PartB(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.28f, 0.32f, 0.28f), wine);
        PartB(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.28f, 0f), new Vector3(0.295f, 0.14f, 0.295f), label);
        PartB(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.60f, 0f), new Vector3(0.26f, 0.22f, 0.26f), wine);
        PartB(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.10f, 0.06f, 0.10f), cap);

        var bh = root.AddComponent<KoccintosBottleHazard>();
        bh.startPos = fromPos; bh.endPos = toPos;
        var cc = root.AddComponent<CapsuleCollider>();
        cc.isTrigger = true;
        cc.radius = 0.15f;
        cc.height = 0.77f;
        cc.center = new Vector3(0f, 0.385f, 0f);
        cc.enabled = false;
        bh.trig = cc;
        return root;
    }

    static void PartB(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    void Update()
    {
        if (!landed)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / dur);
            Vector3 p = Vector3.Lerp(startPos, endPos, u);
            p.y += Mathf.Sin(u * Mathf.PI) * 5.2f;
            transform.position = p;
            transform.Rotate(new Vector3(240f, 320f, 0f) * Time.deltaTime);
            if (u >= 1f) { landed = true; transform.position = endPos; transform.rotation = Quaternion.identity; if (trig) trig.enabled = true; }
        }
        else
        {
            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f) Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!landed || other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        car.ApplyInvertSteer(5.0f);
        Destroy(gameObject);
    }
}

// Sétáló nyugdíjas a Tata Öreg-tó pályán: elütéskor elrepül a pályáról, és betörik a játékos szélvédője!
public class PensionerWalker : MonoBehaviour
{
    public Vector3 pointA, pointB;
    float t;
    float dir = 1f;
    float speed = 1.6f;
    bool hit;
    Vector3 flyVel, flySpin;
    float life;

    void Update()
    {
        float dt = Time.deltaTime;
        if (hit)
        {
            life += dt;
            flyVel.y -= 18f * dt;
            transform.position += flyVel * dt;
            transform.Rotate(flySpin * dt, Space.Self);
            if (life > 4.5f) Destroy(gameObject);
            return;
        }
        t += dir * dt * (speed / Mathf.Max(2f, Vector3.Distance(pointA, pointB)));
        if (t >= 1f) { t = 1f; dir = -1f; }
        else if (t <= 0f) { t = 0f; dir = 1f; }
        Vector3 p = Vector3.Lerp(pointA, pointB, t);
        p.y += Mathf.Abs(Mathf.Sin(Time.time * 5.2f)) * 0.08f;
        transform.position = p;
        Vector3 fwd = (pointB - pointA) * dir; fwd.y = 0f;
        if (fwd.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(fwd.normalized, Vector3.up);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hit || other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        hit = true;
        car.ApplyCrackedWindshield(10.0f);
        Vector3 d = (transform.position - car.transform.position).normalized;
        flyVel = car.transform.forward * 22f + d * 12f + Vector3.up * 15f;
        flySpin = new Vector3(420f, 360f, 290f);
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayImpact(0.85f);
    }
}

// Űrlény csészealj (UFO) tárgy: felszívja az autót egy sugárral, elteleportál az 1. helyezett fölé, és leengedi mellé!
public class AlienUfoAbduction : MonoBehaviour
{
    RaceCar caster;
    RaceCar leader;
    GameObject beamGo;
    Transform ringLights;
    float elapsed;
    bool released;
    Vector3 startCarPos, startUfoPos;
    Vector3 dropCarPos, dropUfoPos;
    Quaternion dropRot = Quaternion.identity;
    int targetLeaderIdx, targetLeaderLaps;
    bool targetLeaderPassedHalf;
    Vector3 targetLeaderVel;

    public static void StartFor(RaceCar car)
    {
        if (car == null || car.IsAbducted) return;
        var root = new GameObject("AlienUfoAbduction");
        var ufo = root.AddComponent<AlienUfoAbduction>();
        ufo.Init(car);
    }

    void Init(RaceCar car)
    {
        caster = car;
        startCarPos = car.transform.position;
        startUfoPos = startCarPos + Vector3.up * 11.5f;
        transform.position = startUfoPos + Vector3.up * 14f;

        leader = FindLeader(car);
        BuildSaucerVisual();
        caster.SetAbducted(true);
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayBeep(true);
    }

    RaceCar FindLeader(RaceCar exclude)
    {
        RaceCar best = null;
        float bestProg = float.NegativeInfinity;
        foreach (var rc in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
        {
            if (rc == null || rc == exclude) continue;
            if (rc.position == 1) return rc;
            if (rc.Progress > bestProg) { bestProg = rc.Progress; best = rc; }
        }
        return best;
    }

    void BuildSaucerVisual()
    {
        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader unlit = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? lit;

        Material metal = new Material(lit) { color = new Color(0.56f, 0.62f, 0.68f) };
        if (metal.HasProperty("_BaseColor")) metal.SetColor("_BaseColor", new Color(0.56f, 0.62f, 0.68f));
        if (metal.HasProperty("_Metallic")) metal.SetFloat("_Metallic", 0.88f);
        if (metal.HasProperty("_Smoothness")) metal.SetFloat("_Smoothness", 0.82f);

        Material dome = new Material(unlit) { color = new Color(0.28f, 0.96f, 0.72f, 0.78f) };
        Material neon = new Material(unlit) { color = new Color(0.32f, 1.0f, 0.36f, 1f) };
        Material beamMat = new Material(unlit) { color = new Color(0.26f, 1.0f, 0.44f, 0.30f) };

        UfoPart(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(7.6f, 0.45f, 7.6f), metal);
        UfoPart(PrimitiveType.Sphere, transform, new Vector3(0f, 0.15f, 0f), new Vector3(7.2f, 1.35f, 7.2f), metal);
        UfoPart(PrimitiveType.Sphere, transform, new Vector3(0f, 0.85f, 0f), new Vector3(3.4f, 2.2f, 3.4f), dome);
        UfoPart(PrimitiveType.Cylinder, transform, new Vector3(0f, -0.55f, 0f), new Vector3(2.4f, 0.18f, 2.4f), neon);

        ringLights = new GameObject("RingLights").transform;
        ringLights.SetParent(transform, false);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 0.25f;
            UfoPart(PrimitiveType.Sphere, ringLights, new Vector3(Mathf.Cos(a) * 3.55f, 0.0f, Mathf.Sin(a) * 3.55f), Vector3.one * 0.48f, neon);
        }

        beamGo = UfoPart(PrimitiveType.Cylinder, transform, new Vector3(0f, -6.2f, 0f), new Vector3(3.6f, 5.8f, 3.6f), beamMat);
        beamGo.SetActive(false);
    }

    static GameObject UfoPart(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>();
        if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    void ComputeLeaderDrop()
    {
        if (leader == null) leader = FindLeader(caster);
        if (leader == null || caster == null)
        {
            dropCarPos = startCarPos;
            dropUfoPos = startUfoPos;
            dropRot = caster != null ? caster.transform.rotation : Quaternion.identity;
            return;
        }
        TrackPath tp = caster.Track ?? leader.Track;
        Vector3 lPos = leader.transform.position;
        Vector3 fwd = leader.transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

        float sideOff = 3.8f;
        if (tp != null && tp.Count > 0)
        {
            int lIdx = tp.FindNearest(lPos, leader.index);
            Vector3 cPos = tp.Point(lIdx);
            Vector3 tRight = Vector3.Cross(Vector3.up, tp.Tangent(lIdx)).normalized;
            float lLat = Vector3.Dot(lPos - cPos, tRight);
            float sign = lLat > 0f ? -1f : 1f;
            float targetLat = Mathf.Clamp(lLat + sign * 4.1f, -tp.width * 0.42f, tp.width * 0.42f);
            Vector3 cand = cPos + tRight * targetLat + Vector3.up * 0.95f;
            dropCarPos = cand;
            targetLeaderIdx = lIdx;
            dropRot = Quaternion.LookRotation(tp.Tangent(lIdx), Vector3.up);
        }
        else
        {
            dropCarPos = lPos + right * sideOff + Vector3.up * 0.95f;
            targetLeaderIdx = leader.index;
            dropRot = Quaternion.LookRotation(fwd, Vector3.up);
        }
        dropUfoPos = dropCarPos + Vector3.up * 11.5f;
        targetLeaderLaps = leader.lapsCompleted;
        targetLeaderPassedHalf = leader.passedHalf;
        var lrb = leader.GetComponent<Rigidbody>();
        targetLeaderVel = lrb != null ? lrb.linearVelocity : fwd * 18f;
        if (targetLeaderVel.magnitude < 14f) targetLeaderVel = dropRot * Vector3.forward * 14f;
    }

    void Update()
    {
        if (caster == null) { Destroy(gameObject); return; }
        float dt = Time.deltaTime;
        elapsed += dt;
        if (ringLights != null) ringLights.Rotate(0f, 180f * dt, 0f);

        if (elapsed < 0.7f)
        {
            // 1. Leszállás a játékos fölé
            float k = Mathf.SmoothStep(0f, 1f, elapsed / 0.7f);
            transform.position = Vector3.Lerp(startUfoPos + Vector3.up * 14f, startUfoPos, k);
            if (beamGo != null) beamGo.SetActive(elapsed > 0.35f);
        }
        else if (elapsed < 1.65f)
        {
            // 2. Felszívás a sugárral
            transform.position = startUfoPos;
            if (beamGo != null) beamGo.SetActive(true);
            float k = Mathf.SmoothStep(0f, 1f, (elapsed - 0.7f) / 0.95f);
            caster.transform.position = Vector3.Lerp(startCarPos, startUfoPos - Vector3.up * 1.4f, k);
            caster.transform.Rotate(0f, 140f * dt, 0f);
        }
        else if (elapsed < 1.95f)
        {
            // 3. Teleportálás az 1. helyezett fölé!
            ComputeLeaderDrop();
            transform.position = dropUfoPos;
            caster.transform.position = dropUfoPos - Vector3.up * 1.4f;
            caster.transform.rotation = dropRot;
        }
        else if (elapsed < 2.95f)
        {
            // 4. Leengedés a sugárral az 1. helyezett mellé
            transform.position = dropUfoPos;
            if (beamGo != null) beamGo.SetActive(true);
            float k = Mathf.SmoothStep(0f, 1f, (elapsed - 1.95f) / 1.0f);
            caster.transform.position = Vector3.Lerp(dropUfoPos - Vector3.up * 1.4f, dropCarPos, k);
            caster.transform.rotation = dropRot;
        }
        else
        {
            if (!released)
            {
                released = true;
                caster.TeleportNextToLeader(dropCarPos, dropRot, targetLeaderIdx, targetLeaderLaps, targetLeaderPassedHalf, targetLeaderVel);
                if (beamGo != null) beamGo.SetActive(false);
            }
            transform.position += Vector3.up * (32f * dt);
            if (elapsed > 3.8f) Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (!released && caster != null && caster.IsAbducted)
            caster.SetAbducted(false);
    }
}
