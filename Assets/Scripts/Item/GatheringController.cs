using Mirror;
using System.Collections.Generic;
using System.Data;
using UnityEngine;


public class GatheringController : NetworkBehaviour
{
    [SerializeField] private float gatherDistance = 2f;

    private void Update()
    {
        if (!isLocalPlayer)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            FindAndGatherItem();
        }
    }

    // Ищем ближайший ингредиент рядом с игроком
    private void FindAndGatherItem()
    {
        Collider[] colliders = Physics.OverlapSphere(
            transform.position,
            gatherDistance,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        );

        GatherableItem nearestItem = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider col in colliders)
        {
            GatherableItem item = col.GetComponentInParent<GatherableItem>();

            if (item == null)
                continue;

            float distance = Vector3.Distance(
                transform.position,
                item.transform.position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestItem = item;
            }
        }

        if (nearestItem == null)
            return;

        NetworkIdentity identity = nearestItem.GetComponent<NetworkIdentity>();

        if (identity != null)
            CmdTryGather(identity.netId);
    }

    // Отправляем запрос серверу
    [Command]
    private void CmdTryGather(uint itemNetId)
    {
        // Получаем компонент игрового персонажа
        GamePlayerController player = GetComponent<GamePlayerController>();

        // Собирать растения может только гном
        if (player == null || player.role != PlayerRole.Dwarf)
            return;

        if (!NetworkServer.spawned.TryGetValue(
            itemNetId, out NetworkIdentity itemIdentity))
            return;

        GatherableItem item =
            itemIdentity.GetComponent<GatherableItem>();

        PlayerInventory inventory = GetComponent<PlayerInventory>();

        if (item == null || inventory == null)
            return;

        // Повторно проверяем расстояние на сервере
        float distance = Vector3.Distance(
            transform.position,
            item.transform.position
        );

        if (distance > gatherDistance)
            return;

        item.TryGather(inventory);
    }
}
