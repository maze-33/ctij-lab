using UnityEngine;

public class KeyPickup : MonoBehaviour, IInteractable
{
    [SerializeField] GameObject model;
    [SerializeField] GameObject checkpointMarker;

    bool collected;

    public bool Collected => collected;
    public string Prompt => collected ? "" : "[E] Pick up Key";

    void Awake()
    {
        if (checkpointMarker != null) checkpointMarker.SetActive(false);
    }

    public void Interact(GameObject interactor)
    {
        if (collected) return;
        collected = true;

        if (model != null) model.SetActive(false);
        if (checkpointMarker != null) checkpointMarker.SetActive(true);
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;

        if (GameManager.Instance != null) GameManager.Instance.CollectKey(this);
    }
}
