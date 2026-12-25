using System;
using System.Collections;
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
        f.lieOnSide = kind == Kind.Deer;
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
            cf.clearance = 0.16f;
            cf.flat = true;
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
    public float side = 1f;
    public int bounces;
    public Action onSettled;

    bool settled;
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
            if (settleTime > 1.3f) enabled = false;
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
