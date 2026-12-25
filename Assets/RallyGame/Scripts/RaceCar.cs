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
    }

    public void Tick(float raceTime)
    {
        if (path == null) return;
        int n = path.Count;
        int prev = index;
        index = path.FindNearest(transform.position, prev);

        float off = OffsetFromLine();
        if (!exploding && transform.position.y >= path.main[index].y - 3.5f && off < path.width * 0.55f + 3f)
            lastSafeIndex = index;
        if (off < path.width * 0.5f + 12f) sectorMask |= 1 << Mathf.Min(Sectors - 1, index * Sectors / n);
        if (SectorCount >= Sectors / 2) passedHalf = true;

        bool forwardCross = prev > n * 0.75f && index < n * 0.25f;
        bool backwardCross = prev < n * 0.25f && index > n * 0.75f;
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

    void AutoRecover()
    {
        if (finished) return;
        float dt = Time.deltaTime;

        if (exploding)
        {
            explodeTimer -= dt;
            if (explodeTimer <= 0f)
            {
                exploding = false;
                var rb = GetComponent<Rigidbody>();
                if (rb) rb.isKinematic = false;
                var fx = GetComponent<CarEffects>();
                if (fx) fx.RestoreIntactVisuals();
                Car.controlsEnabled = true;
                RespawnExactCenter(lastSafeIndex);
            }
            return;
        }
        if (!Car.controlsEnabled) return;

        bool skyFall = path.isSkyTrack && transform.position.y < path.main[lastSafeIndex].y - 11.5f;
        if (skyFall || transform.position.y < -35f || Car.Health <= 0f)
        {
            exploding = true;
            explodeTimer = 1.45f;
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
        i = path.Wrap(i);
        index = i;
        Vector3 p = path.main[i];
        Vector3 t = path.tangents[i];
        Car.ResetHealth();
        Car.Teleport(p + Vector3.up * 0.85f, Quaternion.LookRotation(t));
    }

    public void Respawn()
    {
        exploding = false;
        Car.controlsEnabled = true;
        var rb = GetComponent<Rigidbody>();
        if (rb) rb.isKinematic = false;
        var fx = GetComponent<CarEffects>();
        if (fx) fx.RestoreIntactVisuals();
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
        Vector3 p = path.main[i];
        Vector3 t = path.tangents[i];
        Vector3 right = Vector3.Cross(Vector3.up, t);
        p += right * Random.Range(-2.5f, 2.5f);
        Car.ResetHealth();
        Car.Teleport(p + Vector3.up * 1.2f, Quaternion.LookRotation(t));
    }

    void OnCollisionEnter(Collision c)
    {
        if (!isPlayer || c.relativeVelocity.magnitude < 4f) return;
        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud) aud.PlayImpact(c.relativeVelocity.magnitude / 22f);
    }
}
