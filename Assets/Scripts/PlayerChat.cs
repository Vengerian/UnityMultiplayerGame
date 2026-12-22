using Mirror;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerChat : NetworkBehaviour
{
    public static event Action<string> MessageReceived;

    [Command]
    public void CmdSendMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        message = message.Trim();

        if (message.Length > 150)
            message = message.Substring(0, 150);

        GamePlayerController player = GetComponent<GamePlayerController>();

        if (player == null)
            return;

        string formattedMessage = player.nickname + ": " + message;

        RpcReceiveMessage(formattedMessage);
    }

    [ClientRpc]
    private void RpcReceiveMessage(string message)
    {
        MessageReceived?.Invoke(message);
    }
}
