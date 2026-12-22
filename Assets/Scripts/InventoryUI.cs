using Mirror;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private Sprite moonHerbIcon;
    [SerializeField] private Sprite fireFlowerIcon;
    [SerializeField] private Sprite magicMushroomIcon;

    private Sprite[] emptySlotSprites;

    [System.Serializable]
    public class InventorySlot
    {
        public Image slotImage;
        public TMP_Text amountText;
    }

    [SerializeField] private InventorySlot[] slots;

    // Панель инвентаря
    [SerializeField] private GameObject inventoryPanel;

    private PlayerInventory inventory;

    private void Start()
    {
        // При запуске игры инвентарь закрыт
        inventoryPanel.SetActive(false);

        StartCoroutine(WaitForInventory());

        emptySlotSprites = new Sprite[slots.Length];

        for (int i = 0; i < slots.Length; i++)
        {
            emptySlotSprites[i] = slots[i].slotImage.sprite;
        }
    }

    private void Update()
    {
        // Открываем и закрываем инвентарь клавишей Tab
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
        }
    }

    // Ждём появления локального игрового персонажа
    private IEnumerator WaitForInventory()
    {
        while (NetworkClient.active &&
               (NetworkClient.localPlayer == null ||
                NetworkClient.localPlayer.GetComponent<PlayerInventory>() == null))
        {
            yield return null;
        }

        if (!NetworkClient.active)
            yield break;

        inventory = NetworkClient.localPlayer.GetComponent<PlayerInventory>();

        inventory.items.Callback += OnInventoryChanged;

        RefreshInventory();
    }

    // Вызывается при изменении SyncList
    private void OnInventoryChanged(
        SyncList<Item>.Operation operation,
        int index,
        Item oldItem,
        Item newItem)
    {
        RefreshInventory();
    }

    // Обновляем отображение инвентаря
    private void RefreshInventory()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (i < inventory.items.Count)
            {
                Item item = inventory.items[i];

                slots[i].slotImage.sprite = GetItemIcon(item.type);
                slots[i].amountText.text = "×" + item.amount;
            }
            else
            {
                slots[i].slotImage.sprite = emptySlotSprites[i];
                slots[i].amountText.text = "";
            }
        }
    }

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.items.Callback -= OnInventoryChanged;
    }

    private Sprite GetItemIcon(ItemType type)
    {
        switch (type)
        {
            case ItemType.MoonHerb:
                return moonHerbIcon;

            case ItemType.FireFlower:
                return fireFlowerIcon;

            case ItemType.MagicMushroom:
                return magicMushroomIcon;

            default:
                return null;
        }
    }

}
