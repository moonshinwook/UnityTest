using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SimplePlayer : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float AssassinationRange = 1.5f;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private SimpleEnemy targetEnemy;
    [SerializeField] private Transform AssassinationPoint;
    [SerializeField] private GameObject crosshairUI;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private float detectionDistance = 20f;
    [SerializeField] private LayerMask detectionMask = ~0;

    [SerializeField, Range(0f, 1f)] public float MatchEndTime = 0.1f;
    [SerializeField]private float rotationSpeed = 540f;
    [SerializeField] private float assassinationRotationSpeed = 720f;
    [SerializeField] private float assassinationAngleTolerance = 5f;
    [SerializeField] private float orbitRadius = 0.85f;
    [SerializeField] private float warpLead = 0.22f;
    private Keyboard keyboard = Keyboard.current;

    private float assassinationStartDistance = 1.4f;

    private bool bIsApproaching = false;
    private Image crosshairImage;
    private Color defaultCrosshairColor;
    private float currentSpeed;
    private bool bisSpeedDown = false;
    private bool runningApproach;
    [SerializeField] private float deceleration = 20f;
    private Vector3 lastMoveDirection;
    private bool motionWarpingPending = false;

    private void Start()
    {
        currentSpeed = 0f;

        if (crosshairUI != null)
        {
            crosshairImage = crosshairUI.GetComponent<Image>();

            if (crosshairImage != null)
                defaultCrosshairColor = crosshairImage.color;
        }

        if (animator == null)
        {
            Debug.LogError("Player의 Animator 칸을 연결해 주세요.", this);
            enabled = false;
            return;
        }

        animator.applyRootMotion = false;
        animator.Play("Base Layer.BS_Walk", 0, 0f);
    }

    private void Update()
    {
        keyboard = Keyboard.current;
        if (keyboard != null && keyboard.f5Key.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
            return;
        }

        if (motionWarpingPending)
        {
            MotionWarping();
        }

        bool isEnemyDetected = Crosshair();

        if (crosshairImage != null)
        {
            crosshairImage.color = isEnemyDetected
                ? new Color(0f, 1f, 0f, defaultCrosshairColor.a)
                : defaultCrosshairColor;
        }

        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TryAssassination();
        }

        if (animator.GetBool("IsAssassinating"))
            return;

        if (!bisSpeedDown && keyboard != null &&
            keyboard.rKey.wasPressedThisFrame)
        {
            runningApproach = currentSpeed > moveSpeed || keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            if (runningApproach)
                currentSpeed = moveSpeed * 2f;
            bIsApproaching = true;
        }

        if (bIsApproaching)
        {
            ApproachToAssassination();
        }
        else
        {
            Move();
        }


    }

    public void Move()
    {
        if (bisSpeedDown)
        {
            MoveAroundEnemy();
            return;
        }

        if (cameraTransform == null)
        {
            Debug.LogError("Camera Transform에 Main Camera를 연결해 주세요.", this);
            enabled = false;
            return;
        }

        if (keyboard == null)
        {
            Debug.LogError("Keyboard를 찾을 수 없습니다.");
            return;
        }

        float x = keyboard.aKey.isPressed ? -1f : keyboard.dKey.isPressed ? 1f : 0f;
        float z = keyboard.wKey.isPressed ? 1f : keyboard.sKey.isPressed ? -1f : 0f;

        Quaternion cameraYaw = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
        Vector2 input = Vector2.ClampMagnitude(new Vector2(x, z), 1f);
        Vector3 moveDirection = cameraYaw * new Vector3(input.x, 0f, input.y);

        bool running = z >= 0f && input.sqrMagnitude > 0.001f &&
            (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);

        if (input.sqrMagnitude > 0.001f)
        {
            currentSpeed = running ? moveSpeed * 2f : moveSpeed;

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                cameraYaw,
                rotationSpeed * Time.deltaTime);

            transform.position += moveDirection * currentSpeed * Time.deltaTime;
        }
        else
        {
            currentSpeed = 0f;
        }

        // BS_Walk uses a unit radius for jogs and a radius of two for runs.
        Vector3 localMove = transform.InverseTransformDirection(moveDirection);
        float blendRadius = running ? 2f : 1f;
        animator.SetFloat("MoveX", localMove.x * blendRadius, 0.1f, Time.deltaTime);
        animator.SetFloat("MoveY", localMove.z * blendRadius, 0.1f, Time.deltaTime);
    }

    public void TryAssassination()
    {

        if (targetEnemy == null || AssassinationPoint == null)
        {
            Debug.LogError("Target Enemy와 Assassination Point를 연결해 주세요.", this);
            return;
        }

        Vector3 offset = targetEnemy.transform.position - transform.position;
        offset.y = 0f;
        float currentdistance = offset.magnitude;

        if(bisSpeedDown || animator.GetBool("IsAssassinating") == true)
        {
            Debug.Log("이미 암살 중입니다.");
            return;
        }

        if(currentdistance > AssassinationRange || !Crosshair())
        {
            return;
        }

        bIsApproaching = false;
        runningApproach = currentSpeed > moveSpeed;
        bisSpeedDown = true;
    }

    private void StartAssassination()
    {
        bisSpeedDown = false;
        currentSpeed = 0f;

        if (targetEnemy == null || AssassinationPoint == null)
        {
            return;
        }

        animator.applyRootMotion = true;
        animator.SetBool("IsAssassinating", true);

        motionWarpingPending = true;

        targetEnemy.Die();
    }

    public void EndAssassination()
    {
        motionWarpingPending = false;

        animator.applyRootMotion = false;
        animator.SetBool("IsAssassinating", false);
    }

    public void MotionWarping()
    {
        if (!motionWarpingPending)
            return;

        if (animator.IsInTransition(0))
            return;

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (!state.IsName("Base Layer.Assassination"))
            return;

        if (animator.isMatchingTarget)
            return;

        float startTime = state.normalizedTime;

        motionWarpingPending = false;

        if (startTime >= MatchEndTime || AssassinationPoint == null)
            return;

        animator.MatchTarget(
            AssassinationPoint.position,
            AssassinationPoint.rotation, 
            AvatarTarget.Root,
            new MatchTargetWeightMask(
                new Vector3(1f, 0f, 1f), 1f),
            startTime,
            MatchEndTime
        );
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    private void FaceEnemy(Vector3 toEnemy)
    {
        if (toEnemy.sqrMagnitude < 0.000001f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(toEnemy);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            assassinationRotationSpeed * Time.deltaTime
        );
    }

    private void AnimateStep(Vector3 delta)
    {
        Vector3 local =
            transform.InverseTransformDirection(delta)
            / Mathf.Max(moveSpeed * Time.deltaTime, 0.00001f);

        animator.SetFloat(
            "MoveX",
            local.x,
            0.08f,
            Time.deltaTime
        );

        animator.SetFloat(
            "MoveY",
            local.z,
            0.08f,
            Time.deltaTime
        );
    }

    private void MoveAroundEnemy()
    {
        if (targetEnemy == null ||
            AssassinationPoint == null ||
            moveSpeed <= 0f)
        {
            StopApproach();
            return;
        }

        Vector3 center = targetEnemy.transform.position;

        Vector3 radial = Flat(transform.position - center);

        Vector3 goal = Flat(AssassinationPoint.position - center);

        float radius = radial.magnitude;

        if (goal.sqrMagnitude < 0.0001f)
        {
            Debug.LogWarning(
                "AssassinationPoint를 적의 뒤쪽에 배치하세요.", this);

            StopApproach();
            return;
        }

        Vector3 dir = radius > 0.001f
            ? radial / radius
            : goal.normalized;

        float angle = Vector3.SignedAngle(
            dir,
            goal.normalized,
            Vector3.up
        );

        if (Mathf.Abs(angle) > 179.99f)
            angle = 180f;

        float endRadius = goal.magnitude + warpLead;

        float desiredRadius = Mathf.SmoothStep(
            endRadius,
            Mathf.Max(endRadius, orbitRadius),
            Mathf.Clamp01(Mathf.Abs(angle) / 60f)
        );

        float dt = Time.deltaTime;
        float brake = Mathf.Max(0.1f, deceleration);
        float arc = angle * Mathf.Deg2Rad * Mathf.Max(radius, 0.1f);

        Vector2 remaining = new Vector2(
            desiredRadius - radius,
            arc
        );

        float speed = Mathf.Min(
            moveSpeed * (runningApproach ? 2f : 1.3f),
            Mathf.Sqrt(2f * brake * remaining.magnitude)
        );

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            speed,
            brake * dt
        );

        Vector2 step = Vector2.ClampMagnitude(
            remaining,
            currentSpeed * dt
        );

        float maxTurn = (runningApproach ? 360f : 180f) * dt;
        float turn = Mathf.Clamp(
            step.y / Mathf.Max(radius, 0.1f) * Mathf.Rad2Deg,
            -maxTurn,
            maxTurn
        );

        Vector3 next =
            Quaternion.AngleAxis(turn, Vector3.up)
            * dir
            * (radius + step.x);

        Vector3 delta = next - radial;

        transform.position += delta;

        FaceEnemy(-next);

        AnimateStep(delta);

    
        Vector3 entry = goal.normalized * endRadius;

        float facingError = Vector3.Angle(
            Flat(transform.forward),
            -goal
        );

        // Let the existing root match finish the last step while still running.
        float entryTolerance = runningApproach ? 0.12f : 0.04f;
        if (Vector3.Distance(next, entry) <= entryTolerance &&
            facingError <= assassinationAngleTolerance &&
            (runningApproach || currentSpeed <= 1.2f))
        {
            StartAssassination();
        }
    }

    private void StopApproach()
    {
        bIsApproaching = false;
        bisSpeedDown = false;
        currentSpeed = 0f;

        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);
    }

    public void ApproachToAssassination()
    {
        if (targetEnemy == null || moveSpeed <= 0f)
        {
            bIsApproaching = false;
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
            return;
        }

        Vector3 offset = targetEnemy.transform.position - transform.position;
        offset.y = 0f;


        float currentdistance = offset.magnitude;
        float stopDistance = assassinationStartDistance;

        if (currentdistance > stopDistance)
        {
            float step = Mathf.Min(
                (runningApproach ? 2f : 1f) * moveSpeed * Time.deltaTime,
                currentdistance - stopDistance
            );

            transform.rotation = Quaternion.LookRotation(offset.normalized);

            animator.SetFloat("MoveX", 0f, 0.1f, Time.deltaTime);
            animator.SetFloat("MoveY", runningApproach ? 2f : 1f, 0.1f, Time.deltaTime);

            transform.Translate(Vector3.forward * step, Space.Self);

            offset = targetEnemy.transform.position - transform.position;
            offset.y = 0f;
            currentdistance = offset.magnitude;
        }

        if (currentdistance <= stopDistance + 0.001f)
        {
            bIsApproaching = false;
            TryAssassination();
            if (!bisSpeedDown)
                StopApproach();
        }
    }

    public bool Crosshair()
    {
        if (aimCamera == null)
        {
            return false;
        }

        Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit,
        detectionDistance, detectionMask,
        QueryTriggerInteraction.Ignore))
        {
            
            return hit.collider.GetComponentInParent<SimpleEnemy>() != null;
        }

        return false;
    }
}
