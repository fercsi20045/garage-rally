using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Látványelem-rakomány a járművön: koporsó + hulla (Halottaskocsi) és őz (Vadász Terepjáró).
// - 50% élet alatt leesik az autóról (a koporsó kinyílik, a hulla kiesik) és a pályán marad.
// - Újraéledéskor (élet visszatöltése) a lehullott rakomány eltűnik, az autó ép rakománnyal indul újra.
// - Csak vizuális elem: NINCS ütköződoboza (collider), nem lassít és nem sebez.
public class CarCargo : MonoBehaviour
{
    public enum Kind { Coffin, Deer }

    public Kind kind;
    public Transform cargo;      // a lehulló csoport (koporsó vagy őz)
    public Transform lidPivot;   // koporsófedél csuklópontja
    public Transform corpse;     // a koporsóban fekvő hulla

    CarController car;
    Rigidbody rb;
    bool captured;
    bool dropped;
    float side = 1f;
    Transform cargoParent, corpseParent;
    Vector3 cargoPos, cargoScale, corpsePos, corpseScale;
    Quaternion cargoRot, corpseRot, lidRot;
    bool corpseReleased;

    public bool Dropped => dropped;
    public bool CorpseOut => corpseReleased;

    void Capture()
    {
        if (captured || cargo == null) return;
        captured = true;
        cargoParent = cargo.parent;
        cargoPos = cargo.localPosition; cargoRot = cargo.localRotation; cargoScale = cargo.localScale;
        if (lidPivot != null) lidRot = lidPivot.localRotation;
        if (corpse != null)
        {
            corpseParent = corpse.parent;
            corpsePos = corpse.localPosition; corpseRot = corpse.localRotation; corpseScale = corpse.localScale;
        }
    }

    void Update()
    {
        if (cargo == null) return;
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
            rb = car.GetComponent<Rigidbody>();
        }
        Capture();
        float hp = car.HealthNormalized;
        if (!dropped && hp <= 0.5f && hp > 0.001f) Drop();
        else if (dropped && hp > 0.5f) Restore();
    }

    public void Drop()
    {
        if (dropped || cargo == null) return;
        Capture();
        dropped = true;
        side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        Vector3 carVel = rb != null ? rb.linearVelocity : Vector3.zero;
        Transform ct = car != null ? car.transform : transform;

        cargo.SetParent(null, true);
        var f = cargo.gameObject.AddComponent<CargoFlight>();
        f.vel = carVel * 0.65f + Vector3.up * 5.0f + ct.right * side * 3.4f - ct.forward * 2.4f;
        f.spin = new Vector3(UnityEngine.Random.Range(-110f, 110f), UnityEngine.Random.Range(-80f, 80f), 210f * side);
        f.clearance = kind == Kind.Coffin ? 0.34f : 0.26f;
        f.flat = kind == Kind.Coffin;
        f.lieOnSide = false;
        f.runAwayAfterSettle = kind == Kind.Deer;
        if (kind == Kind.Deer) { f.clearance = 0.65f; f.chaseTarget = ct; f.chaseRb = rb; f.chaseDuration = 20f; }
        f.side = side;
        if (kind == Kind.Coffin) f.onSettled = () => StartCoroutine(OpenCoffinRoutine());
    }

    IEnumerator OpenCoffinRoutine()
    {
        if (corpse != null)
        {
            corpse.gameObject.SetActive(true);
            corpse.localPosition = corpsePos + new Vector3(0f, 0.16f, 0f);
        }
        if (lidPivot != null)
        {
            Quaternion from = lidPivot.localRotation;
            float openSign = (Quaternion.Euler(0f, 0f, 90f) * Vector3.right).y >= 0f ? 1f : -1f;
            Quaternion to = Quaternion.Euler(0f, 0f, openSign * 118f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
                if (lidPivot == null) yield break;
                lidPivot.localRotation = Quaternion.Slerp(from, to, k);
                yield return null;
            }
            if (lidPivot != null) lidPivot.localRotation = to;
        }
        yield return new WaitForSeconds(0.12f);
        if (corpse != null && dropped && cargo != null)
        {
            corpseReleased = true;
            Vector3 outDir = cargo.right * side;
            if (Vector3.Dot(outDir, cargo.right) < 0f) outDir = cargo.right;
            corpse.SetParent(null, true);
            var cf = corpse.gameObject.AddComponent<CargoFlight>();
            cf.vel = outDir * 3.0f + Vector3.up * 3.6f;
            cf.spin = new Vector3(0f, UnityEngine.Random.Range(-40f, 40f), -260f);
            cf.clearance = 0.96f;
            cf.flat = true;
            cf.runAwayAfterSettle = true;
            cf.standUpWhenRunning = true;
            cf.chaseTarget = car != null ? car.transform : null;
            cf.chaseRb = rb;
            cf.chaseDuration = 20f;
            cf.bounces = 1;
        }
    }

    public void Restore()
    {
        if (!dropped) return;
        StopAllCoroutines();
        dropped = false;

        if (corpse != null)
        {
            var cf = corpse.GetComponent<CargoFlight>();
            if (cf != null) Destroy(cf);
            corpse.SetParent(corpseParent, false);
            corpse.localPosition = corpsePos; corpse.localRotation = corpseRot; corpse.localScale = corpseScale;
            corpse.gameObject.SetActive(false);
            corpseReleased = false;
        }
        if (cargo != null)
        {
            var f = cargo.GetComponent<CargoFlight>();
            if (f != null) Destroy(f);
            foreach (var tr in cargo.GetComponentsInChildren<Transform>(true))
            {
                if (tr == null) continue;
                if (tr.name == "DeerRunLegF" || tr.name == "DeerRunLegR") Destroy(tr.gameObject);
                else if (tr.name == "DeerFrontLeg" || tr.name == "DeerRearLeg" || tr.name == "DeerHoofF"
                    || tr.name == "DeerHoofR" || tr.name == "DeerRopeA" || tr.name == "DeerRopeB")
                    tr.gameObject.SetActive(true);
            }
            cargo.SetParent(cargoParent, false);
            cargo.localPosition = cargoPos; cargo.localRotation = cargoRot; cargo.localScale = cargoScale;
        }
        if (lidPivot != null) lidPivot.localRotation = lidRot;
    }

    void OnDestroy()
    {
        // A modell újraépítésekor (garázs) ne maradjon árván lehullott rakomány
        if (dropped)
        {
            if (cargo != null && cargo.parent == null) Destroy(cargo.gameObject);
            if (corpse != null && corpse.parent == null) Destroy(corpse.gameObject);
        }
    }
}

