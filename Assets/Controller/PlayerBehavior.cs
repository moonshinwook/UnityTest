using NUnit.Framework.Internal.Commands;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SimplePlayer : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float AssassinationRange = 1.5f;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private SimpleEnemy targetEnemy;
    [SerializeField] private Transform AssassinationPoint;

    [SerializeField, Range(0f, 1f)]
    public float MatchEndTime = 0.1f;
    private Keyboard keyboard = Keyboard.current;



    private void Start()
    {
        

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
        if(!animator.GetBool("IsAssassinating") == true)
        {
            Move();
        }

        if(keyboard != null && keyboard.eKey.wasPressedThisFrame)
        {
            TryAssassination();
        }
    }

    public void Move()
    {
        if (keyboard == null)
        {
            Debug.LogError("Keyboard를 찾을 수 없습니다.");
            return;
        }

        float x = keyboard.aKey.isPressed ? -1f : keyboard.dKey.isPressed ? 1f : 0f;
        float z = keyboard.wKey.isPressed ? 1f : keyboard.sKey.isPressed ? -1f : 0f;

        Vector3 moveDirection = new Vector3(x, 0f, z).normalized;
        transform.position += moveDirection * moveSpeed * Time.deltaTime;

        animator.SetFloat("MoveX", x, 0.1f, Time.deltaTime);
        animator.SetFloat("MoveY", z, 0.1f, Time.deltaTime);


    }

    public void TryAssassination()
    {
        if (targetEnemy == null)
        {
            Debug.LogError("Target Enemy가 설정되지 않았습니다.");
            return;
        }

        if(animator.GetBool("IsAssassinating") == true)
        {
            Debug.Log("이미 암살 중입니다.");
            return;
        }

        animator.SetBool("IsAssassinating", true);
        animator.applyRootMotion = true;
        animator.Play("Base Layer.Assassination");
        animator.Update(0f); 

        MotionWarping();
        targetEnemy.Die();
    }

    public void EndAssassination()
    {
        animator.applyRootMotion = false;
        animator.SetBool("IsAssassinating", false);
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

    

}

    