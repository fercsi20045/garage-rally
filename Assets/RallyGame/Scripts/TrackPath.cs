using UnityEngine;

// A pálya középvonala (2 méterenként egy pont) és speciális szakasz-jelzői (híd, alagút, tó-ugrató).
public class TrackPath : MonoBehaviour
{
    public string trackName;
    public float width = 15f;
    public Vector3[] main;
    public Vector3[] joker;
    public int jokerStart;
    public float spacing = 2f;
    public bool[] bridgeMask;
    public bool[] tunnelMask;
    public bool[] lakeMask;
    public bool isSkyTrack;
    public int[] portalJumpIndices;

    public bool IsPortalJumpAfter(int idx)
    {
        if (portalJumpIndices == null) return false;
        int w = Wrap(idx);
        for (int i = 0; i < portalJumpIndices.Length; i++)
            if (portalJumpIndices[i] == w) return true;
        return false;
    }

    [System.NonSerialized] public Vector3[] tangents;
    [System.NonSerialized] public float[] curvature;
    [System.NonSerialized] public Vector3[] jokerTangents;
    [System.NonSerialized] public float[] jokerCurvature;

    public int Count => main.Length;
    public int JokerEnd => jokerStart + (joker != null ? joker.Length : 0) - 1;
    public float Length => main.Length * spacing;

    void Awake() => Prepare();

    public void Prepare()
    {
        if (tangents != null && tangents.Length == main.Length) return;
        Compute(main, true, out tangents, out curvature);
        if (joker != null && joker.Length > 2) Compute(joker, false, out jokerTangents, out jokerCurvature);
    }

    static void Compute(Vector3[] pts, bool loop, out Vector3[] tan, out float[] curv)
    {
        int n = pts.Length;
        tan = new Vector3[n];
        curv = new float[n];
        for (int i = 0; i < n; i++)
        {
            Vector3 a = Get(pts, i - 1, loop), b = Get(pts, i + 1, loop);
            Vector3 t = b - a; t.y = 0f;
            tan[i] = t.sqrMagnitude > 1e-6f ? t.normalized : Vector3.forward;
        }
        for (int i = 0; i < n; i++)
        {
            Vector3 a = Get(tan, i - 3, loop), b = Get(tan, i + 3, loop);
            float ang = Vector3.Angle(a, b) * Mathf.Deg2Rad;
            curv[i] = ang / (6f * 2f);
        }
    }

    static Vector3 Get(Vector3[] arr, int i, bool loop)
    {
        int n = arr.Length;
        if (loop) return arr[((i % n) + n) % n];
        return arr[Mathf.Clamp(i, 0, n - 1)];
    }

    public int Wrap(int i) => ((i % main.Length) + main.Length) % main.Length;

    public bool InJoker(int mainIndex)
    {
        if (joker == null || joker.Length == 0) return false;
        return mainIndex >= jokerStart && mainIndex <= JokerEnd;
    }

    public Vector3 Point(int mainIndex, bool useJoker = false)
    {
        int i = Wrap(mainIndex);
        if (useJoker && InJoker(i)) return joker[i - jokerStart];
        return main[i];
    }

    public Vector3 Tangent(int mainIndex, bool useJoker = false)
    {
        int i = Wrap(mainIndex);
        if (useJoker && InJoker(i) && jokerTangents != null) return jokerTangents[i - jokerStart];
        return tangents[i];
    }

    public float Curvature(int mainIndex, bool useJoker = false)
    {
        int i = Wrap(mainIndex);
        if (useJoker && InJoker(i) && jokerCurvature != null) return jokerCurvature[i - jokerStart];
        return curvature[i];
    }

    public int FindNearest(Vector3 pos, int hint, int back = 18, int forward = 45)
    {
        int n = main.Length;
        int best = hint;
        float bestD = float.MaxValue;
        if (hint >= 0)
        {
            for (int k = -back; k <= forward; k++)
            {
                int i = Wrap(hint + k);
                float d = Flat(main[i] - pos);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (bestD < 52f * 52f) return best;
        }
        bestD = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            float d = Flat(main[i] - pos);
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    static float Flat(Vector3 d) => d.x * d.x + d.z * d.z;
}
