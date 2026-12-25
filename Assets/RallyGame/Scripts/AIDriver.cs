using System.Collections.Generic;
using UnityEngine;

// Gépi ellenfél 3 nehézségi szinttel:
// - Kezdő: nyugodt tempó, nincs Boost, nincs lökdösődés
// - Haladó: gyorsabb ívek és aktív Boost használat egyenesekben/ugratókon
// - Profi: agresszív driftelés kanyarokban, gyors Boost és szándékos ellenfél-lökdösés!
[RequireComponent(typeof(CarController), typeof(RaceCar))]
public class AIDriver : MonoBehaviour
{
    [Range(0.65f, 1.12f)] public float skill = 0.94f;
    public float cornerFactor = 0.96f;
    public bool allowBoost = true;
    public float boostMinNitro = 0.24f;
    public float driftAggression = 0.2f;
    public float shoveAggression = 0.15f;
    public float laneOffset;

    CarController car;
    RaceCar rc;
    CarPowerups powerups;
    TrackPath path;
    IList<RaceCar> allCars;
    float laneTarget, laneTimer;
    float reverseTimer;
    float driftPulseTimer;
    float itemTimer;

    void Awake()
    {
        car = GetComponent<CarController>();
        rc = GetComponent<RaceCar>();
        powerups = GetComponent<CarPowerups>();
    }

    public void Init(TrackPath p, int totalLaps, IList<RaceCar> rivals = null)
    {
        path = p;
        allCars = rivals;
        float lim = Mathf.Min(3.4f, p.width * 0.24f);
        laneOffset = laneTarget = Random.Range(-lim, lim);
    }

