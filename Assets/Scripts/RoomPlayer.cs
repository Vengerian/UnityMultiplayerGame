using System.Collections.Generic;
using UnityEngine;
using Mirror;

// Сетевой компонент игрока в комнате ожидания
public class RoomPlayer : NetworkBehaviour
{
    // SyncVar синхронизирует никнейм с сервера на клиенты
    [SyncVar] public string nickname = "";
    [SyncVar] public int level = 1;
    [SyncVar] public bool ready;

    // Выбранная игроком роль
    [SyncVar] public PlayerRole role = PlayerRole.None;


    // Command выполняется на сервере по запросу клиента, которому принадлежит этот сетевой объект
    [Command]
    public void CmdToggleReady()
    {
        Debug.Log("CmdToggleReady: команда получена сервером.");

        CustomNetworkManager manager = NetworkManager.singleton as CustomNetworkManager;

        if (manager == null)
        {
            Debug.LogError("CmdToggleReady: CustomNetworkManager не найден.");
            return;
        }

        manager.ToggleReady(this);
    }

    // Клиент отправляет серверу запрос на выбор роли
    [Command]
    public void CmdChooseRole(PlayerRole selectedRole)
    {
        CustomNetworkManager manager =
            NetworkManager.singleton as CustomNetworkManager;

        if (manager == null)
        {
            Debug.LogError("CmdChooseRole: CustomNetworkManager не найден.");
            return;
        }

        manager.ChooseRole(this, selectedRole);
    }

}
