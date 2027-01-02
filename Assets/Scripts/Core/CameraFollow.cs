using UnityEngine;

// Keeps the camera above the player.
// Goes on: Main Camera.
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 13f, -6f);

    // LateUpdate runs after the player has moved this frame, which stops jitter.
    private void LateUpdate()
    {
        transform.position = target.position + offset;
    }
}
