using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

// Plays the studio splash, then opens the main menu. Any key skips it.
// The video is in StreamingAssets because browser builds can only play it from there.
// Goes on: the Main Camera in the Splash scene.
public class SplashScreen : MonoBehaviour
{
    [SerializeField] private string fileName = "Splash.mp4";
    [SerializeField] private float giveUpAfter = 9f; // so a broken video can never trap the player

    private bool leaving;

    private void Start()
    {
        VideoPlayer video = GetComponent<VideoPlayer>();
        video.url = Path.Combine(Application.streamingAssetsPath, fileName);

        // These run our method when the video ends, or if it can't be played.
        video.loopPointReached += _ => OpenMenu();
        video.errorReceived += (_, _) => OpenMenu();

        video.SetDirectAudioVolume(0, Sound.Volume);
        video.Play();
    }

    private void Update()
    {
        bool skip = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                 || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                 || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        if (skip || Time.timeSinceLevelLoad > giveUpAfter) OpenMenu();
    }

    private void OpenMenu()
    {
        if (leaving) return;
        leaving = true;
        SceneLoader.Load("MainMenu");
    }
}
