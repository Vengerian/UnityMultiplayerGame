using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public enum ItemType
{
    None,
    MoonHerb,       // Лунная трава
    FireFlower,     // Огненный цветок
    MagicMushroom   // Волшебный гриб
}

[System.Serializable]
public struct Item
{
    public ItemType type;
    public int amount;

    public Item(ItemType type, int amount)
    {
        this.type = type;
        this.amount = amount;
    }
}
