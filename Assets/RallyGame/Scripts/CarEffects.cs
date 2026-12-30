using System.Collections.Generic;
using UnityEngine;

// Vizuális effektek az autóra:
// - Lágy, valósághű porfelhők murván/aszfalton + vízcsobbanás tóban
// - Tartós keréknyomok (skidmarks)
// - Nitro/Boost lángok + fényszórók (alagútban és esőben is!)
[RequireComponent(typeof(CarController))]
public class CarEffects : MonoBehaviour
{
    CarController car;
    ParticleSystem dustPs, splashPs, sparkPs;
    ParticleSystem nitroPsL, nitroPsR;
    Light headlightSpot;
    Transform steeringWheel;
    MeshRenderer[] headlightBeamCones;

    SkidRibbon skidL, skidR;
    bool prevSkid;
    float dustTimer, splashTimer;

    static Material dustMat, splashMat, nitroMat, skidMat, beamMat;

    void Awake()
    {
        car = GetComponent<CarController>();
        car.OnWaterSplash += HandleWaterSplash;
        car.OnCarImpact += HandleCarImpact;
        car.OnBananaSlip += HandleBananaSlip;
    }

    void OnDestroy()
    {
        if (car != null)
        {
            car.OnWaterSplash -= HandleWaterSplash;
            car.OnCarImpact -= HandleCarImpact;
            car.OnBananaSlip -= HandleBananaSlip;
        }
        if (skidL != null) skidL.Dispose();
        if (skidR != null) skidR.Dispose();
    }

