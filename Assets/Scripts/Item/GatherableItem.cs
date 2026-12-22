using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class GatherableItem : NetworkBehaviour
{
    [SerializeField] private ItemType itemType = ItemType.MoonHerb;
    [SerializeField] private int amount = 1;
    [SerializeField] private float respawnTime = 10f;

    [SyncVar(hook = nameof(OnAvailableChanged))]
    private bool isAvailable = true;

    private Renderer[] plantRenderers;
    private Collider[] plantColliders;

    [Header("Визуальный эффект")]
    [SerializeField] private GameObject gatherEffectPrefab;

    private void Awake()
    {
        plantRenderers = GetComponentsInChildren<Renderer>(true);
        plantColliders = GetComponentsInChildren<Collider>(true);
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        SetPlantVisible(isAvailable);
    }

    [Server]
    public bool TryGather(PlayerInventory inventory)
    {
        if (!isAvailable || inventory == null)
            return false;

        bool added = inventory.AddItem(itemType, amount);

        if (!added)
            return false;

        // Начисляем команде очки за успешный сбор.
        TeamScore teamScore = FindFirstObjectByType<TeamScore>();

        if (teamScore != null)
        {
            teamScore.AddScore(amount);
        }
        else
        {
            Debug.LogError("TeamScore не найден! Очки не начислены.");
        }

        Vector3 effectPosition = transform.position;

        RpcPlayGatherEffect(effectPosition);

        isAvailable = false;
        SetPlantVisible(false);

        StartCoroutine(RespawnPlant());

        return true;
    }

    [Server]
    private IEnumerator RespawnPlant()
    {
        yield return new WaitForSeconds(respawnTime);

        isAvailable = true;
        SetPlantVisible(true);

        Debug.Log(itemType + " снова появился!");
    }

    private void OnAvailableChanged(bool oldValue, bool newValue)
    {
        SetPlantVisible(newValue);
    }

    private void SetPlantVisible(bool visible)
    {
        foreach (Renderer plantRenderer in plantRenderers)
            plantRenderer.enabled = visible;

        foreach (Collider plantCollider in plantColliders)
            plantCollider.enabled = visible;
    }

    [ClientRpc]
    private void RpcPlayGatherEffect(Vector3 position)
    {
        if (gatherEffectPrefab == null)
            return;

        GameObject effect = Instantiate(
            gatherEffectPrefab,
            position,
            Quaternion.identity
        );

        Destroy(effect, 2f);
    }
}
