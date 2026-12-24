using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SimplePlayer : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float AssassinationRange = 3.5f;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SimpleEnemy targetEnemy;
    [SerializeField] private Transform arrivePoint;
    [SerializeField] private Transform targetPoint;
    [SerializeField] private GameObject crosshairUI;
    [SerializeField] private float arrivalDistance = 0.05f;
    [SerializeField] private float currentEnemyDistance;
    [SerializeField] private float currentPointDistance;
    [SerializeField, Range(0f, 1f)] public float matchEndTime = 0.5667f;
    private Keyboard keyboard = Keyboard.current;
    private Mouse mouse = Mouse.current;
    private float detectionDistance = 20f;
    private LayerMask detectionMask = ~0;
    private float rotationSpeed = 600f;
    private bool bIsApproaching = false;
    private Image crosshairImage;
    private Color defaultCrosshairColor;
    private float currentSpeed;

    private void Start()
    {
        currentSpeed = moveSpeed;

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
    }

    private void Update()
    {
        if (keyboard.f5Key.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        UpdateDistance();
        bool isEnemyDetected = Crosshair();

        if (crosshairImage != null)
        {
            crosshairImage.color = isEnemyDetected
                ? new Color(0f, 1f, 0f, defaultCrosshairColor.a)
                : defaultCrosshairColor;
        }
        if (keyboard != null && keyboard.eKey.wasPressedThisFrame
            && !bIsApproaching)
        {
            TryParring();
        }

        if (animator.GetBool("bIsAssassinating"))
        {
            if (keyboard != null && mouse.leftButton.wasPressedThisFrame && targetEnemy != null)
            {
                if (targetEnemy.TryParry())
                {
                    animator.SetTrigger("Dodge");
                }
            }
            return;
        }

        if (bIsApproaching)
        {
            ApproachToAssassination();
            return;
        }
        Move();

    }

    public void Move()
    {
        if (mainCamera == null)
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

        Quaternion cameraYaw = Quaternion.Euler(0f, mainCamera.transform.eulerAngles.y, 0f);
        Vector2 input = Vector2.ClampMagnitude(new Vector2(x, z), 1f);
        Vector3 moveDirection = cameraYaw * new Vector3(input.x, 0f, input.y);

        bool running = input.sqrMagnitude > 0.001f &&
            (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);

        currentSpeed = running ? moveSpeed * 2f : moveSpeed;

        if (input.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                cameraYaw,
                rotationSpeed * Time.deltaTime);

            transform.position += moveDirection * currentSpeed * Time.deltaTime;
        }

        Vector3 localMove = transform.InverseTransformDirection(moveDirection);


        float multiplier = running ? 2f : 1f;

        animator.SetFloat("MoveX", localMove.x * multiplier,
            0.1f, Time.deltaTime);

        animator.SetFloat("MoveY", localMove.z * multiplier,
            0.1f, Time.deltaTime);

    }

    public void TryParring()
    {

        if (targetEnemy == null || arrivePoint == null)
        {
            Debug.LogError("Target Enemy와 arrivePoint를 연결해 주세요.", this);
            return;
        }

        if (animator.GetBool("bIsAssassinating") == true || bIsApproaching)
        {
            Debug.Log("이미 전투 중입니다.");
            return;
        }

        if (currentEnemyDistance > AssassinationRange || !Crosshair())
        {
            return;
        }

        bIsApproaching = true;
    }
    public void EndAssassination()
    {
        animator.applyRootMotion = false;
        animator.SetBool("bIsAssassinating", false);
    }
    public void MotionWarping()
    {
        if (targetPoint == null || animator.isMatchingTarget)
            return;

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        if (!state.IsName("Base Layer.FinishAttack"))
            return;

        if (state.normalizedTime >= matchEndTime)
            return;

        Vector3 targetPosition = targetPoint.position;
        targetPosition.y = transform.position.y;

        animator.MatchTarget(
            targetPosition,
            targetPoint.rotation,
            AvatarTarget.Root,
            new MatchTargetWeightMask(
                new Vector3(1f, 0f, 1f),
                1f
            ),
            state.normalizedTime,
            matchEndTime
        );
    }
    public void ApproachToAssassination()
    {

        if (targetEnemy == null || arrivePoint == null || moveSpeed <= 0f)
        {
            bIsApproaching = false;
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
            return;
        }

        Vector3 arrivePosition = arrivePoint.position;
        arrivePosition.y = transform.position.y;

        Vector3 offset = targetEnemy.transform.position - transform.position;
        offset.y = 0f;

        if (currentPointDistance > arrivalDistance)
        {
            if (offset.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(offset.normalized),
                    rotationSpeed * Time.deltaTime
                );
            }

            transform.position = Vector3.MoveTowards(
                transform.position,
                arrivePosition,
                currentSpeed * Time.deltaTime
            );

            float multiplier = currentSpeed / moveSpeed;

            animator.SetFloat("MoveX", 0f, 0.1f, Time.deltaTime);

            animator.SetFloat("MoveY", multiplier, 0.1f, Time.deltaTime);

            return;
        }

        if (currentPointDistance <= arrivalDistance)
        {
            bIsApproaching = false;
        }

        Debug.Log("패링 포인트 도착");

        Vector3 finalPosition = arrivePoint.position;
        finalPosition.y = transform.position.y;

        transform.SetPositionAndRotation(
            finalPosition,
            arrivePoint.rotation
        );

        animator.applyRootMotion = true;
        animator.SetBool("bIsAssassinating", true);

        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);

        targetEnemy.GetComponent<CapsuleCollider>().isTrigger = true;
        targetEnemy.StartAttack();
    }

    public bool Crosshair()
    {
        if (mainCamera == null)
        {
            return false;
        }

        Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit,
        detectionDistance, detectionMask,
        QueryTriggerInteraction.Ignore))
        {

            return hit.collider.GetComponentInParent<SimpleEnemy>() != null;
        }

        return false;
    }

    private void UpdateDistance()
    {
        if (targetEnemy != null)
        {
            Vector3 enemyOffset =
                targetEnemy.transform.position - transform.position;

            enemyOffset.y = 0f;

            currentEnemyDistance = enemyOffset.magnitude;
        }
        else
        {
            currentEnemyDistance = float.PositiveInfinity;
        }

        if (arrivePoint != null)
        {
            Vector3 pointOffset =
                arrivePoint.position - transform.position;

            pointOffset.y = 0f;

            currentPointDistance = pointOffset.magnitude;
        }
        else
        {
            currentPointDistance = float.PositiveInfinity;
        }
    }

    public void OnAttacked()
    {
        animator.SetTrigger("Attacked");
    }

    public void EndParring()
    {
        EndAssassination();

        if (targetEnemy != null)
        {
            targetEnemy.GetComponent<CapsuleCollider>().isTrigger = false;
        }
    }

    public void FinishAttackHit()
    {
        if (targetEnemy != null)
        {
            targetEnemy.Die();
        }
    }
}
