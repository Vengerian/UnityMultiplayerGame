
using Mirror;

[System.Serializable]
public struct PlayerInfo
{
    public string nickname;
    public int level;
    public bool ready;
    public bool isConnected;
    public PlayerRole role;

    public PlayerInfo(string nickname, int level, bool ready)
        : this(nickname, level, ready, true, PlayerRole.None)
    {
    }

    //  онструктор, позвол€ющий задать все пол€ игрока
    public PlayerInfo(
        string nickname,
        int level,
        bool ready,
        bool isConnected,
        PlayerRole role)
    {
        this.nickname = nickname;
        this.level = level;
        this.ready = ready;
        this.isConnected = isConnected;
        this.role = role;
    }
}




