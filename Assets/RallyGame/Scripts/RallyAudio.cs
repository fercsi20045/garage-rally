using System.Collections.Generic;
using UnityEngine;

// Procedurális motorhang, murva/csúszás zaj, vízcsobbanás, nitro és ütközés hangok.
// Többjátékos osztott képernyős módban az aktív emberi autók hangját egyesíti.
public class RallyAudio : MonoBehaviour
{
    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat("volume", 0.7f);
        set => PlayerPrefs.SetFloat("volume", Mathf.Clamp01(value));
    }

    readonly List<CarController> cars = new List<CarController>();
    AudioSource engineSrc;
    AudioSource skidSrc;
    AudioSource sfxSrc;

    static AudioClip engineClip, skidClip, beepClip, goClip, hitClip, splashClip, boomClip;

    public void AttachTo(CarController targetCar)
    {
        cars.Clear();
        if (targetCar != null) cars.Add(targetCar);
        SetupSources();
    }

    public void AttachSplit(IList<CarController> targetCars)
    {
        cars.Clear();
        if (targetCars != null)
            foreach (var c in targetCars)
                if (c != null) cars.Add(c);
        SetupSources();
    }

    void SetupSources()
    {
        EnsureClips();

        if (engineSrc == null)
        {
            engineSrc = gameObject.AddComponent<AudioSource>();
            engineSrc.clip = engineClip;
            engineSrc.loop = true;
            engineSrc.playOnAwake = false;
            engineSrc.spatialBlend = 0f;
            engineSrc.Play();
        }
        if (skidSrc == null)
        {
            skidSrc = gameObject.AddComponent<AudioSource>();
            skidSrc.clip = skidClip;
            skidSrc.loop = true;
            skidSrc.playOnAwake = false;
            skidSrc.spatialBlend = 0f;
            skidSrc.Play();
        }
        if (sfxSrc == null)
        {
            sfxSrc = gameObject.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            sfxSrc.spatialBlend = 0f;
        }
    }

    void Update()
    {
        float vol = MasterVolume;
        if (Time.timeScale < 0.01f || cars.Count == 0)
        {
            if (engineSrc) engineSrc.volume = 0f;
            if (skidSrc) skidSrc.volume = 0f;
            return;
        }

        float maxRpm = 0f;
        bool anyBoost = false;
        float maxSlip = 0f;
        bool anyGravel = false;
        bool anyWater = false;

        foreach (var car in cars)
        {
            if (car == null) continue;
            maxRpm = Mathf.Max(maxRpm, car.RpmNormalized);
            anyBoost |= car.Boosting;
            float sl = car.Grounded ? Mathf.Max(car.SlipAmount * 0.9f, car.OnGravel && car.SpeedKmh > 25f ? 0.45f : 0f) : 0f;
            if (car.InWater && car.SpeedKmh > 8f) { sl = Mathf.Max(sl, 0.7f); anyWater = true; }
            if (car.Boosting) sl = Mathf.Max(sl, 0.5f);
            maxSlip = Mathf.Max(maxSlip, sl);
            anyGravel |= car.OnGravel;
        }

        if (engineSrc)
        {
            engineSrc.pitch = Mathf.Lerp(0.68f, 2.25f, maxRpm) + (anyBoost ? 0.35f : 0f);
            engineSrc.volume = vol * Mathf.Lerp(0.16f, 0.34f, maxRpm);
        }

        if (skidSrc)
        {
            skidSrc.pitch = anyWater ? 0.55f : (anyGravel ? 0.72f : (anyBoost ? 1.55f : 1.05f));
            skidSrc.volume = vol * Mathf.Clamp01(maxSlip) * (anyWater ? 0.36f : 0.25f);
        }
    }

    public void PlayBeep(bool go)
    {
        EnsureClips();
        if (sfxSrc == null) return;
        sfxSrc.PlayOneShot(go ? goClip : beepClip, MasterVolume * 0.45f);
    }

    public void PlayImpact(float strength)
    {
        EnsureClips();
        if (sfxSrc == null) return;
        sfxSrc.PlayOneShot(hitClip, MasterVolume * Mathf.Clamp01(strength) * 0.48f);
    }

    public void PlaySplash(float strength)
    {
        EnsureClips();
        if (sfxSrc == null) return;
        sfxSrc.PlayOneShot(splashClip, MasterVolume * Mathf.Clamp01(strength) * 0.55f);
    }

    public void PlayExplosion()
    {
        EnsureClips();
        if (sfxSrc == null) return;
        sfxSrc.PlayOneShot(boomClip, MasterVolume * 0.85f);
    }

    static void EnsureClips()
    {
        if (engineClip != null) return;
        const int sr = 22050;

        int len = sr;
        float[] eData = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float f1 = Mathf.Sin(2f * Mathf.PI * 62f * t);
            float f2 = Mathf.Sin(2f * Mathf.PI * 124f * t) * 0.55f;
            float f3 = Mathf.Sin(2f * Mathf.PI * 186f * t) * 0.30f;
            float growl = Mathf.Sin(2f * Mathf.PI * 31f * t) * 0.35f;
            eData[i] = Mathf.Clamp((f1 + f2 + f3 + growl) * 0.35f, -0.9f, 0.9f);
        }
        engineClip = AudioClip.Create("EngineLoop", len, 1, sr, false);
        engineClip.SetData(eData, 0);

        float[] sData = new float[len];
        var rng = new System.Random(101);
        float prev = 0f;
        for (int i = 0; i < len; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            prev = prev * 0.65f + white * 0.35f;
            sData[i] = prev * 0.55f;
        }
        skidClip = AudioClip.Create("SkidLoop", len, 1, sr, false);
        skidClip.SetData(sData, 0);

        beepClip = MakeTone("Beep", 580f, 0.14f, sr);
        goClip = MakeTone("Go", 920f, 0.28f, sr);

        int hLen = Mathf.RoundToInt(sr * 0.18f);
        float[] hData = new float[hLen];
        for (int i = 0; i < hLen; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 22f);
            float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 45f, t / 0.18f) * t);
            hData[i] = thud * env * 0.8f;
        }
        hitClip = AudioClip.Create("Impact", hLen, 1, sr, false);
        hitClip.SetData(hData, 0);

        int wLen = Mathf.RoundToInt(sr * 0.45f);
        float[] wData = new float[wLen];
        float wPrev = 0f;
        for (int i = 0; i < wLen; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Clamp01(t * 20f) * Mathf.Exp(-t * 5.2f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            wPrev = wPrev * 0.72f + white * 0.28f;
            wData[i] = wPrev * env * 0.9f;
        }
        splashClip = AudioClip.Create("WaterSplash", wLen, 1, sr, false);
        splashClip.SetData(wData, 0);

        int bLen = Mathf.RoundToInt(sr * 0.65f);
        float[] bData = new float[bLen];
        float bPrev = 0f;
        for (int i = 0; i < bLen; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 4.8f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            bPrev = bPrev * 0.82f + white * 0.18f;
            float bass = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(95f, 26f, t / 0.65f) * t);
            bData[i] = Mathf.Clamp((bPrev * 0.7f + bass * 0.65f) * env, -1f, 1f);
        }
        boomClip = AudioClip.Create("ExplosionBoom", bLen, 1, sr, false);
        boomClip.SetData(bData, 0);
    }

    static AudioClip MakeTone(string name, float freq, float dur, int sr)
    {
        int n = Mathf.RoundToInt(sr * dur);
        float[] d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Clamp01(1f - t / dur);
            d[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
        }
        var c = AudioClip.Create(name, n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }
}
