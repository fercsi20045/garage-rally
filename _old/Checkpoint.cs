using UnityEngine;

// Ellenőrzőpont / célvonal. A 0. ellenőrzőpont a rajt-cél vonal.
[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [HideInInspector] public RaceManager manager;

    void OnTriggerEnter(Collider other)
    {
        if (manager) manager.OnCheckpoint(this, other);
    }
}
