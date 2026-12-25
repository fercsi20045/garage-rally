using UnityEngine;

// Vízfelület / tó fizikai zónája: ha az autó beleesik az ugratásnál, jelzi a vízszintet,
// csobbanást kelt, mérsékli a tempót, de teljesen vezethető marad kifelé a partra.
public class WaterZone : MonoBehaviour
{
    public float waterSurfaceY;

    void OnTriggerEnter(Collider other)
    {
        var car = other.GetComponentInParent<CarController>();
        if (car == null || car.transform.position.y > waterSurfaceY + 0.35f) return;
        car.MarkInWater(waterSurfaceY, true);
    }

    void OnTriggerStay(Collider other)
    {
        var car = other.GetComponentInParent<CarController>();
        if (car == null || car.transform.position.y > waterSurfaceY + 0.35f) return;
        car.MarkInWater(waterSurfaceY, false);
    }
}
