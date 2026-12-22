using Mirror;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoginUI : MonoBehaviour
{
    public static LoginUI Instance { get; private set; }

    [Header("Авторизация")]
    [SerializeField] private TMP_InputField nicknameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject loginPanel;

    [Header("Комната")]
    [SerializeField] private GameObject roomPanel;
    [SerializeField] private Button readyButton;
    [SerializeField] private Button dwarfButton;
    [SerializeField] private Button witchButton;
    [SerializeField] private TMP_Text roleText;

    private bool requestPending;

    // Токен для восстановления подключения
    private static string reconnectToken = "";

    private void Awake()
    {
        Instance = this;

        if (loginButton != null)
            loginButton.onClick.AddListener(OnLoginClicked);

        if (readyButton != null)
            readyButton.onClick.AddListener(OnReadyClicked);

        if (dwarfButton != null)
            dwarfButton.onClick.AddListener(OnDwarfClicked);

        if (witchButton != null)
            witchButton.onClick.AddListener(OnWitchClicked);

        if (statusText != null)
            statusText.text = "";

        if (loginPanel != null)
            loginPanel.SetActive(false);

        if (roomPanel != null)
            roomPanel.SetActive(false);
    }

    private void Update()
    {
        // Проверяем, подключен ли клиент к серверу
        bool connected = NetworkClient.isConnected;

        NetworkIdentity localPlayer = NetworkClient.localPlayer;

        // Панель входа нужна, если клиент подключен,но локальный игрок еще не создан
        bool showLogin = connected && localPlayer == null;

        // Панель комнаты показывается, если клиент подключен и у локального игрока есть компонент RoomPlayer
        bool showRoom =
            connected &&
            localPlayer != null &&
            localPlayer.GetComponent<RoomPlayer>() != null;

        if (showRoom)
        {
            RoomPlayer roomPlayer = localPlayer.GetComponent<RoomPlayer>();

            if (roomPlayer != null && roleText != null)
            {
                roleText.text = roomPlayer.role switch
                {
                    PlayerRole.Dwarf => "Ваша роль: Гном",
                    PlayerRole.Witch => "Ваша роль: Ведьма",
                    _ => "Выберите роль"
                };
            }
        }

        // Меняем состояние панели входа только при необходимости
        if (loginPanel != null &&
            loginPanel.activeSelf != showLogin)
        {
            loginPanel.SetActive(showLogin);
        }


        // Меняем состояние панели комнаты только при необходимости
        if (roomPanel != null &&
            roomPanel.activeSelf != showRoom)
        {
            roomPanel.SetActive(showRoom);
        }
    }


    // Обрабатывает нажатие кнопки входа
    private void OnLoginClicked()
    {
        // Авторизация возможна только после подключения через Mirror
        if (!NetworkClient.isConnected)
        {
            ShowResult(false, "Сначала подключитесь через Mirror HUD.");
            return;
        }

        // Не отправляем повторный запрос, если игрок уже создан или предыдущий запрос еще обрабатывается
        if (NetworkClient.localPlayer != null || requestPending)
            return;

        string nickname = nicknameInput != null
            ? nicknameInput.text.Trim()
            : "";

        string password = passwordInput != null
            ? passwordInput.text
            : "";

        if (nickname.Length < 3 || nickname.Length > 16)
        {
            ShowResult(false, "Никнейм должен содержать 3–16 символов.");
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowResult(false, "Введите пароль.");
            return;
        }

        requestPending = true;

        if (loginButton != null)
            loginButton.interactable = false;

        if (statusText != null)
            statusText.text = "Проверка данных...";

        Debug.Log(
            $"[Client Auth] Ник: {nickname}; " +
            $"Токен пустой: {string.IsNullOrEmpty(reconnectToken)}; " +
            $"Длина: {reconnectToken.Length}"
        );


        // Отправляем серверу запрос с никнеймом и паролем
        NetworkClient.Send(new PlayerAuthRequest
        {
            nickname = nickname,
            password = password,
            reconnectToken = reconnectToken
        });
    }


    // Обрабатывает нажатие кнопки готовности
    private void OnReadyClicked()
    {
        // Получаем сетевой объект локального игрока
        NetworkIdentity identity = NetworkClient.localPlayer;

        if (identity == null)
        {
            Debug.LogError("Не найден локальный NetworkIdentity.");
            return;
        }

        RoomPlayer roomPlayer = identity.GetComponent<RoomPlayer>();

        if (roomPlayer == null)
        {
            Debug.LogError("На локальном игроке отсутствует RoomPlayer.");
            return;
        }

        if (roomPlayer.role == PlayerRole.None)
        {
            if (statusText != null)
                statusText.text = "Сначала выберите роль.";

            return;
        }

        if (!identity.isLocalPlayer)
        {
            Debug.LogError("RoomPlayer не является локальным игроком.");
            return;
        }

        if (!NetworkClient.isConnected || !NetworkClient.ready)
        {
            Debug.LogError("Клиент не подключён или ещё не готов к сетевой игре.");
            return;
        }

        // Отправляем серверу команду переключения готовности
        roomPlayer.CmdToggleReady();
    }


    // Показывает результат авторизации и обновляет состояние кнопки
    public void ShowResult(
    bool success,
    string message,
    string receivedToken = "")
    {
        requestPending = false;

        Debug.Log($"Авторизация: success={success}, message={message}");
        Debug.Log($"Полученный токен: '{receivedToken}'");

        if (success && !string.IsNullOrEmpty(receivedToken))
        {
            reconnectToken = receivedToken;
            Debug.Log($"Токен сохранён в LoginUI: '{reconnectToken}'");
        }

        if (statusText != null)
            statusText.text = message;

        if (loginButton != null)
            loginButton.interactable = true;

        if (success && loginPanel != null)
            loginPanel.SetActive(false);
    }

    // Сбрасывает состояние интерфейса после отключения клиента
    public void ResetAfterDisconnect()
    {
        requestPending = false;

        if (loginButton != null)
            loginButton.interactable = true;

        if (statusText != null)
            statusText.text = "";
    }


    private void OnDestroy()
    {
        if (loginButton != null)
            loginButton.onClick.RemoveListener(OnLoginClicked);

        if (readyButton != null)
            readyButton.onClick.RemoveListener(OnReadyClicked);

        if (Instance == this)
            Instance = null;

        if (dwarfButton != null)
            dwarfButton.onClick.RemoveListener(OnDwarfClicked);

        if (witchButton != null)
            witchButton.onClick.RemoveListener(OnWitchClicked);
    }


    // Игрок выбирает Гнома
    private void OnDwarfClicked()
    {
        ChooseRole(PlayerRole.Dwarf);
    }

    // Игрок выбирает Ведьму
    private void OnWitchClicked()
    {
        ChooseRole(PlayerRole.Witch);
    }

    // Отправляем серверу запрос на выбор роли
    private void ChooseRole(PlayerRole role)
    {
        NetworkIdentity identity = NetworkClient.localPlayer;

        if (identity == null)
            return;

        RoomPlayer roomPlayer = identity.GetComponent<RoomPlayer>();

        if (roomPlayer == null)
            return;

        roomPlayer.CmdChooseRole(role);
    }

}
