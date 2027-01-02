using UnityEngine;

// Loose stones. Walking over them is loud and brings nearby guards to look.
// Sneaking over them is silent.
// Goes on: Rubble (its collider needs Is Trigger ticked).
public class RubbleFloor : MonoBehaviour
{
    [SerializeField] private float noiseRadius = 9f;
    [SerializeField] private float timeBetweenNoises = 0.45f;

    // Shared by all rubble, so two patches side by side don't double the noise.
    private static float nextNoiseTime;

    private void Awake() => nextNoiseTime = 0f; // level time starts again at 0

    // Called over and over while something is inside the trigger.
    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player") || Time.timeSinceLevelLoad < nextNoiseTime) return;
        if (!other.GetComponent<PlayerMovement>().IsLoud) return;

        nextNoiseTime = Time.timeSinceLevelLoad + timeBetweenNoises;
        Sound.Play("Rubble", 0.8f, 0.1f);
        Noise.Make(other.transform.position, noiseRadius);
    }
}
