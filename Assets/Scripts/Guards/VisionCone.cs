using UnityEngine;

// Draws the guard's view on the floor so the player can see it.
// It fires a fan of rays, stops each one at a wall, and joins the ends into a
// flat shape made of thin triangles, like slices of a pizza.
// Goes on: VisionCone, an empty child object of Guard.

// RequireComponent adds these automatically when the script is attached.
// MeshFilter holds the shape, MeshRenderer draws it.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VisionCone : MonoBehaviour
{
    [SerializeField] private int rayCount = 60; // more slices = smoother edges, more work

    // Colours are red, green, blue, alpha. Alpha is how solid it looks.
    [SerializeField] private Color calmColour = new Color(1f, 0.9f, 0.2f, 0.35f);
    [SerializeField] private Color alertColour = new Color(1f, 0.1f, 0.1f, 0.5f);

    private GuardVision vision;
    private Material material;
    private Mesh mesh;
    private Vector3[] vertices; // the corner points of the shape

    private void Awake()
    {
        vision = GetComponentInParent<GuardVision>(); // it's on the Guard above us
        material = GetComponent<MeshRenderer>().material;

        // 60 slices have 61 outer points, plus 1 at the guard: rayCount + 2.
        // Point 0 is never changed, so it stays at the centre (0, 0, 0).
        vertices = new Vector3[rayCount + 2];

        // Each group of 3 numbers says which points make one triangle:
        // the centre, one outer point, and the next outer point.
        // Which points join up never changes, so this is only done once.
        int[] triangles = new int[rayCount * 3];
        for (int i = 0; i < rayCount; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        mesh = new Mesh();
        mesh.vertices = vertices; // must be set before the triangles that use them
        mesh.triangles = triangles;
        GetComponent<MeshFilter>().mesh = mesh;
    }

    // LateUpdate runs after every Update, so the guard has already made this
    // frame's decisions before the cone is drawn.
    private void LateUpdate()
    {
        float startAngle = -vision.ViewAngle / 2f;      // the left edge of his view
        float step = vision.ViewAngle / rayCount;       // the gap between rays

        // "<=" because there is one more outer point than there are slices.
        for (int i = 0; i <= rayCount; i++)
        {
            // Local = relative to the guard. World = its true direction in the
            // room. The mesh needs local, the raycast needs world.
            Vector3 localDir = Quaternion.Euler(0f, startAngle + step * i, 0f) * Vector3.forward;
            Vector3 worldDir = vision.transform.rotation * localDir;
            float distance = vision.ViewDistance;

            // If this ray hits a wall, shorten it to end there.
            // "out" lets Raycast hand back details of what it hit.
            if (Physics.Raycast(vision.transform.position, worldDir, out RaycastHit hit, distance, vision.ObstacleMask))
                distance = hit.distance;

            vertices[i + 1] = localDir * distance; // + 1 skips the centre point
        }

        mesh.vertices = vertices;

        // Bounds are the box Unity uses to decide if the mesh is on screen.
        // If they were out of date, the cone could vanish at the wrong time.
        mesh.RecalculateBounds();

        // "a ? b : c" means: if a is true use b, otherwise use c.
        material.color = vision.CanSeePlayer ? alertColour : calmColour;
    }
}
