using UnityEngine;

[RequireComponent(typeof(Health))]
public class HitFlash : MonoBehaviour
{
    [SerializeField] Color flashColor = Color.white;
    [SerializeField] float duration = 0.1f;

    static readonly int ColorId = Shader.PropertyToID("_Color");

    Health health;
    Renderer[] renderers;
    MaterialPropertyBlock block;
    float flashUntil;
    bool flashing;

    void Awake()
    {
        health = GetComponent<Health>();
        renderers = GetComponentsInChildren<Renderer>();
        block = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        health.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        health.Damaged -= OnDamaged;
    }

    void OnDamaged(float amount)
    {
        flashUntil = Time.time + duration;
        if (!flashing) SetFlash(true);
    }

    void Update()
    {
        if (flashing && Time.time >= flashUntil) SetFlash(false);
    }

    void SetFlash(bool on)
    {
        flashing = on;
        foreach (Renderer r in renderers)
        {
            if (on)
            {
                block.SetColor(ColorId, flashColor);
                r.SetPropertyBlock(block);
            }
            else
            {
                r.SetPropertyBlock(null);
            }
        }
    }
}
