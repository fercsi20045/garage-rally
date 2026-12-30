using System.Collections.Generic;
using UnityEngine;

// Tata Öreg-tó pálya (Track_11) környezeti és esemény-vezérlője:
// - Középen az Öreg-tó nagy víztükre (a mellékelt térkép pontos körvonala belül)
// - Északon és nyugaton (Óváros): tatai városházak, vár-bástya, Kálvária-domb erdős dombja
// - Keleten (Kertváros): kertes családi házak fasor mögött
// - Délen (Által-ér / Fácánoskert / Remeteség): sűrű erdő és patakátfolyó
// - NINCS lelátó / nézők! Helyette Koccintós boros csövesek és sétáló nyugdíjasok!
public class TataLakeDecor : MonoBehaviour
{
    readonly List<Transform> homeless = new List<Transform>();
    readonly List<float> throwCooldown = new List<float>();

    public static void AttachIfTataLake(TrackPath path)
    {
        if (path == null || path.trackName != "Tata Öreg-tó") return;
        if (FindAnyObjectByType<TataLakeDecor>() != null) return;

        // Lelátók / nézők eltávolítása ezen a pályán
        foreach (var gs in FindObjectsByType<GrandstandSpectators>(FindObjectsSortMode.None))
            if (gs != null) Destroy(gs.gameObject);

        var root = new GameObject("TataLakeDecor");
        var decor = root.AddComponent<TataLakeDecor>();
        decor.BuildWorld(path);
    }

