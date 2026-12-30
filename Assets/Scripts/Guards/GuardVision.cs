using UnityEngine;

public class GuardVision : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float viewDistance = 5f;
    [SerializeField] private float viewAngle = 90f;
    [SerializeField] private LayerMask obstacleMask;

    private Renderer bodyRenderer;
    private Color normalColour;

    public bool CanSeePlayer { get; private set; }
    public float ViewDistance => viewDistance;
    public float ViewAngle => viewAngle;
    public LayerMask ObstacleMask => obstacleMask;

    private void Awake()
    {
        bodyRenderer = GetComponent<Renderer>();
        normalColour = bodyRenderer.material.color;
    }

    private void Update()
    {
        CanSeePlayer = CheckVision();
        bodyRenderer.material.color = CanSeePlayer ? Color.red : normalColour;
    }

    private bool CheckVision()
    {
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;

        if (distance > viewDistance) return false;
        if (Vector3.Angle(transform.forward, toPlayer) > viewAngle / 2f) return false;

        return !Physics.Raycast(transform.position, toPlayer.normalized, distance, obstacleMask);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Vector3 left = Quaternion.Euler(0f, -viewAngle / 2f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, viewAngle / 2f, 0f) * transform.forward;
        Gizmos.DrawRay(transform.position, left * viewDistance);
        Gizmos.DrawRay(transform.position, right * viewDistance);
    }
}