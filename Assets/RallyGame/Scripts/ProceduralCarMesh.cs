using System.Collections.Generic;
using UnityEngine;

// Procedurális szobrászati 3D mesh-építő élethű karosszériákhoz, kerékjáratokhoz,
// aerodinamikai szárnyakhoz és valósághű szerves testekhez (pl. őzbak, szarvasagancs, csövek).
public static class ProceduralCarMesh
{
    public struct CarSection
    {
        public float z;
        public float wBot;      // fél szélesség küszöb magasságban
        public float wWaist;    // fél szélesség övvonal / sárvédőív magasságban
        public float wRoof;     // fél szélesség tetőperemen
        public float yBot;      // alsó padlómagasság
        public float yWaist;    // övvonal / gépháztető oldaléle
        public float yShoulder; // tetőperem / ablak alja
        public float yRoof;     // tető középvonala

        public CarSection(float z, float wBot, float wWaist, float wRoof, float yBot, float yWaist, float yShoulder, float yRoof)
        {
            this.z = z;
            this.wBot = wBot;
            this.wWaist = wWaist;
            this.wRoof = wRoof;
            this.yBot = yBot;
            this.yWaist = yWaist;
            this.yShoulder = yShoulder;
            this.yRoof = yRoof;
        }
    }

    static CarSection LerpSection(CarSection a, CarSection b, float t)
    {
        return new CarSection(
            Mathf.Lerp(a.z, b.z, t),
            Mathf.Lerp(a.wBot, b.wBot, t),
            Mathf.Lerp(a.wWaist, b.wWaist, t),
            Mathf.Lerp(a.wRoof, b.wRoof, t),
            Mathf.Lerp(a.yBot, b.yBot, t),
            Mathf.Lerp(a.yWaist, b.yWaist, t),
            Mathf.Lerp(a.yShoulder, b.yShoulder, t),
            Mathf.Lerp(a.yRoof, b.yRoof, t));
    }

