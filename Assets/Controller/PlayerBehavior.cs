using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
public class SimplePlayer : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float AssassinationRange = 3.5f;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private SimpleEnemy targetEnemy;
    [SerializeField] private Transform AssassinationPoint;
    [SerializeField] private GameObject crosshairUI;
    [SerializeField] private Camera aimCamera;
    private float detectionDistance = 20f;
    private LayerMask detectionMask = ~0;
    [SerializeField, Range(0f, 1f)] public float MatchEndTime = 0.1f;
    private float rotationSpeed = 540f;
    private Keyboard keyboard = Keyboard.current;
    private Mouse mouse = Mouse.current;

    [SerializeField] private float currentEnemyDistance;
    [SerializeField] private float currentPointDistance;
    private bool bparringTime;
    public bool IsParring => bparringTime;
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
        animator.Play("Base Layer.BS_Walk", 0, 0f);
    }

    private void Update()
    {
        if (keyboard != null && keyboard.f5Key.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        UpdateDistance();
        if (bparringTime)
        {
            return;
        }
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
            TryAssassination();
        }

        if (animator.GetBool("bIsAssassinating"))
        {
            return;
        }

        if (bIsApproaching)
        {
            ApproachToAssassination();
            return;
        }

        Move();

    }

    private void UpdateDistance()
    {
        if (targetEnemy != null)
        {
            Vector3 enemyOffset = targetEnemy.transform.position - transform.position;

            enemyOffset.y = 0f;

            currentEnemyDistance = enemyOffset.magnitude;
        }
        else
        {
            currentEnemyDistance = float.PositiveInfinity;
        }

        if (AssassinationPoint != null)
        {
            Vector3 pointOffset =
                AssassinationPoint.position - transform.position;

            pointOffset.y = 0f;

            currentPointDistance = pointOffset.magnitude;
        }
        else
        {
            currentPointDistance = float.PositiveInfinity;
        }
    }
    public void Move()
    {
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

    public void TryAssassination()
    {

        if (targetEnemy == null || AssassinationPoint == null)
        {
            Debug.LogError("Target Enemy와 Assassination Point를 연결해 주세요.", this);
            return;
        }

        if (!Crosshair(true))
        {
            return;
        }


        if (animator.GetBool("bIsAssassinating") == true || bIsApproaching)
        {
            Debug.Log("이미 암살 중입니다.");
            return;
        }

        UpdateDistance();

        if (currentEnemyDistance > AssassinationRange)
        {
            return;
        }

        bIsApproaching = true;
    }
    public void ApproachToAssassination()
    {

        if (targetEnemy == null || AssassinationPoint == null || moveSpeed <= 0f)
        {
            bIsApproaching = false;
            animator.SetFloat("MoveX", 0f);
            animator.SetFloat("MoveY", 0f);
            return;
        }

        Vector3 targetPosition = AssassinationPoint.position - AssassinationPoint.forward * 0.5f;
        targetPosition.y = transform.position.y;
        
        Vector3 offset = targetPosition - transform.position;

        if (offset.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(offset.normalized),
                rotationSpeed * Time.deltaTime
            );

            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                currentSpeed * Time.deltaTime
            );

            float multiplier = currentSpeed / moveSpeed;

            animator.SetFloat("MoveX", 0f, 0.1f, Time.deltaTime);

            animator.SetFloat("MoveY", multiplier, 0.1f, Time.deltaTime);

            return;
        }

        transform.position = targetPosition;

        bIsApproaching = false;

        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);

        Debug.Log("암살 포인트 도착");

        StartCoroutine(Parring());
    }
    public void StartAssassination()
    {
        animator.SetBool("bIsAssassinating", true);

        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);

        transform.rotation = Quaternion.Euler(
            0f,
            AssassinationPoint.eulerAngles.y,
            0f
        );

        animator.applyRootMotion = true;
        animator.Play("Base Layer.Assassination", 0, 0f);

        animator.Update(0f);

        MotionWarping();
        targetEnemy.Die();
    }
    public void MotionWarping()
    {
        animator.MatchTarget(
            AssassinationPoint.position,
            AssassinationPoint.rotation,
            AvatarTarget.Root,
            new MatchTargetWeightMask(new Vector3(1f, 0f, 1f), 1f),
            0f,
            MatchEndTime
        );
    }    
    public void EndAssassination()
    {
        animator.applyRootMotion = false;
        animator.SetBool("bIsAssassinating", false);
    }

    public IEnumerator Parring()
    {
        if (bparringTime || targetEnemy == null ||
               targetEnemy.bisDead || AssassinationPoint == null)
        {
            yield break;
        }

        Animator enemyAnimator =
            targetEnemy.GetComponentInChildren<Animator>();

        if (enemyAnimator == null)
        {
            Debug.LogError("Enemy Animator를 찾을 수 없습니다.");
            yield break;
        }

        bparringTime = true;

        bool parringSuccess = false;
        bool inputConfirmed = false;

        Quaternion originalRotation =
            targetEnemy.transform.rotation;

        Vector3 direction =
            transform.position - targetEnemy.transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            targetEnemy.transform.rotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.LookRotation(-direction);
        }

        enemyAnimator.Play("Base Layer.ZombieAttack", 0, 0f);
        enemyAnimator.Update(0f);

        Debug.Log("패링 시작");

        AnimatorClipInfo[] clipInfo =
            enemyAnimator.GetCurrentAnimatorClipInfo(0);

        if (clipInfo.Length == 0 || 
            !enemyAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.ZombieAttack"))
        {
            Debug.LogError("ZombieAttack 상태를 확인하세요.");

            targetEnemy.transform.rotation = originalRotation;
            bparringTime = false;

            yield break;
        }

        AnimationClip attackClip = clipInfo[0].clip;
 
        while (true)
        {
            AnimatorStateInfo stateInfo =
                enemyAnimator.GetCurrentAnimatorStateInfo(0);

            if (!stateInfo.IsName("Base Layer.ZombieAttack"))
            {
                break;
            }

            int currentFrame = Mathf.FloorToInt(
                stateInfo.normalizedTime *
                attackClip.length *
                attackClip.frameRate
            );


            if (!inputConfirmed && currentFrame <= 33)
            {
                mouse = Mouse.current;

                if (mouse != null)
                {
                    if (mouse.rightButton.wasPressedThisFrame ||
                        mouse.middleButton.wasPressedThisFrame ||
                        mouse.forwardButton.wasPressedThisFrame ||
                        mouse.backButton.wasPressedThisFrame)
                    {
                        parringSuccess = false;
                        inputConfirmed = true;

                        Debug.Log($"패링 실패 입력 : {currentFrame}프레임");
                    }

                    else if (mouse.leftButton.wasPressedThisFrame)
                    {
                        parringSuccess = true;
                        inputConfirmed = true;

                        Debug.Log($"패링 성공 입력 : {currentFrame}프레임");
                    }
                }
            }

            if (currentFrame >= 33)
            {
                break;
            }

            yield return null;
        }

        if (parringSuccess)
        {
            Debug.Log("패링 성공");

            animator.Play("Base Layer.DodgingBack", 0, 0f);

            while (enemyAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            {
                yield return null;
            }

            StartAssassination();
        }
        else
        {
            Debug.Log("패링 실패");

            animator.SetBool("bIsAssassinating", false);

            animator.applyRootMotion = false;

            animator.Play("Base Layer.IsAttacked", 0, 0f);
            animator.Update(0f);

            while (true)
            {
                AnimatorStateInfo hitState =
                    animator.GetCurrentAnimatorStateInfo(0);

                if (!hitState.IsName("Base Layer.IsAttacked") ||
                    hitState.normalizedTime >= 1f)
                {
                    break;
                }

                yield return null;
            }

            animator.Play("Base Layer.BS_Walk", 0, 0f);

            enemyAnimator.Play("Base Layer.Idle", 0, 0f);
        }

        bparringTime = false;
    }


    public bool Crosshair(bool setTarget = false)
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
            SimpleEnemy enemy =
               hit.collider.GetComponentInParent<SimpleEnemy>();

            if (enemy == null || enemy.bisDead)
                return false;

            if (setTarget)
            {
                targetEnemy = enemy;
                AssassinationPoint = enemy.transform.Find("AssassinationPoint");
            }

            return true;
        }

        return false;
    }

}