// Ütközésmentes, szkriptelt ívelt repülés + földet érés (raycast a talajra), majd nyugalmi helyzetbe simul.
public class CargoFlight : MonoBehaviour
{
    public Vector3 vel;
    public Vector3 spin;
    public float clearance = 0.3f;
    public bool flat;
    public bool lieOnSide;
    public bool runAwayAfterSettle;
    public bool standUpWhenRunning;
    public Transform chaseTarget;
    public Rigidbody chaseRb;
    public float chaseDuration = 20f;
    public float side = 1f;
    public int bounces;
    public Action onSettled;

    bool settled;
    bool running;
    bool limbsCached;
    readonly List<Transform> animLegs = new List<Transform>();
    readonly List<Transform> animArms = new List<Transform>();
    readonly List<Vector3> limbBasePos = new List<Vector3>();
    readonly List<Quaternion> limbBaseRot = new List<Quaternion>();
    Transform animHead;
    Quaternion headBaseRot;
    float runAge;
    Vector3 runDir;
    float runSpeed;
    float settleTime;
    float life;
    Quaternion targetRot;
    static readonly RaycastHit[] hits = new RaycastHit[16];

    static bool TryGround(Vector3 from, out float y)
    {
        y = float.NegativeInfinity;
        int n = Physics.RaycastNonAlloc(from + Vector3.up * 2.5f, Vector3.down, hits, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider == null || h.collider.isTrigger || h.rigidbody != null) continue;
            if (h.collider.GetComponent<BreakableGuardrail>() != null || h.collider.GetComponent<Barrier>() != null) continue;
            if (h.point.y > from.y + 1.2f) continue;
            if (h.point.y > y) y = h.point.y;
        }
        return !float.IsNegativeInfinity(y);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        life += dt;
        if (life > 25f && !settled) { enabled = false; return; }

