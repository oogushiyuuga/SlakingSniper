using UnityEngine;

public class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;

    [SerializeField]
    Vector3 offset = new Vector3(3f, 2.8f, -4.65f);

    [SerializeField, Min(0.01f)]
    float smoothTime = 0.12f;

    Vector3 followVelocity;

    void Start()
    {
        if (target != null)
            transform.position = target.position + offset;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        Vector3 destination = target.position + offset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            destination,
            ref followVelocity,
            smoothTime);
    }
}