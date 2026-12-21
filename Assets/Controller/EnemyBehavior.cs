using UnityEngine;
using System.Collections;
public class SimpleEnemy : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private SimplePlayer Player;

    public bool bisDead;
    public void Die()
    {
        if (bisDead)
            return;

        if (animator == null)
        {
            Debug.LogError("Enemy의 Animator를 연결해 주세요.", this);
            return;
        }

        bisDead = true;
        animator.applyRootMotion = true;
        animator.Play("Base Layer.Choke", 0, 0f);
        GetComponent<CapsuleCollider>().isTrigger = true;

    }
}

//    public IEnumerator AttackRotation(Quaternion targetRotation)
//    {
//        Quaternion startRotation = transform.rotation;

//        while (!bisDead)
//        {
//            AnimatorStateInfo stateInfo =
//                animator.GetCurrentAnimatorStateInfo(0);

//            if (!stateInfo.IsName("Base Layer.ZombieAttack"))
//            {
//                yield break;
//            }

//            float progress = Mathf.Clamp01(stateInfo.normalizedTime);

//            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

//            transform.rotation = Quaternion.Slerp(
//                startRotation,
//                targetRotation,
//                smoothProgress
//            );

//            if (progress >= 1f)
//            {
//                transform.rotation = targetRotation;
//                yield break;
//            }

//            yield return null;
//        }
//    }
//}