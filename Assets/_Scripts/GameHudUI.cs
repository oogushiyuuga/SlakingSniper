using TMPro;
using UnityEngine;

public class GameHudUI : MonoBehaviour
{
    [Header("ゲームの参照")]
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] BallKick ballKick;

    [Header("表示するUI")]
    [SerializeField] GameObject hudPanel;
    [SerializeField] TMP_Text roundText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text cansText;
    [SerializeField] TMP_Text ballsText;
    [SerializeField] TMP_Text timeText;

    void LateUpdate()
    {
        if (scoreManager == null || ballKick == null)
            return;

        bool showHud =
            scoreManager.HasStarted
            && !scoreManager.IsMatchFinished;

        hudPanel.SetActive(showHud);

        if (!showHud)
            return;

        roundText.text =
            $"ROUND {scoreManager.CurrentRound}/{scoreManager.TotalRounds}";

        scoreText.text =
            $"SCORE {scoreManager.CurrentScore}";

        cansText.text =
            $"CANS {scoreManager.CansDown}/{scoreManager.ActiveCanCount}";

        ballsText.text =
            $"BALLS {ballKick.BallsRemaining}";

        timeText.text =
            $"{scoreManager.SecondsRemaining}";
    }
}