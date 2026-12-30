using System.Collections.Generic;
using UnityEngine;

// Egy dimenziók közötti zöld Rick & Morty portálkapu:
// áthajtáskor átteleportálja a játékost vagy AI autót a következő dimenzió bejáratához,
// megőrizve a sebességet, sávpozíciót és simán áthelyezve a kamerát!
public class MultiversePortalGate : MonoBehaviour
{
    public int targetZoneIdx;
    public string targetZoneName;
    public int exitPathIndex;
    public Vector3 exitPos;
    public Vector3 exitForward = Vector3.forward;
    public float roadWidth = 18f;
    public Transform swirlVisual;

    static readonly Dictionary<RaceCar, float> cooldownUntil = new Dictionary<RaceCar, float>();

    public static void ResetCooldowns() => cooldownUntil.Clear();

    void Update()
    {
        if (swirlVisual != null)
            swirlVisual.Rotate(0f, 0f, 125f * Time.deltaTime, Space.Self);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var rc = other.GetComponentInParent<RaceCar>();
        if (rc == null || rc.IsAbducted) return;
        if (cooldownUntil.TryGetValue(rc, out float until) && Time.time < until) return;
        cooldownUntil[rc] = Time.time + 1.25f;

        Vector3 fwd = exitForward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 exitRight = Vector3.Cross(Vector3.up, fwd).normalized;

        float lat = Vector3.Dot(rc.transform.position - transform.position, transform.right);
        lat = Mathf.Clamp(lat, -roadWidth * 0.36f, roadWidth * 0.36f);
        Vector3 dest = exitPos + exitRight * lat + Vector3.up * 0.65f;

        var rb = rc.GetComponent<Rigidbody>();
        float spd = rb != null ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude : 18f;
        spd = Mathf.Max(spd, 16f);
        rc.TeleportThroughPortal(dest, Quaternion.LookRotation(fwd, Vector3.up), exitPathIndex, fwd * spd);
    }
}