        if (!settled)
        {
            vel += Physics.gravity * dt;
            transform.position += vel * dt;
            transform.Rotate(spin * dt, Space.Self);
            if (TryGround(transform.position, out float gy))
            {
                if (transform.position.y - clearance <= gy && vel.y <= 0f)
                {
                    Vector3 p = transform.position; p.y = gy + clearance; transform.position = p;
                    if (bounces < 2 && vel.y < -2.2f)
                    {
                        vel.y = -vel.y * 0.30f; vel.x *= 0.55f; vel.z *= 0.55f; spin *= 0.55f; bounces++;
                    }
                    else Settle();
                }
            }
            if (transform.position.y < -150f) Destroy(gameObject);
        }
        else if (running)
        {
            runAge += dt;
            float curSpeed = runSpeed;
            float refY = float.NegativeInfinity;
            if (chaseTarget != null && runAge < chaseDuration)
            {
                Vector3 goal = chaseTarget.position - chaseTarget.forward * 5.0f;
                Vector3 toGoal = goal - transform.position; toGoal.y = 0f;
                float dist = toGoal.magnitude;
                if (dist > 0.25f) runDir = toGoal / dist;
                float carSpd = chaseRb != null ? new Vector3(chaseRb.linearVelocity.x, 0f, chaseRb.linearVelocity.z).magnitude : 0f;
                curSpeed = dist > 5.5f ? Mathf.Max(carSpd * 1.08f, 9.0f) : carSpd;
                refY = chaseTarget.position.y;
                if (runDir.sqrMagnitude > 0.01f) targetRot = Quaternion.LookRotation(runDir, Vector3.up);
            }
            Vector3 p = transform.position + runDir * (curSpeed * dt);
            bool isDeer = !standUpWhenRunning;
            float stridePhase = runAge * (isDeer ? 12.5f : 13.5f);
            float hop = curSpeed > 0.5f ? Mathf.Abs(Mathf.Sin(stridePhase)) * (isDeer ? 0.55f : 0.22f) : 0f;
            Vector3 probe = new Vector3(p.x, Mathf.Max(p.y, refY) + 3.5f, p.z);
            if (TryGround(probe, out float gy))
                p.y = Mathf.Max(gy + clearance, float.IsNegativeInfinity(refY) ? gy + clearance : refY + clearance * 0.35f) + hop;
            else if (!float.IsNegativeInfinity(refY))
                p.y = refY + clearance + hop;
            transform.position = p;
            if (!limbsCached)
            {
                limbsCached = true;
                if (isDeer)
                {
                    // Kötözött fekvő lábak és kötelek elrejtése, majd 4 függőlegesen álló, patával a pályán futó láb építése!
                    foreach (var tr in GetComponentsInChildren<Transform>(true))
                    {
                        if (tr.name == "DeerFrontLeg" || tr.name == "DeerRearLeg" || tr.name == "DeerHoofF"
                            || tr.name == "DeerHoofR" || tr.name == "DeerRopeA" || tr.name == "DeerRopeB")
                            tr.gameObject.SetActive(false);
                        else if (tr.name == "DeerHeadGroup")
                        {
                            animHead = tr;
                            headBaseRot = tr.localRotation;
                        }
                    }
                    Shader sh = Shader.Find("RallyGame/RallyStylizedProp") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    Material legMat = new Material(sh) { color = new Color(0.56f, 0.36f, 0.18f) };
                    Material hoofMat = new Material(sh) { color = new Color(0.12f, 0.10f, 0.08f) };
                    if (legMat.HasProperty("_BaseColor")) legMat.SetColor("_BaseColor", new Color(0.56f, 0.36f, 0.18f));
                    if (hoofMat.HasProperty("_BaseColor")) hoofMat.SetColor("_BaseColor", new Color(0.12f, 0.10f, 0.08f));
                    Vector3[] legAnchors =
                    {
                        new Vector3( 0.28f, 0.02f, -0.14f),
                        new Vector3( 0.28f, 0.02f,  0.14f),
                        new Vector3(-0.30f, 0.02f, -0.15f),
                        new Vector3(-0.30f, 0.02f,  0.15f),
                    };
                    string[] legNames = { "DeerRunLegF", "DeerRunLegF", "DeerRunLegR", "DeerRunLegR" };
                    for (int k = 0; k < 4; k++)
                    {
                        var piv = new GameObject(legNames[k]).transform;
                        piv.SetParent(transform, false);
                        piv.localPosition = legAnchors[k];
                        var seg = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                        Destroy(seg.GetComponent<Collider>());
                        seg.transform.SetParent(piv, false);
                        seg.transform.localPosition = new Vector3(0f, -0.32f, 0f);
                        seg.transform.localScale = new Vector3(0.10f, 0.32f, 0.10f);
                        seg.GetComponent<MeshRenderer>().sharedMaterial = legMat;
                        var hoof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(hoof.GetComponent<Collider>());
                        hoof.transform.SetParent(piv, false);
                        hoof.transform.localPosition = new Vector3(0f, -0.62f, 0f);
                        hoof.transform.localScale = new Vector3(0.11f, 0.07f, 0.14f);
                        hoof.GetComponent<MeshRenderer>().sharedMaterial = hoofMat;
                        animLegs.Add(piv);
                        limbBasePos.Add(piv.localPosition);
                        limbBaseRot.Add(piv.localRotation);
                    }
                    clearance = 0.68f;
                }
                else
                {
                    foreach (var tr in GetComponentsInChildren<Transform>(true))
                    {
                        if (tr.name == "CorpseLeg")
                        {
                            animLegs.Add(tr);
                            limbBasePos.Add(tr.localPosition);
                            limbBaseRot.Add(tr.localRotation);
                        }
                        else if (tr.name == "CorpseArm")
                            animArms.Add(tr);
                    }
                }
            }
            float gait = Mathf.Sin(stridePhase);
            float swingAmp = curSpeed > 0.5f ? (isDeer ? 42f : 32f) : 0f;
            for (int li = 0; li < animLegs.Count; li++)
            {
                var lt = animLegs[li];
                if (lt == null) continue;
                bool isFrontDeer = lt.name == "DeerFrontLeg" || lt.name == "DeerRunLegF";
                bool isRearDeer = lt.name == "DeerRearLeg" || lt.name == "DeerRunLegR";
                // Oh Deer vágtázás: első pár együtt előre, hátsó pár együtt hátra + két lábon magas ugrások!
                float sign = isFrontDeer ? 1f : (isRearDeer ? -1f : ((li % 2 == 0) ? 1f : -1f));
                bool isDeerLeg = isFrontDeer || isRearDeer;
                lt.localRotation = limbBaseRot[li] * Quaternion.Euler(isDeerLeg ? 0f : sign * gait * swingAmp, 0f, isDeerLeg ? sign * gait * swingAmp : 0f);
                lt.localPosition = limbBasePos[li] + Vector3.up * (Mathf.Max(0f, sign * gait) * (isDeer ? 0.14f : 0.08f));
            }
            for (int ai = 0; ai < animArms.Count; ai++)
            {
                var at = animArms[ai];
                if (at == null) continue;
                float sign = (ai % 2 == 0) ? -1f : 1f;
                at.localRotation = Quaternion.Euler(90f + sign * gait * (swingAmp * 0.9f), 0f, 0f);
            }
            if (animHead != null)
                animHead.localRotation = headBaseRot * Quaternion.Euler(0f, Mathf.Sin(runAge * 4.5f) * 14f, gait * 12f);
            Quaternion runRot = standUpWhenRunning
                ? targetRot * Quaternion.Euler(-90f, 0f, 0f)
                : targetRot * Quaternion.Euler(0f, -90f, Mathf.Sin(stridePhase) * 10f);
            transform.rotation = Quaternion.Slerp(transform.rotation, runRot, 12f * dt);
            if (runAge > chaseDuration + 4f) enabled = false;
        }
        else
        {
            settleTime += dt;
            vel = Vector3.Lerp(vel, Vector3.zero, 7f * dt);
            Vector3 p = transform.position + new Vector3(vel.x, 0f, vel.z) * dt;
            if (TryGround(p, out float gy))
            {
                var b = BoundsOfRenderers();
                float lift = gy - b.min.y;
                p.y += Mathf.Clamp(lift, -0.5f, 0.5f) * Mathf.Clamp01(14f * dt);
            }
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(10f * dt));
            if (runAwayAfterSettle && settleTime > 0.35f)
            {
                running = true;
                runAge = 0f;
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                runDir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                runSpeed = UnityEngine.Random.Range(8.5f, 12.5f);
                targetRot = Quaternion.LookRotation(runDir, Vector3.up);
            }
            else if (settleTime > 1.3f) enabled = false;
        }
    }

    Bounds BoundsOfRenderers()
    {
        var rs = GetComponentsInChildren<Renderer>(false);
        Bounds b = new Bounds(transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in rs)
        {
            if (r == null || !r.enabled) continue;
            if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
        }
        return b;
    }

    void Settle()
    {
        settled = true;
        spin = Vector3.zero;
        float yaw = transform.eulerAngles.y;
        Quaternion yawOnly = Quaternion.Euler(0f, yaw, 0f);
        if (lieOnSide)
            targetRot = Quaternion.AngleAxis(90f * side, yawOnly * Vector3.right) * yawOnly;
        else
            targetRot = yawOnly;
        onSettled?.Invoke();
    }
}

