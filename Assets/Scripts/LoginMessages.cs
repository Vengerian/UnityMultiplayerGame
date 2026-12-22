using Mirror;

// Сообщение с данными для авторизации.
// Отправляется клиентом на сервер до создания объекта игрока.
public struct PlayerAuthRequest : NetworkMessage
{
    public string nickname;
    public string password;
    public string reconnectToken;
}

// Сообщение с результатом проверки авторизации
// Сервер отправляет его клиенту после обработки запроса
public struct PlayerAuthResult : NetworkMessage
{
    public bool success;
    public string message;
    public string reconnectToken;
}
