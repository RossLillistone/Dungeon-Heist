using TMPro;
using UnityEngine;

// Shows "?" or "!" over a guard's head, so his mood can be read without relying
// on colour alone.
// Goes on: the text object above the Guard.
public class GuardAlertIcon : MonoBehaviour
{
    private GuardBrain brain;
    private TMP_Text label;
    private GuardBrain.State shown;
    private float popTime; // counts down after a change, to make the icon pop

    private void Awake()
    {
        brain = GetComponentInParent<GuardBrain>();
        label = GetComponent<TMP_Text>();
        label.text = "";
    }

    private void LateUpdate()
    {
        if (brain.CurrentState != shown)
        {
            shown = brain.CurrentState;
            popTime = 0.25f;
            label.text = shown == GuardBrain.State.Patrol ? "" : shown == GuardBrain.State.Chase ? "!" : "?";
            label.color = shown == GuardBrain.State.Chase ? new Color(1f, 0.25f, 0.2f) : new Color(1f, 0.85f, 0.3f);
        }

        popTime = Mathf.Max(0f, popTime - Time.deltaTime);
        transform.localScale = Vector3.one * (1f + popTime * 3f);

        // Face the same way as the camera, or the text would turn with the guard.
        transform.rotation = Camera.main.transform.rotation;
    }
}
