using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public abstract class RangedEnemy : MonoBehaviour
{
    [Header("Senses")]
    [SerializeField] float sightRange = 18f;
    [SerializeField] float sightAngle = 160f;
    [SerializeField] float hearingRange = 12f;
    [SerializeField] float memory = 4f;
    [SerializeField] float eyeHeight = 1.5f;

    [Header("Positioning")]
    [SerializeField] float minRange = 5f;
    [SerializeField] float maxRange = 13f;
    [SerializeField] float moveSpeed = 3.5f;
    [SerializeField] float turnSpeed = 360f;

    [Header("Shooting")]
    [SerializeField] protected Transform muzzle;

    [Header("Sound")]
    [SerializeField] protected AudioSource voice;

    protected NavMeshAgent agent;
    protected Health health;
    protected Transform target;
    protected Health targetHealth;
    PlayerController targetController;

    Vector3 post;
    Quaternion postRotation;
    bool alerted;
    float lastSensedTime = -999f;
    Vector3 lastKnownPosition;
    bool repositioning;

    public bool IsAlerted => alerted;
    protected bool CanSeeTarget { get; private set; }
    protected float TargetDistance { get; private set; }
    protected bool HoldPosition { get; set; }

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        health.Died += () => Destroy(gameObject);
        health.Damaged += OnDamaged;

        if (voice == null)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 2f;
            voice.maxDistance = 35f;
        }
        voice.playOnAwake = false;
    }

    protected virtual void Start()
    {
        post = transform.position;
        postRotation = transform.rotation;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            target = player.transform;
            targetHealth = player.GetComponent<Health>();
            targetController = player.GetComponent<PlayerController>();
        }
    }

    void OnDamaged(float amount)
    {
        if (target == null) return;
        alerted = true;
        lastSensedTime = Time.time;
        lastKnownPosition = target.position;
    }

    void Update()
    {
        bool targetAlive = target != null && (targetHealth == null || !targetHealth.IsDead);
        CanSeeTarget = targetAlive && LineOfSight();
        TargetDistance = target != null ? Vector3.Distance(transform.position, target.position) : float.MaxValue;

        if (targetAlive && Senses())
        {
            alerted = true;
            lastSensedTime = Time.time;
            lastKnownPosition = target.position;
        }
        else if (alerted && (!targetAlive || Time.time - lastSensedTime > memory))
        {
            alerted = false;
            OnLostTarget();
        }

        if (!alerted)
        {
            ReturnToPost();
            return;
        }

        bool inRange = CanSeeTarget && TargetDistance <= maxRange + 2f;

        if (repositioning && !agent.pathPending && agent.remainingDistance <= 0.3f) repositioning = false;

        if (HoldPosition)
        {
            repositioning = false;
            Halt();
            FaceTarget();
        }
        else if (repositioning)
        {
            FaceTarget();
        }
        else
        {
            Position();
        }

        UpdateAttack(inRange);
    }

    protected abstract void UpdateAttack(bool canShoot);

    protected virtual void OnLostTarget() { }

    bool Senses()
    {
        bool noisy = targetController != null && targetController.IsMakingNoise;
        if (noisy && TargetDistance <= hearingRange) return true;
        if (!CanSeeTarget || TargetDistance > sightRange) return false;
        if (alerted) return true;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        return Vector3.Angle(transform.forward, toTarget) <= sightAngle * 0.5f;
    }

    bool LineOfSight()
    {
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 targetEye = target.position + Vector3.up * 1.5f;
        if (!Physics.Linecast(eye, targetEye, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
        return hit.transform == target || hit.transform.IsChildOf(target);
    }

    void Position()
    {
        agent.speed = moveSpeed;

        if (!CanSeeTarget || TargetDistance > maxRange)
        {
            agent.isStopped = false;
            agent.SetDestination(CanSeeTarget ? target.position : lastKnownPosition);
            return;
        }

        if (TargetDistance < minRange && TryRetreat()) return;

        Halt();
        FaceTarget();
    }

    bool TryRetreat()
    {
        Vector3 away = transform.position - target.position;
        away.y = 0f;
        Vector3 wanted = transform.position + away.normalized * 4f;

        if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return false;
        if (Vector3.Distance(hit.position, target.position) <= TargetDistance + 0.5f) return false;

        agent.isStopped = false;
        agent.updateRotation = false;
        agent.SetDestination(hit.position);
        FaceTarget();
        return true;
    }

    protected bool Reposition(float distance)
    {
        Vector2 offset = Random.insideUnitCircle.normalized * distance;
        Vector3 wanted = transform.position + new Vector3(offset.x, 0f, offset.y);
        if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return false;

        agent.isStopped = false;
        agent.updateRotation = false;
        agent.speed = moveSpeed;
        agent.SetDestination(hit.position);
        repositioning = true;
        return true;
    }

    void ReturnToPost()
    {
        repositioning = false;
        agent.updateRotation = true;
        agent.speed = moveSpeed * 0.6f;
        if (Vector3.Distance(transform.position, post) > 0.6f)
        {
            agent.isStopped = false;
            agent.SetDestination(post);
        }
        else
        {
            if (agent.hasPath) agent.ResetPath();
            transform.rotation = Quaternion.RotateTowards(transform.rotation, postRotation, turnSpeed * 0.5f * Time.deltaTime);
        }
    }

    protected void Halt()
    {
        if (agent.hasPath) agent.ResetPath();
        agent.updateRotation = true;
    }

    protected void FaceTarget()
    {
        if (target == null) return;
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    protected Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * eyeHeight + transform.forward * 0.6f;

    protected Vector3 TargetAimPoint => target.position + Vector3.up * 1.2f;

    protected Projectile Fire(Projectile prefab, Vector3 velocity, AudioClip impactSound)
    {
        Projectile projectile = Instantiate(prefab, MuzzlePosition, Quaternion.identity);
        projectile.Launch(velocity, gameObject, impactSound);
        return projectile;
    }
}
