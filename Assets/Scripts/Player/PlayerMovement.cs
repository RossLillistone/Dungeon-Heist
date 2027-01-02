using UnityEngine;
using UnityEngine.InputSystem; // Unity's newer input package

// Moves the player around the floor with WASD. Hold Shift to sneak, which is
// slower but makes no sound on rubble.
// Goes on: Player (which also needs a Character Controller).
public class PlayerMovement : MonoBehaviour
{
    // [SerializeField] shows a private field in the Inspector, so it can be
    // tuned there without other scripts being able to change it.
    [SerializeField] private float speed = 5f;
    [SerializeField] private float sneakSpeed = 2.5f;
    [SerializeField] private float turnSpeed = 720f; // degrees per second
    [SerializeField] private Transform model;        // the visible character, turned to face where we're going

    private CharacterController controller; // moves the capsule and stops it at walls
    private InputAction moveAction;         // the "Move" action: WASD, arrows or a gamepad stick
    private InputAction sneakAction;

    // RubbleFloor reads this to decide whether a step is loud.
    public bool IsLoud { get; private set; }

    // Awake runs once, before the first frame. It's the place to look things
    // up and store them, so we don't search for them again every frame.
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        moveAction = InputSystem.actions.FindAction("Move");

        // Unity's template calls this action "Sprint", and it's already set to
        // Left Shift. This game uses the same key to slow down instead.
        sneakAction = InputSystem.actions.FindAction("Sprint");
    }

    // Update runs once per frame.
    private void Update()
    {
        // Input is 2D: x is left/right (A/D), y is up/down (S/W).
        Vector2 input = moveAction.ReadValue<Vector2>();
        bool sneaking = sneakAction.IsPressed();

        // The floor lies on X and Z, so the input's y becomes the world's z.
        // The middle value is height, and there's no jumping, so it stays 0.
        Vector3 direction = new Vector3(input.x, 0f, input.y);
        bool moving = direction.sqrMagnitude > 0.01f;
        IsLoud = moving && !sneaking;

        // SimpleMove takes a speed in units per second and handles gravity and
        // frame rate itself, so we don't multiply by Time.deltaTime here.
        controller.SimpleMove(direction * (sneaking ? sneakSpeed : speed));

        if (moving && model != null)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            model.rotation = Quaternion.RotateTowards(model.rotation, target, turnSpeed * Time.deltaTime);
        }
    }
}
