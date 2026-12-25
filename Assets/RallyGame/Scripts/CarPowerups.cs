using System.Collections.Generic;
using UnityEngine;

public enum PowerupType
{
    None = 0,
    TurboBoost = 1,
    MagicMushroom = 2,
    SmokeJoint = 3
}

// Autónkénti fegyver / tárgy készlet és 10 másodperces aktív hatáskövetés (Varázsgomba / Füstös cigi).
[RequireComponent(typeof(RaceCar), typeof(CarController))]
public class CarPowerups : MonoBehaviour
{
    public PowerupType heldItem = PowerupType.None;
    public float mushroomTimer;
    public float smokeTimer;

    public class HallucinationItem
    {
        public int kind;
        public float x, y, vx, vy, rot, vrot, scale, phase;
    }

    public readonly List<HallucinationItem> hallucinations = new List<HallucinationItem>();

    RaceCar rc;
    CarController car;
    int totalHumans = 1;

    public bool MushroomActive => mushroomTimer > 0f;
    public bool SmokeActive => smokeTimer > 0f;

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
            case PowerupType.TurboBoost: return "SZUPER GYORSÍTÓ";
            case PowerupType.MagicMushroom: return "VARÁZSGOMBA";
            case PowerupType.SmokeJoint: return "FÜSTÖS CIGI";
            default: return "";
        }
    }

    public void GrantItem(PowerupType item)
    {
        heldItem = item;
    }

    public bool ActivateHeldItem()
    {
        if (heldItem == PowerupType.None) return false;
        PowerupType used = heldItem;
        heldItem = PowerupType.None;

        Vector3 dropPos = FindDropPointBehind();
        if (used == PowerupType.TurboBoost)
        {
            car.GrantSuperBoost(3.0f);
        }
        else if (used == PowerupType.MagicMushroom)
        {
            MushroomTrap.Spawn(dropPos, this);
        }
        else if (used == PowerupType.SmokeJoint)
        {
            JointTrap.Spawn(dropPos, this);
        }

        if (rc.isPlayer)
        {
            var aud = FindAnyObjectByType<RallyAudio>();
            if (aud != null) aud.PlayImpact(0.4f);
        }
        return true;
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

        if (rc != null && rc.isPlayer && car != null && car.controlsEnabled)
        {
            if (RallyInput.ItemPressedFor(rc.playerIndex, totalHumans))
                ActivateHeldItem();
        }
    }
}
