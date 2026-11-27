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

    void OnGUI()
    {
        if (!IsPaused)
            return;

        int previousDepth = GUI.depth;
        Color previousColor = GUI.color;

        // 既存のUIより手前に描く。
        GUI.depth = -1000;

        GUI.color = new Color(0f, 0f, 0f, 0.8f);
        GUI.DrawTexture(
            new Rect(0f, 0f, Screen.width, Screen.height),
            Texture2D.whiteTexture);

        GUI.color = Color.white;

        GameHud.CenteredBox(
            Screen.height / 2f - 130f,
            600f,
            260f,
            "PAUSED\n\n" +
            "WASD: Move\n" +
            "E near the kick mark: Get ready / Leave\n" +
            "Mouse: Aim\n" +
            "Hold Left Click: Charge / Release: Kick\n\n" +
            "Press Esc to resume",
            24);

        GUI.color = previousColor;
        GUI.depth = previousDepth;
    }
}