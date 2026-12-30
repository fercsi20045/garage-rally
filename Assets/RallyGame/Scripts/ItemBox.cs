using UnityEngine;

// Sonic & SEGA All-Stars Racing stílusú lebegő kérdőjeles doboz (felszedhető fegyver / gyorsító láda).
[ExecuteAlways]
public class ItemBox : MonoBehaviour
{
    public float respawnDelay = 4.5f;

    Transform coreCube, outerFrame;
    Collider triggerCol;
    Renderer[] visRenderers;
    float spinPhase;
    float respawnTimer;
    Vector3 basePos;

    static Material crateMat, frameMat;

    static void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    public static ItemBox Spawn(Transform parent, Vector3 groundPos, Quaternion trackRot)
    {
        EnsureMaterials();
        var root = new GameObject("ItemBox");
        if (parent != null) root.transform.SetParent(parent, false);
        Vector3 hoverPos = groundPos + Vector3.up * 1.18f;
        root.transform.SetPositionAndRotation(hoverPos, trackRot);

        var inner = GameObject.CreatePrimitive(PrimitiveType.Cube);
        inner.name = "CrateCore";
        SafeDestroy(inner.GetComponent<Collider>());
        inner.transform.SetParent(root.transform, false);
        inner.transform.localScale = new Vector3(0.96f, 0.96f, 0.96f);
        inner.GetComponent<MeshRenderer>().sharedMaterial = crateMat;

        var frame = new GameObject("HoloFrame").transform;
        frame.SetParent(root.transform, false);
        // Külső arany-cián sarokkeretek a Sonic stílusú lebegő kapszula hatáshoz
        Vector3[] barPos =
        {
            new Vector3(0f, 0.62f, 0.62f), new Vector3(0f, -0.62f, 0.62f),
            new Vector3(0f, 0.62f, -0.62f), new Vector3(0f, -0.62f, -0.62f),
            new Vector3(0.62f, 0f, 0.62f), new Vector3(-0.62f, 0f, 0.62f),
            new Vector3(0.62f, 0f, -0.62f), new Vector3(-0.62f, 0f, -0.62f),
            new Vector3(0.62f, 0.62f, 0f), new Vector3(-0.62f, 0.62f, 0f),
            new Vector3(0.62f, -0.62f, 0f), new Vector3(-0.62f, -0.62f, 0f),
        };
        Vector3[] barScale =
        {
            new Vector3(1.28f, 0.08f, 0.08f), new Vector3(1.28f, 0.08f, 0.08f),
            new Vector3(1.28f, 0.08f, 0.08f), new Vector3(1.28f, 0.08f, 0.08f),
            new Vector3(0.08f, 1.28f, 0.08f), new Vector3(0.08f, 1.28f, 0.08f),
            new Vector3(0.08f, 1.28f, 0.08f), new Vector3(0.08f, 1.28f, 0.08f),
            new Vector3(0.08f, 0.08f, 1.28f), new Vector3(0.08f, 0.08f, 1.28f),
            new Vector3(0.08f, 0.08f, 1.28f), new Vector3(0.08f, 0.08f, 1.28f),
        };
        for (int i = 0; i < barPos.Length; i++)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SafeDestroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(frame, false);
            bar.transform.localPosition = barPos[i];
            bar.transform.localScale = barScale[i];
            bar.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        }

