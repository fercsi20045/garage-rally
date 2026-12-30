using UnityEngine;

// Pályára dobott banánhéj akadály: ráhajtáskor az autó lelassul és megpördül.
public class BananaHazard : MonoBehaviour
{
    Vector3 startPos, endPos;
    float elapsed, flightDur = 0.72f;
    bool landed;
    float lifeTimer = 22f;
    SphereCollider trig;

    static Material bananaYellowMat, bananaTipMat;

    public static GameObject SpawnThrown(Vector3 fromPos, Vector3 toPos, float duration = 0.72f)
    {
        EnsureMaterials();
        var root = new GameObject("ThrownBanana");
        root.transform.position = fromPos;

        // Ívelt 3D sárga banánhéj + barna végek (jól látható méretben a pályán!)
        var body0 = Part(PrimitiveType.Cylinder, root.transform, new Vector3(-0.22f, 0.22f, 0f), Quaternion.Euler(0f, 0f, -58f), new Vector3(0.24f, 0.32f, 0.24f), bananaYellowMat);
        var body1 = Part(PrimitiveType.Cylinder, root.transform, new Vector3(0.22f, 0.22f, 0f), Quaternion.Euler(0f, 0f, 58f), new Vector3(0.24f, 0.32f, 0.24f), bananaYellowMat);
        var crown = Part(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.36f, 0f), Quaternion.identity, new Vector3(0.26f, 0.26f, 0.26f), bananaYellowMat);
        Part(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.50f, 0f), Quaternion.identity, new Vector3(0.11f, 0.12f, 0.11f), bananaTipMat);
        Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.16f, 0.24f), Quaternion.Euler(35f, 0f, 0f), new Vector3(0.18f, 0.08f, 0.42f), bananaYellowMat);
        Part(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.16f, -0.24f), Quaternion.Euler(-35f, 0f, 0f), new Vector3(0.18f, 0.08f, 0.42f), bananaYellowMat);

        var bh = root.AddComponent<BananaHazard>();
        bh.startPos = fromPos;
        bh.endPos = toPos;
        bh.flightDur = Mathf.Max(0.32f, duration);
        bh.trig = root.AddComponent<SphereCollider>();
        bh.trig.isTrigger = true;
        bh.trig.radius = 1.25f;
        bh.trig.enabled = false;
        return root;
    }

    static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        var col = go.GetComponent<Collider>();
        if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(pos, rot);
        go.transform.localScale = scale;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        return go;
    }

    static void EnsureMaterials()
    {
        if (bananaYellowMat != null) return;
        Shader s = Shader.Find("RallyGame/RallyStylizedProp")
                ?? Resources.Load<Material>("ShaderRefs/StylizedPropMat")?.shader
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
        bananaYellowMat = new Material(s) { color = new Color(1.0f, 0.86f, 0.10f) };
        if (bananaYellowMat.HasProperty("_BaseColor")) bananaYellowMat.SetColor("_BaseColor", new Color(1.0f, 0.86f, 0.10f));
        if (bananaYellowMat.HasProperty("_Smoothness")) bananaYellowMat.SetFloat("_Smoothness", 0.55f);

        bananaTipMat = new Material(s) { color = new Color(0.24f, 0.14f, 0.06f) };
        if (bananaTipMat.HasProperty("_BaseColor")) bananaTipMat.SetColor("_BaseColor", new Color(0.24f, 0.14f, 0.06f));
    }

    void Update()
    {
        if (!landed)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / flightDur);
            Vector3 pos = Vector3.Lerp(startPos, endPos, u);
            pos.y += Mathf.Sin(u * Mathf.PI) * 6.5f;
            transform.position = pos;
            transform.Rotate(Vector3.up * 360f * Time.deltaTime);
            if (u >= 1f)
            {
                landed = true;
                transform.position = endPos;
                if (trig) trig.enabled = true;
            }
        }
        else
        {
            transform.Rotate(Vector3.up * 70f * Time.deltaTime);
            lifeTimer -= Time.deltaTime;
            if (lifeTimer <= 0f) Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!landed || other == null) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null || car.ShieldProtected) return;
        car.HitBananaSlip();
        Destroy(gameObject);
    }
}
