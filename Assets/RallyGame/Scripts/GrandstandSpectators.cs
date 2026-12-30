using System.Collections.Generic;
using UnityEngine;

// A lelátón szurkoló nézők időnként sárga banánhéjakat dobálnak be a pályára;
// ha egy autó rámegy, lelassul és látványosan megpördül!
public class GrandstandSpectators : MonoBehaviour
{
    public float throwIntervalMin = 1.9f;
    public float throwIntervalMax = 3.6f;
    public int maxLiveBananas = 5;

    TrackPath path;
    int baseTrackIdx = -1;
    float timer;
    readonly List<GameObject> activeBananas = new List<GameObject>();

    void Start()
    {
        path = FindAnyObjectByType<TrackPath>();
        if (path != null)
        {
            if (path.isSkyTrack) { enabled = false; return; }
            path.Prepare();
            baseTrackIdx = path.FindNearest(transform.position, -1);
        }
        timer = Random.Range(1.2f, throwIntervalMax);
    }

    void Update()
    {
        if (path == null || baseTrackIdx < 0 || path.isSkyTrack) return;

        for (int i = activeBananas.Count - 1; i >= 0; i--)
            if (activeBananas[i] == null) activeBananas.RemoveAt(i);

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(throwIntervalMin, throwIntervalMax);

        if (activeBananas.Count >= maxLiveBananas) return;

        // Közelgő autók keresése (előre dobás: pont a közeledő kocsi elé vagy a pálya kanyarjára mielőtt odaér!)
        RaceCar bestIncoming = null;
        float bestDistSq = 180f * 180f;
        Vector3 p = transform.position;
        int n = path.Count;
        foreach (var rc in FindObjectsByType<RaceCar>(FindObjectsSortMode.None))
        {
            if (rc == null) continue;
            float dSq = (rc.transform.position - p).sqrMagnitude;
            if (dSq > bestDistSq) continue;
            int aheadIdxDelta = (baseTrackIdx - rc.index + n) % n;
            // Előtérben közeledik (még nem ért ide, vagy épp áthalad a lelátó előtt)
            if (aheadIdxDelta <= 44 || aheadIdxDelta >= n - 8)
            {
                bestIncoming = rc;
                bestDistSq = dSq;
            }
        }
        if (bestIncoming == null) return;

        int targetIdx;
        float lane;
        float flightDur = 0.56f;
        if (bestIncoming.Car.ForwardSpeed > 6f && Random.value < 0.72f)
        {
            // Pont a közeledő kocsi sávjába és sebességének megfelelően előre dobja le!
            int leadSteps = Mathf.RoundToInt(Mathf.Clamp(bestIncoming.Car.ForwardSpeed * 0.62f + 13f, 13f, 34f) / Mathf.Max(0.5f, path.spacing));
            targetIdx = path.Wrap(bestIncoming.index + leadSteps);
            Vector3 cPos = path.Point(targetIdx);
            Vector3 cRight = Vector3.Cross(Vector3.up, path.Tangent(targetIdx));
            float curLane = Vector3.Dot(bestIncoming.transform.position - cPos, cRight);
            lane = Mathf.Clamp(curLane + Random.Range(-1.1f, 1.1f), -path.width * 0.40f, path.width * 0.40f);
            flightDur = 0.48f;
        }
        else
        {
            // Megelőző dobás a lelátó előtti szakaszra
            int offset = Random.Range(-22, 16);
            targetIdx = path.Wrap(baseTrackIdx + offset);
            lane = Random.Range(-path.width * 0.38f, path.width * 0.38f);
        }

        if ((path.tunnelMask != null && path.tunnelMask.Length > targetIdx && path.tunnelMask[targetIdx])
            || (path.lakeMask != null && path.lakeMask.Length > targetIdx && path.lakeMask[targetIdx]))
            return;

        Vector3 roadPos = path.Point(targetIdx);
        Vector3 roadRight = Vector3.Cross(Vector3.up, path.Tangent(targetIdx));
        Vector3 landPos = roadPos + roadRight * lane + Vector3.up * 0.08f;

        Vector3 throwFrom = transform.position + transform.up * 3.8f + transform.right * Random.Range(-8f, 8f);
        var bGo = BananaHazard.SpawnThrown(throwFrom, landPos, flightDur);
        activeBananas.Add(bGo);
    }
}
