using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMove : MonoBehaviour
{
    [SerializeField] private Transform MainCamera;
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0.5f, 0f, -3f);
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 70f;

    [SerializeField, Min(0f)] private float verticalFollowTime = 0.09f;
    private float followHeight;
    private float heightVelocity;
    private bool followReady;

    private float yaw;
    private float pitch;

    private void Start()
    {
        if (MainCamera == null)
        {
            Debug.LogError("MainCamera를 연결해 주세요.", this);
            enabled = false;
            return;
        }
        if (target == null)
        {
            Debug.LogError("target을 연결해 주세요.", this);
            enabled = false;
            return;
        }
        yaw = target.eulerAngles.y;
        pitch = Mathf.Clamp(
            Mathf.DeltaAngle(0f, target.eulerAngles.x),
            minPitch,
            maxPitch);
        ApplyCameraPose(Time.deltaTime);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            UnlockCursor();
            return;
        }

        if (mouse == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            return;
        }

        Vector2 delta = mouse.delta.ReadValue();

        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(
            pitch - delta.y * sensitivity,
            minPitch,
            maxPitch
        );
    }

    private void LateUpdate()
    {
        if (MainCamera == null || target == null)
            return;

        ApplyCameraPose(Time.deltaTime);
    }

    private void ApplyCameraPose(float dt)
    {
        // Track horizontal motion and mouse aim immediately. Filter only small height changes.
        Vector3 pivot = target.position;
        if (!followReady || verticalFollowTime <= 0f || Mathf.Abs(pivot.y - followHeight) > 1f)
        {
            followHeight = pivot.y;
            heightVelocity = 0f;
            followReady = true;
        }
        else if (dt > 0f)
        {
            followHeight = Mathf.SmoothDamp(followHeight, pivot.y, ref heightVelocity,
                verticalFollowTime, Mathf.Infinity, dt);
        }
        pivot.y = followHeight;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        MainCamera.SetPositionAndRotation(
            pivot + rotation * offset,
            rotation
        );
    }

    private void OnDisable()
    {
        followReady = false;
        UnlockCursor();
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
