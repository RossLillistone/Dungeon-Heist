using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VisionCone : MonoBehaviour
{
    [SerializeField] private int rayCount = 60;
    [SerializeField] private Color calmColour = new Color(1f, 0.9f, 0.2f, 0.35f);
    [SerializeField] private Color alertColour = new Color(1f, 0.1f, 0.1f, 0.5f);

    private GuardVision vision;
    private Material material;
    private Mesh mesh;
    private Vector3[] vertices;

    private void Awake()
    {
        vision = GetComponentInParent<GuardVision>();
        material = GetComponent<MeshRenderer>().material;
        vertices = new Vector3[rayCount + 2];

        int[] triangles = new int[rayCount * 3];
        for (int i = 0; i < rayCount; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        GetComponent<MeshFilter>().mesh = mesh;
    }

    private void LateUpdate()
    {
        float startAngle = -vision.ViewAngle / 2f;
        float step = vision.ViewAngle / rayCount;

        for (int i = 0; i <= rayCount; i++)
        {
            Vector3 localDir = Quaternion.Euler(0f, startAngle + step * i, 0f) * Vector3.forward;
            Vector3 worldDir = vision.transform.rotation * localDir;
            float distance = vision.ViewDistance;

            if (Physics.Raycast(vision.transform.position, worldDir, out RaycastHit hit, distance, vision.ObstacleMask))
                distance = hit.distance;

            vertices[i + 1] = localDir * distance;
        }

        mesh.vertices = vertices;
        mesh.RecalculateBounds();
        material.color = vision.CanSeePlayer ? alertColour : calmColour;
    }
}