public static class MatchSettings
{
    public static bool isHost;
    public static int totalSlots = 4;   // 3–20
    public static int botCount = 3;      // 0–(totalSlots-1)
    public static int startingLives = 1;
    public static int initialAmmoWithGun = 2;
    public static int maxAmmo = 5;
    public static int maxConsecutiveProtects = 3;
    public static bool publicAmmo = false;
    public static bool randomGunPass = false;
    public static string roomPassword;
    public static string lobbyCode;
    public enum NetworkMode { Lan, Online }
    public static NetworkMode networkMode = NetworkMode.Lan;
}