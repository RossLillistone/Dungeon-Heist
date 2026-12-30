using UnityEngine;
using UnityEngine.AI;

public class GuardBrain : MonoBehaviour
{
    private enum State { Patrol, Suspicious, Chase, Search }

    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;
    [SerializeField] private float spotTime = 0.8f;
    [SerializeField] private float searchTime = 3f;
    [SerializeField] private float turnSpeed = 180f;
    [SerializeField] private float catchDistance = 1.3f;

    private NavMeshAgent agent;
    private GuardVision vision;
    private Renderer body;
    private State state;
    private int currentIndex;
    private float timer;
    private Vector3 lastSeen;

    private bool HasArrived => !agent.pathPending && agent.remainingDistance < 0.2f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<GuardVision>();
        body = GetComponent<Renderer>();
    }

    private void Start()
    {
        if (waypoints.Length == 0)
        {
            Debug.LogError($"{name} has no waypoints assigned.", this);
            enabled = false;
            return;
        }

        ChangeState(State.Patrol);
    }

    private void Update()
    {
        if (vision.CanSeePlayer) lastSeen = vision.PlayerPosition;

        switch (state)
        {
            case State.Patrol: UpdatePatrol(); break;
            case State.Suspicious: UpdateSuspicious(); break;
            case State.Chase: UpdateChase(); break;
            case State.Search: UpdateSearch(); break;
        }
    }

    private void UpdatePatrol()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(State.Suspicious);
        }
        else if (HasArrived)
        {
            currentIndex = (currentIndex + 1) % waypoints.Length;
            agent.SetDestination(waypoints[currentIndex].position);
        }
    }

    private void UpdateSuspicious()
    {
        if (!vision.CanSeePlayer)
        {
            ChangeState(State.Search);
            return;
        }

        FaceLastSeen();
        timer += Time.deltaTime;
        if (timer >= spotTime) ChangeState(State.Chase);
    }

    private void UpdateChase()
    {
        if (!vision.CanSeePlayer)
        {
            ChangeState(State.Search);
            return;
        }

        agent.SetDestination(lastSeen);

        Vector3 toPlayer = lastSeen - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.magnitude < catchDistance) GameManager.Instance.PlayerCaught();
    }

    private void UpdateSearch()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(State.Chase);
        }
        else if (HasArrived)
        {
            transform.Rotate(0f, turnSpeed * Time.deltaTime, 0f);
            timer += Time.deltaTime;
            if (timer >= searchTime) ChangeState(State.Patrol);
        }
    }

    private void ChangeState(State next)
    {
        state = next;
        timer = 0f;

        switch (next)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                agent.SetDestination(waypoints[currentIndex].position);
                body.material.color = Color.white;
                break;
            case State.Suspicious:
                agent.ResetPath();
                body.material.color = Color.yellow;
                break;
            case State.Chase:
                agent.speed = chaseSpeed;
                body.material.color = Color.red;
                break;
            case State.Search:
                agent.speed = patrolSpeed;
                agent.SetDestination(lastSeen);
                body.material.color = new Color(1f, 0.5f, 0f);
                break;
        }
    }

    private void FaceLastSeen()
    {
        Vector3 direction = lastSeen - transform.position;
        direction.y = 0f;
        if (direction == Vector3.zero) return;

        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }
}