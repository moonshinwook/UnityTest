using UnityEngine;
using UnityEngine.Animations.Rigging;

[RequireComponent(typeof(Animator))]
public sealed class ParringIK : MonoBehaviour
{
    [Header("Parry")]
    [SerializeField] TwoBoneIKConstraint leftArmIK;
    [SerializeField] AnimationCurve contact = new(new(0.08f, 0), new(0.2f, 1), new(0.27f, 1), new(0.42f, 0));
    [SerializeField] Vector3 palmCenter = new(-0.075f, 0, 0), fistCenter = new(0.09f, 0, 0);
    [SerializeField, Range(0, 0.12f)] float handSpacing = 0.06f;

    [Header("Counter")]
    [SerializeField] TwoBoneIKConstraint rightArmIK;
    [SerializeField] AnimationCurve punchContact = new(new(24f/60, 0), new(33f/60, 1), new(34f/60, 1), new(38f/60, 0));

    [Header("Enemy punch - Zombie Punching")]
    [SerializeField] Vector3 faceOffset = new(0, 0.07f, 0.11f);
    [SerializeField] AnimationCurve hitContact = new(new(0.294f, 0), new(0.329f, 1), new(0.337f, 1), new(0.365f, 0));

    Animator player, enemy;
    Transform head, fist, spine, leftFoot, rightFoot;

    void Awake()
    {
        player = GetComponent<Animator>();
        if (leftArmIK && leftArmIK.data.target)
            enemy = leftArmIK.data.target.GetComponentInParent<Animator>();
        if (!enemy || enemy == player || !enemy.isHuman || !player.isHuman) return;

        leftArmIK.data.targetRotationWeight = 0;
        head = player.GetBoneTransform(HumanBodyBones.Head);
        fist = enemy.GetBoneTransform(HumanBodyBones.RightHand);
        spine = enemy.GetBoneTransform(HumanBodyBones.Spine);
        leftFoot = enemy.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightFoot = enemy.GetBoneTransform(HumanBodyBones.RightFoot);
    }

    static AnimatorStateInfo State(Animator a) => a.IsInTransition(0)
        ? a.GetNextAnimatorStateInfo(0) : a.GetCurrentAnimatorStateInfo(0);

    float ParryWeight(AnimatorStateInfo p)
    {
        if (!p.IsName("Base Layer.Dodging")) return 0;
        if (!fist) return contact.Evaluate(p.normalizedTime);
        var e = State(enemy);
        if (e.IsName("Base Layer.Parried")) return contact.Evaluate(0.2f + e.normalizedTime * e.length * 1.9f);
        if (e.IsName("Base Layer.Attack")) return contact.Evaluate(0.2f + (e.normalizedTime - 0.326087f) * e.length * 1.5f);
        return 0;
    }

    void Update()
    {
        var p = State(player);
        if (leftArmIK) leftArmIK.weight = ParryWeight(p);
        if (rightArmIK) rightArmIK.weight = p.IsName("Base Layer.FinishAttack") ? punchContact.Evaluate(p.normalizedTime) : 0;
    }

    void OnDisable()
    {
        if (leftArmIK) leftArmIK.weight = 0;
        if (rightArmIK) rightArmIK.weight = 0;
    }

    void LateUpdate()
    {
        if (!enemy || !fist || !head || !enemy.isActiveAndEnabled) return;
        var p = State(player);
        if (p.IsName("Base Layer.Dodging"))
        {
            if (!leftArmIK || !leftArmIK.isActiveAndEnabled) return;
            var palm = leftArmIK.data.tip;
            var target = fist.TransformPoint(fistCenter) - transform.forward * handSpacing;
            SolveTwoBone(palm, target - palm.TransformVector(palmCenter), ParryWeight(p));
            return;
        }

        var e = State(enemy);
        if (!e.IsName("Base Layer.Attack") || !(p.IsName("Base Layer.AttackIdle") || p.IsName("Base Layer.Attacked"))) return;
        float weight = Mathf.Clamp01(hitContact.Evaluate(e.normalizedTime));
        if (weight > 0) Punch(head.position + transform.rotation * faceOffset, weight);
    }

    void Punch(Vector3 face, float weight)
    {
        var elbow = fist.parent;
        var shoulder = elbow.parent;
        const float knuckles = 0.115f;
        float reach = Vector3.Distance(fist.position, elbow.position) + Vector3.Distance(elbow.position, shoulder.position) + knuckles - 0.005f;
        Lean(shoulder.parent);
        Lean(spine);
        void Lean(Transform joint)
        {
            if (!joint || Vector3.Distance(shoulder.position, face) <= reach) return;
            var arm = shoulder.position - joint.position;
            var goal = face - joint.position;
            if (arm.sqrMagnitude < 1e-8f || goal.sqrMagnitude < 1e-8f) return;
            float cosine = (arm.sqrMagnitude + goal.sqrMagnitude - reach * reach) / (2 * arm.magnitude * goal.magnitude);
            float turn = Vector3.Angle(arm, goal) - Mathf.Acos(Mathf.Clamp(cosine, -1, 1)) * Mathf.Rad2Deg;
            joint.rotation = Quaternion.AngleAxis(Mathf.Clamp(turn, 0, 34f) * weight, Vector3.Cross(arm, goal)) * joint.rotation;
        }
        
        float gap = Vector3.Distance(face, shoulder.position) - reach;
        if (gap > 0 && leftFoot && rightFoot && spine)
        {
            Vector3 l = leftFoot.position, r = rightFoot.position;
            Vector3 forward = Vector3.ProjectOnPlane(face - shoulder.position, Vector3.up).normalized;
            spine.parent.position += forward * (Mathf.Min(gap * 1.18f, 0.20f) * weight);
            SolveTwoBone(leftFoot, l, 1);
            SolveTwoBone(rightFoot, r, 1);
        }
        var direction = (face - shoulder.position).normalized;
        fist.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(fist.right, direction), weight) * fist.rotation;
        SolveTwoBone(fist, face - direction * knuckles, weight);
    }

    static void SolveTwoBone(Transform tip, Vector3 target, float weight)
    {
        if (weight <= 0) return;
        Transform mid = tip.parent, root = mid.parent;
        Vector3 upper = mid.position - root.position;
        Vector3 lower = tip.position - mid.position;
        Vector3 line = Vector3.Lerp(tip.position, target, weight) - root.position;
        float a = upper.magnitude, b = lower.magnitude;
        if (line.sqrMagnitude < 1e-8f || Mathf.Min(a, b) < 1e-4f) return;
        Vector3 axis = line.normalized;
        Vector3 bend = Vector3.ProjectOnPlane(upper, axis);
        if (bend.sqrMagnitude < 1e-8f) return;
        float d = Mathf.Clamp(line.magnitude, Mathf.Abs(a - b) + 0.0001f, a + b - 0.0001f);
        float x = (a * a - b * b + d * d) / (2f * d);
        Vector3 newUpper = axis * x + bend.normalized * Mathf.Sqrt(Mathf.Max(0f, a * a - x * x));
        Quaternion rotation = tip.rotation;
        root.rotation = Quaternion.FromToRotation(upper, newUpper) * root.rotation;
        mid.rotation = Quaternion.FromToRotation(tip.position - mid.position,
            axis * d - newUpper) * mid.rotation;
        tip.rotation = rotation;
    }
}
