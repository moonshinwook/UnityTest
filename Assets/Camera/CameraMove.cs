using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMove : MonoBehaviour
{
    [SerializeField] private Camera MainCamera;
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0.5f, 0f, -3f);
    [SerializeField] private float sensitivity = 0.15f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch = 70f;

    [SerializeField] private float parringFOV = 37f;
    [SerializeField] private float zoomSpeed = 35f;
    private SimplePlayer player;
    private float defaultFOV;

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

        player = target.GetComponentInParent<SimplePlayer>();
        defaultFOV = MainCamera.fieldOfView;

        yaw = target.eulerAngles.y;
        pitch = Mathf.Clamp(
            Mathf.DeltaAngle(0f, target.eulerAngles.x),
            minPitch,
            maxPitch);
        ApplyCameraPose();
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

        ApplyCameraPose();

        if (player != null)
        {
            float targetFOV = player.IsParring
                ? parringFOV
                : defaultFOV;

            MainCamera.fieldOfView = Mathf.MoveTowards(
                MainCamera.fieldOfView,
                targetFOV,
                zoomSpeed * Time.deltaTime
            );
        }

    }

    private void ApplyCameraPose()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);

        MainCamera.transform.SetPositionAndRotation(
                target.position + rotation * offset,
                rotation
                );
    }

    private void OnDisable()
    {

        if (MainCamera != null && defaultFOV > 0f)
        {
            MainCamera.fieldOfView = defaultFOV;
        }

        UnlockCursor();
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
