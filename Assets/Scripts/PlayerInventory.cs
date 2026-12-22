using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : NetworkBehaviour
{
    public const int MaxSlots = 10;

    // Список ингредиентов, синхронизируемый между клиентами
    public readonly SyncList<Item> items = new SyncList<Item>();

    // Добавление ингредиента на сервере
    [Server]
    public bool AddItem(ItemType type, int amount)
    {
        if (type == ItemType.None || amount <= 0)
            return false;

        // Проверяем, есть ли такой ингредиент
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].type == type)
            {
                Item item = items[i];
                item.amount += amount;
                items[i] = item;
                return true;
            }
        }

        // Проверяем свободное место
        if (items.Count >= MaxSlots)
            return false;

        items.Add(new Item(type, amount));
        return true;
    }

    // Удаление ингредиента на сервере
    [Server]
    public bool RemoveItem(ItemType type, int amount)
    {
        if (amount <= 0)
            return false;

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].type == type)
            {
                Item item = items[i];

                if (item.amount < amount)
                    return false;

                item.amount -= amount;

                if (item.amount == 0)
                    items.RemoveAt(i);
                else
                    items[i] = item;

                return true;
            }
        }

        return false;
    }

    [Command]
    public void CmdTestAddItem()
    {
        AddItem(ItemType.MoonHerb, 1);
    }

    private void Update()
    {
        if (isLocalPlayer && Input.GetKeyDown(KeyCode.I))
        {
            CmdTestAddItem();
        }
    }
}