// Batmobil anyósülésén ülő Robin: 50% HP alatt horogpisztollyal kilő és kirepül az autóból!
// Csak vizuális elem (nincs ütköződoboza), újraéledéskor visszaül az anyósülésre.
public class BatRobinGrapple : MonoBehaviour
{
    public Transform robin;
    public Transform gunTip;
    public Transform cape;

    CarController car;
    Transform seatParent;
    Vector3 seatPos, seatScale;
    Quaternion seatRot;
    bool captured;
    bool escaped;
    float flyTime;
    Vector3 launchPos, anchorPos;
    GameObject ropeGo;
    LineRenderer rope;
    GameObject clawGo;

    public bool Escaped => escaped;
    public LineRenderer Rope => rope;

    void Capture()
    {
        if (captured || robin == null) return;
        captured = true;
        seatParent = robin.parent;
        seatPos = robin.localPosition;
        seatRot = robin.localRotation;
        seatScale = robin.localScale;
    }

    void Update()
    {
        if (robin == null) return;
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
        }
        Capture();

        float hp = car.HealthNormalized;
        if (!escaped && hp < 0.50f && hp > 0.001f)
            Launch();
        else if (escaped && hp > 0.50f)
            Restore();

        if (escaped)
        {
            flyTime += Time.deltaTime;
            float t = Mathf.Clamp01(flyTime / 2.2f);
            float ease = 1f - Mathf.Pow(1f - t, 2.0f);
            Vector3 p = Vector3.Lerp(launchPos, anchorPos, ease);
            p.y += Mathf.Sin(t * Mathf.PI) * 1.4f;
            robin.position = p;
            Vector3 dir = (anchorPos - p).normalized;
            if (dir.sqrMagnitude > 0.01f)
                robin.rotation = Quaternion.Slerp(robin.rotation, Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(-22f, 0f, 0f), 8f * Time.deltaTime);
            if (cape != null)
                cape.localRotation = Quaternion.Euler(-38f + Mathf.Sin(flyTime * 20f) * 14f, 0f, 0f);
            if (rope != null)
            {
                Vector3 from = gunTip != null ? gunTip.position : (robin.position + Vector3.up * 0.35f);
                rope.SetPosition(0, from);
                rope.SetPosition(1, anchorPos);
            }
            if (flyTime > 6.5f && robin.gameObject.activeSelf)
            {
                robin.gameObject.SetActive(false);
                CleanupRope();
            }
        }
    }

    public void Launch()
    {
        if (escaped || robin == null) return;
        Capture();
        escaped = true;
        flyTime = 0f;
        Transform ct = car != null ? car.transform : transform;
        launchPos = robin.position;
        anchorPos = launchPos + ct.right * 6.5f + Vector3.up * 8.5f + ct.forward * 2.5f;
        robin.SetParent(null, true);

        ropeGo = new GameObject("RobinGrappleRope");
        rope = ropeGo.AddComponent<LineRenderer>();
        rope.positionCount = 2;
        rope.startWidth = 0.06f;
        rope.endWidth = 0.045f;
        var sh = Shader.Find("Sprites/Default")
              ?? Resources.Load<Material>("ShaderRefs/SpritesDefaultMat")?.shader
              ?? Shader.Find("Universal Render Pipeline/Unlit");
        rope.sharedMaterial = new Material(sh) { color = new Color(0.98f, 0.90f, 0.42f) };
        rope.SetPosition(0, gunTip != null ? gunTip.position : launchPos);
        rope.SetPosition(1, anchorPos);

        clawGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        clawGo.name = "RobinGrappleClaw";
        Destroy(clawGo.GetComponent<Collider>());
        clawGo.transform.position = anchorPos;
        clawGo.transform.localScale = Vector3.one * 0.24f;
        clawGo.GetComponent<MeshRenderer>().sharedMaterial = new Material(sh) { color = new Color(0.88f, 0.90f, 0.94f) };
    }

    void CleanupRope()
    {
        if (ropeGo != null) Destroy(ropeGo);
        ropeGo = null; rope = null;
        if (clawGo != null) Destroy(clawGo);
        clawGo = null;
    }

    public void Restore()
    {
        if (!escaped) return;
        escaped = false;
        flyTime = 0f;
        CleanupRope();
        if (robin != null)
        {
            robin.gameObject.SetActive(true);
            robin.SetParent(seatParent, false);
            robin.localPosition = seatPos;
            robin.localRotation = seatRot;
            robin.localScale = seatScale;
        }
        if (cape != null) cape.localRotation = Quaternion.Euler(-16f, 0f, 0f);
    }

    void OnDestroy()
    {
        CleanupRope();
        if (escaped && robin != null && robin.parent == null) Destroy(robin.gameObject);
    }
}

// Fortnite Battle Bus: minden 10% elvesztett életerőnél kinyílik a hátsó ajtó, kiugrik egy pici karakter gliderrel, majd becsukódik!
public class BattleBusDropper : MonoBehaviour
{
    CarController car;
    Rigidbody rb;
    Transform doorPivot;
    int nextThreshold = 90;
    int droppedCount;
    float doorOpenTimer;
    float curDoorAngle;
    readonly List<GameObject> activeJumpers = new List<GameObject>();

    public int DroppedCount => droppedCount;
    public float DoorAngle => curDoorAngle;

    void Update()
    {
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
            rb = car.GetComponent<Rigidbody>();
            doorPivot = CarModels.FindDeep(transform, "BusRearDoorPivot");
        }
        float hp = car.Health;
        if (hp >= car.MaxHealth - 0.5f && nextThreshold < 90)
        {
            nextThreshold = 90;
            doorOpenTimer = 0f;
            return;
        }
        while (hp <= nextThreshold && nextThreshold >= 10 && hp > 0.001f)
        {
            doorOpenTimer = Mathf.Max(doorOpenTimer, 1.15f);
            SpawnJumper(nextThreshold);
            nextThreshold -= 10;
        }

