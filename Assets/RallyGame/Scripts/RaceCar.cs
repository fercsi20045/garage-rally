using UnityEngine;

// Egy versenyző állapota: körök, köridők, szektorok, helyezés, víz/borulás utáni visszahelyezés.
[RequireComponent(typeof(CarController))]
public class RaceCar : MonoBehaviour
{
    public string driverName = "Versenyző";
    public Color color = Color.red;
    public bool isPlayer;
    public int playerIndex = -1;
    public int avatar;

    [System.NonSerialized] public int index;
    [System.NonSerialized] public int lapsCompleted;
    [System.NonSerialized] public bool passedHalf;
    [System.NonSerialized] public bool finished;
    [System.NonSerialized] public float finishTime;
    [System.NonSerialized] public float lapStartTime;
    [System.NonSerialized] public float lastLap = -1f, bestLap = -1f;
    [System.NonSerialized] public int position;
    [System.NonSerialized] public int finishOrder;
    [System.NonSerialized] public bool penalized;
    [System.NonSerialized] public float cutPenalty;

    public const int Sectors = 12;
    public const float PenaltyPerSector = 4f;
    int sectorMask;
    int SectorCount { get { int c = 0; for (int i = 0; i < Sectors; i++) if ((sectorMask & (1 << i)) != 0) c++; return c; } }

    public CarController Car { get; private set; }
    TrackPath path;
    RaceManager manager;
    float upsideDownTimer, stuckTimer;
    int lastSafeIndex;
    bool exploding;
    float explodeTimer;
    bool reassembling;
    float reassembleTimer;
    bool abducted;
    public float portalFlashTimer;
    public float wrongWayTimer;
    public bool WrongWay => wrongWayTimer > 0.35f;
    public bool Reassembling => reassembling;
    public bool IsAbducted => abducted;
    public TrackPath Track => path;

    public float Progress
    {
        get
        {
            int n = path.Count;
            int idx = index;
            if (!passedHalf && idx > n / 2) idx -= n;
            return lapsCompleted * n + idx;
        }
    }

    public int CurrentLap => lapsCompleted + 1;

    void Awake() => Car = GetComponent<CarController>();

    public void Init(TrackPath p, RaceManager m)
    {
        path = p;
        manager = m;
        index = path.FindNearest(transform.position, -1);
        lapsCompleted = 0;
        passedHalf = false;
        sectorMask = 0;
        lastSafeIndex = index;
        exploding = false;
        explodeTimer = 0f;
        reassembling = false;
        reassembleTimer = 0f;
        abducted = false;
        portalFlashTimer = 0f;
        wrongWayTimer = 0f;
    }

    public void Tick(float raceTime)
    {
        if (path == null) return;
        if (portalFlashTimer > 0f) portalFlashTimer = Mathf.Max(0f, portalFlashTimer - Time.deltaTime);
        int n = path.Count;
        int prev = index;
        index = path.FindNearest(transform.position, prev);

        float off = OffsetFromLine();
        if (!exploding && !abducted && transform.position.y >= path.main[index].y - 3.5f && off < path.width * 0.55f + 3f)
            lastSafeIndex = index;
        if (off < path.width * 0.5f + 12f) sectorMask |= 1 << Mathf.Min(Sectors - 1, index * Sectors / n);
        if (SectorCount >= Sectors / 2) passedHalf = true;

        bool forwardCross = !abducted && prev > n * 0.75f && index < n * 0.25f;
        bool backwardCross = !abducted && prev < n * 0.25f && index > n * 0.75f;
        if (forwardCross && passedHalf)
        {
            int missed = Sectors - SectorCount;
            passedHalf = false;
            sectorMask = 1;
            float pen = missed * PenaltyPerSector;
            cutPenalty += pen;
            CompleteLap(raceTime, pen, missed);
        }
        else if (backwardCross && lapsCompleted > 0 && !passedHalf)
        {
            lapsCompleted--;
            passedHalf = true;
            sectorMask = (1 << Sectors) - 1;
        }

        AutoRecover();
    }

    float OffsetFromLine()
    {
        Vector3 d = transform.position - path.main[index];
        d.y = 0f;
        return d.magnitude;
    }

