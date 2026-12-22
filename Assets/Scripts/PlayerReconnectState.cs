using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerReconnectState
{
    public string token;
    public string nickname;

    public int level;
    public PlayerRole role;

    public Vector3 position;
    public List<Item> inventory = new List<Item>();

    public float expiresAt;
    public float lastKeepAliveTime;
}

