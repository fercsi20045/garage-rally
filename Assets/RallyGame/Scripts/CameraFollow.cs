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
    bool wasLookingBack;
    float smoothObstDist = -1f;
    float smoothCamY = float.NaN;
    Quaternion baseRot = Quaternion.identity;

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

    public void SnapBehindNow()
    {
        if (!target) return;
        Vector3 fwd = target.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        smoothVelDir = fwd;
        smoothObstDist = -1f;
        smoothCamY = float.NaN;
        SnapNow();
    }

    void SnapNow()
    {
        if (mode == 3)
        {
            transform.position = target.position + new Vector3(0f, 40f, -18f);
            baseRot = Quaternion.LookRotation(target.position - transform.position, Vector3.up);
            transform.rotation = baseRot;
        }
        else
        {
            Vector3 fwd = target.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            float d = isTallBus ? 10.4f : 6.4f;
            float h = isTallBus ? 5.9f : 2.5f;
            transform.position = target.position - fwd * d + Vector3.up * h;
            baseRot = Quaternion.LookRotation(target.position + fwd * 5f + Vector3.up * (isTallBus ? 1.6f : 1.1f) - transform.position, Vector3.up);
            transform.rotation = baseRot;
        }
    }

    void LateUpdate()
    {
        if (!target) return;
        bool lookBack = RallyInput.LookBackHeldFor(playerIndex, totalHumans);
        bool snapTransition = lookBack != wasLookingBack;
        wasLookingBack = lookBack;

        if (driverHead == null) driverHead = CarModels.FindDeep(target, "Head");
        if (driverHead != null) driverHead.gameObject.SetActive(mode != 2 || lookBack);

        float dt = Time.deltaTime;
        Vector3 vel = trb ? trb.linearVelocity : Vector3.zero;
        Vector3 flatVel = new Vector3(vel.x, 0f, vel.z);
        float speed = flatVel.magnitude;

        if (cam != null)
        {
            cam.nearClipPlane = 0.16f;
            float baseFov = mode == 2 ? 64f : (mode == 3 ? 45f : (totalHumans == 2 ? 60f : 56f));
            float speedFov = Mathf.Clamp01(speed / 55f) * 8f + (tcar != null && tcar.BoostVisualActive ? 9f : 0f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFov + speedFov, 7f * dt);
        }

        Vector3 lookGoal = target.position + target.forward * 5.5f + Vector3.up * 1.15f;

        if (mode == 0 || mode == 1)
        {
            Vector3 fwd = target.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 aimDir = lookBack ? -fwd : (speed > 6f ? Vector3.Slerp(fwd, flatVel.normalized, 0.32f) : fwd);
            smoothVelDir = snapTransition ? aimDir : Vector3.Slerp(smoothVelDir, aimDir, 1f - Mathf.Exp(-7.5f * dt));

            float dist = (isTallBus ? (mode == 0 ? 10.4f : 13.0f) : (mode == 0 ? 6.2f : 9.4f)) + (tcar != null && tcar.BoostVisualActive ? 0.55f : 0f);
            float height = isTallBus ? (mode == 0 ? 5.9f : 7.8f) : (mode == 0 ? 2.45f : 5.2f);
            float lookUp = isTallBus ? 1.6f : (mode == 0 ? 1.15f : 0.9f);
            float lookAheadDist = isTallBus ? 7.5f : (mode == 0 ? 5.5f : 7.0f);

            Vector3 desiredPos = target.position - smoothVelDir * dist + Vector3.up * height;
            transform.position = snapTransition ? desiredPos : Vector3.Lerp(transform.position, desiredPos, 1f - Mathf.Exp(-12f * dt));
            lookGoal = target.position + (lookBack ? -fwd : fwd) * lookAheadDist + Vector3.up * lookUp;
            Quaternion desiredRot = Quaternion.LookRotation(lookGoal - transform.position, Vector3.up);
            baseRot = snapTransition ? desiredRot : Quaternion.Slerp(baseRot, desiredRot, 1f - Mathf.Exp(-14f * dt));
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
            if (lookBack) localEye += new Vector3(0f, 0.65f, -0.35f);
            transform.position = chassis.TransformPoint(localEye);
            Vector3 dir = lookBack ? (-chassis.forward + chassis.up * -0.05f) : (chassis.forward + chassis.up * -0.04f);
            Quaternion look = Quaternion.LookRotation(dir, chassis.up);
            baseRot = snapTransition ? look : Quaternion.Slerp(baseRot, look, 1f - Mathf.Exp(-24f * dt));
        }
        else
        {
            lead = Vector3.Lerp(lead, Vector3.ClampMagnitude(flatVel * 0.35f, 18f), 2f * dt);
            float zoom = 1f + Mathf.Clamp01(speed / 50f) * 0.45f;
            Vector3 desired = target.position + lead + new Vector3(0f, 42f * zoom, lookBack ? 20f * zoom : -20f * zoom);
            transform.position = snapTransition ? desired : Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * dt));
            Quaternion look = Quaternion.LookRotation(target.position + lead * 0.6f - transform.position, Vector3.up);
            baseRot = snapTransition ? look : Quaternion.Slerp(baseRot, look, 1f - Mathf.Exp(-5f * dt));
        }

        // Mindig az elforgatatlan alap orientációval tartsuk a kamerát a földfelszín fölött (azonos távolság a földtől)!
        transform.rotation = baseRot;
        KeepCameraAboveGround(lookGoal);

        // Varázsgomba: egy helyben, pontosan 180°-kal fejjel lefelé fordul (saját előre-tengelyen, slerp-visszafordítás nélkül)!
        if (tpowerups == null && target != null) tpowerups = target.GetComponent<CarPowerups>();
        if (tpowerups != null && tpowerups.MushroomActive)
            transform.rotation = Quaternion.LookRotation(baseRot * Vector3.forward, -(baseRot * Vector3.up));
        else
            transform.rotation = baseRot;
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

    bool IsThinBeam(Collider c)
    {
        Vector3 sz = c.bounds.size;
        return (sz.x < 1.6f && sz.z < 1.6f) || sz.y < 0.7f;
    }

    float SampleOverheadCeiling(Vector3 pos, float focusY)
    {
        int n = Physics.RaycastNonAlloc(new Vector3(pos.x, focusY, pos.z), Vector3.up, camHits, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float lowest = float.PositiveInfinity;
        for (int i = 0; i < n; i++)
        {
            if (!SolidGround(camHits[i]) || IsThinBeam(camHits[i].collider)) continue;
            if (camHits[i].point.y > focusY + 0.8f && camHits[i].point.y < lowest)
                lowest = camHits[i].point.y;
        }
        return lowest;
    }

    float SampleGroundY(Vector3 xzPos, float focusY, float ceilingCapY)
    {
        float maxStart = float.IsPositiveInfinity(ceilingCapY) ? (Mathf.Max(xzPos.y, focusY) + 3.0f) : Mathf.Min(Mathf.Max(xzPos.y, focusY) + 3.0f, ceilingCapY - 0.15f);
        int m = Physics.RaycastNonAlloc(new Vector3(xzPos.x, maxStart, xzPos.z), Vector3.down, camHits, 35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float lowestCeilingY = ceilingCapY;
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
            if (camHits[i].normal.y < 0.25f) continue;
            if (camHits[i].point.y > lowestCeilingY - 0.15f) continue;
            if (!float.IsPositiveInfinity(ceilingCapY) && camHits[i].point.y > focusY + 1.4f) continue;
            groundY = Mathf.Max(groundY, camHits[i].point.y);
        }
        return groundY;
    }

    void KeepCameraAboveGround(Vector3 lookGoal)
    {
        if (target == null) return;
        float dt = Mathf.Max(0.001f, Time.deltaTime);
        Vector3 pos = transform.position;
        Vector3 origPos = pos;
        Vector3 focus = target.position + Vector3.up * (isTallBus ? 1.5f : 1.05f);

        // Híd/alagút érzékelése több ponton simított mennyezet-korláttal (nincs ugrálás a híd szélén!)
        Vector3 mid = (focus + pos) * 0.5f;
        float carCeil = SampleOverheadCeiling(focus, focus.y);
        float midCeil = SampleOverheadCeiling(mid, focus.y);
        float camCeil = SampleOverheadCeiling(pos, focus.y);
        float ceilingCap = Mathf.Min(carCeil, Mathf.Min(midCeil, camCeil));
        float targetY = pos.y;
        if (!float.IsPositiveInfinity(ceilingCap) && (mode == 0 || mode == 1))
        {
            float roofMaxY = Mathf.Max(target.position.y + 1.35f, ceilingCap - 0.55f);
            targetY = Mathf.Min(targetY, roofMaxY);
        }

        // 1. Tereptárgy-takarás simított visszahúzással (vékony hídpillér / rács nem rántja be a kamerát!)
        if (mode == 0 || mode == 1)
        {
            Vector3 toCam = pos - focus;
            float dist = toCam.magnitude;
            if (dist > 0.6f)
            {
                Vector3 dir = toCam / dist;
                int n = Physics.RaycastNonAlloc(focus, dir, camHits, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                RaycastHit bestHit = default;
                for (int i = 0; i < n; i++)
                {
                    if (!SolidGround(camHits[i]) || IsThinBeam(camHits[i].collider)) continue;
                    // Híd alsó lapja csak magasságot korlátozzon, ne rántsa be előre a kamerát!
                    if (camHits[i].normal.y < -0.25f) continue;
                    if (camHits[i].distance < best) { best = camHits[i].distance; bestHit = camHits[i]; }
                }
                float goalDist = best < float.MaxValue ? Mathf.Max(2.2f, best - 0.45f) : dist;
                if (smoothObstDist < 0f) smoothObstDist = goalDist;
                float rate = goalDist < smoothObstDist ? 18f : 6.5f;
                smoothObstDist = Mathf.Lerp(smoothObstDist, goalDist, 1f - Mathf.Exp(-rate * dt));
                if (smoothObstDist < dist - 0.05f)
                {
                    pos = focus + dir * smoothObstDist;
                    targetY = Mathf.Max(pos.y, target.position.y + 1.25f);
                    if (!float.IsPositiveInfinity(ceilingCap))
                        targetY = Mathf.Min(targetY, Mathf.Max(target.position.y + 1.25f, ceilingCap - 0.50f));
                }
            }
        }

        // 2. A kamera soha ne mehessen a földfelszín alá (híd tetejét ignorálva!)
        float minClear = mode == 2 ? 0.45f : 0.92f;
        float groundY = SampleGroundY(pos, focus.y, ceilingCap);
        if (mode == 0 || mode == 1)
        {
            Vector3 r = transform.right * 0.60f;
            groundY = Mathf.Max(groundY, SampleGroundY(pos + r, focus.y, ceilingCap));
            groundY = Mathf.Max(groundY, SampleGroundY(pos - r, focus.y, ceilingCap));
        }

        if (!float.IsNegativeInfinity(groundY) && targetY < groundY + minClear)
            targetY = groundY + minClear;
        if (mode != 3 && targetY < target.position.y + (mode == 2 ? 0.25f : 0.88f))
            targetY = target.position.y + (mode == 2 ? 0.25f : 0.88f);

        // Selymes függőleges szűrés: megszünteti a híd alatti / utáni egykockás akadozást!
        if (float.IsNaN(smoothCamY)) smoothCamY = targetY;
        float vRate = targetY < smoothCamY ? 16f : 8.5f;
        smoothCamY = Mathf.Lerp(smoothCamY, targetY, 1f - Mathf.Exp(-vRate * dt));
        if (!float.IsNegativeInfinity(groundY)) smoothCamY = Mathf.Max(smoothCamY, groundY + minClear);
        if (!float.IsPositiveInfinity(ceilingCap) && (mode == 0 || mode == 1))
            smoothCamY = Mathf.Min(smoothCamY, Mathf.Max(target.position.y + 1.05f, ceilingCap - 0.40f));
        pos.y = smoothCamY;

        transform.position = pos;
        if ((mode == 0 || mode == 1) && (pos - origPos).sqrMagnitude > 0.0025f)
        {
            Vector3 look = lookGoal - pos;
            if (look.sqrMagnitude > 0.01f)
            {
                baseRot = Quaternion.Slerp(baseRot, Quaternion.LookRotation(look, Vector3.up), 1f - Mathf.Exp(-14f * dt));
                transform.rotation = baseRot;
            }
        }
    }
}
