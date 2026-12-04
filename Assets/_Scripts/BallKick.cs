using System.Collections;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 移動や缶の判定より後で更新する。
// LateUpdateもカメラ追従後に実行し、軌道の表示位置を合わせる。
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(Rigidbody))]
public class BallKick : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] PlayerKickMode player;
    [SerializeField] Camera aimCamera;
    [SerializeField] PlayerAnimation playerAnimation;
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] LineRenderer aimTrajectory;

    [Header("キック")]
    [SerializeField] float aimPlaneZ = 12f;
    [SerializeField, Min(0.1f)] float chargeSeconds = 1.2f;
    [SerializeField, Min(0.1f)] float weakFlightTime = 0.85f;
    [SerializeField, Min(0.1f)] float strongFlightTime = 0.42f;
    [SerializeField, Min(0.5f)] float reloadSeconds = 2.5f;
    [SerializeField, Min(1)] int ballsPerRound = 3;

    [Header("効果音")]
    [SerializeField] AudioSource soundSource;
    [SerializeField] AudioClip kickSound;
    [SerializeField] AudioClip canHitSound;

    Rigidbody ball;

    Vector3 spawnPosition;
    Quaternion spawnRotation;

    int ballsRemaining;

    bool ballInFlight;
    bool roundEnding;
    bool matchFinished;
    bool isCharging;
    bool isKicking;
    bool playedCanHitSound;

    float reloadAt;
    float chargeStartTime;
    float charge;

    public bool IsCharging => isCharging;
    public float ChargeAmount => charge;

    public int BallsRemaining => ballsRemaining;
    public bool IsCheckingScore =>
    ShouldEndRound()
    && !matchFinished
    && (scoreManager == null || !scoreManager.IsPerfect);

    void Awake()
    {
        ball = GetComponent<Rigidbody>();

        spawnPosition = ball.position;
        spawnRotation = ball.rotation;
        ballsRemaining = ballsPerRound;

        if (soundSource == null)
            soundSource = GetComponent<AudioSource>();

        // 軌道計算と実際の飛行条件をそろえる。
        ball.useGravity = true;
        ball.linearDamping = 0f;

        ResetBall();

        if (aimTrajectory != null)
            aimTrajectory.useWorldSpace = true;
    }

    void Update()
    {
        if (PauseManager.IsPaused)
        {
            if (!isKicking)
                CancelCharge();

            return;
        }

        if (matchFinished)
            return;

        if (ShouldEndRound())
            roundEnding = true;

        if (roundEnding)
        {
            UpdateRoundEnding();
            return;
        }

        if (ballInFlight && Time.time >= reloadAt)
            ResetBall();

        if (isKicking)
            return;

        if (!CanKickNow())
        {
            CancelCharge();
            return;
        }

        UpdateCharge();
    }

    // ラウンド終了

    bool ShouldEndRound()
    {
        return ballsRemaining == 0
            || (scoreManager != null
                && (scoreManager.IsPerfect
                    || scoreManager.HasTimeExpired));
    }

    void UpdateRoundEnding()
    {
        if (isKicking)
            return;

        CancelCharge();

        if (scoreManager != null && scoreManager.IsPerfect)
        {
            // 全缶クリアなら、残り球があっても成功演出後に進む。
            if (!scoreManager.IsPerfectCelebrating)
                AdvanceRound();
        }
        else if (!ballInFlight || Time.time >= reloadAt)
        {
            // 発射済みの球がある場合は、集計時間まで待つ。
            AdvanceRound();
        }
    }

    void AdvanceRound()
    {
        // 前の球を回収してから、次のラウンドを作る。
        ResetBall();

        if (scoreManager != null
            && scoreManager.TryStartNextRound())
        {
            ballsRemaining = ballsPerRound;
            roundEnding = false;
            return;
        }

        matchFinished = true;

        if (scoreManager != null)
            scoreManager.FinishRound();
    }

    // チャージ

    bool CanKickNow()
    {
        return !ballInFlight
            && !roundEnding
            && !matchFinished
            && ballsRemaining > 0
            && player != null
            && player.IsKickReady
            && aimCamera != null
            && (scoreManager == null
                || scoreManager.IsRoundActive);
    }

    void UpdateCharge()
    {
        if (KickPressed())
        {
            isCharging = true;
            chargeStartTime = Time.time;
        }

        if (!isCharging)
            return;

        charge = Mathf.Clamp01(
            (Time.time - chargeStartTime) / chargeSeconds);

        playerAnimation.ShowChargePose(charge);

        if (!KickReleased())
            return;

        float power = charge;

        float startProgress =
            playerAnimation.GetChargeProgress(charge);

        isCharging = false;
        charge = 0f;

        if (TryGetAimPoint(out Vector3 aimPoint))
        {
            StartCoroutine(
                AnimateKick(startProgress, aimPoint, power));
        }
        else
        {
            playerAnimation.ReturnToIdle();
        }
    }

    void CancelCharge()
    {
        isCharging = false;
        charge = 0f;

        if (playerAnimation != null)
            playerAnimation.ReturnToIdle();
    }

    IEnumerator AnimateKick(
    float startProgress,
    Vector3 aimPoint,
    float power)
    {
        isKicking = true;
        player.SetKickAnimationPlaying(true);

        float contactProgress =
            playerAnimation.ContactProgress;

        float duration =
            playerAnimation.KickDuration;

        // 構えた位置から、足がボールに当たる位置まで進める。
        float swingDuration =
            duration * (contactProgress - startProgress);

        float elapsed = 0f;

        while (elapsed < swingDuration)
        {
            if (PauseManager.IsPaused)
            {
                yield return null;
                continue;
            }

            if (!CanKickNow())
            {
                FinishKickAnimation();
                yield break;
            }

            float progress = Mathf.Lerp(
                startProgress,
                contactProgress,
                elapsed / swingDuration);

            playerAnimation.ShowKickPose(progress);

            elapsed += Time.deltaTime;
            yield return null;
        }

        while (PauseManager.IsPaused)
            yield return null;

        if (!CanKickNow())
        {
            FinishKickAnimation();
            yield break;
        }

        // 足が当たる姿勢に合わせて発射する。
        playerAnimation.ShowKickPose(contactProgress);
        Launch(aimPoint, power);

        // 蹴った後の動作を最後まで進める。
        float recoveryDuration =
            duration * (1f - contactProgress);

        elapsed = 0f;

        while (elapsed < recoveryDuration)
        {
            if (PauseManager.IsPaused)
            {
                yield return null;
                continue;
            }

            float progress = Mathf.Lerp(
                contactProgress,
                1f,
                elapsed / recoveryDuration);

            playerAnimation.ShowKickPose(progress);

            elapsed += Time.deltaTime;
            yield return null;
        }

        FinishKickAnimation();
    }

    void FinishKickAnimation()
    {
        playerAnimation.ReturnToIdle();

        isKicking = false;

        if (player != null)
            player.SetKickAnimationPlaying(false);
    }

    Vector3 GetLaunchVelocity(
        Vector3 aimPoint,
        float flightTime)
    {
        Vector3 displacement = aimPoint - ball.position;

        return displacement / flightTime
            - Physics.gravity * (flightTime * 0.5f);
    }

    void Launch(Vector3 aimPoint, float power)
    {
        float flightTime = Mathf.Lerp(
            weakFlightTime,
            strongFlightTime,
            power);

        Vector3 launchVelocity =
            GetLaunchVelocity(aimPoint, flightTime);

        ball.isKinematic = false;

        ball.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        ball.AddForce(
            launchVelocity,
            ForceMode.VelocityChange);

        ballInFlight = true;
        playedCanHitSound = false;
        ballsRemaining--;

        reloadAt = Time.time + reloadSeconds;

        if (scoreManager != null)
            scoreManager.RecordShot();

        PlaySound(kickSound);
    }

    void ResetBall()
    {
        if (!ball.isKinematic)
        {
            ball.linearVelocity = Vector3.zero;
            ball.angularVelocity = Vector3.zero;
        }

        ball.collisionDetectionMode =
            CollisionDetectionMode.Discrete;

        ball.isKinematic = true;

        transform.SetPositionAndRotation(
            spawnPosition,
            spawnRotation);

        ball.position = spawnPosition;
        ball.rotation = spawnRotation;

        ballInFlight = false;
    }

    // 照準と軌道

    bool TryGetAimPoint(out Vector3 aimPoint)
    {
        aimPoint = Vector3.zero;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current == null)
            return false;

        Vector2 screenPosition =
            Mouse.current.position.ReadValue();
