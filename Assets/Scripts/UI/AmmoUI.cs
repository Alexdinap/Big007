using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class AmmoUI : MonoBehaviour
{
    public GameObject bulletPrefab;
    public Transform container;

    public Color loadedColor = Color.white;
    public Color emptyColor = Color.gray;

    private List<Image> bullets = new List<Image>();

    private const int MAX_AMMO = 5;

    void Start()
    {
        CreateSlots();
    }

    void CreateSlots()
    {
        if (bullets.Count > 0)
            return;

        for (int i = 0; i < MAX_AMMO; i++)
        {
            GameObject obj = Instantiate(bulletPrefab, container);

            Image img = obj.GetComponent<Image>();

            bullets.Add(img);
        }
    }

    public void UpdateAmmo(PlayerData player)
    {
        if (player == null)
            return;

        int currentAmmo = Mathf.Clamp(
            player.ammoBase + player.ammoExtra,
            0,
            MAX_AMMO);

        for (int i = 0; i < MAX_AMMO; i++)
        {
            bullets[i].color =
                (i < currentAmmo)
                ? loadedColor
                : emptyColor;
        }
    }
}