using UnityEngine;

public class WeaponPickup : MonoBehaviour, IInteractable
{
    [SerializeField] MeleeWeapon weapon;

    public string Prompt => weapon != null ? $"[E] Pick up {weapon.displayName}" : "";

    public void Interact(GameObject interactor)
    {
        PlayerCombat combat = interactor.GetComponent<PlayerCombat>();
        if (combat == null || weapon == null) return;

        combat.Equip(weapon);
        Destroy(gameObject);
    }
}
