using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Animator animator;
    [SerializeField] private CharacterController controller;
    [SerializeField] private PlayerKickMode player;
    [SerializeField] private AnimationClip kickClip;

    [Header("キックの再生位置")]
    [SerializeField, Range(0f, 0.8f)]
    private float windupProgress = 0.25f;

    [SerializeField, Range(0.01f, 0.99f)]
    private float contactProgress = 0.5f;

    [Header("キックの再生速度")]
    [SerializeField, Min(0.1f)]
    private float kickPlaybackSpeed = 1f;

    private bool isShowingKick;

    public float ContactProgress => contactProgress;

    public float KickDuration =>
        kickClip.length / kickPlaybackSpeed;

    private void LateUpdate()
    {
        if (Time.timeScale == 0f)
            return;

        Vector3 horizontalVelocity = controller.velocity;
        horizontalVelocity.y = 0f;

        bool isMoving =
            !isShowingKick &&
            !player.IsKickReady &&
            horizontalVelocity.sqrMagnitude > 0.01f;

        animator.SetBool("IsMoving", isMoving);
    }

    public float GetChargeProgress(float charge)
    {
        float easedCharge = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.Clamp01(charge));

        return windupProgress * easedCharge;
    }

    public void ShowChargePose(float charge)
    {
        ShowKickPose(GetChargeProgress(charge));
    }

    public void ShowKickPose(float progress)
    {
        isShowingKick = true;

        animator.SetBool("IsMoving", false);

        animator.Play(
            "Base Layer.Kick",
            0,
            Mathf.Clamp(progress, 0f, 0.999f));
    }

    public void ReturnToIdle()
{
    if (!isShowingKick)
        return;

    isShowingKick = false;

    animator.SetBool("IsMoving", false);
    animator.Play("Base Layer.Idle_A", 0, 0f);
}
}