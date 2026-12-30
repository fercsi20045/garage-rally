using System.Collections.Generic;
using UnityEngine;

// Kiüthető villanypózna: ha nekiütődik egy autó, eldőlve/pörögve elrepül!
public class BreakableLampPole : MonoBehaviour
{
    bool knocked;
    Vector3 vel, spin;
    float life = 4.5f;
    float groundY;

    void Start() => groundY = transform.position.y - 0.5f;

    void OnTriggerEnter(Collider other)
    {
        if (knocked || other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        var rb = car.GetComponent<Rigidbody>();
        knocked = true;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        Vector3 v = rb != null ? rb.linearVelocity : car.transform.forward * 10f;
        float speed = v.magnitude;
        float k = speed > 6f ? 0.72f : Mathf.Lerp(0.88f, 0.72f, speed / 6f);
        if (rb != null) rb.linearVelocity = new Vector3(v.x * k, v.y * 0.9f, v.z * k);
        float kmh = Mathf.Max(speed * 3.6f, car.SpeedKmh);
        if (kmh >= 140f)
            car.TakeDamageDirect(Mathf.Clamp((kmh / 140f) * 10f, 10f, 90f), transform.position);
        Vector3 dir = speed > 1f ? v.normalized : car.transform.forward;
        vel = dir * Mathf.Clamp(speed * 0.55f, 6f, 18f) + Vector3.up * Random.Range(3.5f, 6.0f);
        spin = new Vector3(Random.Range(-180f, 180f), Random.Range(-120f, 120f), Random.Range(-180f, 180f));
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayImpact(Mathf.Clamp(speed / 20f, 0.45f, 1.0f));
    }

    void Update()
    {
        if (!knocked) return;
        float dt = Time.deltaTime;
        life -= dt;
        if (life <= 0f) { Destroy(gameObject); return; }
        vel.y -= 18f * dt;
        transform.position += vel * dt;
        transform.Rotate(spin * dt, Space.World);
        if (transform.position.y < groundY && vel.y < 0f)
        {
            Vector3 p = transform.position; p.y = groundY; transform.position = p;
            vel.y = -vel.y * 0.25f; vel.x *= 0.6f; vel.z *= 0.6f; spin *= 0.55f;
        }
    }
}

// Égi pálya vadludak: keresztben repülő élethű vadlúdcsapatok, találatnál a banánéval azonos megcsúszás/pördülés!
public class SkyGeeseHazard : MonoBehaviour
{
    TrackPath path;
    float spawnTimer = 0.8f;
    readonly List<GameObject> activeGeese = new List<GameObject>();
    readonly List<int> activeSpawnIndices = new List<int>();

    public static void AttachIfSkyTrack(TrackPath p)
    {
        if (p == null || !p.isSkyTrack) return;
        if (FindAnyObjectByType<SkyGeeseHazard>() != null) return;
        var go = new GameObject("SkyGeeseHazard");
        var sg = go.AddComponent<SkyGeeseHazard>();
        sg.path = p;
    }

    void Update()
    {
        if (path == null) return;
        for (int i = activeGeese.Count - 1; i >= 0; i--)
        {
            if (activeGeese[i] == null)
            {
                activeGeese.RemoveAt(i);
                activeSpawnIndices.RemoveAt(i);
            }
        }
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;
        spawnTimer = Random.Range(0.75f, 1.35f);
        if (activeGeese.Count >= 10) return;

        int n = path.Count;
        int idx = Random.Range(0, n);
        for (int tries = 0; tries < 8; tries++)
        {
            bool tooClose = false;
            for (int k = 0; k < activeSpawnIndices.Count; k++)
            {
                int diff = Mathf.Abs(idx - activeSpawnIndices[k]);
                if (Mathf.Min(diff, n - diff) < 18) { tooClose = true; break; }
            }
            if (!tooClose) break;
            idx = Random.Range(0, n);
        }

        Vector3 pt = path.Point(idx);
        Vector3 right = Vector3.Cross(Vector3.up, path.Tangent(idx)).normalized;
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 spawnPos = pt + right * (side * (path.width * 0.5f + 22f)) + Vector3.up * 1.0f;
        Vector3 flyDir = -right * side;

        // Egyszerre mindig csak EGY vadlúd repül át egy adott ponton, de a pálya több pontján!
        var goose = WildGoose.Spawn(spawnPos, flyDir);
        activeGeese.Add(goose);
        activeSpawnIndices.Add(idx);
    }
}

public class WildGoose : MonoBehaviour
{
    Vector3 dir;
    float speed = 15f;
    float life = 6.5f;
    Transform wingL, wingR;
    float phase;
    bool hit;

