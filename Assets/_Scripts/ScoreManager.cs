using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ScoreManager : MonoBehaviour
{
    [Header("得点設定")]
    [SerializeField, Min(0)] int redCanPoints = 20;
    [SerializeField, Min(0)] int silverCanPoints = 0;
    [SerializeField, Min(0)] int perfectBonus = 50;

    [Header("ラウンド設定")]
    [SerializeField, Min(1)] int totalRounds = 3;
    [SerializeField, Min(0f)] float countdownSeconds = 3f;
    [SerializeField, Min(1f)] float roundSeconds = 20f;

    [Header("台と缶")]
    [SerializeField] MovingTargetPlatform targetPlatform;
    [SerializeField] Transform canLayoutOrigin;
    [SerializeField] ScoringCan[] cans = new ScoringCan[0];
    [SerializeField] Material redCanMaterial;
    [SerializeField] Material silverCanMaterial;

    [Header("得点演出")]
    [SerializeField] Camera popupCamera;
    [SerializeField] AudioSource perfectSoundSource;
    [SerializeField] AudioClip perfectSound;
    [SerializeField] ParticleSystem perfectConfetti;

    const float PointPopupDuration = 1f;
    const float PerfectDisplayDuration = 1.5f;
    const float CanSpacing = 0.72f;
    const float CanHeight = 0.8f;
    const string HighScoreKey = "KickingSniper.HighScore";

    int highScore;
    bool isNewRecord;

    int currentRound = 1;
    int score;
    int cansDown;
    int activeCanCount;
    int previousLayoutIndex = -1;

    bool roundHasShot;
    bool matchFinished;

    float roundStartTime;
    float perfectDisplayUntil;

    Vector3 pointPopupPosition;
    int pointPopupValue;
    float pointPopupUntil;

    public bool HasStarted { get; private set; }
    public bool IsPerfect { get; private set; }

    public bool HasTimeExpired =>
        HasStarted
        && !matchFinished
        && Time.time >= roundStartTime + roundSeconds;

    public bool IsRoundActive =>
        HasStarted
        && !matchFinished
        && !IsPerfect
        && Time.time >= roundStartTime
        && !HasTimeExpired;

    // 時間切れ後も、発射済みの球による得点は集計する。
    // 次のラウンドでは、最初の発射まで判定を止める。
    public bool CanCountKnockdowns =>
        HasStarted
        && roundHasShot
        && !matchFinished
        && !IsPerfect;

    public bool IsPerfectCelebrating =>
        IsPerfect && Time.time < perfectDisplayUntil;

    public int SecondsRemaining =>
        Mathf.CeilToInt(Mathf.Clamp(
            roundStartTime + roundSeconds - Time.time,
            0f,
            roundSeconds));

    // RowCountsは下段からの本数。
    // RedIndicesは下段から順に数えた、赤い缶の番号。
    class CanLayout
    {
        public readonly int[] RowCounts;
        public readonly int[] RedIndices;
        public readonly int TotalCanCount;

        public CanLayout(int[] rowCounts, int[] redIndices)
        {
            RowCounts = rowCounts;
            RedIndices = redIndices;

            foreach (int count in rowCounts)
                TotalCanCount += count;
        }
    }

    static readonly CanLayout[] CanLayouts =
    {
        // 小ピラミッド：6本
        new CanLayout(
            new[] { 3, 2, 1 },
            new[] { 0, 3, 5 }),

        // 大ピラミッド：10本
        new CanLayout(
            new[] { 4, 3, 2, 1 },
            new[] { 1, 5, 9 }),

        // 3列タワー：9本
        new CanLayout(
            new[] { 3, 3, 3 },
            new[] { 1, 4, 7 }),

        // 横長タワー：8本
        new CanLayout(
            new[] { 4, 4 },
            new[] { 1, 3, 6 }),

        // 上を狭めたタワー：9本
        new CanLayout(
            new[] { 4, 3, 2 },
            new[] { 1, 4, 8 })
    };

    void Start()
    {
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);

        foreach (ScoringCan can in cans)
        {
            if (can != null)
                can.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        if (PauseManager.IsPaused)
            return;

        if (!HasStarted)
        {
            if (StartPressed() && ValidateTargetSettings())
                StartGame();

            return;
        }

        if (matchFinished && RetryPressed())
        {
            SceneManager.LoadScene(
                SceneManager.GetActiveScene().buildIndex);
        }
    }

    // ゲーム進行 
    void StartGame()
    {
        ResetRoundState();
        ResetTargets();

        HasStarted = true;
        BeginCountdown();
    }

    void BeginCountdown()
    {
        roundStartTime = Time.time + countdownSeconds;
    }

    public void RecordShot()
    {
        if (IsRoundActive)
            roundHasShot = true;
    }

    public bool TryStartNextRound()
    {
        if (currentRound >= totalRounds)
            return false;

        if (!ValidateTargetSettings())
            return false;

        currentRound++;

        ResetRoundState();
        ResetTargets();
        BeginCountdown();

        return true;
    }

    void ResetRoundState()
    {
        // 缶を配置し直す前に、前ラウンドの受付を閉じる。
        roundHasShot = false;
        cansDown = 0;
        activeCanCount = 0;

        IsPerfect = false;
        pointPopupUntil = 0f;
        perfectDisplayUntil = 0f;

        if (perfectConfetti != null)
        {
            perfectConfetti.Stop(
                true,
                ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    void ResetTargets()
    {
        targetPlatform.ResetPlatform();
        ApplyCanLayout();
    }

    public void FinishRound()
    {
        if (matchFinished)
            return;

        matchFinished = true;
        roundHasShot = false;

        isNewRecord = score > highScore;

        if (isNewRecord)
        {
            highScore = score;

            PlayerPrefs.SetInt(HighScoreKey, highScore);
            PlayerPrefs.Save();
        }
    }

    // 得点と演出

    public void RegisterKnockdown(
        int points,
        Vector3 canPosition)
    {
        if (!CanCountKnockdowns || cansDown >= activeCanCount)
            return;

        score += points;
        cansDown++;

        if (points > 0)
        {
            pointPopupValue = points;
            pointPopupPosition = canPosition + Vector3.up * 0.5f;
            pointPopupUntil = Time.time + PointPopupDuration;
        }

        if (activeCanCount > 0 && cansDown == activeCanCount)
            AwardPerfectBonus(canPosition);
    }

    void AwardPerfectBonus(Vector3 canPosition)
    {
        IsPerfect = true;
        score += perfectBonus;
        perfectDisplayUntil = Time.time + PerfectDisplayDuration;

        if (perfectSoundSource != null && perfectSound != null)
            perfectSoundSource.PlayOneShot(perfectSound);

        if (perfectConfetti != null)
        {
            perfectConfetti.transform.position =
                canPosition + Vector3.up * 0.6f;

            perfectConfetti.Play();
        }
    }

    // 缶の配置

    bool ValidateTargetSettings()
    {
        if (targetPlatform == null || canLayoutOrigin == null
            || redCanMaterial == null || silverCanMaterial == null)
        {
            Debug.LogError(
                "台、配置の基準点、赤と銀のMaterialを設定してください。",
                this);

            return false;
        }

        int requiredCanCount = 0;

        foreach (CanLayout layout in CanLayouts)
        {
            requiredCanCount = Mathf.Max(
                requiredCanCount,
                layout.TotalCanCount);
        }

        if (cans == null || cans.Length < requiredCanCount)
        {
            Debug.LogError(
                $"Cansに缶を{requiredCanCount}本以上登録してください。",
                this);

            return false;
        }

        HashSet<ScoringCan> registeredCans =
            new HashSet<ScoringCan>();

        foreach (ScoringCan can in cans)
        {
            if (can == null || !registeredCans.Add(can))
            {
                Debug.LogError(
                    "Cansに空欄、または同じ缶の重複があります。",
                    this);

                return false;
            }
        }

        return true;
    }

    int ChooseLayoutIndex()
    {
        if (previousLayoutIndex < 0)
            return Random.Range(0, CanLayouts.Length);

        // 前回からずらし、同じ配置の連続を防ぐ。
        int offset = Random.Range(1, CanLayouts.Length);

        return (previousLayoutIndex + offset)
            % CanLayouts.Length;
    }

    void ApplyCanLayout()
    {
        int layoutIndex = ChooseLayoutIndex();
        previousLayoutIndex = layoutIndex;

        CanLayout layout = CanLayouts[layoutIndex];

        foreach (ScoringCan can in cans)
            can.gameObject.SetActive(false);

        int canIndex = 0;

        for (int row = 0; row < layout.RowCounts.Length; row++)
        {
            int columns = layout.RowCounts[row];

            for (int column = 0; column < columns; column++)
            {
                float x =
                    (column - (columns - 1) * 0.5f) * CanSpacing;

                float y =
                    CanHeight * 0.5f + row * CanHeight;

                Vector3 position =
                    canLayoutOrigin.position
                    + new Vector3(x, y, 0f);

                bool isRed =
                    System.Array.IndexOf(
                        layout.RedIndices,
                        canIndex) >= 0;

                int points =
                    isRed ? redCanPoints : silverCanPoints;

                Material material =
                    isRed ? redCanMaterial : silverCanMaterial;

                cans[canIndex].PrepareForRound(
                    this,
                    position,
                    points,
                    material);

                canIndex++;
            }
        }

        activeCanCount = canIndex;

        // 全缶の配置が完了してから、物理演算を再開する。
        Physics.SyncTransforms();

        for (int i = 0; i < activeCanCount; i++)
            cans[i].ResumePhysics();
    }

    // 入力

    bool StartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null
            && Keyboard.current.enterKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Return);
#endif
    }

    bool RetryPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null
            && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    // 画面表示

    void OnGUI()
    {
        if (!HasStarted)
        {
            GameHud.CenteredBox(
                Screen.height / 2f - 160f,
                600f,
                320f,
                "KICKING SNIPER\n" +
                $"BEST SCORE {highScore}\n\n" +
                "WASD: Move   /   E near the kick mark: Get ready\n" +
                "Mouse: Aim   /   Hold Left Click: Charge\n" +
                "Release Left Click: Kick\n\n" +
                "Press Enter to start");

            return;
        }

        GameHud.Box(
            new Rect(16f, 16f, 230f, 100f),
            $"ROUND {currentRound}/{totalRounds}\n" +
            $"SCORE {score}\n" +
            $"CANS DOWN {cansDown}/{activeCanCount}");

        if (IsPerfectCelebrating)
        {
            GameHud.CenteredBox(
                20f,
                280f,
                52f,
                $"PERFECT! +{perfectBonus}",
                30);
        }

        if (matchFinished)
        {
            string recordMessage = isNewRecord
                ? "NEW RECORD!\n"
                : "";

            GameHud.CenteredBox(
                Screen.height / 2f - 100f,
                400f,
                200f,
                recordMessage +
                "ROUND FINISHED\n" +
                $"FINAL SCORE {score}\n" +
                $"BEST SCORE {highScore}\n" +
                "Press R to retry",
                26);
        }
        else if (Time.time < roundStartTime)
        {
            int secondsLeft =
                Mathf.CeilToInt(roundStartTime - Time.time);

            GameHud.CenteredBox(
                76f,
                260f,
                86f,
                $"ROUND {currentRound}\n{secondsLeft}",
                28);
        }

        DrawPointPopup();
    }

    void DrawPointPopup()
    {
        float remaining = pointPopupUntil - Time.time;

        if (popupCamera == null || remaining <= 0f)
            return;

        Vector3 screen =
            popupCamera.WorldToScreenPoint(pointPopupPosition);

        if (screen.z <= 0f)
            return;

        float progress =
            1f - remaining / PointPopupDuration;

        float guiY =
            Screen.height - screen.y - progress * 50f;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 36,
            fontStyle = FontStyle.Bold
        };

        style.normal.textColor =
            new Color(1f, 0.85f, 0.2f, 1f - progress);

        GUI.Label(
            new Rect(screen.x - 70f, guiY - 26f, 140f, 52f),
            $"+{pointPopupValue}",
            style);
    }
}