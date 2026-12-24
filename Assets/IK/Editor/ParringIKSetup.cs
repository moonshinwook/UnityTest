using UnityEngine;
using UnityEditor;
using UnityEngine.Animations.Rigging;

internal static class ParringIKSetup
{
    [MenuItem("Tools/Combat/Set Up Parring IK")]
    private static void SetUp()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var player = GameObject.Find("Player");
        var controller = player ? player.GetComponent<SimplePlayer>() : null;
        if (!controller)
        {
            Debug.LogError("Open SampleScene and check Player / SimplePlayer.");
            return;
        }
        var enemy = new SerializedObject(controller).FindProperty("targetEnemy").objectReferenceValue as SimpleEnemy;
        var a = player.GetComponent<Animator>();
        var b = enemy ? enemy.GetComponent<Animator>() : null;
        if (!a || !b || !a.isHuman || !b.isHuman)
        {
            Debug.LogError("Check Player's Target Enemy and both Humanoid Animators.", player);
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Set Up Parring IK");
        try
        {
            var ik = GetOrAdd<ParringIK>(player);
            var builder = GetOrAdd<RigBuilder>(player);
            var fields = new SerializedObject(ik);
            var left = fields.FindProperty("leftArmIK");
            var right = fields.FindProperty("rightArmIK");
            var rig = left.objectReferenceValue ? ((Component)left.objectReferenceValue).GetComponentInParent<Rig>() : null;
            if (!rig) rig = GetOrAdd<Rig>(Child(player.transform, "ParryRig", Vector3.zero).gameObject);
            if (!builder.layers.Exists(layer => layer.rig == rig))
            {
                Undo.RecordObject(builder, "Register rig");
                builder.layers.Add(new RigLayer(rig));
                PrefabUtility.RecordPrefabInstancePropertyModifications(builder);
            }

            Undo.RecordObject(ik, "Connect arm constraints");
            if (!left.objectReferenceValue)
            {
                var forearm = b.GetBoneTransform(HumanBodyBones.RightLowerArm);
                left.objectReferenceValue = Arm(rig, a, "LeftArmIK", HumanBodyBones.LeftHand,
                    Child(forearm, "ParryTarget", new Vector3(0.18f, 0, 0)));
            }
            if (!right.objectReferenceValue)
            {
                var head = b.GetBoneTransform(HumanBodyBones.Head);
                
                var face = Child(head, "FaceTarget", head.InverseTransformVector(
                    b.transform.up * 0.07f + b.transform.forward * 0.10f));
                var wrist = Child(face, "PunchWristTarget",
                    face.InverseTransformVector(b.transform.forward * 0.10f));
                right.objectReferenceValue = Arm(rig, a, "RightArmIK", HumanBodyBones.RightHand, wrist);
            }
            fields.ApplyModifiedProperties();
            Selection.activeGameObject = player;
            Debug.Log("ParringIK: arm constraints connected. Check PunchWristTarget and save the scene.", ik);
        }
        catch (System.Exception ex)
        {
            Undo.RevertAllDownToGroup(group);
            Debug.LogException(ex);
            return;
        }
        Undo.CollapseUndoOperations(group);
    }

    private static T GetOrAdd<T>(GameObject obj) where T : Component =>
        obj.TryGetComponent<T>(out var existing) ? existing : Undo.AddComponent<T>(obj);

    private static Transform Child(Transform parent, string childName, Vector3 position)
    {
        var child = parent.Find(childName);
        if (child) return child;
        child = new GameObject(childName).transform;
        Undo.RegisterCreatedObjectUndo(child.gameObject, "Create " + childName);
        Undo.SetTransformParent(child, parent, "Parent " + childName);
        child.localPosition = position;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
        return child;
    }

    private static TwoBoneIKConstraint Arm(Rig rig, Animator a, string label,
        HumanBodyBones hand, Transform target)
    {
        var tip = a.GetBoneTransform(hand);
        foreach (var existing in rig.GetComponentsInChildren<TwoBoneIKConstraint>(true))
            if (existing.data.tip == tip && existing.IsValid()) return existing;
        var arm = GetOrAdd<TwoBoneIKConstraint>(Child(rig.transform, label, Vector3.zero).gameObject);
        Undo.RecordObject(arm, "Configure " + label);
        arm.data.tip = tip;
        arm.data.mid = tip.parent;
        arm.data.root = tip.parent.parent;
        arm.data.target = target;
        arm.data.targetPositionWeight = 1f;
        arm.data.targetRotationWeight = 0f;
        arm.data.maintainTargetPositionOffset = false;
        arm.weight = 0f;
        if (!arm.IsValid()) throw new System.InvalidOperationException("Invalid IK chain: " + label);
        PrefabUtility.RecordPrefabInstancePropertyModifications(arm);
        return arm;
    }

}


