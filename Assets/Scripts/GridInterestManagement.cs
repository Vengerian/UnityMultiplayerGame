using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridInterestManagement : InterestManagement
{
    [Header("Настройки сетки")]
    [SerializeField] private float mapSize = 200f;
    [SerializeField] private float zoneSize = 20f;

    [Header("Радиус видимости")]
    [SerializeField] private int neighboringZones = 1;

    [Header("Обновление")]
    [SerializeField] private float rebuildInterval = 1f;

    private float rebuildTimer;

    private Vector2Int GetZone(Vector3 position)
    {
        int x = Mathf.FloorToInt(
            (position.x + mapSize / 2f) / zoneSize
        );

        int z = Mathf.FloorToInt(
            (position.z + mapSize / 2f) / zoneSize
        );

        return new Vector2Int(x, z);
    }

    public override bool OnCheckObserver(
        NetworkIdentity identity,
        NetworkConnectionToClient newObserver)
    {
        // Все объекты, кроме тестовых NPC, видны всем игрокам.
        bool isTestNPC = identity.GetComponent<TestNPCMovement>() != null;
        bool isIngredient = identity.GetComponent<GatherableItem>() != null;

        // Все остальные объекты видны всем игрокам.
        if (!isTestNPC && !isIngredient)
            return true;

        if (newObserver.identity == null)
            return false;

        Vector2Int objectZone =
            GetZone(identity.transform.position);

        Vector2Int playerZone =
            GetZone(newObserver.identity.transform.position);

        return Mathf.Abs(objectZone.x - playerZone.x) <= neighboringZones &&
               Mathf.Abs(objectZone.y - playerZone.y) <= neighboringZones;
    }

    public override void OnRebuildObservers(
        NetworkIdentity identity,
        HashSet<NetworkConnectionToClient> newObservers)
    {
        foreach (NetworkConnectionToClient connection
                 in NetworkServer.connections.Values)
        {
            if (OnCheckObserver(identity, connection))
                newObservers.Add(connection);
        }
    }

    private void Update()
    {
        if (!NetworkServer.active)
            return;

        rebuildTimer += Time.deltaTime;

        if (rebuildTimer < rebuildInterval)
            return;

        rebuildTimer = 0f;

        foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
        {
            NetworkServer.RebuildObservers(identity, false);
        }
    }
}