        var box = root.AddComponent<ItemBox>();
        box.coreCube = inner.transform;
        box.outerFrame = frame;
        box.basePos = hoverPos;
        box.spinPhase = Random.Range(0f, Mathf.PI * 2f);
        box.visRenderers = root.GetComponentsInChildren<Renderer>(true);

        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.65f;
        box.triggerCol = col;
        return box;
    }

    static void EnsureMaterials()
    {
        if (crateMat != null) return;
        Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
        Texture2D qTex = ProceduralTextures.QuestionMarkIcon();
        crateMat = new Material(s) { mainTexture = qTex, color = Color.white };
        crateMat.mainTextureScale = new Vector2(1f, -1f);
        crateMat.mainTextureOffset = new Vector2(0f, 1f);
        if (crateMat.HasProperty("_BaseMap"))
        {
            crateMat.SetTexture("_BaseMap", qTex);
            crateMat.SetTextureScale("_BaseMap", new Vector2(1f, -1f));
            crateMat.SetTextureOffset("_BaseMap", new Vector2(0f, 1f));
        }
        if (crateMat.HasProperty("_BaseColor")) crateMat.SetColor("_BaseColor", Color.white);

        frameMat = new Material(s) { color = new Color(0.24f, 0.90f, 1.0f, 1f) };
        if (frameMat.HasProperty("_BaseColor")) frameMat.SetColor("_BaseColor", new Color(0.24f, 0.90f, 1.0f, 1f));
    }

    void OnEnable()
    {
        EnsureMaterials();
        if (coreCube == null)
        {
            basePos = transform.position;
            visRenderers = GetComponentsInChildren<Renderer>(true);
            triggerCol = GetComponent<Collider>();
            coreCube = transform.Find("CrateCore");
            outerFrame = transform.Find("HoloFrame");
        }
        if (coreCube != null) coreCube.GetComponent<MeshRenderer>().sharedMaterial = crateMat;
        if (outerFrame != null)
            foreach (var mr in outerFrame.GetComponentsInChildren<MeshRenderer>(true))
                mr.sharedMaterial = frameMat;
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        if (respawnTimer > 0f)
        {
            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f) SetAvailable(true);
            return;
        }

        spinPhase += Time.deltaTime;
        float bob = Mathf.Sin(spinPhase * 2.6f) * 0.22f;
        transform.position = basePos + Vector3.up * bob;
        if (coreCube) coreCube.localRotation = Quaternion.Euler(Mathf.Sin(spinPhase * 1.4f) * 14f, spinPhase * 105f, Mathf.Cos(spinPhase * 1.1f) * 10f);
        if (outerFrame) outerFrame.localRotation = Quaternion.Euler(22f, -spinPhase * 65f, 18f);
    }

    void SetAvailable(bool active)
    {
        if (triggerCol) triggerCol.enabled = active;
        if (visRenderers != null)
            for (int i = 0; i < visRenderers.Length; i++)
                if (visRenderers[i] != null) visRenderers[i].enabled = active;
    }

    void OnTriggerEnter(Collider other)
    {
        if (respawnTimer > 0f || other == null) return;
        var rc = other.GetComponentInParent<RaceCar>();
        if (rc == null) return;
        var pu = rc.GetComponent<CarPowerups>() ?? rc.gameObject.AddComponent<CarPowerups>();
        if (pu.heldItem == PowerupType.None)
        {
            PowerupType pick = PowerupType.None;
            // Űrlény csészealj: csak az utolsó 2 versenyzőnek, nem az utolsó körben, 5% eséllyel!
            if (GameSession.Mode != GameMode.TimeTrial && rc.CurrentLap < GameSession.Laps)
            {
                int totalCars = FindObjectsByType<RaceCar>(FindObjectsSortMode.None).Length;
                if (totalCars >= 3 && rc.position >= totalCars - 1 && Random.value < 0.05f)
                    pick = PowerupType.AlienUFO;
            }
            if (pick == PowerupType.None)
            {
                int roll = Random.Range(0, 8);
                pick = roll == 0 ? PowerupType.MagicMushroom
                     : (roll == 1 ? PowerupType.SmokeJoint
                     : (roll == 2 ? PowerupType.TurboBoost
                     : (roll == 3 ? PowerupType.PenisRocket
                     : (roll == 4 ? PowerupType.TrafficCone
                     : (roll == 5 ? PowerupType.Shield
                     : (roll == 6 ? PowerupType.OilBarrel : PowerupType.HomingMissile))))));
            }
            pu.GrantItem(pick);
        }

        if (rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayBeep(true);
        }

        respawnTimer = respawnDelay;
        SetAvailable(false);
    }
}
