using Mirror;
using System.Text;
using TMPro;
using UnityEngine;


// Отвечает за отображение списка игроков в комнате ожидания
public class RoomListUI : MonoBehaviour
{

    // Статическая ссылка на единственный экземпляр интерфейса
    public static RoomListUI Instance { get; private set; }

    [SerializeField] private GameObject playersPanel;
    [SerializeField] private TMP_Text playersText;

    private void Awake()
    {
        // Если интерфейс уже существует, уничтожаем дубликат.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        //DontDestroyOnLoad(gameObject);
    }


    private void Start()
    {
        if (RoomState.ClientInstance != null)
            RoomState.ClientInstance.RefreshUI();
    }


    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }


    private void Update()
    {
        // Если панель не назначена в Inspector, отключаем этот компонент, чтобы не выполнять проверку дальше
        if (playersPanel == null)
        {
            enabled = false;
            return;
        }

        // Если панель выключена, включаем ее
        if (!playersPanel.activeSelf)
        {            
            playersPanel.SetActive(true);
        }

    }


    // Получает синхронизированный список и отображает его в UI
    public void Refresh(SyncList<PlayerInfo> players)
    {
        if (playersText == null || players == null)
            return;

        // Создаем буфер для формирования текста
        StringBuilder text = new StringBuilder();
        text.AppendLine("Игроки");

        for (int i = 0; i < players.Count; i++)
        {
            PlayerInfo info = players[i];

            string status = info.isConnected
                ? "В сети"
                : "Отключён (ожидание переподключения)";

            text.AppendLine(
                $"{i + 1}. {info.nickname} — {status}" +
                (info.ready ? " — Готов" : "")
            );
        }

        playersText.text = text.ToString();
    }

}
