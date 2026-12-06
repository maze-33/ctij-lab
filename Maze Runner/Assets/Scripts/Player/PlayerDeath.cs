using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Health))]
public class PlayerDeath : MonoBehaviour
{
    [SerializeField] float restartDelay = 2f;

    Health health;
    PlayerController controller;

    void Awake()
    {
        health = GetComponent<Health>();
        controller = GetComponent<PlayerController>();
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
        if (controller != null) controller.enabled = false;
        foreach (MonoBehaviour action in new MonoBehaviour[] { GetComponent<PlayerCombat>(), GetComponent<PlayerInteractor>() })
        {
            if (action != null) action.enabled = false;
        }
        Invoke(nameof(Restart), restartDelay);
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
