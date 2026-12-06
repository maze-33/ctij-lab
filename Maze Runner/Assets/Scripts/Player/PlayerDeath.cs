using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Health))]
public class PlayerDeath : MonoBehaviour
{
    [SerializeField] float restartDelay = 2f;

    Health health;
    PlayerController controller;
    Behaviour[] actions;

    public Health Health => health;

    void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();
        actions = new Behaviour[] { controller, GetComponent<PlayerCombat>(), GetComponent<PlayerInteractor>() };
    }

    void OnEnable()
    {
        health.Died += OnDied;
    }

    void OnDisable()
    {
        health.Died -= OnDied;
    }

    void OnDied()
    {
        SetActionsEnabled(false);

        if (GameManager.Instance != null) GameManager.Instance.PlayerDied();
        else Invoke(nameof(Restart), restartDelay);
    }

    public void Respawn(Vector3 position, Quaternion rotation, float invulnerability)
    {
        health.Revive();
        health.SetInvulnerable(invulnerability);
        controller.Teleport(position, rotation);
        SetActionsEnabled(true);
    }

    public void Freeze()
    {
        SetActionsEnabled(false);
    }

    void SetActionsEnabled(bool value)
    {
        foreach (Behaviour action in actions)
        {
            if (action != null) action.enabled = value;
        }
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
