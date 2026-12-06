using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] float maxHealth = 100f;

    public float Max => maxHealth;
    public float Current { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    float invulnerableUntil;

    public event Action<float> Damaged;
    public event Action<float> Healed;
    public event Action Died;

    void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || IsInvulnerable || amount <= 0f) return;

        Current = Mathf.Max(0f, Current - amount);
        Damaged?.Invoke(amount);

        if (Current <= 0f)
        {
            IsDead = true;
            Died?.Invoke();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f) return;

        float before = Current;
        Current = Mathf.Min(maxHealth, Current + amount);
        if (Current > before) Healed?.Invoke(Current - before);
    }

    public void Revive()
    {
        IsDead = false;
        Current = maxHealth;
    }

    public void SetInvulnerable(float seconds)
    {
        invulnerableUntil = Time.time + seconds;
    }
}
