using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;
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
    private Keyboard keyboard = Keyboard.current;

    private float assassinationStartDistance = 1.4f;

    private bool bIsApproaching = false;
    private Image crosshairImage;
    private Color defaultCrosshairColor;
    private float currentSpeed;
    private bool bisSpeedDown = false;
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

        keyboard = Keyboard.current;
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TryAssassination();
        }

        if (!bIsApproaching && !animator.GetBool("IsAssassinating"))
        {
            Move();
        }


        if (keyboard != null && keyboard.rKey.wasPressedThisFrame &&
            !animator.GetBool("IsAssassinating"))
        {
            bIsApproaching = true;
        }

        if(bIsApproaching == true)
        {
            ApproachToAssassination();
            return;
        }


    }

    public void Move()
    {
        if (bisSpeedDown)
        {
            if (targetEnemy == null || AssassinationPoint == null)
            {
                bisSpeedDown = false;
                currentSpeed = 0f;
                animator.SetFloat("MoveX", 0f);
                animator.SetFloat("MoveY", 0f);
                return;
            }

            currentSpeed = Mathf.MoveTowards(
                currentSpeed,
                0f,
                deceleration * Time.deltaTime);

            Vector3 assassinationOffset =  AssassinationPoint.position - transform.position;
            assassinationOffset.y = 0f;

            Vector3 brakingDirection = lastMoveDirection.normalized;

            float remainingDistance = Mathf.Max(
                0f,
                Vector3.Dot(assassinationOffset, brakingDirection));

            float step = Mathf.Min(
                currentSpeed * Time.deltaTime,
                remainingDistance);

            transform.position += brakingDirection * step;

            if (step >= remainingDistance)
            {
                currentSpeed = 0f;
            }

            Vector3 slowingDirection =
                transform.InverseTransformDirection(lastMoveDirection);

            float speedRatio = moveSpeed > 0f ? currentSpeed / moveSpeed : 0f;

            animator.SetFloat("MoveX", slowingDirection.x * speedRatio,
                0.1f, Time.deltaTime);

            animator.SetFloat("MoveY", slowingDirection.z * speedRatio,
                0.1f, Time.deltaTime);

            if (currentSpeed <= 1.2f)
            {
                StartAssassination();
            }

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

        bool running = z > 0f && x == 0f &&
            (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);

        if (input.sqrMagnitude > 0.001f)
        {
            currentSpeed = running ? moveSpeed * 2f : moveSpeed;
            lastMoveDirection = moveDirection;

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

        Vector3 localMove = transform.InverseTransformDirection(moveDirection);


        animator.SetFloat("MoveX", running ? 0f : localMove.x,
            0.1f, Time.deltaTime);

        animator.SetFloat("MoveY", running ? 2f : localMove.z,
            0.1f, Time.deltaTime);

        Vector3 offset = targetEnemy.transform.position - transform.position;
        offset.y = 0f;
        float currentdistance = offset.magnitude;

        if (currentdistance <= assassinationStartDistance)
        {
            Debug.Log("암살 가능 거리 내에 있습니다.");
        }
        else
        {
            Debug.Log("암살 가능 거리 밖에 있습니다.");
        }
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
        if (currentSpeed > 0f)
        {
            bisSpeedDown = true;
            return;
        }

        StartAssassination();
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

        if (currentdistance <= stopDistance)
        {
            bIsApproaching = false;
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
            TryAssassination();
            return;
        }

        if (currentdistance > stopDistance)
        {
            float step = Mathf.Min(
                moveSpeed * Time.deltaTime,
                currentdistance - stopDistance
            );

            transform.rotation = Quaternion.LookRotation(offset.normalized);

            animator.SetFloat("MoveX", 0f, 0.1f, Time.deltaTime);
            animator.SetFloat("MoveY", 1f, 0.1f, Time.deltaTime);

            transform.Translate(Vector3.forward * step, Space.Self);

            offset = targetEnemy.transform.position - transform.position;
            offset.y = 0f;
            currentdistance = offset.magnitude;
        }

        if (currentdistance <= stopDistance + 0.001f)
        {
            bIsApproaching = false; 

            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);

            TryAssassination();
            return;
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