    void CompleteLap(float raceTime, float penalty, int missed)
    {
        lapsCompleted++;
        float lapTime = raceTime - lapStartTime + penalty;
        lapStartTime = raceTime;
        lastLap = lapTime;
        if (bestLap < 0f || lapTime < bestLap) bestLap = lapTime;
        manager.OnLapCompleted(this, lapTime, missed, penalty);
    }

    public void Finish(float raceTime, float unusedPenalty = 0f)
    {
        finished = true;
        penalized = false;
        finishTime = raceTime + cutPenalty;
    }

    void SetCarCollidersEnabled(bool enabled)
    {
        foreach (var c in GetComponentsInChildren<Collider>(true))
            if (c != null) c.enabled = enabled;
    }

    Vector3 FindFreeRespawnPos(int baseIdx, out Quaternion rot)
    {
        var allCars = FindObjectsByType<RaceCar>(FindObjectsSortMode.None);
        int[] idxOffsets = { 0, -4, 4, -8, 8 };
        float[] latOffsets = { 0f, -3.8f, 3.8f, -6.2f, 6.2f };
        int chosenIdx = path.Wrap(baseIdx);
        rot = Quaternion.LookRotation(path.tangents[chosenIdx]);
        Vector3 fallback = path.main[chosenIdx] + Vector3.up * 0.95f;

        foreach (int io in idxOffsets)
        {
            int ci = path.Wrap(baseIdx + io);
            Vector3 t = path.tangents[ci];
            Vector3 r = Vector3.Cross(Vector3.up, t);
            foreach (float lo in latOffsets)
            {
                Vector3 cand = path.main[ci] + r * lo + Vector3.up * 0.95f;
                bool blocked = false;
                for (int k = 0; k < allCars.Length; k++)
                {
                    var other = allCars[k];
                    if (other == null || other == this) continue;
                    Vector3 d = other.transform.position - cand; d.y = 0f;
                    if (d.sqrMagnitude < 4.2f * 4.2f) { blocked = true; break; }
                }
                if (!blocked) { index = ci; rot = Quaternion.LookRotation(t); return cand; }
            }
        }
        return fallback;
    }

    public void TeleportThroughPortal(Vector3 exitPos, Quaternion exitRot, int exitIdx, Vector3 outVel)
    {
        index = exitIdx;
        lastSafeIndex = exitIdx;
        int curSec = Mathf.Clamp(exitIdx * Sectors / Mathf.Max(1, path != null ? path.Count : 1), 0, Sectors - 1);
        sectorMask |= (1 << curSec);
        if (SectorCount >= Sectors / 2) passedHalf = true;
        upsideDownTimer = stuckTimer = wrongWayTimer = 0f;
        portalFlashTimer = 0.34f;
        Car.Teleport(exitPos, exitRot);
        var rb = GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = outVel;
            rb.angularVelocity = Vector3.zero;
        }
        if (isPlayer)
        {
            foreach (var cf in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (cf != null && cf.target == transform) cf.SnapBehindNow();
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayBeep(true);
        }
    }

