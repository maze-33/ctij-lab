using UnityEngine;

public class AcidPuddle : MonoBehaviour
{
    [SerializeField] float radius = 1.2f;
    [SerializeField] float damagePerTick = 3f;
    [SerializeField] float tickInterval = 0.3f;
    [SerializeField] float lifetime = 5f;
    [SerializeField] float shrinkTime = 1f;

    Health targetHealth;
    Transform target;
    Vector3 fullScale;
    float spawnTime;
    float nextTick;

    void Awake()
    {
        fullScale = transform.localScale;
        spawnTime = Time.time;
    }

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            target = player.transform;
            targetHealth = player.GetComponent<Health>();
        }
    }

    void Update()
    {
        float age = Time.time - spawnTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float left = lifetime - age;
        float size = left < shrinkTime ? left / shrinkTime : Mathf.Clamp01(age / 0.15f);
        transform.localScale = new Vector3(fullScale.x * size, fullScale.y, fullScale.z * size);

        if (target == null || targetHealth == null || Time.time < nextTick) return;

        Vector3 delta = target.position - transform.position;
        bool standingIn = Mathf.Abs(delta.y) < 1f && new Vector2(delta.x, delta.z).magnitude <= radius * size;
        if (!standingIn) return;

        nextTick = Time.time + tickInterval;
        targetHealth.TakeDamage(damagePerTick);
    }
}
