using UnityEngine;

public class SimpleEnemy : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SimplePlayer Player;

    private bool isDead;
    private bool isAttacking;
    public void Die()
    {
        if (isDead)
            return;

        if (animator == null)
        {
            Debug.LogError("Enemy의 Animator를 연결해 주세요.", this);
            return;
        }

        isDead = true;
        
        animator.Play("Base Layer.Choke", 0, 0f);
        GetComponent<CapsuleCollider>().isTrigger = true;

    }
}