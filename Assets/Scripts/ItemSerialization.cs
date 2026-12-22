using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ItemSerialization
{
    public static void WriteItem(
        this NetworkWriter writer,
        Item item)
    {
        writer.WriteInt((int)item.type);
        writer.WriteInt(item.amount);
    }

    public static Item ReadItem(this NetworkReader reader)
    {
        ItemType type = (ItemType)reader.ReadInt();
        int amount = reader.ReadInt();

        return new Item(type, amount);
    }
}
