using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GamePlayUI : MonoBehaviour
{
    [Header("ゲームの参照")]
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] BallKick ballKick;
    [SerializeField] PlayerKickMode player;

    [Header("パワーゲージ")]
    [SerializeField] GameObject powerPanel;
    [SerializeField] Slider powerGauge;

    [Header("操作案内")]
    [SerializeField] GameObject interactionPanel;
    [SerializeField] TMP_Text interactionText;

    [Header("ポーズ")]
    [SerializeField] GameObject pausePanel;

    void LateUpdate()
    {
        if (scoreManager == null || ballKick == null || player == null)
            return;

        bool isPaused = PauseManager.IsPaused;

        bool showPlayUI =
            scoreManager.HasStarted
            && !scoreManager.IsMatchFinished
            && !isPaused;

        pausePanel.SetActive(isPaused);

        UpdatePowerGauge(showPlayUI);
        UpdateInteraction(showPlayUI);
    }

    void UpdatePowerGauge(bool showPlayUI)
    {
        bool showGauge = showPlayUI && ballKick.IsCharging;
        powerPanel.SetActive(showGauge);

        powerGauge.value = showGauge
            ? Mathf.Clamp01(ballKick.ChargeAmount)
            : 0f;
    }

    void UpdateInteraction(bool showPlayUI)
    {
        if (!showPlayUI)
        {
            interactionPanel.SetActive(false);
            return;
        }

        if (player.IsKickReady)
        {
            interactionPanel.SetActive(true);

            interactionText.text =
                "Hold Left Click: Charge\n";
        }
        else if (player.IsNearKickMark())
        {
            interactionPanel.SetActive(true);

            interactionText.text =
                "Press E to prepare a kick";
        }
        else
        {
            interactionPanel.SetActive(false);
        }
    }
}