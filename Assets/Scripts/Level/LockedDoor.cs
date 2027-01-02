using UnityEngine;
using UnityEngine.AI;

// Blocks the way until the player arrives with the key, then sinks into the floor.
// Goes on: LockedDoor. Its trigger is bigger than the door, so it opens as you
// walk up to it.
public class LockedDoor : MonoBehaviour
{
    [SerializeField] private Transform door;           // the part that moves
    [SerializeField] private Collider blocker;         // stops the player, and blocks sight
    [SerializeField] private NavMeshObstacle obstacle; // stops the guards walking through
    [SerializeField] private float openSpeed = 1.3f;

    private bool open;

    private void OnTriggerEnter(Collider other)
    {
        if (open || !other.CompareTag("Player") || !GameManager.Instance.HasKey) return;

        open = true;
        blocker.enabled = false;
        obstacle.enabled = false;
        Sound.Play("Door");
        GameManager.Instance.DoorOpened();
    }

    private void Update()
    {
        if (open) door.localPosition = Vector3.MoveTowards(door.localPosition, Vector3.down * 1.75f, openSpeed * Time.deltaTime);
    }
}
