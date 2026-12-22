using Mirror;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CustomNetworkManager : NetworkManager
{
    [Header("Сцены и префабы")]
    [SerializeField] private string lobbySceneName = "Lobby";
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private GameObject roomStatePrefab;

    [Header("Правила комнаты")]
    [SerializeField] private float reconnectSeconds = 30f;
    [SerializeField] private int maxPlayers = 2;

    [Header("Модели персонажей")]
    [SerializeField] private GameObject dwarfPrefab;
    [SerializeField] private GameObject witchPrefab;

    [Header("Ингредиенты")]
    public IngredientSpawnInfo[] ingredients;

    [Header("Игровые системы")]
    public GameObject teamScorePrefab;

    [Header("Lab 5 - Interest Management")]
    [SerializeField] private GameObject testNPCPrefab;
    [SerializeField] private int testNPCCount = 100;

    [System.Serializable]
    public class IngredientSpawnInfo
    {
        public ItemType itemType;
        public GameObject prefab;
        public string[] spawnPointNames;
    }


    // Данные об отключенном игроке
    private sealed class Reservation
    {
        public PlayerInfo info;
        public float expiresAt; // Время окончания резерва
    }

    private readonly Dictionary<string, string> accounts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    // Ники игроков, которые сейчас подключены и авторизованы
    private readonly HashSet<string> activeNicknames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    // Временные резервы ников отключённых игроко
    private readonly Dictionary<string, Reservation> reservations = new Dictionary<string, Reservation>(StringComparer.OrdinalIgnoreCase);

    // Данные авторизованных игроков по идентификатору сетевого соединения
    private readonly Dictionary<int, PlayerInfo> connectedPlayers = new Dictionary<int, PlayerInfo>();

    // Сохраненные состояния игроков для переподключения по токену
    private readonly Dictionary<string, PlayerReconnectState> reconnectStates = new Dictionary<string, PlayerReconnectState>();

    // Токены текущих подключенных игроков
    private readonly Dictionary<string, string> activePlayerTokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);


    private GameObject spawnedRoomState;
    private bool gameStarted;

    private readonly Dictionary<int, float> lastKeepAliveTimes = new Dictionary<int, float>();

    public override void OnStartServer()
    {
        base.OnStartServer();

        // Очищаем данные предыдущего запуска сервера
        accounts.Clear();
        activeNicknames.Clear();
        reservations.Clear();
        connectedPlayers.Clear();
        gameStarted = false;
        activePlayerTokens.Clear();
        reconnectStates.Clear();

        // Регистрируем обработчик сообщений авторизации от клиентов
        NetworkServer.RegisterHandler<PlayerAuthRequest>(OnAuthRequest);

        if (roomStatePrefab == null)
        {
            Debug.LogError("CustomNetworkManager: назначь Room State Prefab в Inspector.");
            return;
        }

        // Создаем сетевой объект, который хранит синхронизируемый список игроков
        spawnedRoomState = Instantiate(roomStatePrefab);
        NetworkServer.Spawn(spawnedRoomState);
    }


    // Вызывается при остановке сервера
    public override void OnStopServer()
    {
        // Отписываем обработчик авторизации и очищаем серверные данные
        NetworkServer.UnregisterHandler<PlayerAuthRequest>();
        accounts.Clear();
        activeNicknames.Clear();
        reservations.Clear();
        connectedPlayers.Clear();
        spawnedRoomState = null;
        gameStarted = false;
        base.OnStopServer();
        activePlayerTokens.Clear();
        reconnectStates.Clear();
        lastKeepAliveTimes.Clear();
    }

    // Вызывается при запуске клиентской стороны
    public override void OnStartClient()
    {
        base.OnStartClient();

        // Регистрируем обработчик результата авторизации, который приходит от сервера
        NetworkClient.RegisterHandler<PlayerAuthResult>(OnAuthResult);
    }


    // Вызывается при остановке клиентской стороны
    public override void OnStopClient()
    {
        NetworkClient.UnregisterHandler<PlayerAuthResult>();

        // Сбрасываем интерфейс авторизации после отключения
        if (LoginUI.Instance != null)
            LoginUI.Instance.ResetAfterDisconnect();
        base.OnStopClient();
    }

    // Отключаем автоматическое создание игрока при обычном подключении,т.к. игрок должен появиться только после успешной авторизации
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        Debug.Log($"Запрос автоматического создания игрока для {conn.connectionId} проигнорирован: сначала нужна авторизация.");
    }


    // Вызывается, когда клиент сообщает серверу, что готов получать сетевые объекты
    public override void OnServerReady(NetworkConnectionToClient conn)
    {
        base.OnServerReady(conn);

        // Игрок создается здесь только после начала игры
        if (conn == null || !gameStarted)
            return;

        // Проверяем, что активна игровая сцена
        if (SceneManager.GetActiveScene().name != gameSceneName)
            return;

        // Получаем сохраненные данные авторизованного игрока
        if (!connectedPlayers.TryGetValue(conn.connectionId, out PlayerInfo info))
            return;

        // Не создаем второго игрового персонажа, если он уже существует
        if (conn.identity != null &&
            conn.identity.GetComponent<GamePlayerController>() != null)
            return;

        // Создаем игрового персонажа для этого соединения
        SpawnGamePlayer(conn, info);

    }

    // Обрабатывает запрос авторизации, полученный от клиента

    private void OnAuthRequest(NetworkConnectionToClient conn, PlayerAuthRequest request)
    {
        if (conn == null || conn.identity != null)
        {
            SendAuthResult(conn, false, "Для этого подключения вход уже выполнен.");
            return;
        }

        string nickname = (request.nickname ?? "").Trim();
        string password = request.password ?? "";

        if (nickname.Length < 3 || nickname.Length > 16)
        {
            SendAuthResult(conn, false, "Никнейм должен содержать 3–16 символов.");
            return;
        }

        foreach (char character in nickname)
        {
            if (!char.IsLetterOrDigit(character) && character != '_')
            {
                SendAuthResult(conn, false, "В никнейме разрешены буквы, цифры и _.");
                return;
            }
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            SendAuthResult(conn, false, "Введите пароль.");
            return;
        }

        RemoveExpiredReservations();

        if (activeNicknames.Contains(nickname))
        {
            SendAuthResult(conn, false, "Этот ник уже используется.");
            return;
        }

        bool reconnecting = reservations.TryGetValue(nickname, out Reservation reservation);

        if (activeNicknames.Count + reservations.Count >= maxPlayers &&
            !reconnecting)
        {
            SendAuthResult(conn, false, "Комната заполнена.");
            return;
        }

        if (accounts.TryGetValue(nickname, out string savedPassword))
        {
            if (!string.Equals(savedPassword, password, StringComparison.Ordinal))
            {
                SendAuthResult(conn, false, "Неверный пароль.");
                return;
            }
        }
        else if (reconnecting)
        {
            SendAuthResult(conn, false, "Не удалось проверить аккаунт для восстановления.");
            return;
        }

        // Проверяем токен при переподключении.
        if (reconnecting)
        {
            bool tokenExists =
                activePlayerTokens.TryGetValue(nickname, out string savedToken);

            Debug.Log(
                $"[Reconnect] Ник: {nickname}; " +
                $"резерв найден: {reconnecting}; " +
                $"токен в словаре найден: {tokenExists}; " +
                $"токен клиента: '{request.reconnectToken}'; " +
                $"токен сервера: '{savedToken}'"
            );

            if (!tokenExists ||
                string.IsNullOrEmpty(request.reconnectToken) ||
                !string.Equals(request.reconnectToken, savedToken, StringComparison.Ordinal))
            {
                SendAuthResult(conn, false, "Недействительный токен восстановления.");
                return;
            }
        }

        // Новому игроку выдаём токен.
        // Возвращающемуся оставляем прежний.
        string token = reconnecting
            ? request.reconnectToken
            : Guid.NewGuid().ToString("N");

        PlayerInfo info = reconnecting
            ? new PlayerInfo(
                reservation.info.nickname,
                reservation.info.level,
                reservation.info.ready,
                true,
                reservation.info.role
            )
            : new PlayerInfo(
                nickname,
                1,
                false,
                true,
                PlayerRole.None
            );

        bool shouldSpawnGamePlayer =
            gameStarted &&
            SceneManager.GetActiveScene().name == gameSceneName;

        if (!shouldSpawnGamePlayer && RoomState.ServerInstance == null)
        {
            SendAuthResult(conn, false, "Комната ещё загружается. Попробуйте снова.");
            return;
        }

        bool spawned = shouldSpawnGamePlayer
    ? SpawnGamePlayer(conn, info)
    : SpawnRoomPlayer(conn, info);

        if (!spawned)
        {
            SendAuthResult(
                conn,
                false,
                "Не удалось создать игрока. Проверьте префабы в Inspector."
            );
            return;
        }

        if (!accounts.ContainsKey(nickname))
            accounts.Add(nickname, password);

        if (reconnecting)
            reservations.Remove(nickname);

        // Сохраняем токен и данные нового подключения.
        activePlayerTokens[nickname] = token;
        activeNicknames.Add(nickname);
        connectedPlayers[conn.connectionId] = info;

        if (!shouldSpawnGamePlayer)
        {
            UpsertPlayerInfo(info);
        }

        Debug.Log($"Сервер выдал игроку {nickname} токен: {token}");

        SendAuthResult(
            conn,
            true,
            reconnecting
                ? "С возвращением, " + nickname + "!"
                : "Добро пожаловать, " + nickname + "!",
            token
        );
    }



    // Создаем игрока для Lobby
    private bool SpawnRoomPlayer(NetworkConnectionToClient conn, PlayerInfo info)
    {
        if (playerPrefab == null)
        {
            Debug.LogError("Player Prefab не назначен в NetworkManager.");
            return false;
        }

        GameObject playerObject = Instantiate(playerPrefab);
        RoomPlayer roomPlayer = playerObject.GetComponent<RoomPlayer>();


        if (roomPlayer == null)
        {
            Destroy(playerObject);
            Debug.LogError("На Player Prefab должен быть компонент RoomPlayer.");
            return false;
        }

        roomPlayer.nickname = info.nickname;
        roomPlayer.level = info.level;
        roomPlayer.ready = info.ready;
        roomPlayer.role = info.role;
        AddOrReplacePlayer(conn, playerObject);
        return conn.identity != null;
    }


    // Создаем игрового персонажа в сцене Game
    private bool SpawnGamePlayer(NetworkConnectionToClient conn, PlayerInfo info)
    {
        GameObject selectedPrefab = null;

        switch (info.role)
        {
            case PlayerRole.Dwarf:
                selectedPrefab = dwarfPrefab;
                break;

            case PlayerRole.Witch:
                selectedPrefab = witchPrefab;
                break;

            default:
                Debug.LogError(
                    $"Не удалось создать персонажа для {info.nickname}: роль не выбрана."
                );
                return false;
        }

        if (selectedPrefab == null)
        {
            Debug.LogError($"Префаб для роли {info.role} не назначен.");
            return false;
        }

        string spawnPointName = info.role == PlayerRole.Dwarf
            ? "DwarfSpawnPoint"
            : "WitchSpawnPoint";

        GameObject spawnPointObject = GameObject.Find(spawnPointName);

        if (spawnPointObject == null)
        {
            Debug.LogError($"Не найдена точка появления: {spawnPointName}");
            return false;
        }

        GameObject playerObject = Instantiate(
            selectedPrefab,
            spawnPointObject.transform.position,
            spawnPointObject.transform.rotation
        );

        GamePlayerController gamePlayer =
            playerObject.GetComponent<GamePlayerController>();

        if (gamePlayer == null)
        {
            Destroy(playerObject);
            Debug.LogError("На префабе отсутствует GamePlayerController.");
            return false;
        }

        gamePlayer.nickname = info.nickname;
        gamePlayer.level = info.level;
        gamePlayer.role = info.role;

        string restoredToken = null;
        PlayerReconnectState savedState = null;

        if (activePlayerTokens.TryGetValue(info.nickname, out string savedToken) &&
            reconnectStates.TryGetValue(savedToken, out savedState))
        {
            if (Time.time < savedState.expiresAt)
            {
                restoredToken = savedToken;
            }
            else
            {
                reconnectStates.Remove(savedToken);
                savedState = null;
            }
        }
        Debug.Log(
    $"[RESTORE CHECK] nick={info.nickname}, " +
    $"tokenFound={activePlayerTokens.ContainsKey(info.nickname)}, " +
    $"stateFound={savedState != null}"
);

        // Сначала назначаем игрока соединению.
        // Сначала восстанавливаем состояние до передачи объекта Mirror.
        if (savedState != null)
        {
            RestorePlayerState(playerObject, savedState);

            Debug.Log(
                $"[RESTORE POSITION] {info.nickname}: " +
                $"saved={savedState.position}, " +
                $"actual={playerObject.transform.position}"
            );
        }

        // Только теперь передаём игрока Mirror.
        AddOrReplacePlayer(conn, playerObject);

        bool success = conn.identity != null;
        if (!success) return false;

        lastKeepAliveTimes[conn.connectionId] = Time.time;

        if (restoredToken != null)
            reconnectStates.Remove(restoredToken);

        return true;
    }


    // Назначаем созданный объект игроком соединения
    // Если у соединения уже есть игрок, заменяем его новым объектом
    private void AddOrReplacePlayer(NetworkConnectionToClient conn, GameObject playerObject)
    {
        if (conn.identity != null)
            NetworkServer.ReplacePlayerForConnection(conn, playerObject, ReplacePlayerOptions.Destroy);
        else
            NetworkServer.AddPlayerForConnection(conn, playerObject);
    }


    // Отправляем клиенту сообщение с результатом авторизации
    private void SendAuthResult(
    NetworkConnectionToClient conn,
    bool success,
    string message,
    string token = "")
    {
        if (conn != null)
        {
            conn.Send(new PlayerAuthResult
            {
                success = success,
                message = message,
                reconnectToken = token
            });
        }
    }


    // Получаем результат авторизации и передаем его интерфейсу
    private void OnAuthResult(PlayerAuthResult result)
    {
        if (LoginUI.Instance != null)
        {
            LoginUI.Instance.ShowResult(
                result.success,
                result.message,
                result.reconnectToken
            );
        }
    }


    // Меняет состояние готовности игрока и проверяет, можно ли начать игру
    public void ToggleReady(RoomPlayer player)
    {
        if (!NetworkServer.active || gameStarted || player == null ||
            string.IsNullOrWhiteSpace(player.nickname) || RoomState.ServerInstance == null)
            return;

        // Не стартуем, если подключён хотя бы один клиент, который ещё не прошёл авторизацию.
        foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
        {
            if (conn != null && conn.identity == null)
            {
                Debug.Log("Ожидаем авторизации всех подключённых клиентов.");
                return;
            }
        }

        player.ready = !player.ready;
        PlayerInfo info = new PlayerInfo(
            player.nickname,
            player.level,
            player.ready,
            true,
            player.role
        );

        connectedPlayers[player.connectionToClient.connectionId] = info;
        UpsertPlayerInfo(info);

        if (activeNicknames.Count == 0)
            return;

        foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
        {
            if (conn == null || conn.identity == null)
                continue;

            RoomPlayer roomPlayer = conn.identity.GetComponent<RoomPlayer>();
            if (roomPlayer != null && !roomPlayer.ready)
                return;
        }

        if (player.role == PlayerRole.None)
        {
            Debug.Log("Игрок не выбрал роль.");
            return;
        }

        gameStarted = true;
        ServerChangeScene(gameSceneName);
    }

    // Назначает игроку выбранную роль, если она ещё свободна
    public void ChooseRole(RoomPlayer player, PlayerRole selectedRole)
    {
        if (!NetworkServer.active || gameStarted || player == null)
            return;

        // Проверяем, что игрок ещё не нажал Ready
        if (player.ready)
            return;

        // Нельзя выбрать роль None или неизвестное значение
        if (selectedRole != PlayerRole.Dwarf &&
            selectedRole != PlayerRole.Witch)
            return;

        // Проверяем, не занята ли роль другим игроком
        foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
        {
            if (conn == null || conn.identity == null)
                continue;

            RoomPlayer otherPlayer = conn.identity.GetComponent<RoomPlayer>();

            if (otherPlayer == null || otherPlayer == player)
                continue;

            if (otherPlayer.role == selectedRole)
            {
                Debug.Log("Эта роль уже занята.");
                return;
            }
        }

        // Назначаем роль игроку на сервере
        player.role = selectedRole;

        PlayerInfo info = new PlayerInfo(
            player.nickname,
            player.level,
            player.ready,
            true,
            player.role
        );

        connectedPlayers[player.connectionToClient.connectionId] = info;
        UpsertPlayerInfo(info);

        Debug.Log($"Игрок {player.nickname} выбрал роль: {selectedRole}");
    }

    // Вызывается после смены сцены на сервере
    public override void OnServerSceneChanged(string sceneName)
    {
        base.OnServerSceneChanged(sceneName);

        if (sceneName == gameSceneName)
        {
            SpawnAllIngredients();
            // Игровые персонажи создаются в OnServerReady,
            // когда каждый клиент закончит загрузку сцены.

            SpawnTeamScore();

            SpawnTestNPCs();

        }
        else if (sceneName == lobbySceneName)
        {
            gameStarted = false;

            foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
            {
                if (conn == null ||
                    !connectedPlayers.TryGetValue(conn.connectionId, out PlayerInfo info))
                    continue;

                if (conn.identity != null &&
                    conn.identity.GetComponent<RoomPlayer>() != null)
                    continue;

                SpawnRoomPlayer(conn, info);
            }
        }
    }


    // Вызывается при отключении клиента от сервера

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {

        if (conn != null)
            lastKeepAliveTimes.Remove(conn.connectionId);

        if (conn != null &&
            connectedPlayers.TryGetValue(conn.connectionId, out PlayerInfo info))
        {
            string nickname = info.nickname;

            // Сохраняем игровое состояние до уничтожения персонажа.
            if (conn.identity != null)
            {
                GamePlayerController gamePlayer =
                    conn.identity.GetComponent<GamePlayerController>();

                PlayerInventory inventory =
                    conn.identity.GetComponent<PlayerInventory>();

                if (gamePlayer != null &&
                    activePlayerTokens.TryGetValue(nickname, out string token))
                {
                    PlayerReconnectState state =
                        SavePlayerState(gamePlayer, inventory, token);

                    reconnectStates[token] = state;

                    Debug.Log(
                        $"[SAVE POSITION] {nickname}: {state.position}, token={token}"
                    );
                }
            }

            Debug.Log(
    $"[Disconnect] Игрок {nickname} отключился. " +
    $"Токен существует: {activePlayerTokens.ContainsKey(nickname)}"
);
            activeNicknames.Remove(nickname);
            connectedPlayers.Remove(conn.connectionId);

            PlayerInfo offlineInfo = new PlayerInfo(
                info.nickname,
                info.level,
                info.ready,
                false,
                info.role
            );

            reservations[nickname] = new Reservation
            {
                info = offlineInfo,
                expiresAt = Time.time + reconnectSeconds
            };

            if (!gameStarted)
            {
                UpsertPlayerInfo(offlineInfo);
            }

            Debug.Log(
                $"Игрок {nickname} отключился. Резерв на {reconnectSeconds} секунд."
            );
        }

        base.OnServerDisconnect(conn);
    }


    private void Update()
    {
        if (!NetworkServer.active)
            return;

        RemoveExpiredReservations();

        List<int> timedOutConnections = new List<int>();

        foreach (NetworkConnectionToClient conn in NetworkServer.connections.Values)
        {
            if (conn == null || conn.identity == null)
                continue;

            // Проверяем только игровых персонажей.
            if (conn.identity.GetComponent<GamePlayerController>() == null)
                continue;

            int id = conn.connectionId;

            if (!lastKeepAliveTimes.TryGetValue(id, out float lastTime))
            {
                lastKeepAliveTimes[id] = Time.time;
                continue;
            }

            if (Time.time - lastTime > 5f)
            {
                Debug.Log($"[KeepAlive] Игрок {id} отключён: нет сигнала более 5 секунд.");
                timedOutConnections.Add(id);
            }
        }

        foreach (int id in timedOutConnections)
        {
            if (NetworkServer.connections.TryGetValue(
                id, out NetworkConnectionToClient conn))
            {
                Debug.Log($"[KeepAlive] Отключаем игрока connectionId={id}");
                conn.Disconnect();
            }

            lastKeepAliveTimes.Remove(id);
        }
    }


    [Server]
    private PlayerReconnectState SavePlayerState(
    GamePlayerController player,
    PlayerInventory inventory,
    string token)
    {
        PlayerReconnectState state = new PlayerReconnectState();

        state.token = token;
        state.nickname = player.nickname;
        state.level = player.level;
        state.role = player.role;
        state.position = player.transform.position;
        state.expiresAt = Time.time + reconnectSeconds;

        if (inventory != null)
        {
            for (int i = 0; i < inventory.items.Count; i++)
            {
                state.inventory.Add(inventory.items[i]);
            }
        }

        state.lastKeepAliveTime = Time.time;

        return state;
    }



    [Server]
    private void RestorePlayerState(
        GameObject playerObject,
        PlayerReconnectState state)
    {
        GamePlayerController player =
            playerObject.GetComponent<GamePlayerController>();

        PlayerInventory inventory =
            playerObject.GetComponent<PlayerInventory>();

        if (player == null)
            return;

        player.nickname = state.nickname;
        player.level = state.level;
        player.role = state.role;

        CharacterController controller =
    player.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        player.transform.SetPositionAndRotation(
            state.position,
            player.transform.rotation
        );

        if (controller != null)
            controller.enabled = true;

        if (inventory != null)
        {
            inventory.items.Clear();

            foreach (Item item in state.inventory)
            {
                inventory.items.Add(item);
            }
        }

        Debug.Log($"Состояние игрока {state.nickname} восстановлено.");
    }


    // Удаляем резервы игроков, у которых закончилось время восстановления

    private void RemoveExpiredReservations()
    {
        if (reservations.Count == 0)
            return;

        List<string> expired = new List<string>();

        foreach (KeyValuePair<string, Reservation> item in reservations)
        {
            if (Time.time >= item.Value.expiresAt)
                expired.Add(item.Key);
        }

        foreach (string nickname in expired)
        {
            reservations.Remove(nickname);
            RemovePlayerInfo(nickname);

            // Удаляем токен и сохранённое состояние игрока.
            if (activePlayerTokens.TryGetValue(nickname, out string token))
            {
                reconnectStates.Remove(token);
                activePlayerTokens.Remove(nickname);
            }

            Debug.Log($"Резерв игрока {nickname} истёк.");
        }
    }



    // Добавляем игрока в SyncList либо заменяем существующую запись с тем же ником
    private void UpsertPlayerInfo(PlayerInfo info)
    {
        RoomState state = RoomState.ServerInstance;
        if (state == null)
            return;



        int index = FindPlayerIndex(info.nickname);

        Debug.Log(
    $"[RoomState] Upsert | nick={info.nickname} | " +
    $"index={index} | count={state.players.Count}"
);

        if (index >= 0)
            state.players[index] = info;
        else
            state.players.Add(info);
    }


    // Удаляем игрока из синхронизируемого списка по нику
    private void RemovePlayerInfo(string nickname)
    {
        RoomState state = RoomState.ServerInstance;
        if (state == null)
            return;

        int index = FindPlayerIndex(nickname);
        if (index >= 0)
            state.players.RemoveAt(index);
    }

    // Возвращаем индекс игрока в списке или -1, если игрок не найден
    private int FindPlayerIndex(string nickname)
    {
        RoomState state = RoomState.ServerInstance;
        if (state == null)
            return -1;

        for (int i = 0; i < state.players.Count; i++)
        {
            if (string.Equals(state.players[i].nickname, nickname, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    // Позволяет серверу вернуть всех игроков в Lobby отдельным вызовом
    public void ReturnAllToLobby()
    {
        if (NetworkServer.active && gameStarted)
            ServerChangeScene(lobbySceneName);
    }

    private void SpawnIngredient(ItemType itemType)
    {
        foreach (IngredientSpawnInfo ingredient in ingredients)
        {
            if (ingredient.itemType != itemType)
                continue;

            if (ingredient.prefab == null)
            {
                Debug.LogError("Не назначен префаб: " + itemType);
                return;
            }

            foreach (string pointName in ingredient.spawnPointNames)
            {
                GameObject spawnPoint = GameObject.Find(pointName);

                if (spawnPoint == null)
                {
                    Debug.LogError("Не найдена точка появления: " + pointName);
                    continue;
                }

                GameObject plant = Instantiate(
                    ingredient.prefab,
                    spawnPoint.transform.position,
                    spawnPoint.transform.rotation
                );

                NetworkServer.Spawn(plant);
            }

            return;
        }

        Debug.LogError("Ингредиент не найден: " + itemType);
    }

    private void SpawnAllIngredients()
    {
        foreach (IngredientSpawnInfo ingredient in ingredients)
        {
            SpawnIngredient(ingredient.itemType);
        }
    }

    private void SpawnTeamScore()
    {
        if (teamScorePrefab == null)
        {
            Debug.LogError("TeamScore Prefab не назначен!");
            return;
        }

        GameObject scoreObject = Instantiate(
            teamScorePrefab,
            Vector3.zero,
            Quaternion.identity
        );

        NetworkServer.Spawn(scoreObject);
    }

    [Server]
    private void SpawnTestNPCs()
    {
        if (testNPCPrefab == null)
        {
            Debug.LogError("TestNPC Prefab не назначен!");
            return;
        }

        for (int i = 0; i < testNPCCount; i++)
        {
            Vector3 randomPosition = new Vector3(
                UnityEngine.Random.Range(-100f, 100f),
                1f,
                UnityEngine.Random.Range(-100f, 100f)
            );

            GameObject npc = Instantiate(
                testNPCPrefab,
                randomPosition,
                Quaternion.identity
            );

            NetworkServer.Spawn(npc);
        }

        Debug.Log($"Создано тестовых NPC: {testNPCCount}");
    }

    [Server]
    public void ServerReceiveKeepAlive(GamePlayerController player)
    {
        if (player == null || player.connectionToClient == null)
            return;

        int connectionId = player.connectionToClient.connectionId;

        lastKeepAliveTimes[connectionId] = Time.time;
    }
}