#else
        Vector2 screenPosition = Input.mousePosition;
#endif

        Ray ray =
            aimCamera.ScreenPointToRay(screenPosition);

        Plane targetPlane = new Plane(
            Vector3.forward,
            new Vector3(0f, 0f, aimPlaneZ));

        if (!targetPlane.Raycast(ray, out float distance))
            return false;

        aimPoint = ray.GetPoint(distance);
        return true;
    }

    void LateUpdate()
    {
        if (aimTrajectory == null)
            return;

        if (PauseManager.IsPaused
            || isKicking
            || !CanKickNow()
            || !TryGetAimPoint(out Vector3 aimPoint))
        {
            aimTrajectory.enabled = false;
            return;
        }

        const int pointCount = 25;

        float power = isCharging ? charge : 0f;

        float flightTime = Mathf.Lerp(
            weakFlightTime,
            strongFlightTime,
            power);

        Vector3 start = ball.position;
        Vector3 velocity =
            GetLaunchVelocity(aimPoint, flightTime);

        aimTrajectory.positionCount = pointCount;

        for (int i = 0; i < pointCount; i++)
        {
            float time =
                flightTime * i / (pointCount - 1);

            Vector3 point =
                start
                + velocity * time
                + Physics.gravity * (0.5f * time * time);

            aimTrajectory.SetPosition(i, point);
        }

        aimTrajectory.enabled = true;
    }

    // 効果音

    void OnCollisionEnter(Collision collision)
    {
        if (!ballInFlight || playedCanHitSound)
            return;

        ScoringCan hitCan =
            collision.collider.GetComponentInParent<ScoringCan>();

        if (hitCan == null)
            return;

        playedCanHitSound = true;
        PlaySound(canHitSound);
    }

    void PlaySound(AudioClip clip)
    {
        if (soundSource != null && clip != null)
            soundSource.PlayOneShot(clip);
    }

    // 入力と後片付け

    bool KickPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null
            && Mouse.current.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    bool KickReleased()
    {
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null
            && Mouse.current.leftButton.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }

    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && isCharging)
            CancelCharge();
    }

    void OnDisable()
    {
        StopAllCoroutines();

        isKicking = false;
        CancelCharge();

        if (player != null)
            player.SetKickAnimationPlaying(false);

        if (aimTrajectory != null)
            aimTrajectory.enabled = false;
    }
}