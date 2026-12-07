using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class Stalker : MonoBehaviour
{
    static readonly List<Stalker> active = new List<Stalker>();

    [Header("Senses")]
    [SerializeField] float senseRadius = 8f;
    [SerializeField] float hearingRadius = 22f;
    [SerializeField] float memory = 2.5f;

    [Header("Movement")]
    [SerializeField] float chaseSpeed = 8.5f;
    [SerializeField] float wanderSpeed = 2f;
    [SerializeField] float wanderRadius = 6f;
    [SerializeField] float wanderInterval = 4f;

    [Header("Attack")]
    [SerializeField] float attackRange = 1.7f;
    [SerializeField] float damage = 6f;
    [SerializeField] float attackCooldown = 0.7f;

    [Header("Phasing")]
    [SerializeField] int phasesPerChase = 3;
    [SerializeField] float phaseMinDistance = 2f;
    [SerializeField] float phaseMaxDistance = 7.5f;
    [SerializeField] float phaseMinDetour = 2.5f;
    [SerializeField] float phaseSpeed = 7f;
    [SerializeField] float phaseCooldown = 2.5f;
    [SerializeField] float flickerRate = 20f;

    [Header("Sound")]
    [SerializeField] AudioSource voice;
    [SerializeField] float screechVolume = 0.8f;

    NavMeshAgent agent;
    Health health;
    Collider[] colliders;
    Renderer[] renderers;
    NavMeshPath path;
    AudioClip screech;

    Transform target;
    Health targetHealth;
    PlayerController targetController;

    Vector3 home;
    bool chasing;
    float lastSensedTime = -999f;
    Vector3 lastKnownPosition;
    float nextAttackTime;
    float nextWanderTime;
    float threat;

    int phasesLeft;
    float nextPhaseCheck;
    float nextPhaseTime;
    bool phasing;
    Vector3 phaseFrom;
    Vector3 phaseTo;
    float phaseElapsed;
    float phaseDuration;

    public bool IsChasing => chasing;
    public bool IsPhasing => phasing;
    public int PhasesLeft => phasesLeft;

    public static float Threat
    {
        get
        {
            float max = 0f;
            foreach (Stalker stalker in active) max = Mathf.Max(max, stalker.threat);
            return max;
        }
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        colliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        path = new NavMeshPath();
        health.Died += () => Destroy(gameObject);

        if (voice == null)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 2f;
            voice.maxDistance = 35f;
        }
        voice.playOnAwake = false;
        screech = ProceduralAudio.Screech();
    }

    void OnEnable()
    {
        active.Add(this);
    }

    void OnDisable()
    {
        active.Remove(this);
        threat = 0f;
    }

    void Start()
    {
        home = transform.position;
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            target = player.transform;
            targetHealth = player.GetComponent<Health>();
            targetController = player.GetComponent<PlayerController>();
        }
    }

    void Update()
    {
        if (phasing)
        {
            UpdatePhase();
            return;
        }

        if (target == null || (targetHealth != null && targetHealth.IsDead))
        {
            LoseTarget();
            Wander();
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        bool noisy = targetController != null && targetController.IsMakingNoise;
        bool sensed = distance <= senseRadius || (noisy && distance <= hearingRadius);

        if (sensed)
        {
            if (!chasing) StartChase();
            lastSensedTime = Time.time;
            lastKnownPosition = target.position;
        }
        else if (chasing && Time.time - lastSensedTime > memory)
        {
            LoseTarget();
        }

        if (!chasing)
        {
            Wander();
            return;
        }

        threat = Mathf.Clamp01(1f - distance / hearingRadius);
        agent.speed = chaseSpeed;

        if (sensed && Time.time >= nextPhaseCheck)
        {
            nextPhaseCheck = Time.time + 0.25f;
            if (TryStartPhase(distance)) return;
        }

        agent.SetDestination(sensed ? target.position : lastKnownPosition);

        if (distance <= attackRange && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackCooldown;
            if (targetHealth != null) targetHealth.TakeDamage(damage);
        }
    }

    void StartChase()
    {
        chasing = true;
        phasesLeft = phasesPerChase;
        nextPhaseTime = Time.time + 0.5f;
        voice.PlayOneShot(screech, screechVolume);
    }

    void LoseTarget()
    {
        if (!chasing) return;
        chasing = false;
        threat = 0f;
        phasesLeft = phasesPerChase;
        nextWanderTime = 0f;
    }

    void Wander()
    {
        threat = 0f;
        agent.speed = wanderSpeed;
        if (Time.time < nextWanderTime) return;

        nextWanderTime = Time.time + wanderInterval;
        Vector2 offset = Random.insideUnitCircle * wanderRadius;
        Vector3 point = home + new Vector3(offset.x, 0f, offset.y);
        if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
    }

    bool TryStartPhase(float distance)
    {
        if (phasesLeft <= 0 || Time.time < nextPhaseTime) return false;
        if (distance < phaseMinDistance || distance > phaseMaxDistance) return false;

        Vector3 from = transform.position + Vector3.up;
        Vector3 to = target.position + Vector3.up;
        if (!Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return false;
        if (hit.transform == target || hit.transform.IsChildOf(target)) return false;

        if (NavMesh.CalculatePath(transform.position, target.position, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete
            && PathLength(path) < distance * phaseMinDetour) return false;

        if (!FindLanding(out Vector3 landing)) return false;

        StartPhase(landing);
        return true;
    }

    bool FindLanding(out Vector3 landing)
    {
        Vector3 back = transform.position - target.position;
        back.y = 0f;
        back = back.normalized;

        if (NavMesh.SamplePosition(target.position + back * 1.2f, out NavMeshHit near, 1f, NavMesh.AllAreas)
            && !NavMesh.Raycast(near.position, target.position, out _, NavMesh.AllAreas))
        {
            landing = near.position;
            return true;
        }

        if (NavMesh.SamplePosition(target.position, out NavMeshHit onTarget, 1.5f, NavMesh.AllAreas))
        {
            landing = onTarget.position;
            return true;
        }

        landing = Vector3.zero;
        return false;
    }

    static float PathLength(NavMeshPath navPath)
    {
        float length = 0f;
        Vector3[] corners = navPath.corners;
        for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
        return length;
    }

    void StartPhase(Vector3 landing)
    {
        phasing = true;
        phasesLeft--;
        phaseFrom = transform.position;
        phaseTo = landing;
        phaseElapsed = 0f;
        phaseDuration = Mathf.Max(0.2f, Vector3.Distance(phaseFrom, phaseTo) / phaseSpeed);

        if (agent.hasPath) agent.ResetPath();
        agent.enabled = false;
        SetCollidersEnabled(false);
        health.SetInvulnerable(phaseDuration + 0.1f);
    }

    void UpdatePhase()
    {
        phaseElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(phaseElapsed / phaseDuration);

        Vector3 position = Vector3.Lerp(phaseFrom, phaseTo, t);
        Vector3 direction = phaseTo - phaseFrom;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(direction);
        transform.position = position;

        bool visible = Mathf.Repeat(phaseElapsed * flickerRate, 1f) < 0.5f;
        SetRenderersEnabled(visible);

        if (target != null) threat = Mathf.Clamp01(1f - Vector3.Distance(position, target.position) / hearingRadius);

        if (t >= 1f) EndPhase();
    }

    void EndPhase()
    {
        phasing = false;
        SetRenderersEnabled(true);
        SetCollidersEnabled(true);
        agent.enabled = true;
        agent.Warp(phaseTo);
        nextPhaseTime = Time.time + phaseCooldown;
        lastSensedTime = Time.time;
    }

    void SetRenderersEnabled(bool value)
    {
        foreach (Renderer r in renderers) r.enabled = value;
    }

    void SetCollidersEnabled(bool value)
    {
        foreach (Collider c in colliders) c.enabled = value;
    }
}
