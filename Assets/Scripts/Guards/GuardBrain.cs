using UnityEngine;
using UnityEngine.AI; // NavMeshAgent, Unity's pathfinding

// The guard's brain, built as a state machine: he is always in exactly one
// state, and each state has clear rules for when he leaves it.
//
//   Patrol      sees player            -> Suspicious
//   Suspicious  sees player for 0.8s   -> Chase
//               loses player           -> Search
//   Chase       loses player           -> Search
//               gets close enough      -> player is caught
//   Search      sees player            -> Chase
//               finds nothing for 3s   -> Patrol
//
// Goes on: Guard (which also needs a Nav Mesh Agent and GuardVision).
public class GuardBrain : MonoBehaviour
{
    // An enum is a fixed list of named options. It's safer than using text or
    // numbers, because a typo won't compile.
    private enum State { Patrol, Suspicious, Chase, Search }

    [SerializeField] private Transform[] waypoints;     // his route, in order
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float chaseSpeed = 4f;     // slower than the player's 5, so you can escape
    [SerializeField] private float spotTime = 0.8f;     // your chance to hide before he chases
    [SerializeField] private float searchTime = 3f;     // how long he looks around
    [SerializeField] private float turnSpeed = 180f;    // degrees per second
    [SerializeField] private float catchDistance = 1.3f; // both capsules are 0.5 wide from the centre, so this is almost touching

    private NavMeshAgent agent;
    private GuardVision vision;
    private Renderer body;
    private State state;       // what he's doing now
    private int currentIndex;  // which waypoint he's heading for
    private float timer;       // time spent on the current state's countdown
    private Vector3 lastSeen;  // where he last saw the player

    // Worked out fresh each time it's read. pathPending is true while a route
    // is still being calculated, when remainingDistance can't be trusted.
    private bool HasArrived => !agent.pathPending && agent.remainingDistance < 0.2f;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        vision = GetComponent<GuardVision>();
        body = GetComponent<Renderer>();
    }

    // Start runs after every object's Awake, so everything is ready to use.
    private void Start()
    {
        // With no route, give a clear message and switch this script off,
        // rather than throwing an error every frame.
        if (waypoints.Length == 0)
        {
            Debug.LogError($"{name} has no waypoints assigned.", this);
            enabled = false;
            return;
        }

        ChangeState(State.Patrol);
    }

    // Each frame: note where the player is, then run the current state only.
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

    // PATROL: walk the route until he sees something.
    private void UpdatePatrol()
    {
        if (vision.CanSeePlayer)
        {
            ChangeState(State.Suspicious);
        }
        else if (HasArrived)
        {
            // % gives the remainder, which wraps back to 0 after the last
            // waypoint. With 3 waypoints: 0, 1, 2, 0, 1, 2...
            currentIndex = (currentIndex + 1) % waypoints.Length;
            agent.SetDestination(waypoints[currentIndex].position);
        }
    }

    // SUSPICIOUS: stand still, turn to the player and count up to a chase.
    private void UpdateSuspicious()
    {
        if (!vision.CanSeePlayer)
        {
            ChangeState(State.Search);
            return; // skip the rest, because he's in a new state now
        }

        FaceLastSeen();

        // Time.deltaTime is how long the last frame took. Adding it up gives
        // real seconds, whatever the frame rate.
        timer += Time.deltaTime;
        if (timer >= spotTime) ChangeState(State.Chase);
    }

    // CHASE: run at the player until he loses or catches them.
    private void UpdateChase()
    {
        if (!vision.CanSeePlayer)
        {
            ChangeState(State.Search);
            return;
        }

        // Update the destination every frame, because the player keeps moving.
        agent.SetDestination(lastSeen);

        Vector3 toPlayer = lastSeen - transform.position;
        toPlayer.y = 0f; // measure along the floor only
        if (toPlayer.magnitude < catchDistance) GameManager.Instance.PlayerCaught();
    }

    // SEARCH: go to where the player was last seen, then spin and look around.
    private void UpdateSearch()
    {
        if (vision.CanSeePlayer)
        {
            // Straight to Chase. He's already alert, so no second warning.
            ChangeState(State.Chase);
        }
        else if (HasArrived)
        {
            // The timer only runs once he gets there, not on the way.
            transform.Rotate(0f, turnSpeed * Time.deltaTime, 0f);
            timer += Time.deltaTime;
            if (timer >= searchTime) ChangeState(State.Patrol);
        }
    }

    // The only place the state ever changes. Anything that should happen once,
    // on entering a state, goes here. Anything that happens every frame goes
    // in the Update methods above.
    private void ChangeState(State next)
    {
        state = next;
        timer = 0f; // every state starts its countdown from zero

        switch (next)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                // currentIndex is remembered, so he picks up where he left off.
                agent.SetDestination(waypoints[currentIndex].position);
                body.material.color = Color.white;
                break;
            case State.Suspicious:
                agent.ResetPath(); // forget the route, so he stops walking
                body.material.color = Color.yellow;
                break;
            case State.Chase:
                agent.speed = chaseSpeed;
                body.material.color = Color.red;
                break;
            case State.Search:
                agent.speed = patrolSpeed;
                agent.SetDestination(lastSeen);
                body.material.color = new Color(1f, 0.5f, 0f); // orange
                break;
        }
    }

    // Turns smoothly towards the player. The agent turns him while he walks,
    // but he's standing still when Suspicious, so we do it ourselves.
    private void FaceLastSeen()
    {
        Vector3 direction = lastSeen - transform.position;
        direction.y = 0f; // stay upright, don't tilt up or down
        if (direction == Vector3.zero) return; // no direction to face

        Quaternion target = Quaternion.LookRotation(direction); // the rotation we want

        // Turn part of the way each frame, never faster than turnSpeed.
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }
}