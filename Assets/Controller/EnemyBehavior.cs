using UnityEngine;

public class SimpleEnemy : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SimplePlayer Player;

    public void Die()
    {
        if (animator.GetBool("bIsDead"))
            return;

        if (animator == null)
        {
            Debug.LogError("Enemy의 Animator를 연결해 주세요.", this);
            return;
        }


        animator.SetBool("bIsAttacking", true);

        animator.SetBool("bIsDead", true);
    }
}