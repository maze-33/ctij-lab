using UnityEngine;

public class ExitDoor : MonoBehaviour, IInteractable
{
    [SerializeField] Renderer doorRenderer;
    [SerializeField] Color lockedColor = new Color(0.6f, 0.1f, 0.1f);
    [SerializeField] Color unlockedColor = new Color(0.1f, 0.7f, 0.2f);

    static readonly int ColorId = Shader.PropertyToID("_Color");

    MaterialPropertyBlock block;
    bool? shownUnlocked;

    bool Unlocked => GameManager.Instance == null || GameManager.Instance.HasAllKeys;

    public string Prompt
    {
        get
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.HasAllKeys) return "[E] Escape";
            return $"Locked - keys {gm.KeysCollected} / {gm.KeysRequired}";
        }
    }

    void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    void Update()
    {
        bool unlocked = Unlocked;
        if (shownUnlocked == unlocked || doorRenderer == null) return;

        shownUnlocked = unlocked;
        block.SetColor(ColorId, unlocked ? unlockedColor : lockedColor);
        doorRenderer.SetPropertyBlock(block);
    }

    public void Interact(GameObject interactor)
    {
        if (!Unlocked) return;
        if (GameManager.Instance != null) GameManager.Instance.Win();
    }
}
