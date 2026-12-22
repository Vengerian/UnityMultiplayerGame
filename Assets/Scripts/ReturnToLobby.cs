using Mirror;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturnToLobby : MonoBehaviour
{
    public void OnClick()
    {
        // Проверяем, является ли приложение одновременно сервером и подключенным клиентом, то есть работает ли оно как хост
        // Хост не должен отключаться как обычный клиент
        if (NetworkServer.active && NetworkClient.isConnected)
        {
            Debug.LogWarning(
                "Хост не может использовать клиентскую кнопку отключения."
            );
            return;
        }

        // Проверяем, активен ли сетевой клиент
        if (NetworkClient.active)
        {
            NetworkManager.singleton.StopClient();
            return;
        }

        // Если клиент уже не активен, сообщаем об этом в Console
        Debug.Log("Клиент уже отключён.");
    }

}