    void HandleBananaSlip(Vector3 pos)
    {
        if (sparkPs != null)
        {
            for (int k = 0; k < 18; k++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = pos + Random.insideUnitSphere * 0.4f + Vector3.up * 0.4f,
                    velocity = Random.insideUnitSphere * 5.2f + Vector3.up * Random.Range(2.5f, 5.5f),
                    startSize = Random.Range(0.28f, 0.56f),
                    startLifetime = Random.Range(0.32f, 0.62f),
                    startColor = new Color(1.0f, 0.88f, 0.14f, 0.95f),
                };
                sparkPs.Emit(ep, 1);
            }
        }
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayImpact(0.55f);
    }

    void HandleCarImpact(Vector3 point, float strength)
    {
        if (sparkPs != null)
        {
            for (int k = 0; k < 14; k++)
            {
                var ep = new ParticleSystem.EmitParams
                {
                    position = point + Random.insideUnitSphere * 0.25f,
                    velocity = Random.insideUnitSphere * (4.5f + strength * 6f) + Vector3.up * Random.Range(1.5f, 4.5f),
                    startSize = Random.Range(0.18f, 0.42f),
                    startLifetime = Random.Range(0.18f, 0.38f),
                    startColor = Color.Lerp(new Color(1f, 0.86f, 0.28f, 1f), new Color(1f, 0.42f, 0.08f, 1f), Random.value),
                };
                sparkPs.Emit(ep, 1);
            }
        }
        var rc = GetComponent<RaceCar>();
        if (rc != null && rc.isPlayer && strength > 0.2f)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayImpact(strength);
        }
    }

    readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    readonly List<GameObject> activeDebris = new List<GameObject>();

    public void RestoreIntactVisuals()
    {
        for (int i = 0; i < hiddenRenderers.Count; i++)
            if (hiddenRenderers[i] != null) hiddenRenderers[i].enabled = true;
        hiddenRenderers.Clear();
        for (int i = 0; i < activeDebris.Count; i++)
            if (activeDebris[i] != null) Destroy(activeDebris[i]);
        activeDebris.Clear();
        var cp = transform.Find("ChassisPivot");
        if (cp != null) cp.localScale = Vector3.one;
    }

    // 3 másodperces újraösszeállási animáció: a szétszóródott roncsok visszarepülnek és összeáll az autó!
    public void BeginReassemble(float duration = 3.0f)
    {
        StartCoroutine(ReassembleRoutine(duration));
    }

    public void FinishReassemble()
    {
        StopAllCoroutines();
        RestoreIntactVisuals();
    }

    System.Collections.IEnumerator ReassembleRoutine(float dur)
    {
        var startPos = new List<Vector3>();
        var startRot = new List<Quaternion>();
        var startScale = new List<Vector3>();
        var debrisList = new List<Transform>();
        for (int i = 0; i < activeDebris.Count; i++)
        {
            var d = activeDebris[i];
            if (d == null) continue;
            var drb = d.GetComponent<Rigidbody>();
            if (drb != null) drb.isKinematic = true;
            var dcol = d.GetComponent<Collider>();
            if (dcol != null) dcol.enabled = false;
            debrisList.Add(d.transform);
            startPos.Add(d.transform.position);
            startRot.Add(d.transform.rotation);
            startScale.Add(d.transform.localScale);
        }

        Transform cp = transform.Find("ChassisPivot");
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / dur);
            float e = u * u * (3f - 2f * u);
            Vector3 goal = transform.position + Vector3.up * 0.65f;
            for (int i = 0; i < debrisList.Count; i++)
            {
                if (debrisList[i] == null) continue;
                debrisList[i].position = Vector3.Lerp(startPos[i], goal, e);
                debrisList[i].rotation = Quaternion.Slerp(startRot[i], transform.rotation, e);
                debrisList[i].localScale = Vector3.Lerp(startScale[i], Vector3.one * 0.1f, e);
            }
            if (cp != null)
            {
                float s = Mathf.SmoothStep(0.05f, 1.0f, Mathf.Clamp01((u - 0.15f) / 0.85f));
                cp.localScale = Vector3.one * s;
            }
            if (u > 0.30f)
            {
                for (int i = 0; i < hiddenRenderers.Count; i++)
                    if (hiddenRenderers[i] != null) hiddenRenderers[i].enabled = true;
            }
            yield return null;
        }
        RestoreIntactVisuals();
    }

    public void SpawnShatterExplosion(Vector3 pos)
    {
        SpawnExplosion(pos);

        // Eredeti ép alkatrészek elrejtése és fizikai roncsdarabok szétszórása!
        RestoreIntactVisuals();
        var rbSelf = GetComponent<Rigidbody>();
        Vector3 inheritVel = rbSelf ? rbSelf.linearVelocity * 0.45f : Vector3.zero;
        var myCols = GetComponentsInChildren<Collider>(true);

        Material sampleBodyMat = null;
        Material sampleRimMat = null;

        // 1. A 4 kerék látványosan leszakad és elgurul / repül
        string[] wheelRoots = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };
        for (int w = 0; w < wheelRoots.Length; w++)
        {
            Transform wt = transform.Find(wheelRoots[w]);
            if (wt == null) continue;
            var piece = new GameObject("DebrisWheel_" + w);
            piece.transform.SetPositionAndRotation(wt.position, wt.rotation);
            var mr0 = wt.GetComponentInChildren<MeshRenderer>();
            if (sampleRimMat == null && mr0 != null) sampleRimMat = mr0.sharedMaterial;

            var tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.transform.SetParent(piece.transform, false);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            float d = (car != null ? car.wheelRadius * 2f : 0.74f);
            tire.transform.localScale = new Vector3(d, d * 0.22f, d);
            Destroy(tire.GetComponent<Collider>());
            if (mr0 != null) tire.GetComponent<MeshRenderer>().sharedMaterial = mr0.sharedMaterial;

            var sc = piece.AddComponent<SphereCollider>();
            sc.radius = d * 0.45f;
            IgnoreCarCollisions(sc, myCols);
            var prb = piece.AddComponent<Rigidbody>();
            prb.mass = 22f;
            Vector3 radial = (wt.position - pos).normalized;
            if (radial.sqrMagnitude < 0.05f) radial = Random.onUnitSphere;
            prb.linearVelocity = inheritVel + radial * Random.Range(7.5f, 13.5f) + Vector3.up * Random.Range(6.0f, 12.5f);
            prb.angularVelocity = Random.insideUnitSphere * 14f;
            activeDebris.Add(piece);
            Destroy(piece, 3.6f);
        }

        // 2. Karosszéria darabok (motorháztető, ajtók, lökhárítók, tető, csomagtartó) szétszórása
        Transform chassis = transform.Find("ChassisPivot") ?? transform;
        foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r == null || !r.enabled) continue;
            if (r.gameObject.name.StartsWith("LightCone_")) { r.enabled = false; hiddenRenderers.Add(r); continue; }
            if (sampleBodyMat == null && r.transform.IsChildOf(chassis)) sampleBodyMat = r.sharedMaterial;
            r.enabled = false;
            hiddenRenderers.Add(r);
        }

        Vector3[] chunkSizes =
        {
            new Vector3(1.15f, 0.14f, 0.95f), // motorháztető
            new Vector3(1.20f, 0.16f, 1.05f), // tetőpanel
            new Vector3(0.22f, 0.48f, 1.05f), // bal ajtó
            new Vector3(0.22f, 0.48f, 1.05f), // jobb ajtó
            new Vector3(1.45f, 0.24f, 0.34f), // első lökhárító
            new Vector3(1.42f, 0.24f, 0.34f), // hátsó lökhárító
            new Vector3(0.45f, 0.20f, 0.45f), // sárvédő / alkatrész
            new Vector3(0.42f, 0.18f, 0.52f), // motorblokk / futómű
        };
        Vector3[] chunkOffsets =
        {
            new Vector3(0f, 0.72f, 1.15f),
            new Vector3(0f, 1.18f, -0.10f),
            new Vector3(-0.78f, 0.62f, 0.05f),
            new Vector3(0.78f, 0.62f, 0.05f),
            new Vector3(0f, 0.35f, 1.85f),
            new Vector3(0f, 0.38f, -1.85f),
            new Vector3(-0.62f, 0.55f, 1.25f),
            new Vector3(0.45f, 0.52f, -1.10f),
        };
        for (int k = 0; k < chunkSizes.Length; k++)
        {
            var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "DebrisShard_" + k;
            shard.transform.position = transform.TransformPoint(chunkOffsets[k]);
            shard.transform.rotation = transform.rotation * Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(-15f, 15f), Random.Range(-15f, 15f));
            shard.transform.localScale = chunkSizes[k];
            var sr = shard.GetComponent<MeshRenderer>();
            if (k >= 6 && sampleRimMat != null) sr.sharedMaterial = sampleRimMat;
            else if (sampleBodyMat != null) sr.sharedMaterial = sampleBodyMat;
            else sr.sharedMaterial = GetDustMat();

            var bc = shard.GetComponent<BoxCollider>();
            IgnoreCarCollisions(bc, myCols);
            var srb = shard.AddComponent<Rigidbody>();
            srb.mass = Random.Range(16f, 28f);
            Vector3 outDir = (shard.transform.position - pos + Vector3.up * 0.45f).normalized + Random.insideUnitSphere * 0.35f;
            srb.linearVelocity = inheritVel + outDir.normalized * Random.Range(8f, 16f) + Vector3.up * Random.Range(5f, 13f);
            srb.angularVelocity = Random.insideUnitSphere * 11f;
            activeDebris.Add(shard);
            Destroy(shard, 3.6f);
        }
    }

    static void IgnoreCarCollisions(Collider debrisCol, Collider[] myCols)
    {
        if (debrisCol == null) return;
        for (int i = 0; i < myCols.Length; i++)
            if (myCols[i] != null) Physics.IgnoreCollision(debrisCol, myCols[i], true);
        foreach (var rc in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
        {
            if (rc == null) continue;
            foreach (var c in rc.GetComponentsInChildren<Collider>(true))
                if (c != null) Physics.IgnoreCollision(debrisCol, c, true);
        }
    }

    public void SpawnExplosion(Vector3 pos)
    {
        EnsureSplashPs();
        var go = new GameObject("SkyExplosionFX");
        go.transform.position = pos;

        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = false;
        main.duration = 0.6f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 18f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 1.05f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0.3f;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 55) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.9f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.92f, 0.45f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.06f), 0.35f), new GradientColorKey(new Color(0.18f, 0.16f, 0.15f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.4f), new GradientAlphaKey(0f, 1f) }
        );
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = GetDustMat();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();

        var fl = new GameObject("ExplosionFlash");
        fl.transform.SetParent(go.transform, false);
        var l = fl.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.56f, 0.16f);
        l.range = 32f;
        l.intensity = 35f;

        Destroy(go, 1.8f);

        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayExplosion();
    }

    void HandleWaterSplash()
    {
        if (splashPs != null)
        {
            for (int k = 0; k < 22; k++)
                EmitSplash(transform.position + Random.insideUnitSphere * 0.9f, 5.5f);
        }
        var rc = GetComponent<RaceCar>();
        if (rc != null && rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlaySplash(Mathf.Clamp01(car.SpeedKmh / 65f + 0.35f));
        }
    }

    public void RefreshVisualAnchors()
    {
        steeringWheel = CarModels.FindDeep(transform, "SteeringWheel");

        var np0 = CarModels.FindDeep(transform, "NitroPoint_0");
        var np1 = CarModels.FindDeep(transform, "NitroPoint_1");
        if (nitroPsL == null && np0 != null) nitroPsL = CreateNitroPs(np0);
        if (nitroPsR == null && np1 != null) nitroPsR = CreateNitroPs(np1);

        var hl = CarModels.FindDeep(transform, "HeadlightAnchor");
        if (hl != null && headlightSpot == null)
        {
            var lgo = new GameObject("HeadlightSpot");
            lgo.transform.SetParent(hl, false);
            lgo.transform.localPosition = new Vector3(0f, 0.12f, 0.1f);
            lgo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            headlightSpot = lgo.AddComponent<Light>();
            headlightSpot.type = LightType.Spot;
            headlightSpot.color = new Color(1f, 0.96f, 0.84f);
            headlightSpot.spotAngle = 58f;
            headlightSpot.range = 32f;
            headlightSpot.intensity = 3.2f;

            headlightBeamCones = new MeshRenderer[2];
            var quadMesh = new Mesh { name = "LightConeQuad" };
            quadMesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
            quadMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quadMesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
            quadMesh.RecalculateNormals();
            for (int i = 0; i < 2; i++)
            {
                var cone = new GameObject("LightCone_" + i);
                cone.transform.SetParent(hl, false);
                cone.transform.localPosition = new Vector3(i == 0 ? -0.45f : 0.45f, -0.22f, 2.3f);
                cone.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cone.transform.localScale = new Vector3(1.1f, 4.4f, 1f);
                cone.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                var mr = cone.AddComponent<MeshRenderer>();
                mr.sharedMaterial = GetBeamMat();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                headlightBeamCones[i] = mr;
            }
        }
    }

    void Start()
    {
        EnsureDustPs();
        EnsureSplashPs();
        EnsureSparkPs();
        RefreshVisualAnchors();
        skidL = new SkidRibbon("Skid_L", GetSkidMat());
        skidR = new SkidRibbon("Skid_R", GetSkidMat());
    }

    void Update()
    {
        if (steeringWheel != null)
            steeringWheel.localRotation = Quaternion.Euler(22f, 0f, -car.CurrentSteer * 115f);

        bool rainy = GameSession.ActiveWeather == WeatherType.Rainy;
        float brakeGlow = (!car.controlsEnabled || car.CurrentBrake > 0.1f || car.CurrentHandbrake) ? 1.0f : 0.0f;
        float headGlow = rainy ? 2.2f : 1.0f;
        CarPaint.SetLights(gameObject, brakeGlow, headGlow);

        if (headlightSpot != null)
            headlightSpot.intensity = rainy ? 8.5f : 2.8f;
        if (headlightBeamCones != null)
        {
            foreach (var c in headlightBeamCones)
                if (c) c.enabled = rainy || car.SpeedKmh > 10f;
        }

        bool boosting = car.BoostVisualActive;
        TogglePs(nitroPsL, boosting);
        TogglePs(nitroPsR, boosting);

        // Vízcsobbanás tóban vezetés közben
        if (car.InWater && splashPs != null && car.SpeedKmh > 5f)
        {
            splashTimer -= Time.deltaTime;
            if (splashTimer <= 0f)
            {
                splashTimer = 0.035f;
                for (int w = 0; w < 4 && w < car.wheelPoints.Length; w++)
                    EmitSplash(car.wheelPoints[w].position, 2.8f);
            }
        }

        bool dusty = car.Grounded && !car.InWater && (car.OnGravel || car.OffTrack || car.SlipAmount > 0.28f) && car.SpeedKmh > 16f;
        if (dusty && dustPs != null)
        {
            dustTimer -= Time.deltaTime;
            float rate = (car.OnGravel ? 0.038f : 0.068f) / Mathf.Lerp(0.8f, 1.8f, car.SlipAmount);
            if (dustTimer <= 0f)
            {
                dustTimer = rate;
                EmitDust(car.wheelPoints[2].position, car.OnGravel || car.OffTrack);
                EmitDust(car.wheelPoints[3].position, car.OnGravel || car.OffTrack);
            }
        }

        bool skidding = car.Grounded && !car.InWater && (car.Drifting || car.SlipAmount > 0.30f || car.OnGravel && car.SpeedKmh > 35f);
        if (skidding && car.wheelPoints != null && car.wheelPoints.Length >= 4)
        {
            Vector3 pL = car.wheelPoints[2].position; pL.y = car.WheelGroundY(2) + 0.04f;
            Vector3 pR = car.wheelPoints[3].position; pR.y = car.WheelGroundY(3) + 0.04f;
            Color sc = car.OnGravel ? new Color(0.24f, 0.17f, 0.11f, 0.50f) : new Color(0.05f, 0.05f, 0.06f, 0.54f);
            skidL.AddPoint(pL, transform.right, sc, !prevSkid);
            skidR.AddPoint(pR, transform.right, sc, !prevSkid);
            prevSkid = true;
        }
        else
        {
            prevSkid = false;
        }
    }

    void EmitDust(Vector3 wheelPos, bool warmTan)
    {
        var ep = new ParticleSystem.EmitParams
        {
            position = wheelPos + new Vector3(Random.Range(-0.25f, 0.25f), -0.10f, Random.Range(-0.25f, 0.25f)),
            velocity = -transform.forward * 2.2f + Vector3.up * Random.Range(0.7f, 1.8f) + Random.insideUnitSphere * 0.5f,
            startSize = Random.Range(0.9f, 1.8f),
            startLifetime = Random.Range(0.50f, 0.90f),
            startColor = warmTan ? new Color(0.68f, 0.58f, 0.45f, 0.44f) : new Color(0.84f, 0.85f, 0.86f, 0.38f),
        };
        dustPs.Emit(ep, 1);
    }

    void EmitSplash(Vector3 pos, float upForce)
    {
        var ep = new ParticleSystem.EmitParams
        {
            position = pos + new Vector3(Random.Range(-0.3f, 0.3f), 0.15f, Random.Range(-0.3f, 0.3f)),
            velocity = Random.insideUnitSphere * 3.5f + Vector3.up * Random.Range(upForce * 0.6f, upForce * 1.3f),
            startSize = Random.Range(0.45f, 1.1f),
            startLifetime = Random.Range(0.35f, 0.72f),
            startColor = new Color(0.82f, 0.94f, 1.0f, 0.72f),
        };
        splashPs.Emit(ep, 1);
    }

    void EnsureDustPs()
    {
        var go = new GameObject("DustEmitter");
        go.transform.SetParent(transform, false);
        dustPs = go.AddComponent<ParticleSystem>();
        var main = dustPs.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 160;
        var em = dustPs.emission; em.enabled = false;
        var sz = dustPs.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 2.3f)));
        var col = dustPs.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0.65f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = GetDustMat();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void EnsureSplashPs()
    {
        var go = new GameObject("SplashEmitter");
        go.transform.SetParent(transform, false);
        splashPs = go.AddComponent<ParticleSystem>();
        var main = splashPs.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1.6f;
        main.maxParticles = 180;
        var em = splashPs.emission; em.enabled = false;
        var sz = splashPs.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.5f)));
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = GetSplashMat();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void EnsureSparkPs()
    {
        if (sparkPs != null) return;
        var go = new GameObject("SparkEmitter");
        go.transform.SetParent(transform, false);
        sparkPs = go.AddComponent<ParticleSystem>();
        var main = sparkPs.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 1.4f;
        main.maxParticles = 120;
        var em = sparkPs.emission; em.enabled = false;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.sharedMaterial = GetDustMat();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static ParticleSystem CreateNitroPs(Transform anchor)
    {
        var go = new GameObject("NitroFlame");
        go.transform.SetParent(anchor, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 0.16f;
        main.startSpeed = 12f;
        main.startSize = 0.42f;
        main.startColor = new Color(0.18f, 0.92f, 1f, 0.95f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = ps.emission; em.rateOverTime = 80f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.05f;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1.1f), new Keyframe(1f, 0.05f)));
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = GetNitroMat();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Stop();
        return ps;
    }

    static void TogglePs(ParticleSystem ps, bool active)
    {
        if (!ps) return;
        if (active && !ps.isPlaying) ps.Play();
        else if (!active && ps.isPlaying) ps.Stop();
    }

    static Texture2D MakeSoftDiscTex()
    {
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }

    static Material GetDustMat()
    {
        if (dustMat != null) return dustMat;
        var s = Shader.Find("Sprites/Default")
             ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/ParticlesUnlitMat")?.shader;
        dustMat = new Material(s) { mainTexture = MakeSoftDiscTex(), color = Color.white };
        return dustMat;
    }

    static Material GetSplashMat()
    {
        if (splashMat != null) return splashMat;
        var s = Shader.Find("Sprites/Default")
             ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/ParticlesUnlitMat")?.shader;
        splashMat = new Material(s) { mainTexture = MakeSoftDiscTex(), color = new Color(0.88f, 0.96f, 1f, 0.85f) };
        return splashMat;
    }

    static Material GetNitroMat()
    {
        if (nitroMat != null) return nitroMat;
        var s = Shader.Find("Universal Render Pipeline/Particles/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/ParticlesUnlitMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/UnlitMat")?.shader
             ?? Shader.Find("Standard");
        nitroMat = new Material(s);
        nitroMat.color = new Color(0.25f, 0.95f, 1f, 1f);
        if (nitroMat.HasProperty("_BaseColor")) nitroMat.SetColor("_BaseColor", new Color(0.25f, 0.95f, 1f, 1f));
        return nitroMat;
    }

    static Material GetSkidMat()
    {
        if (skidMat != null) return skidMat;
        var s = Shader.Find("Sprites/Default")
             ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/UnlitMat")?.shader;
        skidMat = new Material(s) { color = Color.white };
        return skidMat;
    }

    static Material GetBeamMat()
    {
        if (beamMat != null) return beamMat;
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float fx = Mathf.Abs(x / 63f * 2f - 1f);
                float fy = y / 63f;
                float a = Mathf.Clamp01(1f - fx * 1.15f) * Mathf.Clamp01(1f - fy) * 0.28f;
                tex.SetPixel(x, y, new Color(1f, 0.96f, 0.78f, a));
            }
        tex.Apply();
        var s = Shader.Find("Sprites/Default")
             ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/UnlitMat")?.shader;
        beamMat = new Material(s) { mainTexture = tex };
        return beamMat;
    }

    class SkidRibbon
    {
        const int MaxSegs = 220;
        readonly GameObject go;
        readonly Mesh mesh;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color32> cols = new List<Color32>();
        readonly List<int> tris = new List<int>();
        Vector3 lastPos;
        bool hasLast;

        public SkidRibbon(string name, Material mat)
        {
            go = new GameObject(name);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void AddPoint(Vector3 pos, Vector3 right, Color col, bool breakStrip)
        {
            if (breakStrip || !hasLast)
            {
                lastPos = pos;
                hasLast = true;
                return;
            }
            if ((pos - lastPos).sqrMagnitude < 0.35f * 0.35f) return;

            Vector3 r = right.normalized * 0.16f;
            int idx = verts.Count;
            verts.Add(lastPos - r); verts.Add(lastPos + r);
            verts.Add(pos - r); verts.Add(pos + r);
            Color32 c32 = col;
            cols.Add(c32); cols.Add(c32); cols.Add(c32); cols.Add(c32);
            tris.Add(idx); tris.Add(idx + 2); tris.Add(idx + 1);
            tris.Add(idx + 1); tris.Add(idx + 2); tris.Add(idx + 3);
            lastPos = pos;

            if (verts.Count > MaxSegs * 4)
            {
                verts.RemoveRange(0, 4);
                cols.RemoveRange(0, 4);
                tris.RemoveRange(0, 6);
                for (int i = 0; i < tris.Count; i++) tris[i] -= 4;
            }
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0);
        }

        public void Dispose()
        {
            if (go) Object.Destroy(go);
            if (mesh) Object.Destroy(mesh);
        }
    }
}
