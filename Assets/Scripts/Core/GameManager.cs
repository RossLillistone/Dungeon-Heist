using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private TMP_Text messageText;

    private bool hasTreasure;
    private bool gameOver;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        messageText.text = "Steal the treasure";
    }

    private void Update()
    {
        if (gameOver && Keyboard.current.rKey.wasPressedThisFrame)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void CollectTreasure()
    {
        hasTreasure = true;
        messageText.text = "Get to the exit!";
    }

    public void ReachExit()
    {
        if (hasTreasure) EndGame("You escaped! Press R to play again");
    }

    public void PlayerCaught() => EndGame("Caught! Press R to retry");

    private void EndGame(string message)
    {
        if (gameOver) return;
        gameOver = true;
        messageText.text = message;
        Time.timeScale = 0f;
    }
}