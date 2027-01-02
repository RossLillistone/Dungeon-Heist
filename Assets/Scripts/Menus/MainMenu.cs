using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Runs the title screen and its pages: levels, options and credits.
// Goes on: the Canvas in the MainMenu scene.
public class MainMenu : MonoBehaviour
{
    // Set after the last level, so the menu opens on the credits.
    public static bool OpenCreditsNext;

    [SerializeField] private GameObject titlePage;
    [SerializeField] private GameObject levelsPage;
    [SerializeField] private GameObject optionsPage;
    [SerializeField] private GameObject creditsPage;
    [SerializeField] private TMP_Text playLabel;
    [SerializeField] private Button[] levelButtons;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private GameObject quitButton;

    private void Start()
    {
        Time.timeScale = 1f; // it's still frozen if we came from the pause menu
        Sound.PlayMusic("Ambience", 0.5f);

        playLabel.text = LevelProgress.Unlocked > 1 ? "Continue" : "Play";

        for (int i = 0; i < levelButtons.Length; i++)
        {
            int level = i + 1; // a copy for the button to keep, because i goes on changing
            levelButtons[i].interactable = level <= LevelProgress.Unlocked;
            levelButtons[i].onClick.AddListener(() => LoadLevel(level));

            float best = LevelProgress.BestTime(level);
            if (best > 0f) levelButtons[i].GetComponentInChildren<TMP_Text>().text += $"  <size=60%><alpha=#99>{LevelProgress.FormatTime(best)}";
        }

        volumeSlider.value = Sound.Volume;
        volumeSlider.onValueChanged.AddListener(value => Sound.Volume = value);

        // There's nothing to quit to in a browser.
        quitButton.SetActive(Application.platform != RuntimePlatform.WebGLPlayer);

        ShowPage(OpenCreditsNext ? creditsPage : titlePage);
        OpenCreditsNext = false;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !titlePage.activeSelf)
            ShowPage(titlePage);
    }

    // The menu buttons call everything below.
    public void Play() => LoadLevel(LevelProgress.Unlocked);

    public void ShowPage(GameObject page)
    {
        titlePage.SetActive(page == titlePage);
        levelsPage.SetActive(page == levelsPage);
        optionsPage.SetActive(page == optionsPage);
        creditsPage.SetActive(page == creditsPage);
        page.GetComponentInChildren<Button>().Select();
    }

    public void ClickSound() => Sound.Play("Click", 0.6f);

    public void Quit() => Application.Quit();

    private void LoadLevel(int level) => SceneLoader.Load(LevelProgress.SceneName(level));
}
