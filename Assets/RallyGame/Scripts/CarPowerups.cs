using System.Collections.Generic;
using UnityEngine;

public enum PowerupType
{
    None = 0,
    TurboBoost = 1,
    MagicMushroom = 2,
    SmokeJoint = 3,
    PenisRocket = 4,
    TrafficCone = 5,
    Shield = 6,
    OilBarrel = 7,
    HomingMissile = 8,
    AlienUFO = 9
}

// Autónkénti fegyver / tárgy készlet és aktív hatáskövetés (Varázsgomba / Cigaretta Bagaretta / Speedy Gonzales / Rakéta / Bója / Szivárvány Pajzs).
[RequireComponent(typeof(RaceCar), typeof(CarController))]
public class CarPowerups : MonoBehaviour
{
    public PowerupType heldItem = PowerupType.None;
    public int heldCharges;
    public float mushroomTimer;
    public float smokeTimer;
    public float shieldTimer;

    public class HallucinationItem
    {
        public int kind;
        public float x, y, vx, vy, rot, vrot, scale, phase;
    }

    public readonly List<HallucinationItem> hallucinations = new List<HallucinationItem>();

    RaceCar rc;
    CarController car;
    int totalHumans = 1;
    float itemHoldTimer;
    bool holdingRocket;
    bool rocketAimBack;
    TrailRenderer rainbowTrail;
    readonly List<Renderer> shieldRendCache = new List<Renderer>();
    MaterialPropertyBlock shieldMpb;
    bool shieldVisualsOn;

    public bool MushroomActive => mushroomTimer > 0f;
    public bool SmokeActive => smokeTimer > 0f;
    public bool ShieldActive => shieldTimer > 0f;

    void Awake()
    {
        rc = GetComponent<RaceCar>();
        car = GetComponent<CarController>();
        totalHumans = GameSession.Mode == GameMode.SplitScreen ? Mathf.Clamp(GameSession.SplitPlayerCount, 2, 4) : 1;
    }

    public static string ItemName(PowerupType t)
    {
        switch (t)
        {
            case PowerupType.TurboBoost: return "Speedy Gonzales";
            case PowerupType.MagicMushroom: return "VARÁZSGOMBA";
            case PowerupType.SmokeJoint: return "Cigaretta Bagaretta";
            case PowerupType.PenisRocket: return "Rakéta";
            case PowerupType.TrafficCone: return "Közlekedési bója";
            case PowerupType.Shield: return "Pajzs";
            case PowerupType.OilBarrel: return "Olajos hordó";
            case PowerupType.HomingMissile: return "Követő rakéta";
            case PowerupType.AlienUFO: return "Űrlény csészealj";
            default: return "";
        }
    }

    public void GrantItem(PowerupType item)
    {
        heldItem = item;
        heldCharges = item == PowerupType.PenisRocket ? 3 : (item == PowerupType.None ? 0 : 1);
    }

    public bool ActivateHeldItem(bool aimBack = false)
    {
        if (heldItem == PowerupType.None) return false;
        PowerupType used = heldItem;
        if (used == PowerupType.PenisRocket)
        {
            heldCharges = Mathf.Max(0, heldCharges - 1);
            if (heldCharges <= 0) heldItem = PowerupType.None;
        }
        else
        {
            heldCharges = 0;
            heldItem = PowerupType.None;
        }

        Vector3 dropPos = FindDropPointBehind();
        if (used == PowerupType.TurboBoost)
        {
            car.GrantSuperBoost(5.0f);
        }
        else if (used == PowerupType.MagicMushroom)
        {
            MushroomTrap.Spawn(dropPos, this);
        }
        else if (used == PowerupType.SmokeJoint)
        {
            JointTrap.Spawn(dropPos, this);
        }
        else if (used == PowerupType.PenisRocket)
        {
            Vector3 shotDir = aimBack ? -transform.forward : transform.forward;
            Vector3 muzzle = transform.position + shotDir * 3.6f + Vector3.up * 1.25f;
            PenisRocketProjectile.Spawn(muzzle, shotDir, this);
        }
        else if (used == PowerupType.TrafficCone)
        {
            TrafficConeTrap.Spawn(dropPos, this);
        }
        else if (used == PowerupType.Shield)
        {
            shieldTimer = 10.0f;
            mushroomTimer = 0f;
            smokeTimer = 0f;
            hallucinations.Clear();
            EnableShieldVisuals();
        }
        else if (used == PowerupType.OilBarrel)
        {
            OilBarrelTrap.Spawn(dropPos, this);
        }
        else if (used == PowerupType.HomingMissile)
        {
            Vector3 shotDir = aimBack ? -transform.forward : transform.forward;
            Vector3 muzzle = transform.position + shotDir * 3.5f + Vector3.up * 1.35f;
            HomingMissileProjectile.Spawn(muzzle, shotDir, this);
        }
        else if (used == PowerupType.AlienUFO)
        {
            AlienUfoAbduction.StartFor(rc);
        }

        if (rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayImpact(0.4f);
        }
        return true;
    }