        if (doorOpenTimer > 0f) doorOpenTimer = Mathf.Max(0f, doorOpenTimer - Time.deltaTime);
        float targetAngle = doorOpenTimer > 0f ? 105f : 0f;
        curDoorAngle = Mathf.MoveTowards(curDoorAngle, targetAngle, 340f * Time.deltaTime);
        if (doorPivot != null) doorPivot.localRotation = Quaternion.Euler(0f, curDoorAngle, 0f);
    }

    void SpawnJumper(int threshold)
    {
        droppedCount++;
        float side = (droppedCount % 2 == 0) ? 0.35f : -0.35f;
        Transform ct = car != null ? car.transform : transform;
        Vector3 spawnPos = ct.position - ct.forward * 2.25f + ct.right * side + Vector3.up * 1.18f;
        var go = ProceduralCarBuilder.BuildFortniteJumper(droppedCount);
        go.transform.position = spawnPos;
        go.transform.rotation = Quaternion.LookRotation(-ct.forward + ct.right * side * 0.4f);
        var fl = go.AddComponent<FortniteJumperFlight>();
        Vector3 baseVel = rb != null ? rb.linearVelocity * 0.42f : Vector3.zero;
        fl.vel = baseVel + ct.right * (side * 4.5f) - ct.forward * 3.8f + Vector3.up * 3.8f;
        fl.glider = go.transform.Find("Glider");
        activeJumpers.Add(go);
        activeJumpers.RemoveAll(x => x == null);
    }

    void OnDestroy()
    {
        foreach (var j in activeJumpers)
            if (j != null) Destroy(j);
        activeJumpers.Clear();
    }
}

// Lowrider utasok: 3 stilizált bikinis utas, minden 30% HP esésnél (70, 40, 10) ajtót nyitva kiszállnak, majd becsukódik az ajtó!
public class LowriderPassengers : MonoBehaviour
{
    public Transform[] passengers = new Transform[3];
    public bool[] useRightDoor = { true, false, true };

    CarController car;
    Rigidbody rb;
    Transform doorL, doorR;
    Transform[] origParent = new Transform[3];
    Vector3[] origPos = new Vector3[3], origScale = new Vector3[3];
    Quaternion[] origRot = new Quaternion[3];
    bool[] exited = new bool[3];
    bool captured;
    float doorOpenTimerL, doorOpenTimerR;
    float angleL, angleR;
    int nextIdx;
    static readonly int[] Thresholds = { 70, 40, 10 };

    public int ExitedCount => nextIdx;
    public float DoorAngleR => angleR;
    public float DoorAngleL => angleL;

    void Capture()
    {
        if (captured) return;
        captured = true;
        doorL = CarModels.FindDeep(transform, "LowDoorPivotL");
        doorR = CarModels.FindDeep(transform, "LowDoorPivotR");
        for (int i = 0; i < passengers.Length; i++)
        {
            if (passengers[i] == null) continue;
            origParent[i] = passengers[i].parent;
            origPos[i] = passengers[i].localPosition;
            origRot[i] = passengers[i].localRotation;
            origScale[i] = passengers[i].localScale;
        }
    }

    void Update()
    {
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
            rb = car.GetComponent<Rigidbody>();
        }
        Capture();

        float hp = car.Health;
        if (hp >= car.MaxHealth - 0.5f && nextIdx > 0)
        {
            RestoreAll();
            return;
        }
        while (nextIdx < Thresholds.Length && hp <= Thresholds[nextIdx] && hp > 0.001f)
        {
            ExitPassenger(nextIdx);
            nextIdx++;
        }

        if (doorOpenTimerL > 0f) doorOpenTimerL = Mathf.Max(0f, doorOpenTimerL - Time.deltaTime);
        if (doorOpenTimerR > 0f) doorOpenTimerR = Mathf.Max(0f, doorOpenTimerR - Time.deltaTime);
        angleL = Mathf.MoveTowards(angleL, doorOpenTimerL > 0f ? -82f : 0f, 320f * Time.deltaTime);
        angleR = Mathf.MoveTowards(angleR, doorOpenTimerR > 0f ? 82f : 0f, 320f * Time.deltaTime);
        if (doorL != null) doorL.localRotation = Quaternion.Euler(0f, angleL, 0f);
        if (doorR != null) doorR.localRotation = Quaternion.Euler(0f, angleR, 0f);
    }

    void ExitPassenger(int idx)
    {
        if (idx < 0 || idx >= passengers.Length || exited[idx] || passengers[idx] == null) return;
        exited[idx] = true;
        bool right = useRightDoor[idx];
        if (right) doorOpenTimerR = Mathf.Max(doorOpenTimerR, 1.25f);
        else doorOpenTimerL = Mathf.Max(doorOpenTimerL, 1.25f);

        Transform p = passengers[idx];
        Transform ct = car != null ? car.transform : transform;
        float side = right ? 1f : -1f;
        p.SetParent(null, true);
        p.position = ct.position + ct.right * (side * 1.15f) + Vector3.up * 0.65f - ct.forward * (idx * 0.35f);
        var fl = p.gameObject.AddComponent<CargoFlight>();
        fl.vel = (rb != null ? rb.linearVelocity * 0.25f : Vector3.zero) + ct.right * (side * 3.6f) + Vector3.up * 3.2f;
        fl.spin = new Vector3(0f, 120f * side, 0f);
        fl.clearance = 0.42f;
        fl.flat = true;
        fl.bounces = 1;
    }

    public void RestoreAll()
    {
        nextIdx = 0;
        doorOpenTimerL = doorOpenTimerR = 0f;
        for (int i = 0; i < passengers.Length; i++)
        {
            if (!exited[i] || passengers[i] == null) continue;
            exited[i] = false;
            var fl = passengers[i].GetComponent<CargoFlight>();
            if (fl != null) Destroy(fl);
            passengers[i].SetParent(origParent[i], false);
            passengers[i].localPosition = origPos[i];
            passengers[i].localRotation = origRot[i];
            passengers[i].localScale = origScale[i];
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < passengers.Length; i++)
            if (exited[i] && passengers[i] != null && passengers[i].parent == null)
                Destroy(passengers[i].gameObject);
    }
}

