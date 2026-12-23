using UnityEngine;

public class SimpleEnemy : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SimplePlayer Player;

    private static readonly int Parried = Animator.StringToHash("Parried");

    private bool canParry;
    private bool parrySuccess;
    private bool hitProcessed;
    private bool isAttacking;
    private bool isDead;

    public void StartAttack()
    {
        if (isDead || isAttacking)
            return;

        animator.ResetTrigger(Parried);
        isAttacking = true;
        canParry = false;
        parrySuccess = false;
        hitProcessed = false;

        animator.SetBool("bIsAttacking", true);
    }
    public void OpenParryWindow()
    {
        if (isAttacking && !isDead && !hitProcessed)
            canParry = true;
    }
    public void CloseParryWindow()
    {
        canParry = false;
    }

    public bool TryParry()
    {
        if (!canParry || parrySuccess ||
            hitProcessed || isDead)
            return false;

        animator.SetTrigger(Parried);
        parrySuccess = true;
        canParry = false;

        return true;
    }

    public void AttackHit()
    {
        if (isDead || hitProcessed || !isAttacking)
            return;

        hitProcessed = true;
        canParry = false;

        if (!parrySuccess)
        {
            Player.OnAttacked();
        }
    }

    public void EndAttack()
    {
        canParry = false;
        isAttacking = false;

        animator.SetBool("bIsAttacking", false);
    }

    public void Die()
    {
        if (isDead)
            return;

        animator.ResetTrigger(Parried);
        isDead = true;
        canParry = false;
        isAttacking = false;

        animator.SetBool("bIsAttacking", false);
        animator.SetBool("bIsDead", true);
    }
}