    float MinDistToTrack(Vector3 pos, TrackPath path)
    {
        float minD = float.MaxValue;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 p = path.Point(i);
            float dx = pos.x - p.x, dz = pos.z - p.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (d < minD) minD = d;
        }
        return minD;
    }

    void BuildWorld(TrackPath path)
    {
        Shader lit = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mWater = Mat(lit, new Color(0.14f, 0.44f, 0.68f), 0.94f);
        Material mGrass = Mat(lit, new Color(0.24f, 0.44f, 0.18f), 0.15f);
        Material mTrunk = Mat(lit, new Color(0.32f, 0.22f, 0.12f), 0.1f);
        Material mLeaf = Mat(lit, new Color(0.18f, 0.42f, 0.16f), 0.18f);
        Material mPine = Mat(lit, new Color(0.12f, 0.30f, 0.14f), 0.15f);
        Material mWallCream = Mat(lit, new Color(0.92f, 0.86f, 0.72f), 0.2f);
        Material mWallOchre = Mat(lit, new Color(0.88f, 0.72f, 0.46f), 0.2f);
        Material mWallPeach = Mat(lit, new Color(0.90f, 0.68f, 0.56f), 0.2f);
        Material mRoof = Mat(lit, new Color(0.68f, 0.24f, 0.14f), 0.25f);
        Material mStone = Mat(lit, new Color(0.72f, 0.70f, 0.66f), 0.2f);
        Material mChrome = Mat(lit, new Color(0.82f, 0.84f, 0.88f), 0.8f);

        // Központi hatalmas Tata Öreg-tó víztükör a hurok belsejében (víz dísz, nem ütközik)
        var lake = Part(PrimitiveType.Cube, transform, new Vector3(38f, -0.35f, 15f), new Vector3(395f, 0.4f, 595f), mWater);
        lake.name = "OregToWater";

        // Északi / Nyugati Óváros & Kálvária-domb + Keleti Kertváros + Déli Fácánoskert / Remeteség (MINDEN ház & fa szilárd hitboxszal, pályából NEM lóghatnak ki!)
        var r = new System.Random(1864);
        int n = path.Count;
        float halfW = path.width * 0.5f;
        Vector3 center = new Vector3(38f, 0f, 15f);
        for (int i = 0; i < n; i += 6)
        {
            Vector3 pt = path.Point(i);
            Vector3 t = path.Tangent(i);
            Vector3 outDir = (pt - center); outDir.y = 0f; outDir.Normalize();

            bool isTown = pt.z > 210f || (pt.x > 155f && pt.z > -160f) || (pt.x < -125f && pt.z > 130f);
            bool isHillForest = pt.x < -120f && pt.z >= -80f && pt.z <= 140f;
            if (isTown)
            {
                float bh = 7f + (float)r.NextDouble() * 8f;
                float bw = 11f + (float)r.NextDouble() * 10f;
                Vector3 hp = pt + outDir * (halfW + bw * 0.72f + 16f + (float)r.NextDouble() * 24f);
                if (MinDistToTrack(hp, path) >= halfW + bw * 0.78f + 9f)
                {
                    Material w = r.Next(3) == 0 ? mWallCream : (r.Next(2) == 0 ? mWallOchre : mWallPeach);
                    var house = PartSolid(PrimitiveType.Cube, transform, hp + Vector3.up * (bh * 0.5f - 0.5f), new Vector3(bw, bh, bw * 0.85f), w);
                    house.transform.rotation = Quaternion.LookRotation(-outDir);
                    Part(PrimitiveType.Cube, house.transform, new Vector3(0f, 0.58f, 0f), new Vector3(1.12f, 0.28f, 1.12f), mRoof).name = "HouseRoof";
                }
            }
            if (isHillForest)
            {
                Vector3 hillPos = pt + outDir * 68f;
                if (MinDistToTrack(hillPos, path) > 46f)
                    PartSolid(PrimitiveType.Sphere, transform, hillPos + Vector3.up * -8f, new Vector3(78f, 38f, 78f), mGrass);
            }
            int treeCnt = isTown ? 1 : 3;
            for (int tr = 0; tr < treeCnt; tr++)
            {
                Vector3 tp = pt + outDir * (halfW + 10f + (float)r.NextDouble() * 32f) + Vector3.Cross(Vector3.up, t) * (float)(r.NextDouble() * 10 - 5);
                if (MinDistToTrack(tp, path) < halfW + 6.5f) continue;
                PartSolid(PrimitiveType.Cylinder, transform, tp + Vector3.up * 2.4f, new Vector3(0.65f, 2.6f, 0.65f), mTrunk);
                Part(PrimitiveType.Sphere, transform, tp + Vector3.up * 6.2f, Vector3.one * (3.8f + (float)r.NextDouble() * 2.6f), r.Next(2) == 0 ? mLeaf : mPine);
            }
        }
        // Tatai Vár-bástya az északi parton (szilárd fallal, bőven a pályán kívül!)
        Vector3 castlePos = new Vector3(-35f, 7.5f, 358f);
        if (MinDistToTrack(castlePos, path) >= halfW + 22f)
        {
            PartSolid(PrimitiveType.Cube, transform, castlePos, new Vector3(42f, 16f, 18f), mStone);
            PartSolid(PrimitiveType.Cylinder, transform, castlePos + new Vector3(-21f, 1.5f, 0f), new Vector3(12f, 10f, 12f), mStone);
            PartSolid(PrimitiveType.Cylinder, transform, castlePos + new Vector3( 21f, 1.5f, 0f), new Vector3(12f, 10f, 12f), mStone);
        }

        // 8 db bevásárlókocsit toló, Koccintós-dobáló csöves a pálya mentén
        Material mCoat = Mat(lit, new Color(0.26f, 0.24f, 0.18f), 0.1f);
        Material mSkin = Mat(lit, new Color(0.84f, 0.68f, 0.56f), 0.15f);
        Material mPants = Mat(lit, new Color(0.18f, 0.20f, 0.24f), 0.1f);
        Material mHairDark = Mat(lit, new Color(0.32f, 0.28f, 0.22f), 0.1f);
        for (int k = 0; k < 8; k++)
        {
            int idx = Mathf.RoundToInt(n * (k / 8f + 0.06f)) % n;
            Vector3 pt = path.Point(idx);
            Vector3 right = Vector3.Cross(Vector3.up, path.Tangent(idx));
            float side = (k % 2 == 0) ? 1f : -1f;
            Vector3 pos = pt + right * (side * (halfW + 4.4f));
            var h = BuildPerson("HomelessThrower_" + k, pos, mCoat, mPants, mSkin, mHairDark);
            h.transform.localScale = Vector3.one * 2.0f;
            h.transform.rotation = Quaternion.LookRotation(-right * side, Vector3.up);
            BuildMiniCart(h.transform, mChrome);
            homeless.Add(h.transform);
            throwCooldown.Add(1.5f + k * 0.3f);
        }

        // 12 db sétáló nyugdíjas (elütve elrepülnek + betörik a szélvédőt!)
        Material mCardigan = Mat(lit, new Color(0.56f, 0.42f, 0.64f), 0.1f);
        Material mGrey = Mat(lit, new Color(0.76f, 0.76f, 0.78f), 0.1f);
        for (int p = 0; p < 12; p++)
        {
            int idx = Mathf.RoundToInt(n * (p / 12f + 0.04f)) % n;
            Vector3 pt = path.Point(idx);
            Vector3 right = Vector3.Cross(Vector3.up, path.Tangent(idx));
            var g = BuildPerson("Pensioner_" + p, pt, mCardigan, mPants, mSkin, mGrey);
            g.transform.localScale = Vector3.one * 2.0f;
            BuildWalkerFrame(g.transform, mChrome);
            var pw = g.AddComponent<PensionerWalker>();
            pw.pointA = pt - right * (path.width * 0.44f);
            pw.pointB = pt + right * (path.width * 0.44f);
            var trig = g.AddComponent<CapsuleCollider>();
            trig.isTrigger = true;
            trig.height = 1.8f;
            trig.radius = 0.65f;
            trig.center = new Vector3(0f, 0.9f, 0f);
        }
    }

    void BuildWalkerFrame(Transform parent, Material chrome)
    {
        var wf = new GameObject("WalkerFrame").transform;
        wf.SetParent(parent, false);
        wf.localPosition = new Vector3(0f, 0f, 0.56f);
        // Járókeret: két oldalsó lábpár, keresztmerevítő, fogantyúk és kis kerekek
        foreach (float sx in new[] { -0.34f, 0.34f })
        {
            Part(PrimitiveType.Cylinder, wf, new Vector3(sx, 0.46f, 0.18f), new Vector3(0.055f, 0.46f, 0.055f), chrome);
            Part(PrimitiveType.Cylinder, wf, new Vector3(sx, 0.46f, -0.18f), new Vector3(0.055f, 0.46f, 0.055f), chrome);
            Part(PrimitiveType.Cube, wf, new Vector3(sx, 0.92f, 0f), new Vector3(0.07f, 0.07f, 0.42f), chrome);
            Part(PrimitiveType.Cylinder, wf, new Vector3(sx, 0.08f, 0.18f), new Vector3(0.16f, 0.04f, 0.16f), chrome).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        Part(PrimitiveType.Cube, wf, new Vector3(0f, 0.62f, 0.18f), new Vector3(0.72f, 0.055f, 0.055f), chrome);
        Part(PrimitiveType.Cube, wf, new Vector3(0f, 0.90f, 0.18f), new Vector3(0.72f, 0.055f, 0.055f), chrome);
    }

    void BuildMiniCart(Transform parent, Material chrome)
    {
        var cart = new GameObject("PushCart").transform;
        cart.SetParent(parent, false);
        cart.localPosition = new Vector3(0f, 0f, 0.95f);
        // Alap váz + kosár + tolókar + 4 pici kerék (csöves előtte tolja!)
        Part(PrimitiveType.Cube, cart, new Vector3(0f, 0.25f, 0f), new Vector3(0.66f, 0.05f, 0.95f), chrome);
        Part(PrimitiveType.Cube, cart, new Vector3(-0.33f, 0.68f, 0f), new Vector3(0.05f, 0.46f, 0.92f), chrome);
        Part(PrimitiveType.Cube, cart, new Vector3( 0.33f, 0.68f, 0f), new Vector3(0.05f, 0.46f, 0.92f), chrome);
        Part(PrimitiveType.Cube, cart, new Vector3(0f, 0.68f,  0.46f), new Vector3(0.66f, 0.46f, 0.05f), chrome);
        Part(PrimitiveType.Cube, cart, new Vector3(0f, 0.68f, -0.46f), new Vector3(0.66f, 0.46f, 0.05f), chrome);
        Part(PrimitiveType.Cube, cart, new Vector3(0f, 0.46f, 0f), new Vector3(0.64f, 0.04f, 0.90f), chrome);
        Part(PrimitiveType.Cube, cart, new Vector3(0f, 0.96f, -0.52f), new Vector3(0.72f, 0.07f, 0.07f), chrome);
        foreach (float sx in new[] { -0.30f, 0.30f })
            foreach (float sz in new[] { -0.38f, 0.38f })
                Part(PrimitiveType.Cylinder, cart, new Vector3(sx, 0.12f, sz), new Vector3(0.22f, 0.05f, 0.22f), chrome).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
    }

    GameObject PartSolid(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material m)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = sc;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    GameObject BuildPerson(string name, Vector3 pos, Material top, Material leg, Material skin, Material hair)
    {
        var g = new GameObject(name);
        g.transform.SetParent(transform, false);
        g.transform.position = pos;
        Part(PrimitiveType.Cube, g.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.52f, 0.72f, 0.30f), top);
        Part(PrimitiveType.Sphere, g.transform, new Vector3(0f, 1.62f, 0f), new Vector3(0.36f, 0.38f, 0.36f), skin);
        Part(PrimitiveType.Sphere, g.transform, new Vector3(0f, 1.72f, -0.04f), new Vector3(0.38f, 0.22f, 0.36f), hair);
        Part(PrimitiveType.Capsule, g.transform, new Vector3(-0.14f, 0.38f, 0f), new Vector3(0.18f, 0.36f, 0.18f), leg);
        Part(PrimitiveType.Capsule, g.transform, new Vector3( 0.14f, 0.38f, 0f), new Vector3(0.18f, 0.36f, 0.18f), leg);
        return g;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var cars = FindObjectsByType<RaceCar>(FindObjectsSortMode.None);
        for (int i = 0; i < homeless.Count; i++)
        {
            if (homeless[i] == null) continue;
            throwCooldown[i] -= dt;
            if (throwCooldown[i] > 0f) continue;

            RaceCar target = null;
            float bestD = 52f;
            foreach (var c in cars)
            {
                if (c == null || c.Car == null || !c.Car.controlsEnabled) continue;
                float d = Vector3.Distance(homeless[i].position, c.transform.position);
                if (d < bestD) { bestD = d; target = c; }
            }
            if (target != null)
            {
                throwCooldown[i] = Random.Range(3.2f, 5.8f);
                Vector3 leadPos = target.transform.position + target.transform.forward * Random.Range(8f, 16f);
                if (Physics.Raycast(leadPos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    leadPos = hit.point + Vector3.up * 0.05f;
                KoccintosBottleHazard.SpawnThrown(homeless[i].position + Vector3.up * 3.0f, leadPos, Random.value < 0.5f);
            }
        }
    }

    static Material Mat(Shader s, Color c, float smooth)
    {
        var m = new Material(s) { color = c };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        return m;
    }

    static GameObject Part(PrimitiveType t, Transform p, Vector3 pos, Vector3 sc, Material m)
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
}