// Babajáróka: a sofőr lábbal hajtja a sebességtől függő lépő-animációval!
public class BabyWalkerLegs : MonoBehaviour
{
    public Transform legL;
    public Transform legR;
    CarController car;
    float phase;

    void Update()
    {
        if (car == null) car = GetComponentInParent<CarController>();
        float spd = car != null ? Mathf.Abs(car.ForwardSpeed) : 0f;
        float freq = spd > 0.3f ? Mathf.Clamp(2.5f + spd * 0.48f, 3.0f, 13.5f) : 0f;
        if (freq > 0f) phase += Time.deltaTime * freq;
        float amp = spd > 0.3f ? Mathf.Clamp(22f + spd * 0.9f, 22f, 44f) : 6f;
        float swing = Mathf.Sin(phase) * amp;
        if (legL != null) legL.localRotation = Quaternion.Euler(-22f + swing, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-22f - swing, 0f, 0f);
    }
}

// Zuhanykád: 50% HP alatt leáll a zuhany vízsugara, a víz lassan kifolyik a pályára (csak dísz), és üres marad a kád!
public class BathtubDrain : MonoBehaviour
{
    CarController car;
    ParticleSystem showerPs;
    readonly List<GameObject> streamThreads = new List<GameObject>();
    readonly List<GameObject> puddles = new List<GameObject>();
    Transform tubWater;
    Vector3 waterOrigPos, waterOrigScale;
    readonly List<Transform> foams = new List<Transform>();
    readonly List<Vector3> foamOrigPos = new List<Vector3>();
    readonly List<Vector3> foamOrigScale = new List<Vector3>();
    bool initialized;
    bool waterStopped;
    float drainProgress;
    float puddleTimer;
    Material puddleMat;

    public bool WaterStopped => waterStopped;
    public float DrainProgress => drainProgress;
    public int PuddleCount => puddles.Count;

    void InitRefs()
    {
        if (initialized) return;
        initialized = true;
        var psGo = CarModels.FindDeep(transform, "ShowerWater");
        if (psGo != null) showerPs = psGo.GetComponent<ParticleSystem>();
        var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        if (sh != null) puddleMat = new Material(sh) { color = new Color(0.32f, 0.68f, 0.96f, 0.58f) };
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "ShowerStreamThread") streamThreads.Add(t.gameObject);
            else if (t.name == "TubWater")
            {
                tubWater = t;
                waterOrigPos = t.localPosition;
                waterOrigScale = t.localScale;
            }
            else if (t.name == "TubFoam")
            {
                foams.Add(t);
                foamOrigPos.Add(t.localPosition);
                foamOrigScale.Add(t.localScale);
            }
        }
    }

    void SpawnPuddleOnRoad()
    {
        if (car == null || puddleMat == null) return;
        Vector3 p = car.transform.position - car.transform.forward * 1.1f + car.transform.right * UnityEngine.Random.Range(-0.6f, 0.6f) + Vector3.up * 1.0f;
        if (Physics.Raycast(p, Vector3.down, out RaycastHit h, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var pud = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pud.name = "TubSpillPuddle";
            Destroy(pud.GetComponent<Collider>());
            pud.transform.position = h.point + Vector3.up * 0.03f;
            float sz = UnityEngine.Random.Range(0.9f, 1.8f);
            pud.transform.localScale = new Vector3(sz, 0.015f, sz * UnityEngine.Random.Range(0.8f, 1.4f));
            pud.GetComponent<MeshRenderer>().sharedMaterial = puddleMat;
            puddles.Add(pud);
            Destroy(pud, 12f);
            if (puddles.Count > 24)
            {
                if (puddles[0] != null) Destroy(puddles[0]);
                puddles.RemoveAt(0);
            }
        }
    }

    void Update()
    {
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
        }
        InitRefs();

        bool shouldStop = car.HealthNormalized < 0.50f;
        if (shouldStop != waterStopped)
        {
            waterStopped = shouldStop;
            if (showerPs != null)
            {
                if (waterStopped) showerPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                else showerPs.Play();
            }
            for (int i = 0; i < streamThreads.Count; i++)
                if (streamThreads[i] != null) streamThreads[i].SetActive(!waterStopped);
        }

        if (waterStopped)
        {
            if (drainProgress < 1f)
            {
                drainProgress = Mathf.Clamp01(drainProgress + Time.deltaTime / 6.0f);
                puddleTimer -= Time.deltaTime;
                if (puddleTimer <= 0f)
                {
                    puddleTimer = 0.24f;
                    SpawnPuddleOnRoad();
                }
            }
        }
        else if (car.HealthNormalized > 0.90f && drainProgress > 0f)
        {
            drainProgress = 0f;
            foreach (var pud in puddles) if (pud != null) Destroy(pud);
            puddles.Clear();
        }

        if (tubWater != null)
        {
            float drop = drainProgress * 0.56f;
            tubWater.localPosition = new Vector3(waterOrigPos.x, waterOrigPos.y - drop, waterOrigPos.z);
            float sc = Mathf.Lerp(1f, 0.04f, Mathf.InverseLerp(0.75f, 1f, drainProgress));
            tubWater.localScale = new Vector3(waterOrigScale.x * sc, waterOrigScale.y, waterOrigScale.z * sc);
            tubWater.gameObject.SetActive(drainProgress < 0.99f);
        }
        for (int i = 0; i < foams.Count; i++)
        {
            if (foams[i] == null) continue;
            float drop = drainProgress * 0.58f;
            float sc = Mathf.Lerp(1f, 0.0f, Mathf.Clamp01((drainProgress - 0.10f) / 0.80f));
            foams[i].localPosition = new Vector3(foamOrigPos[i].x, foamOrigPos[i].y - drop, foamOrigPos[i].z);
            foams[i].localScale = foamOrigScale[i] * sc;
            foams[i].gameObject.SetActive(sc > 0.02f);
        }
    }

    void OnDestroy()
    {
        foreach (var pud in puddles) if (pud != null) Destroy(pud);
        puddles.Clear();
    }
}

