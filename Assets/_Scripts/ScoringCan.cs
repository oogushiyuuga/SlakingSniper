using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class ScoringCan : MonoBehaviour
{
    [SerializeField] ScoreManager scoreManager;
    [SerializeField, Min(0)] int points;

    Rigidbody canBody;
    BoxCollider canCollider;
    Renderer canRenderer;

    Vector3 startPosition;
    Quaternion startRotation;
    float standingHeight;

    bool initialized;
    bool counted;

    void Awake()
    {
        Initialize();
        SuspendPhysics();
    }

    void Initialize()
    {
        if (initialized)
            return;

        canBody = GetComponent<Rigidbody>();
        canCollider = GetComponent<BoxCollider>();
        canRenderer = GetComponent<Renderer>();

        startPosition = canBody.position;
        startRotation = canBody.rotation;
        standingHeight = startPosition.y;

        initialized = true;
    }

    void Update()
    {
        if (PauseManager.IsPaused)
            return;
            
        if (counted || canBody.isKinematic)
            return;

        if (scoreManager == null
            || !scoreManager.CanCountKnockdowns)
            return;

        Vector3 canUp = canBody.rotation * Vector3.up;

        bool tippedOver =
            Vector3.Angle(canUp, Vector3.up) >= 55f;

        bool fellOffPlatform =
            canBody.position.y < standingHeight - 0.3f;

        if (!tippedOver && !fellOffPlatform)
            return;

        // 同じ缶から二度報告しない。
        counted = true;

        scoreManager.RegisterKnockdown(
            points,
            canBody.position);
    }

    public void PrepareForRound(
        ScoreManager manager,
        Vector3 position,
        int newPoints,
        Material material)
    {
        Initialize();

        scoreManager = manager;
        points = newPoints;

        ResetCan(position);

        if (canRenderer != null && material != null)
            canRenderer.sharedMaterial = material;

        gameObject.SetActive(true);
    }

    public void ResetCan()
    {
        Initialize();
        ResetCan(startPosition);
    }

    public void ResetCan(Vector3 position)
    {
        Initialize();
        SuspendPhysics();

        transform.SetPositionAndRotation(
            position,
            startRotation);

        canBody.position = position;
        canBody.rotation = startRotation;

        standingHeight = position.y;
        counted = false;
    }

    void SuspendPhysics()
    {
        canCollider.enabled = false;

        if (!canBody.isKinematic)
        {
            canBody.linearVelocity = Vector3.zero;
            canBody.angularVelocity = Vector3.zero;
        }

        canBody.isKinematic = true;
    }

    public void ResumePhysics()
    {
        canCollider.enabled = true;
        canBody.isKinematic = false;
        canBody.WakeUp();
    }
}