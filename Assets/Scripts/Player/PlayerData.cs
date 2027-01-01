[System.Serializable]
public class PlayerData
{
    public string playerId;
    public string playerName;
    public int id;

    public bool hasGun = false;
    public bool isAlive = true;

    public int ammoBase = 0;
    public int ammoExtra = 0;
    public int reloadProgress = 0;
    public int lives = 1;
    public int consecutiveProtects = 0;
    public bool inStall = false;
    public string lastTurnStatus = "In attesa";

    public int savePoints = 0;

    public PlayerData(string id, string name)
    {
        this.playerId = id;
        this.playerName = name;
    }
}
