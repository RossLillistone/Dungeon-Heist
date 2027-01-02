using UnityEngine;

// The guard's eyes. Answers one question: "can I see the player right now?"
// It doesn't decide what to do about it. That's GuardBrain's job.
// Goes on: Guard.
public class GuardVision : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float viewDistance = 5f; // how far he can see, in units
    [SerializeField] private float viewAngle = 90f;   // total width of his view, in degrees
    [SerializeField] private LayerMask obstacleMask;  // which layers block sight (Obstacle)

    // Any script can read this, but only this one can set it.
    public bool CanSeePlayer { get; private set; }

    // Read-only access for other scripts. VisionCone uses the first three, so
    // the cone on the floor always matches what the guard can really see.
    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;
    public LayerMask ObstacleMask => obstacleMask;
    public Vector3 PlayerPosition => player.position;
    public bool HasPlayer => player != null; // false in the main menu

    // A prefab can't store a link to an object in the scene, so each guard looks
    // the player up by tag if nobody has set it.
    private void Awake()
    {
        if (player != null) return;
        GameObject found = GameObject.FindWithTag("Player");
        if (found != null) player = found.transform;
    }

    private void Update()
    {
        CanSeePlayer = CheckVision();
    }

    // All three tests must pass. The cheap ones go first, so the raycast only
    // happens when the player is already close and in front of the guard.
    private bool CheckVision()
    {
        if (player == null) return false; // the main menu has guards but no player

        // Subtracting positions gives an arrow from the guard to the player.
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f; // ignore height, only the floor plan matters
        float distance = toPlayer.magnitude;

        // Test 1: is the player close enough?
        if (distance > viewDistance) return false;

        // Test 2: is the player inside the view angle? It's halved because
        // 90 degrees means 45 to each side of where he's facing.
        if (Vector3.Angle(transform.forward, toPlayer) > viewAngle / 2f) return false;

        // Test 3: is anything in the way? The ray only notices objects on the
        // obstacle layer. A hit means sight is blocked, so "!" flips the result.
        // "normalized" keeps the arrow's direction but makes its length 1.
        return !Physics.Raycast(transform.position, toPlayer.normalized, distance, obstacleMask);
    }

    // Draws helper lines in the editor only. Players never see these.
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;

        // Rotate the forward direction left and right to get the view's edges.
        Vector3 left = Quaternion.Euler(0f, -viewAngle / 2f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, viewAngle / 2f, 0f) * transform.forward;
        Gizmos.DrawRay(transform.position, left * viewDistance);
        Gizmos.DrawRay(transform.position, right * viewDistance);
    }
}
