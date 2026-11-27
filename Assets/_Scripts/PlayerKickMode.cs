using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class PlayerKickMode : MonoBehaviour
{
    [Header("キック場所")]
    [SerializeField] Transform kickMark;
    [SerializeField] Transform kickStandPoint;
    [SerializeField, Min(0f)] float interactDistance = 2f;

    [Header("移動")]
    [SerializeField, Min(0f)] float moveSpeed = 4f;

    public bool IsKickReady { get; private set; }

    CharacterController controller;
    float verticalSpeed;
    bool isKickAnimationPlaying;

    public void SetKickAnimationPlaying(bool isPlaying)
    {
        isKickAnimationPlaying = isPlaying;
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
{
    if (PauseManager.IsPaused || isKickAnimationPlaying)
        return;

        if (InteractPressed())
        {
            if (IsKickReady)
            {
                IsKickReady = false;
                return;
            }

            if (kickStandPoint != null && IsNearKickMark())
            {
                EnterKickMode();
                return;
            }
        }

        if (!IsKickReady)
            MovePlayer();
    }

    void MovePlayer()
    {
        Vector2 input = ReadMovement();

        Vector3 direction = Vector3.ClampMagnitude(
            new Vector3(input.x, 0f, input.y),
            1f);

        if (direction.sqrMagnitude > 0f)
            transform.rotation = Quaternion.LookRotation(direction);

        if (controller.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;

        verticalSpeed += Physics.gravity.y * Time.deltaTime;

        Vector3 velocity = direction * moveSpeed;
        velocity.y = verticalSpeed;

        controller.Move(velocity * Time.deltaTime);
    }

    bool IsNearKickMark()
    {
        if (kickMark == null)
            return false;

        Vector3 offset = kickMark.position - transform.position;
        offset.y = 0f;

        return offset.sqrMagnitude
            <= interactDistance * interactDistance;
    }

    void EnterKickMode()
    {
        controller.enabled = false;

        transform.SetPositionAndRotation(
            kickStandPoint.position,
            kickStandPoint.rotation);

        controller.enabled = true;

        verticalSpeed = 0f;
        IsKickReady = true;
    }

    Vector2 ReadMovement()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return Vector2.zero;

        float x = (keyboard.dKey.isPressed ? 1f : 0f)
                - (keyboard.aKey.isPressed ? 1f : 0f);

        float y = (keyboard.wKey.isPressed ? 1f : 0f)
                - (keyboard.sKey.isPressed ? 1f : 0f);

        return new Vector2(x, y);
#else
        return new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical"));
#endif
    }

    bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null
            && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    void OnGUI()
    {
        string message;

        if (IsKickReady)
        {
            message =
                "Hold Left Click: Charge\n" +
                "Release: Kick   /   E: Leave";
        }
        else if (IsNearKickMark())
        {
            message = "Press E to prepare a kick";
        }
        else
        {
            return;
        }

        GameHud.CenteredBox(
            Screen.height - 126f,
            520f,
            66f,
            message);
    }
}