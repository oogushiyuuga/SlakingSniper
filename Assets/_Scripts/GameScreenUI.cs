using TMPro;
using UnityEngine;

public class GameScreenUI : MonoBehaviour
{
    [SerializeField] ScoreManager scoreManager;

    [Header("開始画面")]
    [SerializeField] GameObject titlePanel;
    [SerializeField] TMP_Text titleBestText;

    [Header("結果画面")]
    [SerializeField] GameObject resultPanel;
    [SerializeField] TMP_Text resultScoreText;
    [SerializeField] TMP_Text resultBestText;
    [SerializeField] TMP_Text newRecordText;

    void LateUpdate()
    {
        if (scoreManager == null)
            return;

        titlePanel.SetActive(!scoreManager.HasStarted);
        resultPanel.SetActive(scoreManager.IsMatchFinished);

        titleBestText.text =
            $"BEST SCORE {scoreManager.HighScore}";

        if (!scoreManager.IsMatchFinished)
            return;

        resultScoreText.text =
            $"FINAL SCORE {scoreManager.CurrentScore}";

        resultBestText.text =
            $"BEST SCORE {scoreManager.HighScore}";

        newRecordText.gameObject.SetActive(
            scoreManager.IsNewRecord);
    }
}