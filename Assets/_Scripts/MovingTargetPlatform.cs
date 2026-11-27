using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovingTargetPlatform : MonoBehaviour
{
    [SerializeField] ScoreManager scoreManager;
    [SerializeField] float endX = 7f;

    [SerializeField, Min(0.1f)]
    float travelSeconds = 18f;

    Rigidbody platform;
    Vector3 startPosition;
    float elapsed;

    void Awake()
    {
        platform = GetComponent<Rigidbody>();

        platform.useGravity = false;
        platform.isKinematic = true;

        startPosition = platform.position;
    }

    void FixedUpdate()
    {
        if (scoreManager != null && !scoreManager.IsRoundActive)
            return;

        if (elapsed >= travelSeconds)
            return;

        elapsed = Mathf.Min(
            elapsed + Time.fixedDeltaTime,
            travelSeconds);

        float progress = elapsed / travelSeconds;

        // 開始と停止をゆるやかにして、缶の揺れを抑える。
        float x = Mathf.SmoothStep(
            startPosition.x,
            endX,
            progress);

        Vector3 nextPosition = startPosition;
        nextPosition.x = x;

        platform.MovePosition(nextPosition);
    }

    public void ResetPlatform()
    {
        elapsed = 0f;
        platform.position = startPosition;
    }
}