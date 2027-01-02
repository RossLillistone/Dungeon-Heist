using TMPro; // TextMeshPro, Unity's text system
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The referee. Tracks the key and the treasure, decides when you've won or
// lost, and runs the pause and end screens.
// Goes on: the HUD prefab. There should be one per scene.
public class GameManager : MonoBehaviour
{
    // "static" means it belongs to the class, not to one object, so any script
    // can write GameManager.Instance without needing a link to it.
    // This is called the singleton pattern.
    public static GameManager Instance { get; private set; }

    [SerializeField] private TMP_Text messageText; // the objective, at the top of the screen
    [SerializeField] private TMP_Text hintText;    // the level's tip, at the bottom

    [Header("Level")]
    [SerializeField] private string levelName;
    [SerializeField] private string levelHint;

    [Header("Panels (empty in TestRoom)")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitle;
    [SerializeField] private TMP_Text endDetail;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button retryButton;

    public bool HasKey { get; private set; }

    private bool hasTreasure;
    private bool gameOver;

    private void Awake()
    {
        Instance = this;

        // Time stays frozen when a scene reloads, so start it again here.
        Time.timeScale = 1f;
    }

    private void Start()
    {
        bool hasLockedDoor = FindAnyObjectByType<LockedDoor>() != null;
        messageText.text = hasLockedDoor ? "Find the key" : "Steal the treasure";
        if (hintText != null) hintText.text = $"<font=\"GrenzeGotisch-SemiBold SDF\"><size=150%>{levelName}</size></font>\n{levelHint}";
        Sound.PlayMusic("Ambience", 0.5f);
    }

    private void Update()
    {
        // Update still runs while time is frozen, so these work on every screen.
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        if (gameOver)
        {
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) Restart();
            return;
        }

        bool pausePressed = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                         || (gamepad != null && gamepad.startButton.wasPressedThisFrame);
        if (pausePressed && pausePanel != null) SetPaused(!pausePanel.activeSelf);
    }

    // Called by KeyPickup.
    public void CollectKey()
    {
        HasKey = true;
        messageText.text = "Open the vault";
    }

    // Called by LockedDoor.
    public void DoorOpened() => messageText.text = "Steal the treasure";

    // Called by Treasure.
    public void CollectTreasure()
    {
        hasTreasure = true;
        messageText.text = "Get back to the exit!";
        if (hintText != null) hintText.text = "";
        Sound.Play("Treasure");
    }

    // Called by ExitZone. Does nothing until you have the treasure.
    public void ReachExit()
    {
        if (!hasTreasure || gameOver) return;

        int level = LevelProgress.CurrentLevel;
        float time = Time.timeSinceLevelLoad;
        string detail = "Time " + LevelProgress.FormatTime(time);
        if (level > 0)
        {
            bool isBest = LevelProgress.Complete(level, time);
            detail += isBest ? "   New best!" : "   Best " + LevelProgress.FormatTime(LevelProgress.BestTime(level));
        }

        Sound.Play("Win");
        EndGame(level == LevelProgress.LevelCount ? "The crown is yours" : "You escaped", detail, true);
    }

    // Called by GuardBrain.
    public void PlayerCaught()
    {
        // The guard can report a catch on many frames. Only the first counts.
        if (gameOver) return;
        Sound.Play("Caught");
        EndGame("Caught!", "Press R to try again", false);
    }

    // Winning and losing both end here, so the shared steps are written once.
    private void EndGame(string title, string detail, bool escaped)
    {
        gameOver = true;
        Time.timeScale = 0f; // freezes movement and timers

        // TestRoom has no end panel, so it uses the message at the top.
        if (endPanel == null)
        {
            messageText.text = title + " Press R to restart";
            return;
        }

        messageText.text = "";
        if (hintText != null) hintText.text = "";
        endTitle.text = title;
        endDetail.text = detail;
        nextButton.gameObject.SetActive(escaped);
        endPanel.SetActive(true);

        // Selecting a button lets you use the keyboard or a gamepad.
        (escaped ? nextButton : retryButton).Select();
    }

    private void SetPaused(bool paused)
    {
        pausePanel.SetActive(paused);
        Time.timeScale = paused ? 0f : 1f;
        if (paused) pausePanel.GetComponentInChildren<Button>().Select();
    }

    // The buttons on the pause and end screens call these.
    public void Resume() => SetPaused(false);
    public void Restart() => SceneLoader.Load(SceneManager.GetActiveScene().name);
    public void QuitToMenu() => SceneLoader.Load("MainMenu");

    public void NextLevel()
    {
        int next = LevelProgress.CurrentLevel + 1;
        if (next <= LevelProgress.LevelCount)
        {
            SceneLoader.Load(LevelProgress.SceneName(next));
            return;
        }

        // That was the last one, so finish on the credits.
        MainMenu.OpenCreditsNext = true;
        SceneLoader.Load("MainMenu");
    }
}
