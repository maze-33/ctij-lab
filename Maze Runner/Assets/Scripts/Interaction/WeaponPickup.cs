using UnityEngine;

public class WeaponPickup : MonoBehaviour, IInteractable
{
    [SerializeField] MeleeWeapon weapon;
    [SerializeField] Transform model;
    [SerializeField] float spinSpeed = 90f;
    [SerializeField] float bobHeight = 0.1f;

    Vector3 modelStart;

    public string Prompt => weapon != null ? $"[E] Pick up {weapon.displayName}" : "";

    void Awake()
    {
        if (model != null) modelStart = model.localPosition;
    }

    void Update()
    {
        if (model == null) return;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        model.localPosition = modelStart + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
    }

    public void Interact(GameObject interactor)
    {
        PlayerCombat combat = interactor.GetComponent<PlayerCombat>();
        if (combat == null || weapon == null) return;

        combat.Equip(weapon);
        Destroy(gameObject);
    }
}
