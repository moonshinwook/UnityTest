using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SimplePlayer : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 2.5f;

    [SerializeField] private float finisherRange = 1.5f;

    [SerializeField] private Transform cameraTransform;

    [SerializeField] private SimpleEnemy targetEnemy;

    [SerializeField] private Transform AssassinationPoint;

    [SerializeField, Range(0.01f, 0.6f)]
    private float matchEndTime = 0.1f;

    private bool matchRequested;
    private bool isAttacking;
    private int assassinationStartFrame;
    private int demoMovementFrame = -1;
    [SerializeField] private bool TestMode;
    public bool IsAttacking => isAttacking;


    private void Start()
    {
        if (animator == null)
        {
            Debug.LogError("Player의 Animator 칸을 연결해 주세요.", this);
            enabled = false;
            return;
        }
        animator.applyRootMotion = true;
        animator.Play("Base Layer.BS_Walk", 0, 0f);
    }

    private void Update()
    {
        PlayAssassination();
    }
    private void OnAnimatorMove()
    {
        if (animator == null || (!isAttacking && demoMovementFrame == Time.frameCount))
            return;

        Vector3 movement = animator.deltaPosition;
        movement.y = 0f;

        transform.position += movement;
        transform.rotation *= animator.deltaRotation;
    }

    #region PlayerController
    public void PlayAssassination()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.f5Key.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (isAttacking)
        {
            AnimatorStateInfo state =
                animator.GetCurrentAnimatorStateInfo(0);

            if (!state.IsName("Base Layer.Assassination"))
            {
                if (Time.frameCount <= assassinationStartFrame + 1)
                    return;
                EndAssassination();
                return;
            }

            MotionWarping();

            if (state.normalizedTime < 1f)
                return;

            EndAssassination();

            return;
        }

        if (TestMode || keyboard == null)
            return;

        if (keyboard.eKey.wasPressedThisFrame)
        {
            if (TryAssassination())
                return;
        }
    } 

    public bool TryAssassination()
    {
        if (!isActiveAndEnabled || animator == null || isAttacking)
            return false;

        if (targetEnemy == null || AssassinationPoint == null)
        {
            Debug.LogWarning(
                "Target Enemy와 AssassinationPoint를 연결해 주세요.", this);

            return false;
        }

        matchRequested = false;
        isAttacking = true;
        assassinationStartFrame = Time.frameCount;

        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);

        animator.Play("Base Layer.Assassination", 0, 0f);

        targetEnemy.Die();

        return true;
    }

    public void EndAssassination()
    {
        if (!isAttacking)
            return;
        isAttacking = false;
        if (animator != null)
        {
            animator.InterruptMatchTarget(false);
            animator.Play("Base Layer.BS_Walk", 0, 0f);
        }
    }

    public void Move()
    {
        if (isAttacking || animator == null)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        Vector2 input = Vector2.zero;

        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;

        input = Vector2.ClampMagnitude(input, 1f);

        animator.SetFloat("MoveX", input.x);
        animator.SetFloat("MoveY", input.y);

        Vector3 direction = transform.right * input.x + transform.forward * input.y;

        transform.position += direction * moveSpeed * Time.deltaTime;
    }

    public bool MoveToDemoTarget(Transform target, float stopDistance)
    {
        if (target == null || animator == null || isAttacking)
            return false;

        // Demo movement already applies its own translation this frame.
        demoMovementFrame = Time.frameCount;
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;

        float distance = toTarget.magnitude;

        if (distance <= stopDistance)
        {
            StopDemoMovement();
            return true;
        }

        Vector3 direction = toTarget / distance;

        transform.rotation =
            Quaternion.LookRotation(direction, Vector3.up);

        Vector3 localDirection =
            transform.InverseTransformDirection(direction);

        animator.SetFloat("MoveX", localDirection.x);
        animator.SetFloat("MoveY", localDirection.z);

        float step = Mathf.Min(
            moveSpeed * Time.deltaTime,
            distance - stopDistance);

        transform.position += direction * step;
        toTarget = target.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude <= stopDistance + 0.001f)
        {
            StopDemoMovement();
            return true;
        }

        return false;
    }

    public void StopDemoMovement()
    {
        if (animator == null)
            return;

        animator.SetFloat("MoveX", 0f);
        animator.SetFloat("MoveY", 0f);
    }

    void MotionWarping()
    {
        if (matchRequested)
            return;

        matchRequested = true;
        float progress = Mathf.Max(0f, animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        if (progress >= matchEndTime)
            return;

        animator.MatchTarget(
            AssassinationPoint.position,
            AssassinationPoint.rotation,
            AvatarTarget.Root,
            new MatchTargetWeightMask(new Vector3(1f, 0f, 1f), 1f),
            progress,
            matchEndTime);

    }

}


    #endregion