    void FixedUpdate()
    {
        if (path == null || !car.controlsEnabled) return;
        if (rc.finished)
        {
            car.input = new CarInput { throttle = 0.35f, steer = SteerTo(LookPoint(12f)) };
            return;
        }

        float speed = car.ForwardSpeed;

        laneTimer -= Time.fixedDeltaTime;
        if (laneTimer <= 0f)
        {
            laneTimer = Random.Range(1.6f, 3.8f);
            float lim = path.isSkyTrack ? path.width * 0.28f : 3.8f;
            laneTarget = Random.Range(-lim, lim);
        }

        int aheadIdx = path.Wrap(rc.index + 8);
        bool tightFeature = (path.bridgeMask != null && path.bridgeMask.Length > aheadIdx && path.bridgeMask[aheadIdx])
                         || (path.tunnelMask != null && path.tunnelMask.Length > aheadIdx && path.tunnelMask[aheadIdx])
                         || (path.lakeMask != null && path.lakeMask.Length > aheadIdx && path.lakeMask[aheadIdx]);
        float effLane = tightFeature ? Mathf.Clamp(laneOffset, -1.8f, 1.8f) : laneOffset;
        laneOffset = Mathf.MoveTowards(laneOffset, laneTarget, 2.0f * Time.fixedDeltaTime);

        // Profi lökdösődés: ha rivális van mellette/közvetlenül előtte, ráhúzza az ívet!
        if (shoveAggression > 0.35f && allCars != null && !tightFeature && (!path.isSkyTrack || Mathf.Abs(laneOffset) < path.width * 0.32f))
        {
            for (int k = 0; k < allCars.Count; k++)
            {
                var other = allCars[k];
                if (other == null || other == rc || other.finished) continue;
                Vector3 rel = transform.InverseTransformPoint(other.transform.position);
                if (rel.z > -1.0f && rel.z < 4.5f && Mathf.Abs(rel.x) > 0.7f && Mathf.Abs(rel.x) < 3.6f)
                {
                    effLane = Mathf.Clamp(laneOffset + Mathf.Sign(rel.x) * 2.4f * shoveAggression, -path.width * 0.36f, path.width * 0.36f);
                    break;
                }
            }
        }

        float look = Mathf.Clamp(Mathf.Abs(speed) * 0.55f, 7f, 23f);
        Vector3 target = LookPoint(look, effLane);

        float maxCurv = 0f;
        int steps = Mathf.CeilToInt(Mathf.Clamp(speed * 1.6f, 20f, 70f) / path.spacing);
        for (int k = 2; k < steps; k += 2)
            maxCurv = Mathf.Max(maxCurv, path.Curvature(rc.index + k, false));

        float gripGuess = car.OnGravel ? 0.80f : 1f;
        float cornerSpeed = Mathf.Sqrt(car.maxLateralAccel * 0.65f * cornerFactor * gripGuess / Mathf.Max(maxCurv, 0.0005f));
        float targetSpeed = Mathf.Min(CarController.TrackMaxKmh / 3.6f * skill, cornerSpeed * skill);

        float steer = SteerTo(target);
        Vector3 local = transform.InverseTransformPoint(target);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;

        if (reverseTimer > 0f)
        {
            reverseTimer -= Time.fixedDeltaTime;
            car.input = new CarInput { brake = 1f, steer = -steer };
            return;
        }
        if (Mathf.Abs(speed) < 1f && car.Grounded && rc.Car.controlsEnabled && Mathf.Abs(angle) > 60f)
            reverseTimer = 1.1f;

        var inp = new CarInput { steer = steer };
        if (speed < targetSpeed || car.InWater) inp.throttle = 1f;
        else if (speed > targetSpeed + 2.5f) inp.brake = Mathf.Clamp01((speed - targetSpeed) / 6f);

        // Profi bot aktív driftelése éles kanyarokban (kézifék-bemozdítás + teljes gázas túlkormányzás!)
        if (driftAggression > 0.6f && !car.InWater && !tightFeature && maxCurv > 0.011f && Mathf.Abs(steer) > 0.42f && speed > 13f)
        {
            driftPulseTimer -= Time.fixedDeltaTime;
            if (driftPulseTimer <= 0f) driftPulseTimer = 0.55f;
            inp.handbrake = driftPulseTimer > 0.36f && car.DriftAngleDeg < 22f;
            inp.throttle = 1f;
        }
        else
        {
            inp.handbrake = !car.InWater && Mathf.Abs(angle) > 48f && speed > 10f;
        }

        bool nearLake = path.lakeMask != null && path.lakeMask.Length > aheadIdx && path.lakeMask[aheadIdx];
        bool straightFast = maxCurv < 0.013f && Mathf.Abs(angle) < 18f && speed > 10f;
        inp.boost = allowBoost && (nearLake || straightFast) && car.Nitro > boostMinNitro;

        if (powerups == null) powerups = GetComponent<CarPowerups>();
        if (powerups != null)
        {
            if (powerups.MushroomActive)
                inp.steer = Mathf.Clamp(inp.steer + Mathf.Sin(Time.time * 5.2f) * 0.42f, -1f, 1f);
            if (powerups.SmokeActive)
                inp.throttle *= 0.78f;

            if (powerups.heldItem == PowerupType.TurboBoost && (straightFast || nearLake))
            {
                powerups.ActivateHeldItem();
            }
            else if (powerups.heldItem == PowerupType.MagicMushroom || powerups.heldItem == PowerupType.SmokeJoint)
            {
                bool rivalCloseBehind = false;
                if (allCars != null)
                {
                    for (int k = 0; k < allCars.Count; k++)
                    {
                        var other = allCars[k];
                        if (other == null || other == rc || other.finished) continue;
                        Vector3 rel = transform.InverseTransformPoint(other.transform.position);
                        if (rel.z < -2.2f && rel.z > -32f && Mathf.Abs(rel.x) < 4.5f) { rivalCloseBehind = true; break; }
                    }
                }
                itemTimer += Time.fixedDeltaTime;
                if (rivalCloseBehind || itemTimer > 1.8f)
                {
                    itemTimer = 0f;
                    powerups.ActivateHeldItem();
                }
            }
            else itemTimer = 0f;
        }

        car.input = inp;
    }

    Vector3 LookPoint(float meters, float customLane = 0f)
    {
        int ahead = rc.index + Mathf.Max(1, Mathf.RoundToInt(meters / path.spacing));
        Vector3 p = path.Point(ahead, false);
        Vector3 t = path.Tangent(ahead, false);
        Vector3 right = Vector3.Cross(Vector3.up, t);
        return p + right * (customLane == 0f ? laneOffset : customLane);
    }

    float SteerTo(Vector3 target)
    {
        Vector3 local = transform.InverseTransformPoint(target);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        return Mathf.Clamp(angle / 19f, -1f, 1f);
    }
}
