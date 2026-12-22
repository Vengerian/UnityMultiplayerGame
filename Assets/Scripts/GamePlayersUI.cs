using Mirror;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;


// Отображает список игроков в игровой сцене
public class GamePlayersUI : MonoBehaviour
{
    [SerializeField] private TMP_Text playersText;


    // Корутина ожидает появления RoomState на клиенте
    // Это нужно, потому что сетевой объект может создаться позже UI
    private IEnumerator Start()
    {
        while (RoomState.ClientInstance == null)
            yield return null;

        // Подписываемся на изменения синхронизируемого списка игроков
        RoomState.ClientInstance.players.Callback += OnPlayersChanged;

        // Отображаем текущий список после подписки
        RefreshPlayers();
    }


    // Формирует и отображает актуальный список игроков
    public void RefreshPlayers()
    {
        if (playersText == null)
            return;


        // Если RoomState еще не создан, показываем сообщение ожидания
        if (RoomState.ClientInstance == null)
        {
            playersText.text = "Список игроков загружается...";
            return;
        }

        // Получаем синхронизируемый список игроков
        var players = RoomState.ClientInstance.players;

        // StringBuilder позволяет последовательно собирать текст списка
        StringBuilder text = new StringBuilder();
        text.AppendLine("Игроки:");

        for (int i = 0; i < players.Count; i++)
        {
            PlayerInfo info = players[i];

            string status = info.isConnected
                ? "В сети"
                : "Отключён";

            text.AppendLine(
                $"{i + 1}. {info.nickname} — {status}" +
                (info.ready ? " — Готов" : "")
            );
        }

        // Добавляем номер, никнейм и статус игрока
        // Если игрок готов, дописываем отметку «Готов»
        playersText.text = text.ToString();
    }


    // Вызывается при изменении SyncList в Mirror
    private void OnPlayersChanged(
        SyncList<PlayerInfo>.Operation operation,
        int index,
        PlayerInfo oldItem,
        PlayerInfo newItem)
    {
        RefreshPlayers();
    }
}