    public void SetAbducted(bool active)
    {
        abducted = active;
        SetCarCollidersEnabled(!active);
        if (Car != null) Car.controlsEnabled = !active;
        var rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = active;
            if (!active) rb.angularVelocity = Vector3.zero;
        }
        upsideDownTimer = stuckTimer = wrongWayTimer = 0f;
    }

    public void TeleportNextToLeader(Vector3 pos, Quaternion rot, int leaderIdx, int leaderLaps, bool leaderPassedHalf, Vector3 forwardVel)
    {
        index = leaderIdx;
        lastSafeIndex = leaderIdx;
        lapsCompleted = leaderLaps;
        passedHalf = leaderPassedHalf;
        int curSec = Mathf.Clamp(leaderIdx * Sectors / Mathf.Max(1, path != null ? path.Count : 1), 1, Sectors);
        sectorMask = (1 << curSec) - 1;
        SetAbducted(false);
        Car.Teleport(pos, rot);
        var rb = GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) rb.linearVelocity = forwardVel;
    }

    void AutoRecover()
    {
        if (finished || abducted) return;
        float dt = Time.deltaTime;

        if (reassembling)
        {
            reassembleTimer -= dt;
            if (reassembleTimer <= 0f)
            {
                reassembling = false;
                var fx = GetComponent<CarEffects>();
                if (fx) fx.FinishReassemble();
                SetCarCollidersEnabled(true);
                var rb = GetComponent<Rigidbody>();
                if (rb) rb.isKinematic = false;
                Car.controlsEnabled = true;
            }
            return;
        }

        if (exploding)
        {
            explodeTimer -= dt;
            if (explodeTimer <= 0f)
            {
                exploding = false;
                RespawnExactCenter(lastSafeIndex);
                reassembling = true;
                reassembleTimer = 2.0f; // 2 mp respawn animáció, hitbox nélkül!
                SetCarCollidersEnabled(false);
                var rb = GetComponent<Rigidbody>();
                if (rb) rb.isKinematic = true;
                Car.controlsEnabled = false;
                var fx = GetComponent<CarEffects>();
                if (fx) fx.BeginReassemble(2.0f);
            }
            return;
        }
        if (!Car.controlsEnabled) return;

        // Rossz irány érzékelés: 5 mp után automatikusan megfordítja a járművet menetirányba!
        float align = Vector3.Dot(transform.forward, path.tangents[index]);
        if (align < -0.25f && Car.SpeedKmh > 4f)
        {
            wrongWayTimer += dt;
            if (wrongWayTimer >= 5.0f)
            {
                wrongWayTimer = 0f;
                var rb = GetComponent<Rigidbody>();
                Quaternion goodRot = Quaternion.LookRotation(path.tangents[index], Vector3.up);
                if (rb != null)
                {
                    rb.rotation = goodRot;
                    rb.linearVelocity = path.tangents[index] * Mathf.Clamp(Car.SpeedKmh / 3.6f * 0.5f, 4f, 14f);
                    rb.angularVelocity = Vector3.zero;
                }
                transform.rotation = goodRot;
            }
        }
        else wrongWayTimer = 0f;

        bool skyFall = path.isSkyTrack && transform.position.y < path.main[lastSafeIndex].y - 11.5f;
        if (skyFall || transform.position.y < -35f || Car.Health <= 0f)
        {
            exploding = true;
            explodeTimer = 1.45f;
            SetCarCollidersEnabled(false);
            Car.controlsEnabled = false;
            var rb = GetComponent<Rigidbody>();
            if (rb) rb.isKinematic = true;
            var fx = GetComponent<CarEffects>();
            if (fx != null) fx.SpawnShatterExplosion(transform.position);
            return;
        }

        if (Vector3.Dot(transform.up, Vector3.up) < 0.25f) upsideDownTimer += dt; else upsideDownTimer = 0f;
        if (upsideDownTimer > 2.2f) Respawn();

        if (!isPlayer)
        {
            if (Car.SpeedKmh < 3.5f) stuckTimer += dt; else stuckTimer = 0f;
            if (stuckTimer > 5.5f) Respawn();
        }
    }

    void RespawnExactCenter(int i)
    {
        upsideDownTimer = stuckTimer = 0f;
        Vector3 freePos = FindFreeRespawnPos(i, out Quaternion freeRot);
        Car.ResetHealth();
        Car.Teleport(freePos, freeRot);
    }

    public void Respawn()
    {
        bool wasExploding = exploding;
        exploding = false;
        reassembling = false;
        SetCarCollidersEnabled(true);
        Car.controlsEnabled = true;
        var rb = GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = false;
        if (wasExploding)
        {
            var fx = GetComponent<CarEffects>();
            if (fx) fx.RestoreIntactVisuals();
        }
        upsideDownTimer = stuckTimer = 0f;
        int i = index;
        // Ha a közeli pont híd alatti völgy vagy tó közepe felett van, keressük a legközelebbi száraz, biztonságos pontot
        if (path.lakeMask != null && path.lakeMask.Length > i && path.lakeMask[i])
        {
            for (int k = 1; k < 25; k++)
            {
                int fwd = path.Wrap(i + k);
                if (!path.lakeMask[fwd]) { i = fwd; break; }
            }
        }
        Vector3 freePos = FindFreeRespawnPos(i, out Quaternion freeRot);
        // Kézi újra-spawnnál ugyanazzal az életerővel folytatódik a játék, sebezhetetlenség nélkül!
        Car.PrepareManualRespawn();
        Car.Teleport(freePos, freeRot);
    }

    void OnCollisionEnter(Collision c)
    {
        if (!isPlayer || c.relativeVelocity.magnitude < 4f) return;
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud) aud.PlayImpact(c.relativeVelocity.magnitude / 22f);
    }
}
