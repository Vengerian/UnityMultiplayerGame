
using Mirror;
using UnityEngine;

public class RoomState : NetworkBehaviour
{
    public readonly SyncList<PlayerInfo> players =
        new SyncList<PlayerInfo>();

    public static RoomState ServerInstance { get; private set; }
    public static RoomState ClientInstance { get; private set; }

    public override void OnStartServer()
    {
        base.OnStartServer();

        ServerInstance = this;

        Debug.Log($"[RoomState] Server started. netId={netId}");
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        ClientInstance = this;

        players.Callback += OnPlayersChanged;

        Debug.Log($"[RoomState] Client started. netId={netId}");

        RefreshUI();
    }

    private void OnPlayersChanged(
        SyncList<PlayerInfo>.Operation operation,
        int index,
        PlayerInfo oldItem,
        PlayerInfo newItem)
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (RoomListUI.Instance != null)
            RoomListUI.Instance.Refresh(players);
    }

    public override void OnStopServer()
    {
        if (ServerInstance == this)
            ServerInstance = null;

        base.OnStopServer();
    }

    public override void OnStopClient()
    {
        players.Callback -= OnPlayersChanged;

        if (ClientInstance == this)
            ClientInstance = null;

        base.OnStopClient();
    }
}