// Rendőrautó sziréna: 50% HP alatt folyamatosan váltakozva villog a piros/kék fényhíd és fényszórás!
public class PoliceSiren : MonoBehaviour
{
    public Renderer beaconRed;
    public Renderer beaconBlue;
    public Light lightRed;
    public Light lightBlue;
    public GameObject haloRed;
    public GameObject haloBlue;

    CarController car;
    bool active;
    float timer;
    Color dimRed = new Color(0.32f, 0.03f, 0.03f);
    Color dimBlue = new Color(0.03f, 0.06f, 0.36f);
    Color brightRed = new Color(1.0f, 0.14f, 0.10f);
    Color brightBlue = new Color(0.14f, 0.56f, 1.0f);

    public bool SirenActive => active;

    void Update()
    {
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
        }
        active = car.HealthNormalized < 0.50f && car.Health > 0.001f;
        bool redOn = false, blueOn = false;
        if (active)
        {
            timer += Time.deltaTime * 9.5f;
            int step = Mathf.FloorToInt(timer) % 4;
            redOn = (step == 0 || step == 2) && (Mathf.FloorToInt(timer * 2f) % 2 == 0 || step == 0);
            blueOn = !redOn;
        }
        else timer = 0f;

        ApplyColor(beaconRed, redOn ? brightRed : dimRed);
        ApplyColor(beaconBlue, blueOn ? brightBlue : dimBlue);
        if (lightRed != null) lightRed.intensity = redOn ? 24f : 0f;
        if (lightBlue != null) lightBlue.intensity = blueOn ? 24f : 0f;
        if (haloRed != null) haloRed.SetActive(redOn);
        if (haloBlue != null) haloBlue.SetActive(blueOn);
    }

    static void ApplyColor(Renderer r, Color c)
    {
        if (r == null || r.sharedMaterial == null) return;
        r.sharedMaterial.color = c;
        if (r.sharedMaterial.HasProperty("_BaseColor")) r.sharedMaterial.SetColor("_BaseColor", c);
        if (r.sharedMaterial.HasProperty("_EmissionColor")) r.sharedMaterial.SetColor("_EmissionColor", c * 2.5f);
    }
}

// Lowrider: pénz (zöld dollár bankjegyek) CSAK boost / nitro közben jön ki a két kipufogóból!
public class LowriderMoneySpray : MonoBehaviour
{
    CarController car;
    ParticleSystem psL, psR;

    void Start()
    {
        psL = CreateExhaustEmitter("MoneyExhaustL", new Vector3(-0.54f, 0.24f, -2.20f));
        psR = CreateExhaustEmitter("MoneyExhaustR", new Vector3( 0.54f, 0.24f, -2.20f));
    }

    ParticleSystem CreateExhaustEmitter(string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(7.5f, 14.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.42f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 0.22f;
        main.maxParticles = 90;
        var em = ps.emission;
        em.rateOverTime = 44f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 20f;
        sh.radius = 0.12f;
        var rotLife = ps.rotationOverLifetime;
        rotLife.enabled = true;
        rotLife.z = new ParticleSystem.MinMaxCurve(-5.5f, 5.5f);
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var shd = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        rend.sharedMaterial = new Material(shd) { mainTexture = ProceduralTextures.DollarBillIcon() };
        return ps;
    }

    void Update()
    {
        if (car == null) car = GetComponentInParent<CarController>();
        bool active = car != null && car.BoostVisualActive;
        if (psL != null)
        {
            if (active && !psL.isPlaying) psL.Play();
            else if (!active && psL.isPlaying) psL.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (psR != null)
        {
            if (active && !psR.isPlaying) psR.Play();
            else if (!active && psR.isPlaying) psR.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}

public class FortniteJumperFlight : MonoBehaviour
{
    public Vector3 vel;
    public Transform glider;

    float age;
    bool landed;
    static readonly RaycastHit[] hits = new RaycastHit[16];

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age > 9f) { Destroy(gameObject); return; }
        if (landed) return;

        bool gliderOpen = age > 0.28f;
        if (glider != null && glider.gameObject.activeSelf != gliderOpen)
            glider.gameObject.SetActive(gliderOpen);

        if (!gliderOpen)
        {
            vel += Physics.gravity * dt;
            transform.Rotate(new Vector3(140f, 180f, 0f) * dt, Space.Self);
        }
        else
        {
            vel.x = Mathf.Lerp(vel.x, Mathf.Sin(age * 2.8f) * 1.3f, 2.5f * dt);
            vel.z = Mathf.Lerp(vel.z, Mathf.Cos(age * 2.2f) * 1.1f, 2.5f * dt);
            vel.y = Mathf.Lerp(vel.y, -2.5f, 4.0f * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(Mathf.Sin(age * 3.5f) * 8f, transform.eulerAngles.y, Mathf.Cos(age * 2.9f) * 12f), 6f * dt);
        }

        transform.position += vel * dt;
        int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 1.2f, Vector3.down, hits, 3.0f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float bestY = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider == null || h.collider.isTrigger || h.rigidbody != null) continue;
            if (h.point.y > transform.position.y + 0.4f) continue;
            if (h.point.y > bestY) bestY = h.point.y;
        }
        if (!float.IsNegativeInfinity(bestY) && transform.position.y - 0.24f <= bestY && vel.y <= 0f)
        {
            Vector3 p = transform.position; p.y = bestY + 0.24f; transform.position = p;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (glider != null) glider.gameObject.SetActive(false);
            landed = true;
        }
    }
}

// Rick űrhajója: Morty az anyósülésen ül; <50 HP-nál portált lő a kocsi mellé, kinyitja az ajtót,
// beleugrik a portálba, becsukódik az ajtó, és a portál eltűnik! Csak vizuális elem (nincs hitboxa).
public class MortyPortalEscape : MonoBehaviour
{
    public Transform morty;
    public Transform doorPivot;
    public Transform portalGunTip;

