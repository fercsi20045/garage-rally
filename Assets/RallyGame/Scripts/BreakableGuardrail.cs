using UnityEngine;

// Kitörhető szalagkorlát-elem a pálya szélén.
// Ha egy autó nekimegy, a korlát darabokra törve elrepül, fémes csattanás hallatszik,
// az autó pedig érezhetően lelassul az ütközéstől.
public class BreakableGuardrail : MonoBehaviour
{
    public float slowFactor = 0.62f;      // ennyi marad az autó sebességéből kitöréskor
    public float removeAfter = 3.5f;

    bool broken;
    Vector3 vel;
    Vector3 spin;
    float groundY;
    float life;
    Collider col;

    void Awake()
    {
        col = GetComponent<Collider>();
        groundY = transform.position.y - 0.4f;
    }

    void OnTriggerEnter(Collider other)
    {
        if (broken) return;
        var car = other.GetComponentInParent<CarController>();
        if (car == null) return;
        var crb = car.GetComponent<Rigidbody>();
        if (crb == null) return;

        broken = true;
        if (col != null) col.enabled = false;

        Vector3 carVel = crb.linearVelocity;
        float speed = carVel.magnitude;

        // Sebességcsökkentés ütközés erejéhez mérten (nagy tempónál jobban megfog, de nem ragaszt le 0-ra)
        float k = speed > 6f ? slowFactor : Mathf.Lerp(0.84f, slowFactor, speed / 6f);
        crb.linearVelocity = new Vector3(carVel.x * k, carVel.y * 0.85f, carVel.z * k);

        // 140 km/h-nál 10 HP sebzés, felfelé arányosan növekedve, legfeljebb 90 HP!
        float kmh = Mathf.Max(speed * 3.6f, car.SpeedKmh);
        if (kmh >= 140f)
        {
            float dmg = Mathf.Clamp((kmh / 140f) * 10f, 10f, 90f);
            car.TakeDamageDirect(dmg, transform.position);
        }

        // Kifelé és felfelé repülő korlát animáció
        Vector3 dir = speed > 1f ? carVel.normalized : transform.forward;
        vel = dir * Mathf.Clamp(speed * 0.55f, 5f, 16f) + transform.right * Random.Range(-3.5f, 3.5f) + Vector3.up * Random.Range(3.2f, 5.5f);
        spin = new Vector3(Random.Range(-180f, 180f), Random.Range(-260f, 260f), Random.Range(-200f, 200f));
        life = removeAfter;

        var aud = FindAnyObjectByType<RallyAudio>();
        if (aud != null) aud.PlayImpact(Mathf.Clamp(speed / 20f, 0.35f, 1.0f));
    }

    void Update()
    {
        if (!broken) return;
        float dt = Time.deltaTime;
        life -= dt;
        if (life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        vel.y -= 18f * dt;
        transform.position += vel * dt;
        transform.Rotate(spin * dt, Space.Self);

        if (transform.position.y < groundY && vel.y < 0f)
        {
            Vector3 p = transform.position;
            p.y = groundY;
            transform.position = p;
            vel.y = -vel.y * 0.32f;
            vel.x *= 0.65f;
            vel.z *= 0.65f;
            spin *= 0.55f;
        }
    }
}
