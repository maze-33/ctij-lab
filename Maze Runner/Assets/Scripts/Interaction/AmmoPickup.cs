using UnityEngine;

public class AmmoPickup : MonoBehaviour, IInteractable
{
    [SerializeField] int amount = 12;

    public string Prompt => $"[E] Pick up Ammo (+{amount})";

    public void Interact(GameObject interactor)
    {
        PlayerCombat combat = interactor.GetComponent<PlayerCombat>();
        if (combat == null) return;

        if (combat.AddAmmo(amount))
        {
            Destroy(gameObject);
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowMessage("Ammo full", 1.5f);
        }
    }
}
