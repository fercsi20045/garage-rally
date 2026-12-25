using UnityEngine;

// Kidönthető pályaszéli fal-elem a kanyarokban. Ha egy autó nekimegy, eldől,
// az autó lelassul, az elem pedig pár másodperc múlva eltűnik a pályáról.
[RequireComponent(typeof(Rigidbody))]
public class Barrier : MonoBehaviour
{
    public float slowFactor = 0.55f;     // ennyire marad meg az autó sebessége ütközéskor
    public float removeAfter = 12f;

    bool knocked;
    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.Sleep();
    }

    void OnCollisionEnter(Collision c)
    {
        if (knocked || c.rigidbody == null) return;
        var car = c.rigidbody.GetComponent<CarController>();
        if (car == null || c.relativeVelocity.magnitude < 3f) return;

        knocked = true;
        Vector3 dir = c.rigidbody.linearVelocity.normalized;
        c.rigidbody.linearVelocity *= slowFactor;
        // kicsit meglökjük, hogy látványosan eldőljön
        rb.AddForce(dir * 4f + Vector3.up * 2f, ForceMode.VelocityChange);
        Destroy(gameObject, removeAfter);
    }
}