    public static GameObject Spawn(Vector3 pos, Vector3 flyDir)
    {
        var root = new GameObject("WildGoose");
        root.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(flyDir, Vector3.up));

        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material brown = Mat(lit, new Color(0.36f, 0.28f, 0.22f));
        Material cream = Mat(lit, new Color(0.84f, 0.80f, 0.72f));
        Material black = Mat(lit, new Color(0.08f, 0.08f, 0.10f));
        Material orange = Mat(lit, new Color(0.95f, 0.48f, 0.08f));

        // Test, világos mellkas, hosszú nyak, fehér arcfolt, fekete fej, narancs csőr
        GPart(PrimitiveType.Capsule, root.transform, Vector3.zero, new Vector3(0.46f, 0.56f, 0.42f), Quaternion.Euler(90f, 0f, 0f), brown);
        GPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, -0.10f, 0.14f), new Vector3(0.42f, 0.28f, 0.62f), Quaternion.identity, cream);
        GPart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.12f, 0.68f), new Vector3(0.14f, 0.36f, 0.14f), Quaternion.Euler(78f, 0f, 0f), black);
        GPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.18f, 1.02f), new Vector3(0.22f, 0.20f, 0.24f), Quaternion.identity, black);
        GPart(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.16f, 0.98f), new Vector3(0.24f, 0.09f, 0.14f), Quaternion.identity, cream);
        GPart(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.15f, 1.20f), new Vector3(0.10f, 0.07f, 0.22f), Quaternion.identity, orange);
        GPart(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.02f, -0.58f), new Vector3(0.32f, 0.05f, 0.28f), Quaternion.identity, brown);

        var wl = new GameObject("WingL").transform;
        wl.SetParent(root.transform, false); wl.localPosition = new Vector3(-0.22f, 0.12f, 0.05f);
        GPart(PrimitiveType.Cube, wl, new Vector3(-0.55f, 0f, -0.05f), new Vector3(1.10f, 0.05f, 0.44f), Quaternion.identity, brown);
        GPart(PrimitiveType.Cube, wl, new Vector3(-1.05f, 0f, -0.10f), new Vector3(0.46f, 0.04f, 0.28f), Quaternion.identity, black);

        var wr = new GameObject("WingR").transform;
        wr.SetParent(root.transform, false); wr.localPosition = new Vector3(0.22f, 0.12f, 0.05f);
        GPart(PrimitiveType.Cube, wr, new Vector3(0.55f, 0f, -0.05f), new Vector3(1.10f, 0.05f, 0.44f), Quaternion.identity, brown);
        GPart(PrimitiveType.Cube, wr, new Vector3(1.05f, 0f, -0.10f), new Vector3(0.46f, 0.04f, 0.28f), Quaternion.identity, black);

        var wg = root.AddComponent<WildGoose>();
        wg.dir = flyDir.normalized;
        wg.wingL = wl; wg.wingR = wr;
        wg.phase = Random.Range(0f, 6.28f);
        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true; trig.radius = 1.15f;
        return root;
    }

    static Material Mat(Shader s, Color c)
    {
        var m = new Material(s) { color = c };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        return m;
    }

    static void GPart(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Quaternion rot, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        var c = g.GetComponent<Collider>(); if (c != null) Destroy(c);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localRotation = rot; g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        life -= dt;
        if (life <= 0f) { Destroy(gameObject); return; }
        phase += dt * 11f;
        float flap = Mathf.Sin(phase) * 34f;
        if (wingL) wingL.localRotation = Quaternion.Euler(0f, 0f, flap);
        if (wingR) wingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
        transform.position += dir * (speed * dt) + Vector3.up * (Mathf.Cos(phase) * 0.6f * dt);
    }

    void OnTriggerEnter(Collider other)
    {
        if (hit || other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null || car.ShieldProtected) return;
        hit = true;
        car.HitBananaSlip(); // Ugyanaz a hatás, mint a banánon!
        Destroy(gameObject);
    }
}
