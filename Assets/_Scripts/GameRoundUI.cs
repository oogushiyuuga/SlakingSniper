using TMPro;
using UnityEngine;

public class GameRoundUI : MonoBehaviour
{
    [Header("ゲームの参照")]
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] BallKick ballKick;

    [Header("カウントダウン")]
    [SerializeField] GameObject countdownPanel;
    [SerializeField] TMP_Text countdownText;

    [Header("パーフェクト")]
    [SerializeField] GameObject perfectPanel;
    [SerializeField] TMP_Text perfectText;

    [Header("集計中")]
    [SerializeField] GameObject checkingPanel;

    void LateUpdate()
    {
        if (scoreManager == null || ballKick == null)
            return;

        bool isPlaying =
            scoreManager.HasStarted
            && !scoreManager.IsMatchFinished;

        int countdown = scoreManager.CountdownRemaining;

        countdownPanel.SetActive(isPlaying && countdown > 0);
        perfectPanel.SetActive(
            isPlaying && scoreManager.IsPerfectCelebrating);
        checkingPanel.SetActive(
            isPlaying && ballKick.IsCheckingScore);

        countdownText.text =
            $"ROUND {scoreManager.CurrentRound}\n{countdown}";

        perfectText.text =
            $"PERFECT! +{scoreManager.PerfectBonus}";
    }
}