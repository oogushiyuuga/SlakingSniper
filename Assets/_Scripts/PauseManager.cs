using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// プレイヤーやボールより先に、ポーズ状態を更新する。
[DefaultExecutionOrder(-1000)]
public class PauseManager : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    float previousTimeScale;
    bool previousAudioPause;

    void Awake()
    {
        IsPaused = false;
    }

    void Update()
    {
        if (!PausePressed())
            return;

        if (IsPaused)
            ResumeGame();
        else
            PauseGame();
    }

    void PauseGame()
    {
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;

        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    void ResumeGame()
    {
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        IsPaused = false;
    }

    bool PausePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null
            && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    void OnDisable()
    {
        // ポーズ中にシーンを閉じた場合も、停止状態を残さない。
        if (IsPaused)
            ResumeGame();
    }
}