    public int ActivateRocketVolley(bool aimBack = false)
    {
        if (heldItem != PowerupType.PenisRocket || heldCharges <= 0) return 0;
        int count = heldCharges;
        heldCharges = 0;
        heldItem = PowerupType.None;
        Vector3 shotDir = aimBack ? -transform.forward : transform.forward;
        Vector3 baseMuzzle = transform.position + shotDir * 3.6f + Vector3.up * 1.25f;
        for (int i = 0; i < count; i++)
        {
            float lat = (i - (count - 1) * 0.5f) * 3.1f;
            PenisRocketProjectile.Spawn(baseMuzzle + transform.right * lat, shotDir, this);
        }
        if (rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayImpact(0.7f);
        }
        return count;
    }

    void EnableShieldVisuals()
    {
        if (shieldMpb == null) shieldMpb = new MaterialPropertyBlock();
        if (!shieldVisualsOn)
        {
            shieldVisualsOn = true;
            shieldRendCache.Clear();
            var model = CarModels.FindDeep(transform, "body") ?? CarModels.FindDeep(transform, "Model");
            if (model != null)
            {
                foreach (var r in model.GetComponentsInChildren<MeshRenderer>(false))
                    if (r != null) shieldRendCache.Add(r);
            }
        }
        if (rainbowTrail == null)
        {
            var trGo = new GameObject("RainbowShieldTrail");
            trGo.transform.SetParent(transform, false);
            trGo.transform.localPosition = new Vector3(0f, 0.72f, -1.9f);
            rainbowTrail = trGo.AddComponent<TrailRenderer>();
            rainbowTrail.time = 0.25f;
            rainbowTrail.startWidth = 1.5f;
            rainbowTrail.endWidth = 0.2f;
            var sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            rainbowTrail.sharedMaterial = new Material(sh);
            var grad = new Gradient();
            grad.SetKeys(
                new[] {
                    new GradientColorKey(new Color(1f, 0.12f, 0.12f), 0f),
                    new GradientColorKey(new Color(1f, 0.75f, 0.08f), 0.25f),
                    new GradientColorKey(new Color(0.15f, 0.96f, 0.25f), 0.50f),
                    new GradientColorKey(new Color(0.12f, 0.72f, 1f), 0.75f),
                    new GradientColorKey(new Color(0.75f, 0.18f, 1f), 1f)
                },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            rainbowTrail.colorGradient = grad;
        }
        rainbowTrail.emitting = true;
    }

    void DisableShieldVisuals()
    {
        if (!shieldVisualsOn) return;
        shieldVisualsOn = false;
        for (int i = 0; i < shieldRendCache.Count; i++)
        {
            var r = shieldRendCache[i];
            if (r != null) r.SetPropertyBlock(null);
        }
        shieldRendCache.Clear();
        if (rainbowTrail != null) rainbowTrail.emitting = false;
    }

    Vector3 FindDropPointBehind()
    {
        Vector3 behind = transform.position - transform.forward * 3.1f + Vector3.up * 1.4f;
        if (Physics.Raycast(behind, Vector3.down, out RaycastHit hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.04f;
        return transform.position - transform.forward * 3.1f;
    }

    public void ApplyMagicMushroom(float duration = 10.0f)
    {
        if (ShieldActive) return;
        mushroomTimer = Mathf.Max(mushroomTimer, duration);
        hallucinations.Clear();
        for (int i = 0; i < 10; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float spd = Random.Range(0.22f, 0.52f);
            hallucinations.Add(new HallucinationItem
            {
                kind = i % 4,
                x = Random.Range(0.10f, 0.90f),
                y = Random.Range(0.12f, 0.88f),
                vx = Mathf.Cos(ang) * spd,
                vy = Mathf.Sin(ang) * spd,
                rot = Random.Range(-35f, 35f),
                vrot = Random.Range(-85f, 85f),
                scale = Random.Range(0.75f, 1.30f),
                phase = Random.Range(0f, 6.28f),
            });
        }
        if (rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayImpact(0.8f);
        }
    }

    public void ApplySmokeJoint(float duration = 10.0f)
    {
        if (ShieldActive) return;
        smokeTimer = Mathf.Max(smokeTimer, duration);
        if (rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlaySplash(0.6f);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (mushroomTimer > 0f)
        {
            mushroomTimer = Mathf.Max(0f, mushroomTimer - dt);
            for (int i = 0; i < hallucinations.Count; i++)
            {
                var h = hallucinations[i];
                h.x += h.vx * dt;
                h.y += h.vy * dt;
                h.rot += h.vrot * dt;
                if (h.x < 0.06f) { h.x = 0.06f; h.vx = Mathf.Abs(h.vx); }
                else if (h.x > 0.94f) { h.x = 0.94f; h.vx = -Mathf.Abs(h.vx); }
                if (h.y < 0.08f) { h.y = 0.08f; h.vy = Mathf.Abs(h.vy); }
                else if (h.y > 0.92f) { h.y = 0.92f; h.vy = -Mathf.Abs(h.vy); }
            }
            if (mushroomTimer <= 0f) hallucinations.Clear();
        }

        if (smokeTimer > 0f)
            smokeTimer = Mathf.Max(0f, smokeTimer - dt);

        if (shieldTimer > 0f)
        {
            shieldTimer = Mathf.Max(0f, shieldTimer - dt);
            if (rainbowTrail != null)
                rainbowTrail.time = Mathf.Clamp(5.0f / Mathf.Max(8f, car != null ? car.SpeedKmh / 3.6f : 12f), 0.05f, 0.55f);
            float hue = Mathf.Repeat(Time.time * 1.6f, 1f);
            Color rb = Color.HSVToRGB(hue, 0.92f, 1.0f);
            if (shieldMpb == null) shieldMpb = new MaterialPropertyBlock();
            shieldMpb.SetColor("_BaseColor", rb);
            shieldMpb.SetColor("_Color", rb);
            for (int i = 0; i < shieldRendCache.Count; i++)
            {
                var r = shieldRendCache[i];
                if (r != null) r.SetPropertyBlock(shieldMpb);
            }
            if (shieldTimer <= 0f) DisableShieldVisuals();
        }

        if (rc != null && rc.isPlayer && car != null && car.controlsEnabled)
        {
            bool pressed = RallyInput.ItemPressedFor(rc.playerIndex, totalHumans);
            bool held = RallyInput.ItemHeldFor(rc.playerIndex, totalHumans);
            bool aimBack = RallyInput.AimBackFor(rc.playerIndex, totalHumans);
            if (heldItem == PowerupType.PenisRocket)
            {
                if (pressed) { holdingRocket = true; itemHoldTimer = 0f; rocketAimBack = aimBack; }
                if (holdingRocket)
                {
                    rocketAimBack = aimBack;
                    if (held)
                    {
                        itemHoldTimer += dt;
                        if (itemHoldTimer >= 2.0f)
                        {
                            holdingRocket = false;
                            ActivateRocketVolley(rocketAimBack);
                        }
                    }
                    else
                    {
                        holdingRocket = false;
                        ActivateHeldItem(rocketAimBack);
                    }
                }
            }
            else
            {
                holdingRocket = false;
                if (pressed) ActivateHeldItem(aimBack);
            }
        }
    }
}
