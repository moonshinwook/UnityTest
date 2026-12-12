using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;
using Unity.Properties;

[Serializable, GeneratePropertyBag]
[NodeDescription(name: "Perform Assassination", story: "[Player] performs assassination", category: "Action", id: "37b7b4b334e176313cdda651ebcc9c78")]
public partial class PerformAssassinationAction : Action
{
    [SerializeReference]
    public BlackboardVariable<GameObject> Player;
    private SimplePlayer simplePlayer;

    protected override Status OnStart()
    {
        simplePlayer = null;

        if (Player == null || Player.Value == null)
        {
            Debug.LogWarning(
                "Perform Assassination: Player를 연결해 주세요.");

            return Status.Failure;
        }
        simplePlayer = Player.Value.GetComponent<SimplePlayer>();

        if (simplePlayer == null || !simplePlayer.isActiveAndEnabled)
        {
            Debug.LogWarning(
                "Perform Assassination: 활성화된 SimplePlayer가 필요합니다.",
                Player.Value);

            return Status.Failure;
        }

        if (!simplePlayer.TryAssassination())
        {
            Debug.LogWarning(
                "암살 시작 실패: 거리, 각도, 대상 연결 상태를 확인하세요.",
                Player.Value);

            return Status.Failure;
        }

        return Status.Running;
    }

    protected override Status OnUpdate()
    {
        if (simplePlayer == null || !simplePlayer.isActiveAndEnabled)
            return Status.Failure;

        return simplePlayer.IsAttacking
            ? Status.Running
            : Status.Success;
    }

    protected override void OnEnd()
    {
        if (simplePlayer != null)
            simplePlayer.EndAssassination();
        simplePlayer = null;
    }
}

