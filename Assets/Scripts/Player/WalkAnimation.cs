using UnityEngine;

// Swings a character's arms and legs while it moves, and makes it breathe while
// it stands still. It works for anyone whose model has parts with these names,
// so the thief and the guards share it and nobody needs a rig.
// Goes on: the model inside Player and Guard.
public class WalkAnimation : MonoBehaviour
{
    [SerializeField] private float strideLength = 1.6f; // distance covered by one full left-right cycle
    [SerializeField] private float legSwing = 38f;      // degrees
    [SerializeField] private float armSwing = 26f;
    [SerializeField] private bool footsteps;            // only the player makes step sounds

    private Transform legL, legR, armL, armR, body, head;
    private Vector3 bodyStart, headStart, lastPosition;
    private float cycle;    // how far through the current stride we are, 0 to 1
    private float strength; // 0 standing still, 1 walking

    private void Awake()
    {
        legL = transform.Find("LegL");
        legR = transform.Find("LegR");
        armL = transform.Find("ArmL");
        armR = transform.Find("ArmR");
        body = transform.Find("Body");
        head = transform.Find("Head");
        bodyStart = body.localPosition;
        headStart = head.localPosition;
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (Time.deltaTime == 0f) return; // paused

        // Measure real movement instead of asking other scripts for a speed.
        Vector3 moved = transform.position - lastPosition;
        moved.y = 0f;
        lastPosition = transform.position;

        float before = cycle;
        cycle = Mathf.Repeat(cycle + moved.magnitude / strideLength, 1f);
        bool walking = moved.magnitude / Time.deltaTime > 0.3f;
        strength = Mathf.MoveTowards(strength, walking ? 1f : 0f, Time.deltaTime * 8f);

        float swing = Mathf.Sin(cycle * Mathf.PI * 2f) * strength;
        legL.localRotation = Quaternion.Euler(swing * legSwing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-swing * legSwing, 0f, 0f);
        armL.localRotation = Quaternion.Euler(-swing * armSwing, 0f, 0f);
        armR.localRotation = Quaternion.Euler(swing * armSwing, 0f, 0f);

        float bob = Mathf.Abs(swing) * 0.05f + Mathf.Sin(Time.time * 2.5f) * 0.012f;
        body.localPosition = bodyStart + Vector3.up * bob;
        head.localPosition = headStart + Vector3.up * bob * 1.4f;

        // A foot lands twice per stride: at the halfway point and at the end.
        bool footLanded = before < 0.5f != cycle < 0.5f;
        if (footsteps && walking && footLanded) Sound.Play("Footstep", 0.35f, 0.12f);
    }
}