    // Sűrített hosszmetszetek generálása, plusz valósághű kerékjárati ívkivágásokkal!
    public static Mesh BuildCarShell(string name, CarSection[] rawSections, float frontAxleZ, float rearAxleZ, float archR, float archDepth = 0.26f)
    {
        var denseZ = new List<float>(48);
        for (int i = 0; i < rawSections.Length - 1; i++)
        {
            float z0 = rawSections[i].z, z1 = rawSections[i + 1].z;
            int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(z1 - z0) / 0.14f));
            for (int k = 0; k < steps; k++)
                denseZ.Add(Mathf.Lerp(z0, z1, k / (float)steps));
        }
        denseZ.Add(rawSections[rawSections.Length - 1].z);

        // Biztosítsuk, hogy a kerékjárati ívek pontosan illeszkedjenek az átmenetekbe
        if (archR > 0.05f)
        {
            foreach (float az in new[] { rearAxleZ, frontAxleZ })
            {
                for (int s = -6; s <= 6; s++)
                {
                    float tz = az + (s / 6f) * archR;
                    if (tz > rawSections[0].z + 0.03f && tz < rawSections[rawSections.Length - 1].z - 0.03f)
                        denseZ.Add(tz);
                }
            }
        }
        denseZ.Sort();
        var finalZ = new List<float>(denseZ.Count);
        foreach (float z in denseZ)
            if (finalZ.Count == 0 || Mathf.Abs(z - finalZ[finalZ.Count - 1]) > 0.025f)
                finalZ.Add(z);

        CarSection SampleAtZ(float z)
        {
            if (z <= rawSections[0].z) return rawSections[0];
            for (int i = 0; i < rawSections.Length - 1; i++)
            {
                if (z <= rawSections[i + 1].z + 1e-5f)
                {
                    float t = Mathf.InverseLerp(rawSections[i].z, rawSections[i + 1].z, z);
                    return LerpSection(rawSections[i], rawSections[i + 1], t);
                }
            }
            return rawSections[rawSections.Length - 1];
        }

        // 10-pontos óramutató járásával megegyező (+Z felé nézve) szimmetrikus keresztmetszet
        const int RingPts = 10;
        var rings = new Vector3[finalZ.Count][];
        for (int i = 0; i < finalZ.Count; i++)
        {
            CarSection cs = SampleAtZ(finalZ[i]);
            float cut = 0f;
            float indent = 0f;
            if (archR > 0.05f)
            {
                foreach (float az in new[] { rearAxleZ, frontAxleZ })
                {
                    float dz = Mathf.Abs(cs.z - az);
                    if (dz < archR)
                    {
                        float archH = Mathf.Sqrt(Mathf.Max(0f, archR * archR - dz * dz));
                        cut = Mathf.Max(cut, archH * 0.96f);
                        indent = Mathf.Max(indent, archDepth * Mathf.Clamp01(1f - (dz / archR) * 0.25f));
                    }
                }
            }

            float ybSide = cs.yBot + cut;
            float wb = Mathf.Max(0.28f, cs.wBot - indent);
            float ww = Mathf.Max(wb * 0.95f, cs.wWaist - indent * 0.45f);
            float yw = Mathf.Max(ybSide + 0.04f, cs.yWaist);
            float ys = Mathf.Max(yw + 0.02f, cs.yShoulder);
            float yr = Mathf.Max(ys, cs.yRoof);
            float wr = cs.wRoof;

            rings[i] = new[]
            {
                new Vector3(-wb * 0.72f, cs.yBot, cs.z), // 0: bal alsó alvázperem
                new Vector3(-wb,         ybSide,  cs.z), // 1: bal küszöb / kerékív
                new Vector3(-ww,         yw,      cs.z), // 2: bal sárvédő övvonal
                new Vector3(-wr,         ys,      cs.z), // 3: bal váll / tetőszél
                new Vector3(-wr * 0.42f, yr,      cs.z), // 4: bal tetőív
                new Vector3( wr * 0.42f, yr,      cs.z), // 5: jobb tetőív
                new Vector3( wr,         ys,      cs.z), // 6: jobb váll / tetőszél
                new Vector3( ww,         yw,      cs.z), // 7: jobb sárvédő övvonal
                new Vector3( wb,         ybSide,  cs.z), // 8: jobb küszöb / kerékív
                new Vector3( wb * 0.72f, cs.yBot, cs.z), // 9: jobb alsó alvázperem
            };
        }

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var colors = new List<Color32>();
        var tris = new List<int>();
        float zMin = finalZ[0], zMax = finalZ[finalZ.Count - 1];
        float zSpan = Mathf.Max(0.1f, zMax - zMin);

        // Oldalfelületek + ívek duplikált sarkokkal az éles és lágy átmenetekért
        for (int i = 0; i < finalZ.Count - 1; i++)
        {
            float v0 = (finalZ[i] - zMin) / zSpan;
            float v1 = (finalZ[i + 1] - zMin) / zSpan;
            for (int k = 0; k < RingPts; k++)
            {
                int nk = (k + 1) % RingPts;
                Vector3 p00 = rings[i][k], p10 = rings[i + 1][k];
                Vector3 p01 = rings[i][nk], p11 = rings[i + 1][nk];
                int baseIdx = verts.Count;
                verts.Add(p00); verts.Add(p10); verts.Add(p11); verts.Add(p01);
                uvs.Add(new Vector2(k / (float)RingPts, v0));
                uvs.Add(new Vector2(k / (float)RingPts, v1));
                uvs.Add(new Vector2((k + 1) / (float)RingPts, v1));
                uvs.Add(new Vector2((k + 1) / (float)RingPts, v0));
                Color32 vc = (k == 0 || k == 8 || k == 9) ? new Color32(0, 0, 0, 255) : new Color32(255, 0, 0, 255);
                colors.Add(vc); colors.Add(vc); colors.Add(vc); colors.Add(vc);
                tris.Add(baseIdx); tris.Add(baseIdx + 1); tris.Add(baseIdx + 2);
                tris.Add(baseIdx); tris.Add(baseIdx + 2); tris.Add(baseIdx + 3);
            }
        }

        // Hátsó zárófedlap (-Z) & Első orrfedlap (+Z)
        AddCap(verts, uvs, colors, tris, rings[0], false);
        AddCap(verts, uvs, colors, tris, rings[rings.Length - 1], true);

        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        // Lágyítsd az összeérő palást-normálokat, hogy gyönyörűen tükröződjön rajta a fényezés!
        WeldSharedNormalGroups(mesh, 42f);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddCap(List<Vector3> verts, List<Vector2> uvs, List<Color32> colors, List<int> tris, Vector3[] ring, bool frontPlusZ)
    {
        Vector3 center = Vector3.zero;
        for (int k = 0; k < ring.Length; k++) center += ring[k];
        center /= ring.Length;

        int cIdx = verts.Count;
        verts.Add(center);
        uvs.Add(new Vector2(0.5f, 0.5f));
        colors.Add(new Color32(255, 0, 0, 255));
        for (int k = 0; k < ring.Length; k++)
        {
            verts.Add(ring[k]);
            uvs.Add(new Vector2(ring[k].x * 0.25f + 0.5f, ring[k].y * 0.4f));
            colors.Add(new Color32(255, 0, 0, 255));
        }
        for (int k = 0; k < ring.Length; k++)
        {
            int a = cIdx + 1 + k;
            int b = cIdx + 1 + (k + 1) % ring.Length;
            if (frontPlusZ) { tris.Add(cIdx); tris.Add(b); tris.Add(a); }
            else { tris.Add(cIdx); tris.Add(a); tris.Add(b); }
        }
    }

    static void WeldSharedNormalGroups(Mesh mesh, float angleDeg)
    {
        var verts = mesh.vertices;
        var norms = mesh.normals;
        if (verts.Length == 0 || norms.Length != verts.Length) return;
        float cosThresh = Mathf.Cos(angleDeg * Mathf.Deg2Rad);
        var map = new Dictionary<Vector3Int, List<int>>(verts.Length);
        for (int i = 0; i < verts.Length; i++)
        {
            var key = new Vector3Int(
                Mathf.RoundToInt(verts[i].x * 500f),
                Mathf.RoundToInt(verts[i].y * 500f),
                Mathf.RoundToInt(verts[i].z * 500f));
            if (!map.TryGetValue(key, out var list)) map[key] = list = new List<int>(4);
            list.Add(i);
        }
        var outNorms = new Vector3[norms.Length];
        foreach (var list in map.Values)
        {
            for (int a = 0; a < list.Count; a++)
            {
                int ia = list[a];
                Vector3 sum = Vector3.zero;
                for (int b = 0; b < list.Count; b++)
                {
                    int ib = list[b];
                    if (Vector3.Dot(norms[ia], norms[ib]) >= cosThresh) sum += norms[ib];
                }
                outNorms[ia] = sum.sqrMagnitude > 1e-6f ? sum.normalized : norms[ia];
            }
        }
        mesh.SetNormals(outNorms);
    }

    // Ívelt, peremes kerékjárati sárvédő-szélesítés (Fender Flare)
    public static Mesh BuildWheelArchFlare(string name, bool leftSide, float radius, float widthX, float lipThick)
    {
        const int segs = 16;
        float sign = leftSide ? -1f : 1f;
        float startA = -18f * Mathf.Deg2Rad;
        float endA = 198f * Mathf.Deg2Rad;

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        var rings = new Vector3[segs + 1][];

        float rIn = radius;
        float rOut = radius + lipThick;
        float xIn = sign * -widthX * 0.5f;
        float xOut = sign * widthX * 0.5f;

        for (int i = 0; i <= segs; i++)
        {
            float a = Mathf.Lerp(startA, endA, i / (float)segs);
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            rings[i] = new[]
            {
                new Vector3(xIn,  s * rIn,  c * rIn),
                new Vector3(xOut, s * rIn,  c * rIn),
                new Vector3(xOut, s * rOut, c * rOut),
                new Vector3(xIn,  s * rOut, c * rOut),
            };
        }

        for (int i = 0; i < segs; i++)
        {
            for (int k = 0; k < 4; k++)
            {
                int nk = (k + 1) % 4;
                int b = verts.Count;
                verts.Add(rings[i][k]); verts.Add(rings[i + 1][k]);
                verts.Add(rings[i + 1][nk]); verts.Add(rings[i][nk]);
                uvs.Add(new Vector2(k / 4f, i / (float)segs));
                uvs.Add(new Vector2(k / 4f, (i + 1) / (float)segs));
                uvs.Add(new Vector2((k + 1) / 4f, (i + 1) / (float)segs));
                uvs.Add(new Vector2((k + 1) / 4f, i / (float)segs));
                if (leftSide) { tris.Add(b); tris.Add(b + 2); tris.Add(b + 1); tris.Add(b); tris.Add(b + 3); tris.Add(b + 2); }
                else { tris.Add(b); tris.Add(b + 1); tris.Add(b + 2); tris.Add(b); tris.Add(b + 2); tris.Add(b + 3); }
            }
        }
        var m = new Mesh { name = name };
        m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // Sima szerves test-építő Párhuzamos-Transzport kerettel (pl. élethű őzbak test, nyak, fej, lábak, agancs, csövek!)
    public static Mesh BuildTubeChain(string name, Vector3[] pts, float[] rx, float[] ry, int segs = 12, bool capStart = true, bool capEnd = true)
    {
        int n = pts.Length;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        Vector3 prevTan = (pts[1] - pts[0]).normalized;
        if (prevTan.sqrMagnitude < 1e-6f) prevTan = Vector3.forward;
        Vector3 up = Mathf.Abs(Vector3.Dot(prevTan, Vector3.up)) > 0.92f ? Vector3.right : Vector3.up;
        Vector3 right = Vector3.Cross(up, prevTan).normalized;
        up = Vector3.Cross(prevTan, right).normalized;

        var ringVerts = new Vector3[n][];
        for (int i = 0; i < n; i++)
        {
            Vector3 tan = i == 0 ? (pts[1] - pts[0]) : (i == n - 1 ? (pts[n - 1] - pts[n - 2]) : (pts[i + 1] - pts[i - 1]));
            if (tan.sqrMagnitude < 1e-6f) tan = prevTan;
            else tan.Normalize();

            Quaternion rot = Quaternion.FromToRotation(prevTan, tan);
            right = (rot * right).normalized;
            up = Vector3.Cross(tan, right).normalized;
            prevTan = tan;

            ringVerts[i] = new Vector3[segs];
            for (int k = 0; k < segs; k++)
            {
                float a = k / (float)segs * Mathf.PI * 2f;
                // (cos a, -sin a): óramutató járásával megegyező +tan irányban nézve => kifelé mutató normál!
                ringVerts[i][k] = pts[i] + right * (Mathf.Cos(a) * rx[i]) + up * (-Mathf.Sin(a) * ry[i]);
            }
        }

        for (int i = 0; i < n; i++)
        {
            float v = i / (float)(n - 1);
            for (int k = 0; k <= segs; k++)
            {
                int kk = k % segs;
                verts.Add(ringVerts[i][kk]);
                uvs.Add(new Vector2(k / (float)segs, v));
            }
        }

        int stride = segs + 1;
        for (int i = 0; i < n - 1; i++)
        {
            for (int k = 0; k < segs; k++)
            {
                int i00 = i * stride + k;
                int i10 = (i + 1) * stride + k;
                int i01 = i00 + 1;
                int i11 = i10 + 1;
                tris.Add(i00); tris.Add(i10); tris.Add(i11);
                tris.Add(i00); tris.Add(i11); tris.Add(i01);
            }
        }

        if (capStart)
        {
            int c0 = verts.Count;
            verts.Add(pts[0]); uvs.Add(new Vector2(0.5f, 0f));
            for (int k = 0; k < segs; k++) { verts.Add(ringVerts[0][k]); uvs.Add(new Vector2(k / (float)segs, 0f)); }
            for (int k = 0; k < segs; k++) { tris.Add(c0); tris.Add(c0 + 1 + k); tris.Add(c0 + 1 + (k + 1) % segs); }
        }
        if (capEnd)
        {
            int c1 = verts.Count;
            verts.Add(pts[n - 1]); uvs.Add(new Vector2(0.5f, 1f));
            for (int k = 0; k < segs; k++) { verts.Add(ringVerts[n - 1][k]); uvs.Add(new Vector2(k / (float)segs, 1f)); }
            for (int k = 0; k < segs; k++) { tris.Add(c1); tris.Add(c1 + 1 + (k + 1) % segs); tris.Add(c1 + 1 + k); }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Kétoldalas üvegkupola (félgömb-ellipszoid) — pl. az 1966-os Batmobil buborék-szélvédőihez
    public static Mesh BuildDome(string name, float rx, float ry, float rz, int segs = 24, int rings = 8)
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float phi = (r / (float)rings) * Mathf.PI * 0.5f;
            float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
            for (int s = 0; s <= segs; s++)
            {
                float th = (s / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Sin(th) * cp * rx, sp * ry, Mathf.Cos(th) * cp * rz));
                uvs.Add(new Vector2(s / (float)segs, r / (float)rings));
            }
        }
        int stride = segs + 1;
        int outerCount = verts.Count;
        for (int r = 0; r < rings; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int a = r * stride + s, b = a + 1, c = a + stride, d = c + 1;
                // külső oldal
                tris.Add(a); tris.Add(d); tris.Add(c); tris.Add(a); tris.Add(b); tris.Add(d);
                // belső oldal (külön csúcspontok, hogy a normálok ne oltsák ki egymást)
                int ia = a + outerCount, ib = b + outerCount, ic = c + outerCount, id = d + outerCount;
                tris.Add(ia); tris.Add(ic); tris.Add(id); tris.Add(ia); tris.Add(id); tris.Add(ib);
            }
        }
        for (int i = 0; i < outerCount; i++) { verts.Add(verts[i]); uvs.Add(uvs[i]); }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Döntött, kúposított aerodinamikai szárnyprofil (hátsó GT/WRC szárnyakhoz és diffúzorhoz)
    public static Mesh BuildBeveledAeroWing(string name, float spanX, float chordZ, float thicknessY, float sweepBackZ = 0.08f, float tipTaper = 0.78f)
    {
        float hx = spanX * 0.5f;
        float hzFront = chordZ * 0.52f;
        float hzBack = -chordZ * 0.48f;
        float hy = thicknessY * 0.5f;

        CarSection[] secs =
        {
            new CarSection(-hx,        hy * 0.7f, hy * tipTaper, hy * 0.5f, hzBack - sweepBackZ, 0f, hzFront - sweepBackZ * 0.6f, 0f),
            new CarSection(0f,         hy * 0.8f, hy,            hy * 0.6f, hzBack,              0f, hzFront,                      0f),
            new CarSection(hx,         hy * 0.7f, hy * tipTaper, hy * 0.5f, hzBack - sweepBackZ, 0f, hzFront - sweepBackZ * 0.6f, 0f),
        };
        // Egyszerű 8-lapos áramvonalas szárnyprofil az X-tengely mentén!
        Vector3[][] prof = new Vector3[3][];
        float[] xs = { -hx, 0f, hx };
        float[] sc = { tipTaper, 1f, tipTaper };
        float[] sw = { sweepBackZ, 0f, sweepBackZ };
        for (int i = 0; i < 3; i++)
        {
            float x = xs[i], s = sc[i], b = sw[i];
            prof[i] = new[]
            {
                new Vector3(x,  0.00f,  hzFront * s - b),        // 0: belépőél
                new Vector3(x,  hy * s, hzFront * 0.25f - b),    // 1: felső ív elöl
                new Vector3(x,  hy * 0.75f * s, hzBack * 0.4f - b), // 2: felső ív hátul
                new Vector3(x,  0.01f,  hzBack * s - b),         // 3: kilépőél
                new Vector3(x, -hy * 0.4f * s, hzBack * 0.2f - b),  // 4: alsó ív
            };
        }
        var v = new List<Vector3>();
        var u = new List<Vector2>();
        var t = new List<int>();
        for (int i = 0; i < 2; i++)
        {
            for (int k = 0; k < 5; k++)
            {
                int nk = (k + 1) % 5;
                int idx = v.Count;
                v.Add(prof[i][k]); v.Add(prof[i + 1][k]); v.Add(prof[i + 1][nk]); v.Add(prof[i][nk]);
                u.Add(new Vector2(i * 0.5f, k / 5f)); u.Add(new Vector2((i + 1) * 0.5f, k / 5f));
                u.Add(new Vector2((i + 1) * 0.5f, (k + 1) / 5f)); u.Add(new Vector2(i * 0.5f, (k + 1) / 5f));
                t.Add(idx); t.Add(idx + 1); t.Add(idx + 2);
                t.Add(idx); t.Add(idx + 2); t.Add(idx + 3);
            }
        }
        for (int e = 0; e < 2; e++)
        {
            Vector3 c = Vector3.zero;
            foreach (var p in prof[e == 0 ? 0 : 2]) c += p;
            c /= 5f;
            int ci = v.Count; v.Add(c); u.Add(new Vector2(0.5f, 0.5f));
            for (int k = 0; k < 5; k++) { v.Add(prof[e == 0 ? 0 : 2][k]); u.Add(new Vector2(0.5f, 0.5f)); }
            for (int k = 0; k < 5; k++)
            {
                int nk = (k + 1) % 5;
                if (e == 0) { t.Add(ci); t.Add(ci + 1 + nk); t.Add(ci + 1 + k); }
                else { t.Add(ci); t.Add(ci + 1 + k); t.Add(ci + 1 + nk); }
            }
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(v); mesh.SetUVs(0, u); mesh.SetTriangles(t, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
}
