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

        // Keresd az ideális ívet (belső ívvágás kanyarban, pályaközépre visszatérés ha lement!)
        float curLat = Vector3.Dot(transform.position - path.Point(rc.index), Vector3.Cross(Vector3.up, path.Tangent(rc.index)));
        if (Mathf.Abs(curLat) > path.width * 0.44f)
            effLane = 0f;
        else if (!tightFeature)
        {
            // Kerüld ki a közvetlen veszélyeket (banán, olaj, bója, gomba, cigi, bor, vadlúd)!
            float dodgeX = FindHazardDodgeOffset();
            if (Mathf.Abs(dodgeX) > 0.01f)
                effLane = Mathf.Clamp(curLat + dodgeX, -path.width * 0.40f, path.width * 0.40f);
            else if (powerups != null && powerups.heldItem == PowerupType.None)
            {
                // Ha nincs tárgya, próbálja felvenni a közeli aktív ládát!
                float boxLane = FindNearbyItemBoxOffset();
                if (!float.IsNaN(boxLane))
                    effLane = Mathf.Clamp(boxLane, -path.width * 0.40f, path.width * 0.40f);
            }
        }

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

        float look = Mathf.Clamp(Mathf.Abs(speed) * 0.58f, 8f, 26f);
        Vector3 target = LookPoint(look, effLane);

        float maxCurv = 0f;
        int steps = Mathf.CeilToInt(Mathf.Clamp(speed * 1.55f, 20f, 74f) / path.spacing);
        for (int k = 2; k < steps; k += 2)
        {
            if (path.IsPortalJumpAfter(rc.index + k)) break;
            maxCurv = Mathf.Max(maxCurv, path.Curvature(rc.index + k, false));
        }

        float gripGuess = car.OnGravel ? 0.84f : 1f;
        float cornerSpeed = Mathf.Sqrt(car.maxLateralAccel * 0.82f * cornerFactor * gripGuess / Mathf.Max(maxCurv, 0.0005f));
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
        if (Mathf.Abs(speed) < 2.2f && car.Grounded && rc.Car.controlsEnabled && Mathf.Abs(angle) > 55f)
            reverseTimer = 0.85f;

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

            if (powerups.heldItem == PowerupType.AlienUFO)
            {
                powerups.ActivateHeldItem();
            }
            else if (powerups.heldItem == PowerupType.Shield && (car.Health < 70f || Random.value < 0.02f))
            {
                powerups.ActivateHeldItem();
            }
            else if (powerups.heldItem == PowerupType.HomingMissile)
            {
                powerups.ActivateHeldItem();
            }
            else if (powerups.heldItem == PowerupType.PenisRocket && HasEnemyAhead(55f, 18f))
            {
                powerups.ActivateHeldItem();
            }
            else if (powerups.heldItem == PowerupType.TurboBoost && (straightFast || nearLake))
            {
                powerups.ActivateHeldItem();
            }
            else if (powerups.heldItem == PowerupType.MagicMushroom || powerups.heldItem == PowerupType.SmokeJoint
                  || powerups.heldItem == PowerupType.TrafficCone || powerups.heldItem == PowerupType.OilBarrel)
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
        int steps = Mathf.Max(1, Mathf.RoundToInt(meters / path.spacing));
        // Portál előtt egyenesen átmegyünk a kapu közepén, nem a következő világ felé kanyarodunk!
        for (int k = 0; k <= steps; k++)
        {
            if (path.IsPortalJumpAfter(rc.index + k))
            {
                int edge = path.Wrap(rc.index + k);
                return path.Point(edge, false) + path.Tangent(edge, false) * 6f;
            }
        }
        int ahead = rc.index + steps;
        Vector3 p = path.Point(ahead, false);
        Vector3 t = path.Tangent(ahead, false);
        Vector3 right = Vector3.Cross(Vector3.up, t);
        return p + right * (customLane == 0f ? laneOffset : customLane);
    }

    float FindHazardDodgeOffset()
    {
        float bestZ = 24f;
        float dodge = 0f;
        void Check(Vector3 hp)
        {
            Vector3 rel = transform.InverseTransformPoint(hp);
            if (rel.z > 1.5f && rel.z < bestZ && Mathf.Abs(rel.x) < 2.6f)
            {
                bestZ = rel.z;
                dodge = rel.x >= 0f ? -4.2f : 4.2f;
            }
        }
        foreach (var h in FindObjectsByType<BananaHazard>(FindObjectsSortMode.None)) if (h) Check(h.transform.position);
        foreach (var h in FindObjectsByType<TrafficConeTrap>(FindObjectsSortMode.None)) if (h) Check(h.transform.position);
        foreach (var h in FindObjectsByType<OilBarrelTrap>(FindObjectsSortMode.None)) if (h) Check(h.transform.position);
        foreach (var h in FindObjectsByType<MushroomTrap>(FindObjectsSortMode.None)) if (h) Check(h.transform.position);
        foreach (var h in FindObjectsByType<KoccintosBottleHazard>(FindObjectsSortMode.None)) if (h) Check(h.transform.position);
        return dodge;
    }

    float FindNearbyItemBoxOffset()
    {
        float bestZ = 28f;
        float lat = float.NaN;
        Vector3 cPos = path.Point(rc.index);
        Vector3 right = Vector3.Cross(Vector3.up, path.Tangent(rc.index));
        foreach (var b in FindObjectsByType<ItemBox>(FindObjectsSortMode.None))
        {
            if (b == null) continue;
            var col = b.GetComponent<Collider>();
            if (col == null || !col.enabled) continue;
            Vector3 rel = transform.InverseTransformPoint(b.transform.position);
            if (rel.z > 3f && rel.z < bestZ && Mathf.Abs(rel.x) < 5.5f)
            {
                bestZ = rel.z;
                lat = Vector3.Dot(b.transform.position - cPos, right);
            }
        }
        return lat;
    }

    bool HasEnemyAhead(float maxDist, float maxAngleDeg)
    {
        if (allCars == null) return false;
        for (int k = 0; k < allCars.Count; k++)
        {
            var o = allCars[k];
            if (o == null || o == rc || o.finished) continue;
            Vector3 rel = transform.InverseTransformPoint(o.transform.position);
            if (rel.z > 5f && rel.z < maxDist && Mathf.Abs(Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg) < maxAngleDeg)
                return true;
        }
        return false;
    }

    float SteerTo(Vector3 target)
    {
        Vector3 local = transform.InverseTransformPoint(target);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        return Mathf.Clamp(angle / 16f, -1f, 1f);
    }
}
