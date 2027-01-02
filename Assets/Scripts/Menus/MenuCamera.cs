using UnityEngine;

// Drifts the menu camera gently from side to side, so the title screen isn't still.
// Goes on: the Main Camera in the MainMenu scene.
public class MenuCamera : MonoBehaviour
{
    [SerializeField] private float distance = 1.2f;
    [SerializeField] private float speed = 0.25f;

    private Vector3 start;

    private void Awake() => start = transform.position;

    private void Update()
    {
        transform.position = start + transform.right * (Mathf.Sin(Time.time * speed) * distance);
    }
}
