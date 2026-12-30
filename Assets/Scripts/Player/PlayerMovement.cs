using UnityEngine;
using UnityEngine.InputSystem; // Unity's newer input package

// Moves the player around the floor with WASD.
// Goes on: Player (which also needs a Character Controller).
public class PlayerMovement : MonoBehaviour
{
    // [SerializeField] shows a private field in the Inspector, so it can be
    // tuned there without other scripts being able to change it.
    [SerializeField] private float speed = 5f;

    private CharacterController controller; // moves the capsule and stops it at walls
    private InputAction moveAction;         // the "Move" action: WASD, arrows or a gamepad stick

    // Awake runs once, before the first frame. It's the place to look things
    // up and store them, so we don't search for them again every frame.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        moveAction = InputSystem.actions.FindAction("Move");
    }

    // Update runs once per frame.
    private void Update()
    {
        // Input is 2D: x is left/right (A/D), y is up/down (S/W).
        Vector2 input = moveAction.ReadValue<Vector2>();

        // The floor lies on X and Z, so the input's y becomes the world's z.
        // The middle value is height, and there's no jumping, so it stays 0.
        Vector3 direction = new Vector3(input.x, 0f, input.y);

        // SimpleMove takes a speed in units per second and handles gravity and
        // frame rate itself, so we don't multiply by Time.deltaTime here.
        controller.SimpleMove(direction * speed);
    }
}