using UnityEngine;

// Kameranézetek 1 fős vagy max. 4 fős osztott képernyős módhoz (játékosonként külön kamerával):
// 0 = Követő nézet, 1 = Emelt követő nézet, 2 = Belső pilótafülke, 3 = Felülnézet
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public int mode = 0;
    public int playerIndex = 0;
    public int totalHumans = 1;

    CarController tcar;
    CarPowerups tpowerups;
    Rigidbody trb;
    Camera cam;
    Vector3 lead;
    Vector3 smoothVelDir = Vector3.forward;
    Transform driverHead;
    ParticleSystem rainPs;
    bool isTallBus;
    float mushroomFlipBlend;

    public static readonly string[] ModeNames = { "Követő", "Emelt követő", "Pilótafülke", "Felülnézet" };

    string ModeKey => playerIndex == 0 ? "camMode" : "camMode_p" + playerIndex;

    public void SetTarget(Transform t, int pIndex = 0, int humans = 1)
    {
        target = t;
        playerIndex = pIndex;
        totalHumans = Mathf.Max(1, humans);
        trb = t ? t.GetComponent<Rigidbody>() : null;
        tcar = t ? t.GetComponent<CarController>() : null;
        tpowerups = t ? t.GetComponent<CarPowerups>() : null;
        cam = GetComponent<Camera>();
        if (cam != null)
        {
            var urpData = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()
                       ?? cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpData.renderPostProcessing = true;
        }
        driverHead = t ? CarModels.FindDeep(t, "Head") : null;
        isTallBus = t != null && CarModels.FindDeep(t, "BattleBalloon") != null;
        mode = PlayerPrefs.GetInt(ModeKey, 0);
        if (t)
        {
            smoothVelDir = t.forward;
            SnapNow();
        }
        if (GameSession.ActiveWeather == WeatherType.Rainy && playerIndex == 0) EnsureRain();
    }

    void EnsureRain()
    {
        if (rainPs != null) return;
        var go = new GameObject("RainEffect");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 7f, 10f);
        go.transform.localRotation = Quaternion.Euler(78f, 0f, -12f);
        rainPs = go.AddComponent<ParticleSystem>();
        var main = rainPs.main;
        main.loop = true;
        main.startSpeed = 28f;
        main.startLifetime = 0.7f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.08f);
        main.startColor = new Color(0.75f, 0.85f, 0.96f, 0.45f);
        main.maxParticles = 900;
        var em = rainPs.emission; em.rateOverTime = 550f;
        var sh = rainPs.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(28f, 22f, 2f);
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.lengthScale = 6.5f;
        rend.velocityScale = 0.06f;
        var s = Shader.Find("Sprites/Default")
             ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
             ?? Shader.Find("Universal Render Pipeline/Unlit")
             ?? Resources.Load<Material>("ShaderRefs/UnlitMat")?.shader;
        rend.sharedMaterial = new Material(s) { color = new Color(0.8f, 0.9f, 1f, 0.45f) };
        rainPs.Play();
    }

    void SnapNow()
    {
        if (mode == 3)
        {
            transform.position = target.position + new Vector3(0f, 40f, -18f);
            transform.rotation = Quaternion.LookRotation(target.position - transform.position);
        }
        else
        {
            Vector3 fwd = target.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            float d = isTallBus ? 10.4f : 6.4f;
            float h = isTallBus ? 5.9f : 2.5f;
            transform.position = target.position - fwd * d + Vector3.up * h;
            transform.rotation = Quaternion.LookRotation(target.position + fwd * 5f + Vector3.up * (isTallBus ? 1.6f : 1.1f) - transform.position);
        }
    }

    void LateUpdate()
    {
        if (!target) return;
        if (RallyInput.CameraPressedFor(playerIndex, totalHumans))
        {
            mode = (mode + 1) % 4;
            PlayerPrefs.SetInt(ModeKey, mode);
        }

        if (driverHead == null) driverHead = CarModels.FindDeep(target, "Head");
        if (driverHead != null) driverHead.gameObject.SetActive(mode != 2);

        float dt = Time.deltaTime;
        Vector3 vel = trb ? trb.linearVelocity : Vector3.zero;
        Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
        float speed = flatVel.magnitude;

        if (cam != null)
        {
            cam.nearClipPlane = 0.16f;
            float baseFov = mode == 2 ? 64f : (mode == 3 ? 45f : (totalHumans == 2 ? 60f : 56f));
            float speedFov = Mathf.Clamp01(speed / 55f) * 8f + (tcar != null && tcar.Boosting ? 9f : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + speedFov, 7f * dt);
        }

        Vector3 lookGoal = target.position + target.forward * 5.5f + Vector3.up * 1.15f;

        if (mode == 0 || mode == 1)
        {
            Vector3 fwd = target.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 aimDir = speed > 6f ? Vector3.Slerp(fwd, flatVel.normalized, 0.32f) : fwd;
            smoothVelDir = Vector3.Slerp(smoothVelDir, aimDir, 1f - Mathf.Exp(-7.5f * dt));

            float dist = (isTallBus ? (mode == 0 ? 10.4f : 13.0f) : (mode == 0 ? 6.2f : 9.4f)) + (tcar != null && tcar.Boosting ? 0.55f : 0f);
            float height = isTallBus ? (mode == 0 ? 5.9f : 7.8f) : (mode == 0 ? 2.45f : 5.2f);
            float lookUp = isTallBus ? 1.6f : (mode == 0 ? 1.15f : 0.9f);
            float lookAheadDist = isTallBus ? 7.5f : (mode == 0 ? 5.5f : 7.0f);

            Vector3 desiredPos = target.position - smoothVelDir * dist + Vector3.up * height;
            transform.position = Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-12f * dt));
            lookGoal = target.position + fwd * lookAheadDist + Vector3.up * lookUp;
            Quaternion desiredRot = Quaternion.LookRotation(lookGoal - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, 1f - Mathf.Exp(-14f * dt));
        }
        else if (mode == 2)
        {
            Transform chassis = target.Find("ChassisPivot") ?? target;
            Vector3 localEye = new Vector3(-0.30f, 1.24f, 0.12f);
            Transform seat = CarModels.FindDeep(target, "SeatedDriver");
            if (isTallBus && seat != null)
                localEye = seat.localPosition + new Vector3(0f, 0.52f, 0.18f);
            else if (seat != null && Mathf.Abs(seat.localPosition.x) < 0.05f)
                localEye = new Vector3(0f, 1.02f, 0.05f);
            transform.position = chassis.TransformPoint(localEye);
            Quaternion look = Quaternion.LookRotation(chassis.forward + chassis.up * -0.04f, chassis.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-24f * dt));
        }
        else
        {
            lead = Vector3.Lerp(lead, Vector3.ClampMagnitude(flatVel * 0.35f, 18f), 2f * dt);
            float zoom = 1f + Mathf.Clamp01(speed / 50f) * 0.45f;
            Vector3 desired = target.position + lead + new Vector3(0f, 42f * zoom, -20f * zoom);
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * dt));
            Quaternion look = Quaternion.LookRotation(target.position + lead * 0.6f - transform.position);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-5f * dt));
        }

        // Mindig maradjon a kamera a földfelszín fölött (semmiképpen ne lehessen benézni a föld alá)!
        KeepCameraAboveGround(lookGoal);

        // Varázsgomba: a kép azonnal pontosan 180°-kal fordul meg és FIXEN marad (semmi billegés / oldaldőlés)!
        if (tpowerups == null && target != null) tpowerups = target.GetComponent<CarPowerups>();
        if (tpowerups != null && tpowerups.MushroomActive)
            transform.rotation *= Quaternion.Euler(0f, 0f, 180f);
    }

    // A kamera SOHA nem kerülhet a föld alá: tereptakarás + többpontos földfelszín feletti tartás
    static readonly RaycastHit[] camHits = new RaycastHit[32];

    bool SolidGround(RaycastHit h)
    {
        var c = h.collider;
        if (c == null || c.isTrigger) return false;
        if (h.rigidbody != null) return false;
        if (target != null && c.transform.IsChildOf(target)) return false;
        if (c.GetComponent<BreakableGuardrail>() != null || c.GetComponent<Barrier>() != null) return false;
        if (c.bounds.size.sqrMagnitude < 9f) return false;
        return true;
    }

    float SampleGroundY(Vector3 xzPos, float focusY)
    {
        float startY = Mathf.Max(xzPos.y, focusY) + 8.0f;
        int m = Physics.RaycastNonAlloc(new Vector3(xzPos.x, startY, xzPos.z), Vector3.down, camHits, 75f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float lowestCeilingY = float.PositiveInfinity;
        for (int i = 0; i < m; i++)
        {
            if (!SolidGround(camHits[i])) continue;
            if (camHits[i].normal.y < -0.25f && camHits[i].point.y > focusY + 0.35f)
                lowestCeilingY = Mathf.Min(lowestCeilingY, camHits[i].point.y);
        }

        float groundY = float.NegativeInfinity;
        for (int i = 0; i < m; i++)
        {
            if (!SolidGround(camHits[i])) continue;
            if (camHits[i].normal.y < 0.20f) continue;
            if (camHits[i].point.y > lowestCeilingY - 0.1f) continue;
            groundY = Mathf.Max(groundY, camHits[i].point.y);
        }

        // Ha magasabb domboldal van mögöttünk, magasabbról is ellenőrizzük
        if (float.IsNegativeInfinity(groundY))
        {
            int hm = Physics.RaycastNonAlloc(new Vector3(xzPos.x, Mathf.Max(xzPos.y, focusY) + 45f, xzPos.z), Vector3.down, camHits, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hm; i++)
            {
                if (!SolidGround(camHits[i])) continue;
                if (camHits[i].normal.y < 0.20f) continue;
                groundY = Mathf.Max(groundY, camHits[i].point.y);
            }
        }
        return groundY;
    }

    void KeepCameraAboveGround(Vector3 lookGoal)
    {
        if (target == null) return;
        Vector3 pos = transform.position;
        Vector3 origPos = pos;
        Vector3 focus = target.position + Vector3.up * (isTallBus ? 1.5f : 1.05f);

        // 1. Ha domb / fal / töltés kerül a kocsi és a kamera közé, húzzuk előre a kamerát
        if (mode == 0 || mode == 1)
        {
            Vector3 toCam = pos - focus;
            float dist = toCam.magnitude;
            if (dist > 0.6f)
            {
                int n = Physics.RaycastNonAlloc(focus, toCam / dist, camHits, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                RaycastHit bestHit = default;
                for (int i = 0; i < n; i++)
                {
                    if (!SolidGround(camHits[i])) continue;
                    if (camHits[i].distance < best) { best = camHits[i].distance; bestHit = camHits[i]; }
                }
                if (best < float.MaxValue)
                {
                    float d = Mathf.Max(1.4f, best - 0.42f);
                    pos = focus + toCam / dist * d + bestHit.normal * 0.28f;
                }
            }
        }

        // 2. A kamera és a közeli vágósík négy sarka se mehessen a talajfelszín alá
        float minClear = mode == 2 ? 0.45f : 0.92f;
        float groundY = SampleGroundY(pos, focus.y);
        if (mode == 0 || mode == 1)
        {
            Vector3 r = transform.right * 0.65f;
            Vector3 f = transform.forward * 0.35f;
            groundY = Mathf.Max(groundY, SampleGroundY(pos + r, focus.y));
            groundY = Mathf.Max(groundY, SampleGroundY(pos - r, focus.y));
            groundY = Mathf.Max(groundY, SampleGroundY(pos - f, focus.y));
            groundY = Mathf.Max(groundY, SampleGroundY(pos + f, focus.y));
        }

        if (!float.IsNegativeInfinity(groundY) && pos.y < groundY + minClear)
            pos.y = groundY + minClear;
        if (mode != 3 && pos.y < target.position.y + (mode == 2 ? 0.25f : 0.55f))
        {
            // Ha éppen szabadesésben van az autó, ne hagyjuk alulra süllyedni a pálya alá
            pos.y = Mathf.Max(pos.y, target.position.y + 0.55f);
        }

        transform.position = pos;
        if ((mode == 0 || mode == 1) && (pos - origPos).sqrMagnitude > 0.0004f)
        {
            Vector3 look = lookGoal - pos;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(look);
        }
    }
}