    CarController car;
    Transform seatParent;
    Vector3 seatPos, seatScale;
    Quaternion seatRot, doorClosedRot;
    bool captured;
    bool escaped;
    float seqTime;
    Vector3 portalPos, jumpStartPos;
    GameObject portalGo, beamGo;

    void Capture()
    {
        if (captured || morty == null) return;
        captured = true;
        seatParent = morty.parent;
        seatPos = morty.localPosition;
        seatRot = morty.localRotation;
        seatScale = morty.localScale;
        if (doorPivot != null) doorClosedRot = doorPivot.localRotation;
    }

    void Update()
    {
        if (morty == null) return;
        if (car == null)
        {
            car = GetComponentInParent<CarController>();
            if (car == null) return;
        }
        Capture();

        float hp = car.Health;
        if (!escaped && hp < 50f && hp > 0.01f)
            BeginEscape();
        else if (escaped && hp >= 50f)
            Restore();

        if (!escaped) return;
        seqTime += Time.deltaTime;

        // 0.0–0.45s: portál kilövése és kinyílása
        if (portalGo != null)
        {
            if (seqTime < 0.45f)
            {
                float s = Mathf.SmoothStep(0f, 1f, seqTime / 0.45f);
                portalGo.transform.localScale = new Vector3(1.15f * s, 1.90f * s, 1f);
            }
            else if (seqTime > 1.85f)
            {
                float s = Mathf.Clamp01(1f - (seqTime - 1.85f) / 0.55f);
                portalGo.transform.localScale = new Vector3(1.15f * s, 1.90f * s, 1f);
                if (s <= 0.01f) { Destroy(portalGo); portalGo = null; }
            }
            portalGo.transform.Rotate(0f, 0f, 240f * Time.deltaTime, Space.Self);
        }
        if (beamGo != null && seqTime > 0.30f) { Destroy(beamGo); beamGo = null; }

        // 0.25–0.75s: ajtó kinyitása; 1.45–1.95s: ajtó becsukása
        if (doorPivot != null)
        {
            if (seqTime >= 0.25f && seqTime < 0.75f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (seqTime - 0.25f) / 0.50f);
                doorPivot.localRotation = doorClosedRot * Quaternion.Euler(0f, -92f * k, 0f);
            }
            else if (seqTime >= 1.45f && seqTime < 1.95f)
            {
                float k = Mathf.SmoothStep(0f, 1f, (seqTime - 1.45f) / 0.50f);
                doorPivot.localRotation = doorClosedRot * Quaternion.Euler(0f, -92f * (1f - k), 0f);
            }
            else if (seqTime >= 1.95f) doorPivot.localRotation = doorClosedRot;
        }

        // 0.65–1.40s: Morty kiugrik a portálba és eltűnik!
        if (seqTime >= 0.65f && seqTime < 1.40f)
        {
            if (morty.parent != null) { jumpStartPos = morty.position; morty.SetParent(null, true); }
            float k = (seqTime - 0.65f) / 0.75f;
            Vector3 p = Vector3.Lerp(jumpStartPos, portalPos, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 0.9f;
            morty.position = p;
            morty.localScale = seatScale * Mathf.Clamp01(1f - Mathf.Max(0f, (k - 0.65f) / 0.35f));
        }
        else if (seqTime >= 1.40f && morty.gameObject.activeSelf)
        {
            morty.gameObject.SetActive(false);
        }
    }

    void BeginEscape()
    {
        if (escaped) return;
        Capture();
        escaped = true;
        seqTime = 0f;
        Transform ct = car != null ? car.transform : transform;
        portalPos = ct.position + ct.right * 2.55f + Vector3.up * 1.05f;
        jumpStartPos = morty.position;

        // Zöld portál a kocsi jobb oldala mellett
        portalGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
        portalGo.name = "RickGreenPortal";
        Destroy(portalGo.GetComponent<Collider>());
        portalGo.transform.position = portalPos;
        portalGo.transform.rotation = Quaternion.LookRotation(ct.right, Vector3.up);
        portalGo.transform.localScale = Vector3.zero;
        var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
        var pMat = new Material(sh) { mainTexture = ProceduralTextures.GreenPortalTex(), color = Color.white };
        portalGo.GetComponent<MeshRenderer>().sharedMaterial = pMat;

        // Rövid zöld lövedéksugár a portálpisztolyból
        beamGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beamGo.name = "PortalGunBeam";
        Destroy(beamGo.GetComponent<Collider>());
        Vector3 gunP = portalGunTip != null ? portalGunTip.position : jumpStartPos;
        Vector3 mid = (gunP + portalPos) * 0.5f;
        float len = Vector3.Distance(gunP, portalPos);
        beamGo.transform.position = mid;
        beamGo.transform.up = (portalPos - gunP).normalized;
        beamGo.transform.localScale = new Vector3(0.08f, len * 0.5f, 0.08f);
        beamGo.GetComponent<MeshRenderer>().sharedMaterial = new Material(sh) { color = new Color(0.45f, 1.0f, 0.20f, 0.9f) };
    }

    public void Restore()
    {
        if (!escaped) return;
        escaped = false;
        seqTime = 0f;
        if (portalGo != null) { Destroy(portalGo); portalGo = null; }
        if (beamGo != null) { Destroy(beamGo); beamGo = null; }
        if (doorPivot != null) doorPivot.localRotation = doorClosedRot;
        if (morty != null)
        {
            morty.gameObject.SetActive(true);
            morty.SetParent(seatParent, false);
            morty.localPosition = seatPos;
            morty.localRotation = seatRot;
            morty.localScale = seatScale;
        }
    }

    void OnDestroy()
    {
        if (portalGo != null) Destroy(portalGo);
        if (beamGo != null) Destroy(beamGo);
        if (escaped && morty != null && morty.parent == null) Destroy(morty.gameObject);
    }
}
