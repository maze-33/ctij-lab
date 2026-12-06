using UnityEngine;

[CreateAssetMenu(menuName = "Maze Runner/Melee Weapon", fileName = "NewMeleeWeapon")]
public class MeleeWeapon : ScriptableObject
{
    public string displayName = "Weapon";
    public float damage = 10f;
    public float range = 2f;
    public float hitRadius = 0.3f;
    public float cooldown = 0.5f;

    [Header("View")]
    public GameObject viewPrefab;
    public float swingAngle = 60f;
    public float thrust = 0.1f;
    public float swingDuration = 0.25f;
}
