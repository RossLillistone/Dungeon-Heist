using UnityEngine;

// Opens the level's locked door once you're carrying it.
// Goes on: Key (its collider needs Is Trigger ticked).
public class KeyPickup : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        GameManager.Instance.CollectKey();
        Sound.Play("Key");
        Destroy(gameObject);
    }
}
