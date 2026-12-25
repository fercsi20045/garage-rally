using System.Collections.Generic;
using UnityEngine;

// Valósághű 512px procedurális felülettextúrák: aszfalt, murva, díszkő/macskakő (Kossuth tér),
// réti fű, betonhíd, történelmi homlokzatok, fémkorlát, fakéreg és lomb.
public static class ProceduralTextures
{
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    static Texture2D GetOrCreate(string key, int w, int h, bool point, System.Func<int, int, Color> pixelFn, bool linear = false)
    {
        if (cache.TryGetValue(key, out var t) && t != null) return t;
        t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear)
        {
            name = key,
            filterMode = point ? FilterMode.Point : FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
            anisoLevel = 8,
        };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = pixelFn(x, y);
        t.SetPixels(px);
        t.Apply(true);
        cache[key] = t;
        return t;
    }

    static Texture2D BuildNormalFromHeight(string key, int w, int h, System.Func<int, int, float> heightFn, float strength)
    {
        if (cache.TryGetValue(key, out var t) && t != null) return t;
        var heights = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                heights[y * w + x] = heightFn(x, y);

        t = new Texture2D(w, h, TextureFormat.RGBA32, true, true)
        {
            name = key,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Repeat,
            anisoLevel = 8,
        };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            int ym = (y - 1 + h) % h, yp = (y + 1) % h;
            for (int x = 0; x < w; x++)
            {
                int xm = (x - 1 + w) % w, xp = (x + 1) % w;
                float dx = (heights[y * w + xp] - heights[y * w + xm]) * strength;
                float dy = (heights[yp * w + x] - heights[ym * w + x]) * strength;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                px[y * w + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
        }
        t.SetPixels(px);
        t.Apply(true);
        cache[key] = t;
        return t;
    }

    static float RemapSmooth(float edge0, float edge1, float x)
    {
        float d = edge1 - edge0;
        if (Mathf.Abs(d) < 1e-5f) return x >= edge1 ? 1f : 0f;
        float t = Mathf.Clamp01((x - edge0) / d);
        return t * t * (3f - 2f * t);
    }

    // Tileable Voronoi crack field (visszaadja a repedés közelségét: 0 = mély repedés, 1 = sziklafelület)
    static float TileableVoronoiCrack(float u, float v, int cells, int seed)
    {
        float warpX = (SmoothNoiseTile(u * 6f, v * 6f, 6, seed + 17) - 0.5f) * 0.14f;
        float warpY = (SmoothNoiseTile(u * 6f, v * 6f, 6, seed + 31) - 0.5f) * 0.14f;
        float x = (u + warpX) * cells;
        float y = (v + warpY) * cells;
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);

        float d1 = 99f, d2 = 99f;
        for (int oy = -1; oy <= 1; oy++)
        {
            for (int ox = -1; ox <= 1; ox++)
            {
                int cx = ((ix + ox) % cells + cells) % cells;
                int cy = ((iy + oy) % cells + cells) % cells;
                float px = ix + ox + 0.15f + 0.70f * Hash(cx, cy, seed);
                float py = iy + oy + 0.15f + 0.70f * Hash(cx, cy, seed + 97);
                float dx = x - px, dy = y - py;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < d1) { d2 = d1; d1 = d; }
                else if (d < d2) { d2 = d; }
            }
        }
        return Mathf.Clamp01((d2 - d1) * 1.45f);
    }

    static float SmoothNoiseTile(float x, float y, int period, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        int x0 = ((ix % period) + period) % period;
        int y0 = ((iy % period) + period) % period;
        int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period;
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed);
        float c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    static float Hash(int x, int y, int seed)
    {
        int n = x * 374761393 + y * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7fffffff) / (float)0x7fffffff;
    }

    static float SmoothNoise(float x, float y, int seed)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(ix, iy, seed), b = Hash(ix + 1, iy, seed);
        float c = Hash(ix, iy + 1, seed), d = Hash(ix + 1, iy + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    public static Texture2D Asphalt()
    {
        return GetOrCreate("Proc_Asphalt_HD", 512, 512, false, (x, y) =>
        {
            float u = x / 512f;
            float stone = (Hash(x, y, 1) - 0.5f) * 0.09f + (Hash(x / 2, y / 2, 2) - 0.5f) * 0.06f;
            float patch = (SmoothNoise(x / 38f, y / 38f, 3) - 0.5f) * 0.04f;
            float crack = Mathf.Exp(-Mathf.Pow((SmoothNoise(x / 40f, y / 40f, 7) - 0.5f) * 28f, 2f)) * 0.055f;
            float groove = Mathf.Exp(-Mathf.Pow((u - 0.30f) * 8f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.70f) * 8f, 2f));
            float baseV = 0.19f - groove * 0.048f - crack + stone + patch;

            if ((u > 0.025f && u < 0.048f) || (u > 0.952f && u < 0.975f))
            {
                float wear = SmoothNoise(x / 6f, y / 18f, 5);
                return Color.Lerp(new Color(baseV, baseV, baseV), new Color(0.82f, 0.82f, 0.80f), 0.68f + wear * 0.30f);
            }
            if (u > 0.492f && u < 0.508f && ((y / 64) % 2 == 0))
            {
                float wearC = SmoothNoise(x / 4f, y / 10f, 9);
                return Color.Lerp(new Color(baseV, baseV, baseV), new Color(0.80f, 0.80f, 0.76f), 0.55f + wearC * 0.30f);
            }
            return new Color(baseV, baseV + 0.003f, baseV + 0.008f, 1f);
        });
    }

    public static Texture2D Gravel()
    {
        return GetOrCreate("Proc_Gravel_HD", 512, 512, false, (x, y) =>
        {
            float u = x / 512f;
            float stone = (Hash(x / 2, y / 2, 11) - 0.5f) * 0.17f + (Hash(x, y, 12) - 0.5f) * 0.09f;
            float clump = (SmoothNoise(x / 26f, y / 26f, 13) - 0.5f) * 0.08f;
            float rut = Mathf.Exp(-Mathf.Pow((u - 0.31f) * 6.5f, 2f)) + Mathf.Exp(-Mathf.Pow((u - 0.69f) * 6.5f, 2f));
            float edge = RemapSmooth(0.32f, 0.50f, Mathf.Abs(u - 0.5f));
            Color dark = new Color(0.31f, 0.23f, 0.16f);
            Color mid = new Color(0.43f, 0.33f, 0.23f);
            Color dusty = new Color(0.53f, 0.44f, 0.33f);
            Color c = Color.Lerp(mid, dark, rut * 0.55f);
            c = Color.Lerp(c, dusty, edge * 0.50f);
            float g = stone + clump;
            c.r += g; c.g += g * 0.90f; c.b += g * 0.78f;
            return c;
        });
    }

    public static Texture2D Cobblestone()
    {
        // Térköves / macskaköves díszburkolat (Tata – Kossuth tér!)
        return GetOrCreate("Proc_Cobble_HD", 512, 512, false, (x, y) =>
        {
            float u = x / 512f;
            const int bw = 32, bh = 24;
            int row = y / bh;
            int sx = x + ((row % 2 == 1) ? bw / 2 : 0);
            int colIdx = sx / bw;
            int lx = sx % bw, ly = y % bh;
            bool mortar = lx < 3 || ly < 3;
            float stoneTint = (Hash(colIdx, row, 101) - 0.5f) * 0.12f;
            float grain = (Hash(x / 2, y / 2, 102) - 0.5f) * 0.05f;
            if (u < 0.045f || u > 0.955f) return new Color(0.68f + grain, 0.66f + grain, 0.61f + grain);
            if (mortar) return new Color(0.24f + grain, 0.23f + grain, 0.22f + grain);
            // Meleg süttői mészkő és szürke bazalt díszkő váltakozása
            float warm = (colIdx + row) % 5 == 0 ? 0.06f : 0f;
            float v = 0.48f + stoneTint + grain;
            return new Color(v + warm, v + warm * 0.6f, v - warm * 0.4f, 1f);
        });
    }

    public static Texture2D HistoricBuilding(Color facadeTint)
    {
        string key = "Proc_HistBldg_HD_" + ColorUtility.ToHtmlStringRGB(facadeTint);
        return GetOrCreate(key, 512, 512, false, (x, y) =>
        {
            float plaster = (SmoothNoise(x / 18f, y / 18f, 111) - 0.5f) * 0.055f + (Hash(x / 2, y / 2, 112) - 0.5f) * 0.03f;
            float stoneBand = (y > 96 && y < 106) || (y > 436 && y < 448) ? 0.10f : 0f;
            if (y < 98) // Kő lábazat és boltíves kirakatok
            {
                int bx = x % 128;
                bool stoneJoint = (x % 32 < 2) || (y % 24 < 2);
                if (bx > 26 && bx < 102 && y > 12 && y < 84)
                {
                    if (bx < 31 || bx > 97 || y > 79) return new Color(0.84f, 0.81f, 0.76f);
                    float glass = Mathf.Lerp(0.16f, 0.34f, (y - 12) / 72f);
                    return new Color(glass * 0.78f, glass * 0.92f, glass * 1.15f);
                }
                float bStone = 0.52f + plaster - (stoneJoint ? 0.08f : 0f);
                return new Color(bStone, bStone * 0.97f, bStone * 0.92f);
            }
            if (y > 448) // Cseréppárkány / ereszléc
                return new Color(0.62f + plaster, 0.27f + plaster, 0.18f + plaster);

            // Emeleti osztott polgári ablakok díszes kőkerettel és fényvisszaverő üveggel
            int wx = x % 96;
            int wy = (y - 124) % 148;
            if (y >= 124 && y < 420 && wx >= 24 && wx <= 72 && wy >= 26 && wy <= 118)
            {
                bool frame = wx <= 29 || wx >= 67 || wy <= 31 || wy >= 113;
                bool mullion = (wx >= 47 && wx <= 49) || (wy >= 72 && wy <= 75);
                if (frame || mullion) return new Color(0.91f, 0.89f, 0.85f);
                float skyGlass = Mathf.Lerp(0.12f, 0.38f, (wy - 30) / 84f);
                return new Color(skyGlass * 0.74f, skyGlass * 0.92f, skyGlass * 1.18f);
            }
            float shadeY = Mathf.Lerp(0.92f, 1.04f, y / 512f);
            return new Color(facadeTint.r * shadeY + plaster + stoneBand, facadeTint.g * shadeY + plaster + stoneBand, facadeTint.b * shadeY + plaster + stoneBand, 1f);
        });
    }

    public static Texture2D Grass()
    {
        return GetOrCreate("Proc_Grass_HD", 256, 256, false, (x, y) =>
        {
            float n1 = SmoothNoise(x / 14f, y / 14f, 21);
            float n2 = Hash(x, y, 22);
            float blade = Hash(x / 2, y, 23);
            Color deep = new Color(0.13f, 0.25f, 0.08f);
            Color natural = new Color(0.22f, 0.34f, 0.12f);
            Color dry = new Color(0.29f, 0.33f, 0.15f);
            Color c = Color.Lerp(deep, natural, n1 * 0.7f + blade * 0.3f);
            c = Color.Lerp(c, dry, (n2 - 0.5f) * 0.22f + 0.1f);
            return c;
        });
    }

    public static Texture2D BridgeDeck()
    {
        return GetOrCreate("Proc_BridgeDeck_HD", 512, 512, false, (x, y) =>
        {
            float u = x / 512f;
            float joint = ((y % 64) < 3) ? -0.11f : 0f;
            float rough = (Hash(x / 2, y / 2, 31) - 0.5f) * 0.09f + (SmoothNoise(x / 22f, y / 22f, 32) - 0.5f) * 0.06f;
            float v = 0.38f + rough + joint;
            if (u < 0.045f || u > 0.955f) return new Color(0.66f, 0.65f, 0.62f);
            if (u > 0.488f && u < 0.512f && (y / 64) % 2 == 0) return new Color(0.84f, 0.76f, 0.36f);
            return new Color(v, v, v * 0.98f);
        });
    }

    static float RockHeightSample(int x, int y, int size)
    {
        float u = x / (float)size, v = y / (float)size;
        float majorCrack = RemapSmooth(0.015f, 0.14f, TileableVoronoiCrack(u, v, 4, 301));
        float fineCrack = RemapSmooth(0.010f, 0.09f, TileableVoronoiCrack(u, v, 9, 409));
        float grain = SmoothNoiseTile(u * 20f, v * 20f, 20, 51) * 0.6f + SmoothNoiseTile(u * 56f, v * 56f, 56, 52) * 0.4f;
        return majorCrack * 0.64f + fineCrack * 0.28f + grain * 0.08f;
    }

    public static Texture2D Rock()
    {
        return GetOrCreate("Proc_Rock_HD", 512, 512, false, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float crack = RemapSmooth(0.015f, 0.12f, TileableVoronoiCrack(u, v, 4, 301));
            float microCrack = RemapSmooth(0.010f, 0.08f, TileableVoronoiCrack(u, v, 9, 409));
            float strata = SmoothNoiseTile(u * 6f, v * 14f, 14, 54);
            float f = SmoothNoiseTile(u * 20f, v * 20f, 20, 51) * 0.65f + Hash(x, y, 53) * 0.35f;
            float baseV = Mathf.Lerp(0.74f, 0.94f, f * 0.72f + strata * 0.28f);
            baseV *= Mathf.Lerp(0.22f, 1.0f, crack) * Mathf.Lerp(0.55f, 1.0f, microCrack);
            return new Color(baseV * 0.99f, baseV * 0.97f, baseV * 0.94f, 1f);
        });
    }

    public static Texture2D RockCracksNormal() =>
        BuildNormalFromHeight("Proc_Rock_N_HD", 512, 512, (x, y) => RockHeightSample(x, y, 512), 7.5f);

    public static Texture2D RockCracksAO()
    {
        return GetOrCreate("Proc_Rock_AO_HD", 512, 512, false, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float c1 = RemapSmooth(0.012f, 0.15f, TileableVoronoiCrack(u, v, 4, 301));
            float c2 = RemapSmooth(0.010f, 0.10f, TileableVoronoiCrack(u, v, 9, 409));
            float ao = Mathf.Lerp(0.28f, 1.0f, c1 * 0.75f + c2 * 0.25f);
            return new Color(ao, ao, ao, 1f);
        }, linear: true);
    }

    public static Texture2D AsphaltNormal()
    {
        return BuildNormalFromHeight("Proc_Asphalt_N_HD", 512, 512, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float crack = RemapSmooth(0.01f, 0.10f, TileableVoronoiCrack(u, v, 6, 707));
            float stone = (Hash(x, y, 1) - 0.5f) * 0.28f + SmoothNoiseTile(u * 48f, v * 48f, 48, 2) * 0.35f;
            return crack * 0.55f + stone;
        }, 3.6f);
    }

    public static Texture2D CobbleNormal()
    {
        return BuildNormalFromHeight("Proc_Cobble_N_HD", 512, 512, (x, y) =>
        {
            const int bw = 32, bh = 24;
            int row = y / bh;
            int sx = (x + ((row % 2 == 1) ? bw / 2 : 0)) % 512;
            int lx = sx % bw, ly = y % bh;
            float ex = Mathf.Clamp01(Mathf.Min(lx, bw - 1 - lx) / 3.5f);
            float ey = Mathf.Clamp01(Mathf.Min(ly, bh - 1 - ly) / 3.5f);
            return ex * ey * 0.85f + (Hash(x, y, 102) - 0.5f) * 0.15f;
        }, 5.2f);
    }

    public static Texture2D CobbleAO()
    {
        return GetOrCreate("Proc_Cobble_AO_HD", 512, 512, false, (x, y) =>
        {
            const int bw = 32, bh = 24;
            int row = y / bh;
            int sx = (x + ((row % 2 == 1) ? bw / 2 : 0)) % 512;
            int lx = sx % bw, ly = y % bh;
            float gap = Mathf.Min(Mathf.Clamp01(Mathf.Min(lx, bw - 1 - lx) / 4f), Mathf.Clamp01(Mathf.Min(ly, bh - 1 - ly) / 4f));
            float ao = Mathf.Lerp(0.32f, 1.0f, gap);
            return new Color(ao, ao, ao, 1f);
        }, linear: true);
    }

    // Króm vs Rozsda kettéosztás (Chrome = sima tükörfényes 0.04 roughness + fehér fém, Rust = érdes narancs-barna 0.90 roughness + matt)
    static float RustMaskSample(int x, int y, int size)
    {
        float u = x / (float)size, v = y / (float)size;
        float band = Mathf.Sin(v * Mathf.PI * 4f + SmoothNoiseTile(u * 4f, v * 4f, 4, 801) * 3.8f) * 0.5f + 0.5f;
        float blotch = SmoothNoiseTile(u * 8f, v * 8f, 8, 802) * 0.55f + SmoothNoiseTile(u * 24f, v * 24f, 24, 803) * 0.45f;
        float seam = ((y % (size / 4)) < 7) ? 0.42f : 0f;
        return Mathf.Clamp01((band * 0.48f + blotch * 0.52f + seam - 0.52f) * 5.2f + 0.5f);
    }

    public static Texture2D RustChromeAlbedo()
    {
        return GetOrCreate("Proc_RustChrome_A_HD", 256, 256, false, (x, y) =>
        {
            float rMask = RustMaskSample(x, y, 256);
            float scratch = SmoothNoiseTile((x / 256f) * 64f, (y / 256f) * 6f, 64, 804);
            Color chrome = Color.Lerp(new Color(0.84f, 0.87f, 0.92f), new Color(0.95f, 0.97f, 1.0f), scratch);
            float crust = SmoothNoiseTile((x / 256f) * 32f, (y / 256f) * 32f, 32, 805);
            Color rustA = new Color(0.42f, 0.16f, 0.06f);
            Color rustB = new Color(0.68f, 0.28f, 0.08f);
            Color rust = Color.Lerp(rustA, rustB, crust * 0.8f + Hash(x, y, 806) * 0.2f);
            return Color.Lerp(chrome, rust, rMask);
        });
    }

    public static Texture2D RustChromeRoughness()
    {
        return GetOrCreate("Proc_RustChrome_R_HD", 256, 256, false, (x, y) =>
        {
            float rMask = RustMaskSample(x, y, 256);
            float pit = Hash(x, y, 807) * 0.08f;
            float rough = Mathf.Lerp(0.04f, 0.92f, rMask) + (rMask > 0.5f ? pit : 0f);
            rough = Mathf.Clamp01(rough);
            return new Color(rough, rough, rough, 1f);
        }, linear: true);
    }

    public static Texture2D RustChromeMetallic()
    {
        return GetOrCreate("Proc_RustChrome_M_HD", 256, 256, false, (x, y) =>
        {
            float rMask = RustMaskSample(x, y, 256);
            float metal = Mathf.Lerp(0.98f, 0.06f, rMask);
            return new Color(metal, metal, metal, 1f);
        }, linear: true);
    }

    public static Texture2D RustChromeNormal() =>
        BuildNormalFromHeight("Proc_RustChrome_N_HD", 256, 256, (x, y) =>
        {
            float rMask = RustMaskSample(x, y, 256);
            float grit = (Hash(x, y, 808) - 0.5f) * 0.5f + SmoothNoiseTile((x / 256f) * 28f, (y / 256f) * 28f, 28, 809) * 0.5f;
            return (1f - rMask) * 0.72f + grit * rMask * 0.45f;
        }, 4.5f);

    public static Texture2D RustChromeAO()
    {
        return GetOrCreate("Proc_RustChrome_AO_HD", 256, 256, false, (x, y) =>
        {
            float rMask = RustMaskSample(x, y, 256);
            float seam = (y % 64) < 5 ? 0.35f : 1f;
            float ao = Mathf.Lerp(1.0f, 0.58f, rMask) * seam;
            return new Color(ao, ao, ao, 1f);
        }, linear: true);
    }

    public static Texture2D GarageFloorAO()
    {
        return GetOrCreate("Proc_GarageFloor_AO_HD", 256, 256, false, (x, y) =>
        {
            float dx = Mathf.Min(x % 64, 63 - (x % 64));
            float dy = Mathf.Min(y % 64, 63 - (y % 64));
            float joint = Mathf.Clamp01(Mathf.Min(dx, dy) / 3.5f);
            float ao = Mathf.Lerp(0.42f, 1.0f, joint);
            return new Color(ao, ao, ao, 1f);
        }, linear: true);
    }

    public static Texture2D RallyFlagBanner()
    {
        return GetOrCreate("Proc_RallyFlag_HD", 256, 128, false, (x, y) =>
        {
            if (x < 96)
                return ((x / 16 + y / 16) % 2 == 0) ? new Color(0.96f, 0.80f, 0.14f) : new Color(0.10f, 0.10f, 0.12f);
            bool stripe = (y / 42) % 2 == 0;
            Color baseC = stripe ? new Color(0.90f, 0.16f, 0.14f) : new Color(0.96f, 0.96f, 0.94f);
            float weave = (Hash(x, y, 911) - 0.5f) * 0.05f;
            return new Color(baseC.r + weave, baseC.g + weave, baseC.b + weave, 1f);
        });
    }

    public static Texture2D Bark()
    {
        return GetOrCreate("Proc_Bark_HD", 128, 128, false, (x, y) =>
        {
            float ridge = Mathf.Sin(x / 128f * Mathf.PI * 12f + SmoothNoise(x / 6f, y / 18f, 61) * 3f) * 0.5f + 0.5f;
            float gr = Hash(x, y / 2, 62) * 0.14f;
            float v = Mathf.Lerp(0.26f, 0.52f, ridge) + gr;
            return new Color(v * 1.15f, v * 0.80f, v * 0.56f);
        });
    }

    public static Texture2D Foliage()
    {
        return GetOrCreate("Proc_Foliage_HD", 128, 128, false, (x, y) =>
        {
            float c = SmoothNoise(x / 6f, y / 6f, 71) * 0.6f + Hash(x / 2, y / 2, 72) * 0.4f;
            float r = Mathf.Lerp(0.62f, 1.05f, c);
            return new Color(r * 0.90f, r, r * 0.82f);
        });
    }

    public static Texture2D Kerb()
    {
        return GetOrCreate("Proc_Kerb_HD", 64, 128, false, (x, y) =>
        {
            bool red = (y / 32) % 2 == 0;
            Color c = red ? new Color(0.72f, 0.16f, 0.14f) : new Color(0.82f, 0.81f, 0.78f);
            float wear = (Hash(x, y, 81) - 0.5f) * 0.08f + (SmoothNoise(x / 10f, y / 10f, 82) - 0.5f) * 0.07f;
            float shade = 0.90f + 0.10f * Mathf.Sin(x / 64f * Mathf.PI);
            if (x < 4 || x > 59) shade *= 0.68f;
            return new Color(c.r * shade + wear, c.g * shade + wear, c.b * shade + wear, 1f);
        });
    }

    public static Texture2D Guardrail()
    {
        return GetOrCreate("Proc_Guardrail_HD", 256, 64, false, (x, y) =>
        {
            float rib = Mathf.Sin(y / 64f * Mathf.PI * 3f) * 0.18f + 0.62f;
            float grain = (Hash(x / 2, y, 91) - 0.5f) * 0.06f;
            if ((x % 128) > 10 && (x % 128) < 22 && y > 24 && y < 40)
                return new Color(0.95f, 0.42f, 0.08f, 1f);
            float v = rib + grain;
            if (x % 64 < 3) v *= 0.55f;
            return new Color(v, v + 0.01f, v + 0.025f, 1f);
        });
    }

    public static Texture2D CheckeredBanner(string label = "FINISH")
    {
        return GetOrCreate("Proc_Banner_" + label, 256, 64, false, (x, y) =>
        {
            bool checker = ((x / 16) + (y / 16)) % 2 == 0;
            if (label == "CHECKPOINT")
                return (y / 16) % 2 == 0 ? new Color(0.96f, 0.78f, 0.12f) : new Color(0.14f, 0.14f, 0.16f);
            return checker ? new Color(0.10f, 0.10f, 0.12f) : new Color(0.92f, 0.92f, 0.92f);
        });
    }

    public static Texture2D GarageFloor()
    {
        return GetOrCreate("Proc_GarageFloor", 256, 256, false, (x, y) =>
        {
            float g = (Hash(x, y, 41) - 0.5f) * 0.035f;
            float baseV = 0.14f + g;
            bool tile = (x % 64 < 2) || (y % 64 < 2);
            if (tile) baseV *= 0.76f;
            return new Color(baseV, baseV + 0.004f, baseV + 0.01f, 1f);
        });
    }

    public static Texture2D PitBuilding()
    {
        return GetOrCreate("Proc_PitBuilding_HD", 512, 256, false, (x, y) =>
        {
            float g = (Hash(x / 2, y / 2, 45) - 0.5f) * 0.035f;
            if (y > 200) return new Color(0.72f + g, 0.15f + g, 0.13f + g);
            if (y > 184) return new Color(0.88f + g, 0.88f + g, 0.89f + g);
            if (y > 148 && y < 176 && (x % 128) > 14 && (x % 128) < 114)
                return new Color(0.16f, 0.24f, 0.34f); // Felső üvegezett versenyirányító ablaksor
            int bay = x % 128;
            if (y < 138 && bay > 14 && bay < 114)
            {
                float slat = ((y / 10) % 2 == 0) ? 0.78f : 0.71f;
                bool rib = (y % 10 < 2);
                return new Color(slat + g - (rib ? 0.06f : 0f), slat + 0.01f + g, slat + 0.03f + g);
            }
            return new Color(0.28f + g, 0.30f + g, 0.34f + g);
        });
    }

    public static Texture2D TigerPrint()
    {
        return GetOrCreate("Proc_TigerPrint_HD", 256, 256, false, (x, y) =>
        {
            float u = x / 256f;
            float v = y / 256f;
            float hair = (Hash(x, y / 3, 701) - 0.5f) * 0.09f + (SmoothNoise(x / 3f, y / 11f, 702) - 0.5f) * 0.08f;
            Color orange = new Color(0.92f, 0.48f, 0.11f);
            Color gold = new Color(0.96f, 0.67f, 0.22f);
            Color cream = new Color(0.97f, 0.89f, 0.72f);
            float belly = RemapSmooth(0.28f, 0.0f, Mathf.Abs(u - 0.5f) * 1.35f) * 0.45f;
            Color fur = Color.Lerp(Color.Lerp(orange, gold, SmoothNoise(x / 24f, y / 24f, 703)), cream, belly);

            // Hullámzó, elágazó tigris-csíkok szőrszálas szegéllyel
            float warp = (SmoothNoise(u * 6f, v * 6f, 705) - 0.5f) * 0.38f + (SmoothNoise(u * 14f, v * 14f, 706) - 0.5f) * 0.14f;
            float wave = Mathf.Sin((v * 9.5f + Mathf.Abs(u - 0.5f) * 1.8f + warp) * Mathf.PI * 2f);
            float fork = Mathf.Sin((v * 18.0f + u * 3.1f + warp * 1.6f) * Mathf.PI * 2f) * 0.32f;
            float stripeField = wave + fork + hair * 1.3f;
            float taper = 1f - RemapSmooth(0.40f, 0.50f, Mathf.Abs(u - 0.5f)) * 0.35f;
            float stripe = RemapSmooth(0.22f, 0.54f, stripeField * taper);

            Color darkStripe = new Color(0.08f + hair * 0.25f, 0.06f + hair * 0.2f, 0.04f, 1f);
            Color res = Color.Lerp(fur, darkStripe, stripe);
            res.r = Mathf.Clamp01(res.r + hair * (1f - stripe * 0.7f));
            res.g = Mathf.Clamp01(res.g + hair * 0.85f * (1f - stripe * 0.7f));
            res.b = Mathf.Clamp01(res.b + hair * 0.65f * (1f - stripe * 0.7f));
            res.a = 1f;
            return res;
        });
    }

    public static Texture2D RoeDeerCoat()
    {
        return GetOrCreate("Proc_RoeDeerCoat_HD", 256, 256, false, (x, y) =>
        {
            float hair = (Hash(x / 2, y, 711) - 0.5f) * 0.085f + (Hash(x, y / 2, 712) - 0.5f) * 0.055f;
            float patch = SmoothNoise(x / 28f, y / 22f, 713);
            float fine = SmoothNoise(x / 6f, y / 10f, 714) - 0.5f;
            // Valósághű őzvörös-fahéj nyári/kora őszi prém agouti szálazással
            Color russet = new Color(0.57f, 0.30f, 0.14f);
            Color fawn = new Color(0.67f, 0.41f, 0.22f);
            Color ticked = new Color(0.42f, 0.24f, 0.12f);
            Color c = Color.Lerp(russet, fawn, patch * 0.65f);
            c = Color.Lerp(c, ticked, RemapSmooth(0.10f, 0.45f, fine + 0.25f) * 0.38f);
            return new Color(Mathf.Clamp01(c.r + hair), Mathf.Clamp01(c.g + hair * 0.82f), Mathf.Clamp01(c.b + hair * 0.62f), 1f);
        });
    }

    public static Texture2D TireTread()
    {
        return GetOrCreate("Proc_TireTread_HD", 128, 256, false, (x, y) =>
        {
            float u = x / 128f;
            float v = y / 256f;
            float sideDist = Mathf.Abs(u - 0.5f);
            float grain = (Hash(x, y, 721) - 0.5f) * 0.035f;
            // V-mintás rally/terep gumiabroncs futófelület
            float chevron = (v * 14f + sideDist * 3.8f) % 1f;
            bool groove = (chevron < 0.26f) || Mathf.Abs(sideDist - 0.16f) < 0.035f || Mathf.Abs(sideDist - 0.33f) < 0.028f;
            float val = groove ? 0.06f : 0.135f;
            return new Color(val + grain, val + grain, val + 0.006f + grain, 1f);
        });
    }

    public static Texture2D GrilleMesh()
    {
        return GetOrCreate("Proc_GrilleMesh_HD", 128, 128, false, (x, y) =>
        {
            int period = 16;
            int row = y / (period / 2);
            int sx = (x + (row % 2) * (period / 2)) % period;
            int sy = y % (period / 2);
            float dx = Mathf.Abs(sx - period * 0.5f) / (period * 0.5f);
            float dy = Mathf.Abs(sy - period * 0.25f) / (period * 0.25f);
            bool hole = (dx + dy) < 0.72f;
            float v = hole ? 0.035f : 0.22f;
            return new Color(v, v + 0.005f, v + 0.01f, 1f);
        });
    }

    public static Texture2D CarbonFiber()
    {
        return GetOrCreate("Proc_CarbonFiber_HD", 64, 64, false, (x, y) =>
        {
            int cx = (x / 4 + y / 4) % 2;
            int sub = (cx == 0) ? ((x % 8 < 4) ? 1 : 0) : ((y % 8 < 4) ? 1 : 0);
            float v = sub == 1 ? 0.14f : 0.07f;
            return new Color(v, v + 0.004f, v + 0.008f, 1f);
        });
    }

    static float SdfCircle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

    static float SdfSeg(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-5f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude - r;
    }

    static float SdfBox(Vector2 p, Vector2 c, Vector2 halfSize)
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - halfSize;
        return new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f);
    }

    public static Texture2D QuestionMarkIcon()
    {
        return GetOrCreate("Proc_QuestionMark_HD", 128, 128, false, (x, y) =>
        {
            Vector2 p = new Vector2(x / 127f * 2f - 1f, y / 127f * 2f - 1f);
            float frameD = Mathf.Abs(SdfBox(p, Vector2.zero, new Vector2(0.84f, 0.84f))) - 0.07f;
            // Kérdőjel íve + pontja alul
            Vector2 arcC = new Vector2(0f, 0.28f);
            float rArc = Vector2.Distance(p, arcC);
            float qArc = (p.y > 0.10f || p.x > 0.0f) ? Mathf.Abs(rArc - 0.30f) - 0.11f : 99f;
            float qNeck = SdfSeg(p, new Vector2(0.24f, 0.12f), new Vector2(0.0f, -0.08f), 0.11f);
            float qStem = SdfSeg(p, new Vector2(0.0f, -0.08f), new Vector2(0.0f, -0.26f), 0.11f);
            float qDot = SdfCircle(p, new Vector2(0.0f, -0.54f), 0.12f);
            float qDist = Mathf.Min(Mathf.Min(qArc, qNeck), Mathf.Min(qStem, qDot));

            Color bg = Color.Lerp(new Color(0.06f, 0.36f, 0.92f, 0.90f), new Color(0.10f, 0.68f, 1.0f, 0.92f), p.y * 0.5f + 0.5f);
            if (frameD < 0f) bg = new Color(0.98f, 0.86f, 0.22f, 1f);
            if (qDist < 0.04f && qDist >= 0f) return new Color(0.05f, 0.08f, 0.14f, 1f);
            if (qDist < 0f) return new Color(1.0f, 0.94f, 0.26f, 1f);
            return bg;
        });
    }

    public static Texture2D SmokeCloud()
    {
        Texture2D tex = GetOrCreate("Proc_SmokeCloud_HD3", 256, 256, false, (x, y) =>
        {
            Vector2 p = new Vector2(x / 255f * 2f - 1f, y / 255f * 2f - 1f);
            float r = p.magnitude;
            float w1 = SmoothNoise(x / 46f, y / 46f, 801);
            float w2 = SmoothNoise(x / 20f, y / 20f, 802);
            float w3 = SmoothNoise(x / 9f, y / 9f, 803);
            float fbm = w1 * 0.55f + w2 * 0.30f + w3 * 0.15f;
            float radFade = RemapSmooth(0.88f, 0.14f, r + (fbm - 0.5f) * 0.28f);
            float boxFade = RemapSmooth(0.92f, 0.58f, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)));
            float edge = Mathf.Clamp01(radFade * boxFade);
            float alpha = Mathf.Clamp01(edge * (0.76f + fbm * 0.34f));
            float val = Mathf.Lerp(0.76f, 0.93f, fbm);
            return new Color(val, val + 0.01f, val + 0.02f, alpha);
        });
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    // Varázsgomba hallucinációs rajzok: 0 = Ninja T-Rex, 1 = Csillogó Láma, 2 = Közlekedési bójás Egyszarvú, 3 = Kómikus Pénisz-rajz
    public static Texture2D HallucinationSprite(int kind)
    {
        int k = ((kind % 4) + 4) % 4;
        return GetOrCreate("Proc_TripSprite_" + k, 256, 256, false, (x, y) =>
        {
            Vector2 p = new Vector2(x / 255f * 2f - 1f, y / 255f * 2f - 1f);
            float outline = 0.036f;

            if (k == 0) // Ninja T-Rex
            {
                float head = SdfBox(p, new Vector2(0.06f, 0.36f), new Vector2(0.46f, 0.22f)) - 0.10f;
                float jaw = SdfBox(p, new Vector2(0.14f, 0.04f), new Vector2(0.36f, 0.08f)) - 0.05f;
                float body = SdfSeg(p, new Vector2(-0.18f, 0.16f), new Vector2(-0.12f, -0.58f), 0.26f);
                float tail = SdfSeg(p, new Vector2(-0.24f, -0.45f), new Vector2(-0.78f, -0.32f), 0.14f);
                float arm = SdfSeg(p, new Vector2(0.05f, -0.18f), new Vector2(0.36f, -0.26f), 0.07f);
                float sword = SdfSeg(p, new Vector2(0.36f, -0.26f), new Vector2(0.76f, 0.08f), 0.03f);
                float legL = SdfSeg(p, new Vector2(-0.22f, -0.56f), new Vector2(-0.26f, -0.84f), 0.10f);
                float legR = SdfSeg(p, new Vector2(-0.02f, -0.56f), new Vector2(0.04f, -0.84f), 0.10f);
                float dino = Mathf.Min(Mathf.Min(head, jaw), Mathf.Min(Mathf.Min(body, tail), Mathf.Min(arm, Mathf.Min(legL, legR))));
                float headband = SdfBox(p, new Vector2(0.04f, 0.42f), new Vector2(0.56f, 0.09f));
                float tieA = SdfSeg(p, new Vector2(-0.48f, 0.42f), new Vector2(-0.76f, 0.56f), 0.045f);
                float tieB = SdfSeg(p, new Vector2(-0.48f, 0.40f), new Vector2(-0.80f, 0.30f), 0.045f);
                float eye = SdfCircle(p, new Vector2(0.24f, 0.42f), 0.055f);

                if (sword < 0f) return new Color(0.84f, 0.88f, 0.94f, 1f);
                if (tieA < 0f || tieB < 0f) return new Color(0.92f, 0.14f, 0.16f, 1f);
                if (headband < 0f) return eye < 0f ? new Color(1f, 0.22f, 0.18f, 1f) : new Color(0.09f, 0.09f, 0.12f, 1f);
                if (dino < 0f)
                {
                    if (p.y > 0.12f && p.y < 0.22f && p.x > 0.05f && ((int)((p.x + 1f) * 18f) % 2 == 0))
                        return Color.white;
                    return new Color(0.16f, 0.72f, 0.24f, 1f);
                }
                float edgeAll = Mathf.Min(dino, Mathf.Min(sword, Mathf.Min(headband, Mathf.Min(tieA, tieB))));
                if (edgeAll < outline) return new Color(0.04f, 0.06f, 0.05f, 1f);
                return Color.clear;
            }
            if (k == 1) // Csillogó Láma
            {
                float body = SdfSeg(p, new Vector2(-0.34f, -0.34f), new Vector2(0.20f, -0.32f), 0.26f);
                float neck = SdfSeg(p, new Vector2(0.16f, -0.26f), new Vector2(0.22f, 0.44f), 0.14f);
                float snout = SdfSeg(p, new Vector2(0.20f, 0.44f), new Vector2(0.46f, 0.42f), 0.12f);
                float earL = SdfSeg(p, new Vector2(0.12f, 0.56f), new Vector2(0.06f, 0.82f), 0.055f);
                float earR = SdfSeg(p, new Vector2(0.24f, 0.56f), new Vector2(0.24f, 0.84f), 0.055f);
                float l1 = SdfSeg(p, new Vector2(-0.38f, -0.45f), new Vector2(-0.42f, -0.86f), 0.07f);
                float l2 = SdfSeg(p, new Vector2(0.16f, -0.45f), new Vector2(0.18f, -0.86f), 0.07f);
                float llama = Mathf.Min(Mathf.Min(body, neck), Mathf.Min(snout, Mathf.Min(Mathf.Min(earL, earR), Mathf.Min(l1, l2))));
                float glasses = SdfBox(p, new Vector2(0.32f, 0.46f), new Vector2(0.14f, 0.06f));
                float saddle = SdfBox(p, new Vector2(-0.08f, -0.24f), new Vector2(0.22f, 0.14f));
                float sp1 = Mathf.Min(Mathf.Abs(p.x + 0.62f) + Mathf.Abs(p.y - 0.54f), Mathf.Abs(p.x - 0.68f) + Mathf.Abs(p.y - 0.64f));
                float sp2 = Mathf.Min(Mathf.Abs(p.x + 0.68f) + Mathf.Abs(p.y + 0.20f), Mathf.Abs(p.x - 0.64f) + Mathf.Abs(p.y + 0.34f));
                if (Mathf.Min(sp1, sp2) < 0.13f) return new Color(1.0f, 0.92f, 0.22f, 1f);
                if (glasses < 0f) return new Color(0.08f, 0.08f, 0.12f, 1f);
                if (saddle < 0f && llama < 0f) return new Color(0.95f, 0.28f, 0.78f, 1f);
                if (llama < 0f)
                {
                    float shimmer = 0.88f + 0.12f * Mathf.Sin((p.x + p.y) * 18f);
                    return new Color(shimmer, 0.90f, 1.0f, 1f);
                }
                if (llama < outline) return new Color(0.35f, 0.12f, 0.48f, 1f);
                return Color.clear;
            }
            if (k == 2) // Egyszarvú, aminek a szarva egy narancs-fehér közlekedési bója!
            {
                float neck = SdfSeg(p, new Vector2(-0.24f, -0.75f), new Vector2(0.04f, 0.16f), 0.26f);
                float head = SdfSeg(p, new Vector2(0.00f, 0.16f), new Vector2(0.42f, 0.02f), 0.18f);
                float ear = SdfSeg(p, new Vector2(-0.08f, 0.30f), new Vector2(-0.20f, 0.56f), 0.07f);
                float unicorn = Mathf.Min(Mathf.Min(neck, head), ear);
                float mane = SdfSeg(p, new Vector2(-0.22f, 0.22f), new Vector2(-0.46f, -0.42f), 0.14f);
                // Bója talp + csíkos narancssárga bója szarv a homlokán!
                Vector2 coneLocal = p - new Vector2(0.22f, 0.34f);
                coneLocal = new Vector2(coneLocal.x * 0.88f - coneLocal.y * 0.47f, coneLocal.x * 0.47f + coneLocal.y * 0.88f);
                float coneBase = SdfBox(coneLocal, new Vector2(0f, -0.02f), new Vector2(0.18f, 0.045f));
                float coneTri = (coneLocal.y >= 0f && coneLocal.y <= 0.54f) ? (Mathf.Abs(coneLocal.x) - Mathf.Lerp(0.13f, 0.02f, coneLocal.y / 0.54f)) : 99f;
                float eye = SdfCircle(p, new Vector2(0.14f, 0.20f), 0.055f);

                if (coneBase < 0f) return new Color(0.96f, 0.42f, 0.05f, 1f);
                if (coneTri < 0f) return (coneLocal.y > 0.18f && coneLocal.y < 0.33f) ? Color.white : new Color(0.98f, 0.44f, 0.06f, 1f);
                if (eye < 0f) return new Color(0.10f, 0.08f, 0.16f, 1f);
                if (mane < 0f && unicorn > 0.01f)
                {
                    float band = (p.y * 5f + 5f) % 3f;
                    return band < 1f ? new Color(1f, 0.28f, 0.65f, 1f) : (band < 2f ? new Color(0.28f, 0.92f, 1f, 1f) : new Color(1f, 0.92f, 0.22f, 1f));
                }
                if (unicorn < 0f) return new Color(0.97f, 0.96f, 0.99f, 1f);
                float all = Mathf.Min(Mathf.Min(unicorn, mane), Mathf.Min(coneBase, coneTri));
                if (all < outline) return new Color(0.12f, 0.10f, 0.18f, 1f);
                return Color.clear;
            }
            // k == 3: Vicces rajzfilmes Pénisz-figura (South Park jellegű karikatúra)
            float ballL = SdfCircle(p, new Vector2(-0.22f, -0.44f), 0.24f);
            float ballR = SdfCircle(p, new Vector2( 0.22f, -0.44f), 0.24f);
            float shaft = SdfSeg(p, new Vector2(0f, -0.42f), new Vector2(0f, 0.48f), 0.22f);
            float tipCap = SdfCircle(p, new Vector2(0f, 0.50f), 0.25f);
            float full = Mathf.Min(Mathf.Min(ballL, ballR), Mathf.Min(shaft, tipCap));
            float slit = SdfBox(p, new Vector2(0f, 0.70f), new Vector2(0.02f, 0.08f));
            float collar = Mathf.Abs(p.y - 0.36f) - 0.022f;
            float eL = SdfCircle(p, new Vector2(-0.08f, -0.42f), 0.045f);
            float eR = SdfCircle(p, new Vector2( 0.08f, -0.42f), 0.045f);
            if (eL < 0f || eR < 0f) return new Color(0.10f, 0.08f, 0.10f, 1f);
            if (full < 0f)
            {
                if (slit < 0f || (collar < 0f && Mathf.Abs(p.x) < 0.24f)) return new Color(0.68f, 0.28f, 0.38f, 1f);
                if (p.y > 0.36f) return new Color(0.95f, 0.54f, 0.64f, 1f);
                return new Color(0.98f, 0.74f, 0.72f, 1f);
            }
            if (full < outline) return new Color(0.16f, 0.08f, 0.12f, 1f);
            return Color.clear;
        });
    }
}
