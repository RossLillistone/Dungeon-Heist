using UnityEngine;

// Turns and bobs something so it's easy to spot as a pickup.
// Goes on: the model inside Treasure and Key.
public class Spin : MonoBehaviour
{
    [SerializeField] private float turnSpeed = 60f;
    [SerializeField] private float bobHeight = 0.1f;

    private Vector3 start;

    private void Awake() => start = transform.localPosition;

    private void Update()
    {
        transform.Rotate(0f, turnSpeed * Time.deltaTime, 0f, Space.World);
        transform.localPosition = start + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
    }
}
