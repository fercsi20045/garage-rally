using UnityEngine;

// Rallycross Legends ihletésű fizika + vízi gázolás támogatás (tó-ugratásnál) + kisebb ívű kanyarodás:
// - Sugaras felfüggesztés ugratókhoz, hidakhoz és alagutakhoz
// - Dinamikus karosszéria dőlés, 6-sebességes váltó, drift kombó, Nitro
// - Vízben való vezetés és kijutás a tóból: mérsékelt közegellenállás + extra emelkedő-nyomaték a partra
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    public CarInput input;
    public bool controlsEnabled;

    [Header("Motor és fék")]
    public float acceleration = 15.5f;
    public float brakeDecel = 22f;
    public float reverseMaxSpeed = 8f;
    public float overSpeedDecel = 6f;

    [Header("Végsebesség felületenként")]
    public float grassMaxKmh = 148f;
    public const float TrackMaxKmh = 192f;

    [Header("Kormányzás")]
    public float maxYawRate = 5.6f;
    public float maxLateralAccel = 33f;
    public float handbrakeYawBoost = 1.85f;
    public float yawResponse = 24f;

    [Header("Drift & Nitro")]
    public float driftGrip = 2.5f;
    public float driftYawBoost = 1.32f;
    public float driftMinSpeed = 11f;
    public float nitroAccelBonus = 11f;
    public float nitroDrainRate = 0.28f;

    [Header("Tapadás")]
    public float lateralGrip = 7.4f;
    public float handbrakeGrip = 1.15f;
    public float offTrackGrip = 0.78f;

    [Header("Felfüggesztés (BE, JE, BH, JH)")]
    public Transform[] wheelPoints;
    public Transform[] wheelVisuals;
    public float wheelRadius = 0.34f;
    public float suspensionLength = 0.55f;
    public float spring = 22500f;
    public float damper = 4300f;

    [Header("Levegőben & leszorítóerő")]
    public float extraGravity = 13.0f;
    public float airUpright = 12f;
    public float groundUpright = 4.2f;

    public float SpeedKmh { get; private set; }
    public float ForwardSpeed { get; private set; }
    public bool Grounded { get; private set; }
    public bool OnGravel { get; private set; }
    public bool OffTrack { get; private set; }
    public string CurrentSurface { get; private set; } = "-";
    public float SlipAmount { get; private set; }
    public bool Drifting { get; private set; }
    public float DriftAngleDeg { get; private set; }
    public float SurfaceMaxKmh { get; private set; } = 185f;
    public int Gear { get; private set; } = 1;
    public float Rpm { get; private set; } = 1200f;
    public float RpmNormalized => Mathf.Clamp01((Rpm - 1000f) / 7000f);
    public float Nitro { get; private set; } = 0f;
    public bool Boosting { get; private set; }
    public float MaxHealth = 100f;
    public float Health { get; private set; } = 100f;
    public float HealthNormalized => Mathf.Clamp01(Health / MaxHealth);
    public bool BananaSlipped => bananaTimer > 0f;
    public float CurrentSteer => input.steer;
    public float CurrentBrake => input.brake;
    public bool CurrentHandbrake => input.handbrake;

    // Víz zóna & ütközés-lökdösődés állapot
    public bool InWater => waterTimer > 0f;
    public float WaterDepth => InWater ? Mathf.Max(0f, waterSurfaceY - transform.position.y) : 0f;
    public event System.Action OnWaterSplash;
    public event System.Action<Vector3, float> OnCarImpact;
    public event System.Action<Vector3> OnBananaSlip;

    public int DriftComboScore { get; private set; }
    public int TotalDriftScore { get; private set; }
    public float DriftMultiplier { get; private set; } = 1f;

    CarStyle style;
    CarModels.Entry spec;
    Rigidbody rb;
    Transform chassisPivot;
    float[] wheelSpin = new float[4];
    float[] wheelOffset = new float[4];
    float[] wheelGroundY = new float[4];
    float visualSteer;
    float bodyPitch, bodyRoll;
    float driftHoldTimer;
    float driftScoreAccum;
    float waterTimer;
    float waterSurfaceY;
    bool wasGrounded;
    float shuntTimer;
    float bananaTimer;
    float damageCooldown;
    float superBoostTimer;
    float frontFlipTimer;
    float oilSlipTimer;
    float invertSteerTimer;
    float crackedWindshieldTimer;
    bool isLowrider;
    CarPowerups cachedPowerups;

    public bool BoostVisualActive => Boosting || superBoostTimer > 0f;
    public bool OilSlipActive => oilSlipTimer > 0f;
    public bool InvertSteerActive => invertSteerTimer > 0f;
    public bool CrackedWindshieldActive => crackedWindshieldTimer > 0f;
    public float InvertSteerTimer => invertSteerTimer;
    public float OilSlipTimer => oilSlipTimer;
    public float CrackedWindshieldTimer => crackedWindshieldTimer;

    public void ApplyOilSlip(float dur = 10f) { if (!ShieldProtected) oilSlipTimer = Mathf.Max(oilSlipTimer, dur); }
    public void ApplyInvertSteer(float dur = 10f) { if (!ShieldProtected) invertSteerTimer = Mathf.Max(invertSteerTimer, dur); }
    public void ApplyCrackedWindshield(float dur = 10f) { if (!ShieldProtected) crackedWindshieldTimer = Mathf.Max(crackedWindshieldTimer, dur); }

    public bool ShieldProtected
    {
        get
        {
            if (cachedPowerups == null) cachedPowerups = GetComponent<CarPowerups>();
            return cachedPowerups != null && cachedPowerups.ShieldActive;
        }
    }

    static readonly float[] GearTopKmh = { 0f, 44f, 82f, 118f, 152f, 184f, 225f };

    const float MaxWheelBumpOffset = -0.26f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0f, 0.34f, 0f);
        rb.maxAngularVelocity = 12f;
        for (int i = 0; i < 4; i++) wheelOffset[i] = -0.40f;
    }

    public void ApplyStyleSpec(CarStyle s)
    {
        style = s;
        spec = CarModels.Get(s.carModel);
        isLowrider = spec != null && spec.file == "lowrider";
        chassisPivot = transform.Find("ChassisPivot");
    }

    public void ResetHealth()
    {
        Health = MaxHealth;
        damageCooldown = 0.4f;
        shuntTimer = 0f;
        bananaTimer = 0f;
        superBoostTimer = 0f;
    }

    // Kézi / borulás utáni visszahelyezés: életerő változatlan marad, nincs sebezhetetlenségi idő!
    public void PrepareManualRespawn()
    {
        damageCooldown = 0f;
        shuntTimer = 0f;
        bananaTimer = 0f;
        superBoostTimer = 0f;
    }

    public bool SpeedyActive => superBoostTimer > 0f;

    public void GrantSuperBoost(float dur = 5.0f)
    {
        // Speedy Gonzales: teljesen független a driftből gyűjthető Nitro csíktól (nem tölti fel 100%-ra)!
        superBoostTimer = Mathf.Max(superBoostTimer, dur);
        if (rb != null) rb.AddForce(transform.forward * 6.5f, ForceMode.VelocityChange);
    }

    public void TakeDamageDirect(float amount, Vector3 hitPoint)
    {
        if (amount <= 0f || Health <= 0f || ShieldProtected) return;
        Health = Mathf.Max(0f, Health - amount);
        OnCarImpact?.Invoke(hitPoint, Mathf.Clamp01(amount / 25f));
    }

    public void TakeDamage(float amount, Vector3 hitPoint)
    {
        if (amount <= 0f || Health <= 0f || damageCooldown > 0f || ShieldProtected) return;
        damageCooldown = 0.32f;
        Health = Mathf.Max(0f, Health - amount);
        OnCarImpact?.Invoke(hitPoint, Mathf.Clamp01(amount / 25f));
    }

    public void TriggerConeFrontFlip()
    {
        if (rb == null || rb.isKinematic || ShieldProtected) return;
        frontFlipTimer = 1.65f;
        TakeDamageDirect(40f, transform.position);
        Vector3 v = rb.linearVelocity;
        v.x *= 0.60f;
        v.z *= 0.60f;
        v.y = 20.5f; // Pontosan 1 teljes 360°-os előre szaltó a levegőben, kerékre érkezve!
        rb.linearVelocity = v;
        // T = 2 * 20.5 / 22.81 ≈ 1.80s -> ω = 2π / 1.80 ≈ 3.55 rad/s előre (transform.right)
        rb.angularVelocity = transform.right * 3.55f;
        OnCarImpact?.Invoke(transform.position, 0.8f);
    }

    public void HitBananaSlip()
    {
        if (rb == null || rb.isKinematic || ShieldProtected) return;
        bananaTimer = 0.85f;
        shuntTimer = Mathf.Max(shuntTimer, 0.85f);
        Vector3 v = rb.linearVelocity;
        v.x *= 0.48f;
        v.z *= 0.48f;
        rb.linearVelocity = v;
        float spinDir = Random.value < 0.5f ? -1f : 1f;
        rb.AddTorque(Vector3.up * (spinDir * 8.8f), ForceMode.VelocityChange);
        OnBananaSlip?.Invoke(transform.position);
    }

    public float WheelGroundY(int idx) => idx >= 0 && idx < 4 ? wheelGroundY[idx] : transform.position.y;

    public void MarkInWater(float surfaceY, bool entered)
    {
        bool wasIn = waterTimer > 0f;
        waterSurfaceY = surfaceY;
        waterTimer = 0.14f;
        if (entered && !wasIn) OnWaterSplash?.Invoke();
    }

    void FixedUpdate()
    {
        if (rb == null || rb.isKinematic)
        {
            SpeedKmh = 0f;
            return;
        }
        float dt = Time.fixedDeltaTime;
        if (waterTimer > 0f) waterTimer = Mathf.Max(0f, waterTimer - dt);
        if (shuntTimer > 0f) shuntTimer = Mathf.Max(0f, shuntTimer - dt);
        if (bananaTimer > 0f) bananaTimer = Mathf.Max(0f, bananaTimer - dt);
        if (damageCooldown > 0f) damageCooldown = Mathf.Max(0f, damageCooldown - dt);
        if (superBoostTimer > 0f) superBoostTimer = Mathf.Max(0f, superBoostTimer - dt);
        if (frontFlipTimer > 0f) frontFlipTimer = Mathf.Max(0f, frontFlipTimer - dt);
        if (oilSlipTimer > 0f) oilSlipTimer = Mathf.Max(0f, oilSlipTimer - dt);
        if (invertSteerTimer > 0f) invertSteerTimer = Mathf.Max(0f, invertSteerTimer - dt);
        if (crackedWindshieldTimer > 0f) crackedWindshieldTimer = Mathf.Max(0f, crackedWindshieldTimer - dt);

        CarInput inp = controlsEnabled ? input : new CarInput();
        if (invertSteerTimer > 0f) inp.steer = -inp.steer;
        if (chassisPivot == null) chassisPivot = transform.Find("ChassisPivot");

        bool pureArcade = style != null && style.handlingMode == (int)HandlingMode.PureArcade;
        float suspK = style != null ? Mathf.Clamp(style.suspensionStiffness, 0.7f, 1.4f) : 1f;
        float brakeK = style != null ? Mathf.Clamp(style.brakePower, 0.75f, 1.4f) : 1f;
        float bias = style != null ? Mathf.Clamp(style.brakeBias, -0.3f, 0.3f) : 0f;
        float awd = style != null ? Mathf.Clamp01(style.awdSplit) : 0.5f;
        int tc = style != null ? style.tractionControl : 1;

        float accelMul = pureArcade ? 1.12f : 1f;
        float topMul = pureArcade ? 1.06f : 1f;
        float gripMul = pureArcade ? 1.18f : 1f;
        float rainGrip = GameSession.ActiveWeather == WeatherType.Rainy ? 0.87f : 1.0f;

        int grounded = 0;
        Vector3 normalSum = Vector3.zero;
        float gripSum = 0f, maxKmhSum = 0f;
        int gravel = 0, off = 0;
        float rayLen = suspensionLength + wheelRadius;
        string surf = "Levegő";

        for (int i = 0; i < wheelPoints.Length; i++)
        {
            Transform wp = wheelPoints[i];
            Vector3 origin = wp.position;
            if (Physics.Raycast(origin, -transform.up, out RaycastHit hit, rayLen, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.rigidbody != rb)
            {
                float compression = rayLen - hit.distance;
                float vUp = Vector3.Dot(rb.GetPointVelocity(origin), transform.up);
                float dampMul = vUp < 0f ? 1.65f : 1.0f;
                float rawForce = compression * (spring * suspK) - vUp * (damper * Mathf.Sqrt(suspK) * dampMul);
                float bumpStart = suspensionLength * 0.56f;
                if (compression > bumpStart)
                {
                    float over = (compression - bumpStart) / Mathf.Max(0.05f, suspensionLength - bumpStart);
                    rawForce += over * over * 24000f * suspK;
                }
                float force = Mathf.Clamp(rawForce, 0f, 52000f);
                rb.AddForceAtPosition(transform.up * force, origin);

                // Landolási ütközőbak (prediktív): ne nyomódjon a karosszéria a kerekekbe nagy esésnél!
                float minClearDist = wheelRadius + 0.28f;
                float predictedDist = hit.distance + Mathf.Min(0f, vUp) * dt;
                if (predictedDist < minClearDist)
                {
                    float pen = minClearDist - hit.distance;
                    if (vUp < -1.0f)
                        rb.AddForceAtPosition(hit.normal * (-vUp * rb.mass * 0.22f), origin, ForceMode.Impulse);
                    if (pen > 0f)
                        rb.AddForceAtPosition(transform.up * (pen * 56000f), origin);
                }

                grounded++;
                normalSum += hit.normal;
                wheelGroundY[i] = hit.point.y;
                var ts = SurfaceCache.Get(hit.collider);
                if (ts != null)
                {
                    gripSum += ts.grip;
                    maxKmhSum += ts.maxSpeedKmh;
                    surf = ts.surfaceName;
                    if (ts.isGravel) gravel++;
                }
                else
                {
                    gripSum += InWater ? 0.92f : offTrackGrip;
                    maxKmhSum += InWater ? 92f : grassMaxKmh;
                    surf = InWater ? "Víz / Tómeder" : "Fű";
                    if (!InWater) off++;
                }
                wheelOffset[i] = Mathf.Clamp(-(hit.distance - wheelRadius), -suspensionLength, MaxWheelBumpOffset);
            }
            else
            {
                wheelOffset[i] = -suspensionLength;
                wheelGroundY[i] = origin.y - rayLen;
            }
        }

        Grounded = grounded > 0;
        OnGravel = gravel > 0;
        OffTrack = off >= 2 && !InWater;
        CurrentSurface = surf;

        Vector3 v = rb.linearVelocity;
        Vector3 av = rb.angularVelocity;

        // Vízben közegellenállás: lelassítja az esést, de garantálja a könnyű kimászást
        if (InWater)
        {
            float depth = Mathf.Clamp01(WaterDepth / 1.4f);
            float drag = Mathf.Lerp(0.35f, 1.55f, depth);
            rb.AddForce(-new Vector3(v.x, v.y * 0.6f, v.z) * drag, ForceMode.Acceleration);
        }

        // A Nitro teljesen üresről indul, csak a rajt után kezd töltődni! A Speedy Gonzales független tőle!
        bool freeBoost = superBoostTimer > 0f;
        Boosting = controlsEnabled && inp.boost && Nitro > 0.02f && inp.throttle > 0.1f;
        if (!controlsEnabled) Nitro = 0f;
        else if (Boosting) Nitro = Mathf.Max(0f, Nitro - nitroDrainRate * dt);
        else Nitro = Mathf.Min(1f, Nitro + 0.032f * dt);

        float pitchTarget = 0f;
        float rollTarget = 0f;

        if (Grounded)
        {
            float frac = grounded / 4f;
            float grip = (gripSum / grounded) * gripMul * rainGrip;
            SurfaceMaxKmh = (maxKmhSum / grounded) * topMul + ((Boosting || freeBoost) ? 26f : 0f);
            float vmax = SurfaceMaxKmh / 3.6f;

            // Nagy tempónál leszorítóerő + előre tartó ugrás-kiegyenlítés bukkanókon
            rb.AddForce(-transform.up * Mathf.Min(9f, v.sqrMagnitude * 0.0055f), ForceMode.Acceleration);
            Vector3 n = (normalSum / grounded).normalized;
            float fwdAbs = Mathf.Abs(Vector3.Dot(v, transform.forward));
            float maxRampVy = Mathf.Clamp(fwdAbs * 0.23f, 4.5f, 10.6f);
            if (v.y > maxRampVy)
            {
                v.y = Mathf.Lerp(v.y, maxRampVy, 0.55f);
                rb.linearVelocity = v;
            }
            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, n).normalized;
            Vector3 right = Vector3.Cross(n, fwd);
            float vf = Vector3.Dot(v, fwd);
            float vr = Vector3.Dot(v, right);
            ForwardSpeed = vf;

            if (v.sqrMagnitude > 6f)
            {
                Vector3 flatV = Vector3.ProjectOnPlane(v, n).normalized;
                DriftAngleDeg = Mathf.Abs(Vector3.SignedAngle(fwd, flatV, n));
                if (DriftAngleDeg > 90f) DriftAngleDeg = 180f - DriftAngleDeg;
            }
            else DriftAngleDeg = 0f;

            float acc = 0f;
            if (inp.throttle > 0.01f)
            {
                if (vf < -0.5f) acc += brakeDecel * brakeK * inp.throttle;
                else
                {
                    float target = vmax * Mathf.Clamp01(inp.throttle);
                    if (vf < target)
                    {
                        float s = Mathf.Clamp01(vf / vmax);
                        float tcFactor = (tc == 2 && DriftAngleDeg > 14f) ? 0.85f : 1f;
                        float surfTraction = InWater ? 1.18f : Mathf.Lerp(0.82f, 1.02f, Mathf.Clamp01(grip));
                        acc += acceleration * accelMul * tcFactor * (0.15f + 0.85f * inp.throttle) * (1f - s * s * s) * surfTraction;
                    }
                    if (Boosting) acc += nitroAccelBonus;
                    if (freeBoost) acc += nitroAccelBonus * 0.90f;
                }
            }
            if (inp.brake > 0.01f)
            {
                if (vf > 0.5f) acc -= brakeDecel * brakeK * inp.brake;
                else if (vf > -reverseMaxSpeed) acc -= acceleration * (InWater ? 0.85f : 0.6f) * inp.brake;
            }
            if (inp.handbrake && vf > 0.5f) acc -= 5.5f * (1f - bias * 0.3f);
            if (vf > vmax) acc -= Mathf.Min(overSpeedDecel, (vf - vmax) * 2.2f);
            rb.AddForce(fwd * acc * frac, ForceMode.Acceleration);

            rb.AddForce(-fwd * vf * 0.04f * frac, ForceMode.Acceleration);

            float rwdBiasOversteer = Mathf.Lerp(1.12f, 0.78f, awd);
            float tcStabilize = tc == 2 ? 1.18f : (tc == 1 ? 1.0f : 0.86f);
            bool drifting = !inp.handbrake && Mathf.Abs(inp.steer) > 0.48f && inp.throttle > 0.35f && vf > driftMinSpeed;
            float baseLat = inp.handbrake ? handbrakeGrip * (1f + bias * 0.4f) : (drifting ? driftGrip * rwdBiasOversteer : lateralGrip);
            float g = baseLat * grip * tcStabilize * (oilSlipTimer > 0f ? 0.28f : 1f);
            float shuntGripMul = shuntTimer > 0f ? Mathf.Lerp(0.16f, 1f, 1f - Mathf.Clamp01(shuntTimer / 0.50f)) : 1f;
            float kill = Mathf.Clamp01(g * shuntGripMul * dt) * frac;
            rb.AddForce(-right * vr * kill, ForceMode.VelocityChange);
            SlipAmount = Mathf.Clamp01(Mathf.Abs(vr) / 7.5f);

            float speedAbs = Mathf.Abs(vf);
            float lowSpeed = Mathf.Clamp01(speedAbs / 2.6f);
            float yawMax = Mathf.Min(maxYawRate, maxLateralAccel * grip / Mathf.Max(speedAbs, 1f));
            if (inp.handbrake) yawMax = Mathf.Min(maxYawRate * 1.32f, yawMax * handbrakeYawBoost);
            else if (drifting) yawMax = Mathf.Min(maxYawRate * 1.08f, yawMax * driftYawBoost * Mathf.Lerp(0.95f, 1.12f, awd));
            Drifting = (drifting || (inp.handbrake && vf > 5f) || DriftAngleDeg > 8f) && speedAbs > 8f;

            float dir = vf < -0.5f ? -1f : 1f;
            float targetYaw = inp.steer * yawMax * lowSpeed * dir;
            float curYaw = Vector3.Dot(av, n);
            float newYaw = Mathf.MoveTowards(curYaw, targetYaw, yawResponse * dt);
            av += n * (newYaw - curYaw);

            Vector3 tilt = av - n * Vector3.Dot(av, n);
            av -= tilt * Mathf.Clamp01(3.2f * dt);
            rb.angularVelocity = av;
            rb.AddTorque(Vector3.Cross(transform.up, n) * groundUpright, ForceMode.Acceleration);

            float suspSoft = 1f / suspK;
            pitchTarget = Mathf.Clamp(-acc * 0.24f * suspSoft, -4.5f, 4.5f);
            rollTarget = Mathf.Clamp((-vr * 0.65f + inp.steer * speedAbs * 0.14f) * suspSoft, -6.5f, 6.5f);

            if (!controlsEnabled)
            {
                Vector3 vv = rb.linearVelocity;
                rb.linearVelocity = Vector3.Project(vv, n) * 0.4f;
                rb.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            ForwardSpeed = Vector3.Dot(v, transform.forward);
            SlipAmount = 0f;
            Drifting = false;
            DriftAngleDeg = 0f;
            // Elhagyva az ugratót ne dobjon függőlegesen az égbe — de a bója 5m-es szaltóját engedjük!
            if (wasGrounded && frontFlipTimer <= 0f)
            {
                float maxLaunchVy = Mathf.Clamp(Mathf.Abs(ForwardSpeed) * 0.21f, 4.2f, 9.8f);
                if (v.y > maxLaunchVy)
                {
                    v.y = maxLaunchVy;
                    rb.linearVelocity = v;
                }
            }
            rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
            if (frontFlipTimer <= 0f)
            {
                rb.AddTorque(Vector3.Cross(transform.up, Vector3.up) * airUpright, ForceMode.Acceleration);
                rb.angularVelocity = Vector3.Lerp(av, new Vector3(0f, av.y, 0f), 3.6f * dt);
            }
            pitchTarget = -2.2f;
        }
        wasGrounded = Grounded;

        SpeedKmh = v.magnitude * 3.6f;

        UpdateTransmission(inp, dt);
        UpdateDriftCombo(dt);

        bodyPitch = Mathf.Lerp(bodyPitch, pitchTarget, 9f * dt);
        bodyRoll = Mathf.Lerp(bodyRoll, rollTarget, 9f * dt);
        if (chassisPivot != null)
        {
            float gravelVib = (Grounded && OnGravel && SpeedKmh > 25f) ? Mathf.Sin(Time.time * 48f) * 0.014f : 0f;
            float hydroHop = (isLowrider && Grounded && (inp.handbrake || Boosting)) ? Mathf.Sin(Time.time * 15f) * 0.08f : 0f;
            chassisPivot.localPosition = new Vector3(0f, gravelVib + hydroHop, 0f);
            chassisPivot.localRotation = Quaternion.Euler(bodyPitch, 0f, bodyRoll);
        }

        visualSteer = Mathf.Lerp(visualSteer, inp.steer * 28f, 11f * dt);
        for (int i = 0; i < 4; i++) wheelSpin[i] += ForwardSpeed / wheelRadius * Mathf.Rad2Deg * dt;
    }

    void UpdateTransmission(CarInput inp, float dt)
    {
        if (!controlsEnabled)
        {
            Gear = 0;
            float revTarget = 1350f + inp.throttle * 5800f;
            Rpm = Mathf.Lerp(Rpm, revTarget, 10f * dt);
            return;
        }

        if (ForwardSpeed < -0.5f)
        {
            Gear = -1;
            Rpm = Mathf.Lerp(Rpm, 1800f + Mathf.Clamp01(SpeedKmh / 40f) * 4500f, 12f * dt);
            return;
        }

        int targetGear = 1;
        for (int g = 1; g <= 6; g++)
        {
            if (SpeedKmh > GearTopKmh[g] * 0.86f && g < 6) targetGear = g + 1;
            else break;
        }
        Gear = targetGear;
        float lo = Gear == 1 ? 0f : GearTopKmh[Gear - 1] * 0.62f;
        float hi = GearTopKmh[Gear];
        float frac = Mathf.Clamp01((SpeedKmh - lo) / Mathf.Max(10f, hi - lo));
        float targetRpm = Mathf.Lerp(1800f, 7600f, frac) + (Boosting ? 450f : 0f);
        if (!Grounded && inp.throttle > 0.2f) targetRpm = Mathf.Max(targetRpm, 6600f);
        Rpm = Mathf.Lerp(Rpm, Mathf.Clamp(targetRpm, 1100f, 8000f), 14f * dt);
    }

    void UpdateDriftCombo(float dt)
    {
        if (!controlsEnabled) return;
        if (Drifting && DriftAngleDeg > 6f && SpeedKmh > 25f)
        {
            driftHoldTimer = 1.6f;
            float rate = (DriftAngleDeg * 1.4f + SpeedKmh * 0.25f) * DriftMultiplier;
            driftScoreAccum += rate * dt;
            DriftComboScore = Mathf.RoundToInt(driftScoreAccum);
            DriftMultiplier = Mathf.Min(3.0f, 1.0f + driftScoreAccum / 140f);
            // A drift közben mérsékelt tempóban töltődik vissza a Nitro
            Nitro = Mathf.Min(1f, Nitro + (0.032f + DriftAngleDeg * 0.0018f) * dt);
        }
        else if (driftHoldTimer > 0f)
        {
            driftHoldTimer -= dt;
            if (driftHoldTimer <= 0f)
            {
                TotalDriftScore += DriftComboScore;
                DriftComboScore = 0;
                driftScoreAccum = 0f;
                DriftMultiplier = 1.0f;
            }
        }
    }

    void LateUpdate()
    {
        if (wheelVisuals == null) return;
        for (int i = 0; i < wheelVisuals.Length && i < wheelPoints.Length; i++)
        {
            var vis = wheelVisuals[i];
            if (!vis) continue;
            Vector3 lp = wheelPoints[i].localPosition;
            float targetY = lp.y + Mathf.Clamp(wheelOffset[i], -suspensionLength, MaxWheelBumpOffset);
            float y = Mathf.Lerp(vis.localPosition.y, targetY, Mathf.Clamp01(28f * Time.deltaTime));
            y = Mathf.Clamp(y, lp.y - suspensionLength, lp.y + MaxWheelBumpOffset);
            vis.localPosition = new Vector3(lp.x, y, lp.z);
            float steer = i < 2 ? visualSteer : 0f;
            vis.localRotation = Quaternion.Euler(0f, steer, 0f) * Quaternion.Euler(wheelSpin[i], 0f, 0f);
        }
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        shuntTimer = 0f;
        if (rb.isKinematic) rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = position;
        rb.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
    }

    public void ApplyShunt(Vector3 velDelta, float yawTorque, float duration)
    {
        if (rb == null || rb.isKinematic) return;
        shuntTimer = Mathf.Max(shuntTimer, duration);
        rb.AddForce(velDelta, ForceMode.VelocityChange);
        rb.AddTorque(Vector3.up * yawTorque, ForceMode.VelocityChange);
    }

    void OnCollisionEnter(Collision col)
    {
        if (rb == null) return;
        float impactSpeed = col.relativeVelocity.magnitude;
        Vector3 hitPt = col.contactCount > 0 ? col.GetContact(0).point : transform.position;
        Vector3 hitNormal = col.contactCount > 0 ? col.GetContact(0).normal : Vector3.up;

        var other = col.rigidbody ? col.rigidbody.GetComponent<CarController>() : null;
        if (other != null && other != this)
        {
            Vector3 pushDir = other.transform.position - transform.position;
            pushDir.y = 0f;
            if (pushDir.sqrMagnitude < 1e-4f) pushDir = transform.forward;
            pushDir.Normalize();

            Vector3 myVel = rb.linearVelocity;
            Vector3 theirVel = col.rigidbody.linearVelocity;
            float closingSpeed = Vector3.Dot(myVel - theirVel, pushDir);

            if (closingSpeed > 1.0f)
            {
                float shove = Mathf.Clamp(closingSpeed * 0.78f, 1.8f, 20.0f);
                float yawKick = Vector3.Cross(transform.forward, pushDir).y * Mathf.Clamp(closingSpeed * 0.28f, 0.8f, 5.8f);
                float dur = Mathf.Clamp(0.24f + closingSpeed * 0.016f, 0.24f, 0.56f);
                other.ApplyShunt(pushDir * shove + Vector3.up * Mathf.Min(1.8f, shove * 0.10f), yawKick, dur);
                rb.AddForce(-pushDir * (shove * 0.22f), ForceMode.VelocityChange);

                // Kis koccanások (< 10.5 m/s) NE sebezzenek, csak nagyobb ütközés sebezze a másikat!
                if (closingSpeed >= 10.5f)
                {
                    float dmg = Mathf.Clamp((closingSpeed - 9.5f) * 1.55f, 5f, 38f);
                    other.TakeDamage(dmg, hitPt);
                    if (closingSpeed >= 22f) TakeDamage(dmg * 0.25f, hitPt);
                }
            }

            if (impactSpeed > 2.2f)
                OnCarImpact?.Invoke(hitPt, Mathf.Clamp01(impactSpeed / 22f));
            return;
        }

        // Tereptárgynak / falnak csapódás nagy sebességgel: vízszintes (oldalsó/szemből) ütközés sebezzen >= 14.5 m/s (~52 km/h) felett!
        if (Mathf.Abs(hitNormal.y) < 0.58f && impactSpeed >= 14.5f)
        {
            float envDmg = Mathf.Clamp((impactSpeed - 13.0f) * 1.65f, 6f, 44f);
            TakeDamage(envDmg, hitPt);
        }
    }
}

public static class SurfaceCache
{
    static readonly System.Collections.Generic.Dictionary<Collider, TrackSurface> cache =
        new System.Collections.Generic.Dictionary<Collider, TrackSurface>();

    public static TrackSurface Get(Collider c)
    {
        if (!cache.TryGetValue(c, out var ts))
        {
            ts = c.GetComponent<TrackSurface>();
            cache[c] = ts;
        }
        return ts;
    }

    public static void Clear() => cache.Clear();
}
