using UnityEngine;

[CreateAssetMenu(menuName = "Maze Runner/Ranged Weapon", fileName = "NewRangedWeapon")]
public class RangedWeapon : Weapon
{
    public Projectile bulletPrefab;
    public float damage = 20f;
    public float bulletSpeed = 70f;
    public float spread = 0.6f;
    public float fireInterval = 0.3f;

    [Header("Ammo")]
    public int magazineSize = 8;
    public int startingAmmo = 16;
    public float reloadTime = 1.4f;

    [Header("Noise")]
    public float noise = 1.5f;

    [Header("Recoil")]
    public float recoilAngle = 8f;
    public float recoilKick = 0.06f;
    public float recoilDuration = 0.12f;
}
