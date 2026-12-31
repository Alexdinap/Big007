public enum ActionType
{
    None,
    Protect,
    Reload,
    Shoot,
    Stall
}

public class RoundAction
{
    public int playerId;
    public ActionType action;
    public int targetId = -1;

    public bool protectedSuccessfully = false;
}