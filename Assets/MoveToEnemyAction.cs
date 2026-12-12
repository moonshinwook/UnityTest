using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Move To Enemy", story: "[Player] moves to [Enemy]", category: "Action", id: "c0eacb788166c2da6556f92cb97bf260")]
public partial class MoveToEnemyAction : Action
{
    [SerializeReference]
    public BlackboardVariable<GameObject> Player;

    [SerializeReference]
    public BlackboardVariable<GameObject> Enemy;

    private SimplePlayer simplePlayer;
    private Transform enemyTransform;
    private float elapsedTime;

    protected override Status OnStart()
    {
        simplePlayer = null;
        enemyTransform = null;
        elapsedTime = 0f;

        if (Player == null || Player.Value == null ||
            Enemy == null || Enemy.Value == null)
        {
            Debug.LogWarning("Move To Enemy: Player와 Enemy를 연결하세요.");
            return Status.Failure;
        }

        simplePlayer = Player.Value.GetComponent<SimplePlayer>();
        enemyTransform = Enemy.Value.transform;

        if (simplePlayer == null || !simplePlayer.isActiveAndEnabled)
        {
            Debug.LogWarning("Move To Enemy: 활성화된 SimplePlayer가 필요합니다.");
            return Status.Failure;
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (simplePlayer == null ||
            !simplePlayer.isActiveAndEnabled ||
            enemyTransform == null ||
            simplePlayer.IsAttacking)
        {
            return Status.Failure;
        }

        bool arrived =
            simplePlayer.MoveToDemoTarget(enemyTransform, 1.4f);

        if (arrived)
            return Status.Success;
        elapsedTime += Time.deltaTime;
        if (elapsedTime >= 10f)
        {
            Debug.LogWarning("Move To Enemy: approach timed out.");
            return Status.Failure;
        }
        return Status.Running;
    }

    protected override void OnEnd()
    {
        if (simplePlayer != null)
            simplePlayer.StopDemoMovement();

        simplePlayer = null;
        enemyTransform = null;
        elapsedTime = 0f;
    }
}

