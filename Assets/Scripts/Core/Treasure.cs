using UnityEngine;

// The thing you're here to steal.
// Goes on: Treasure (its Box Collider needs Is Trigger ticked).
public class Treasure : MonoBehaviour
{
    // A trigger is a collider you pass through instead of bumping into.
    // Unity calls this once when something enters it, and "other" is the
    // collider that came in.
    private void OnTriggerEnter(Collider other)
    {
        // Ignore everything except the object tagged "Player".
        if (!other.CompareTag("Player")) return;

        GameManager.Instance.CollectTreasure();
        Destroy(gameObject); // remove the treasure from the scene
    }
}
