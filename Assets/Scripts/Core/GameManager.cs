using TMPro; // TextMeshPro, Unity's text system
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; // for reloading the scene

// The referee. Tracks the treasure, decides when you've won or lost, shows
// messages and restarts the game.
// Goes on: GameManager, an empty object. There should be one per scene.
public class GameManager : MonoBehaviour
{
    // "static" means it belongs to the class, not to one object, so any script
    // can write GameManager.Instance without needing a link to it.
    // This is called the singleton pattern.
    public static GameManager Instance { get; private set; }

    [SerializeField] private TMP_Text messageText; // the text at the top of the screen

    private bool hasTreasure;
    private bool gameOver;

    private void Awake()
    {
        Instance = this;

        // Time stays frozen when a scene reloads, so start it again here.
        Time.timeScale = 1f;
        messageText.text = "Steal the treasure";
    }

    private void Update()
    {
        // Update still runs while time is frozen, so R works on the end screen.
        // wasPressedThisFrame is true once per press, not while it's held.
        if (gameOver && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Called by Treasure.
    public void CollectTreasure()
    {
        hasTreasure = true;
        messageText.text = "Get to the exit!";
    }

    // Called by ExitZone. Does nothing until you have the treasure.
    public void ReachExit()
    {
        if (hasTreasure) EndGame("You escaped! Press R to play again");
    }

    // Called by GuardBrain. "=>" is short for a method with a single line.
    public void PlayerCaught() => EndGame("Caught! Press R to retry");

    // Winning and losing both end here, so the shared steps are written once.
    private void EndGame(string message)
    {
        // The guard can report a catch on many frames. Only the first counts.
        if (gameOver) return;

        gameOver = true;
        messageText.text = message;
        Time.timeScale = 0f; // freezes movement and timers
    }
}