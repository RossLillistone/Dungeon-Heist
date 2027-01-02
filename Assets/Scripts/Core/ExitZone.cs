using UnityEngine;

// The way out.
// Goes on: Exit (its Box Collider needs Is Trigger ticked).
public class ExitZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // This only reports that the player is here. GameManager checks for the
        // treasure, so the rules for winning all live in one place.
        if (other.CompareTag("Player")) GameManager.Instance.ReachExit();
    }
}
