using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class TestChaser : MonoBehaviour
{
    [SerializeField] float detectRange = 20f;
    [SerializeField] float attackRange = 1.8f;
    [SerializeField] float damage = 10f;
    [SerializeField] float attackCooldown = 1f;

    NavMeshAgent agent;
    Health health;
    Transform target;
    Health targetHealth;
    float nextAttackTime;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        health.Died += () => Destroy(gameObject);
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
        if (target == null || (targetHealth != null && targetHealth.IsDead))
        {
            Stop();
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        if (distance > detectRange)
        {
            Stop();
            return;
        }

        agent.SetDestination(target.position);

        if (distance <= attackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (targetHealth != null) targetHealth.TakeDamage(damage);
        }
    }

    void Stop()
    {
        if (agent.hasPath) agent.ResetPath();
    }
}
