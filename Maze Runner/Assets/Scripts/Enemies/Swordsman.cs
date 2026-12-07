using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent), typeof(Health))]
public class Swordsman : MonoBehaviour
{
    enum State { Guard, Chase, WindUp, Swing, Recover }

    [Header("Senses")]
    [SerializeField] float sightRange = 14f;
    [SerializeField] float sightAngle = 140f;
    [SerializeField] float hearingRange = 10f;
    [SerializeField] float memory = 4f;
    [SerializeField] float eyeHeight = 1.6f;

    [Header("Movement")]
    [SerializeField] float chaseSpeed = 4.5f;
    [SerializeField] float returnSpeed = 2.5f;
    [SerializeField] float turnSpeed = 540f;

    [Header("Attack")]
    [SerializeField] float attackStartRange = 1.9f;
    [SerializeField] float attackRange = 2.4f;
    [SerializeField] float attackArc = 100f;
    [SerializeField] float damage = 15f;
    [SerializeField] float windUpTime = 0.4f;
    [SerializeField] float swingTime = 0.18f;
    [SerializeField] float recoverTime = 0.55f;

    [Header("Sword")]
    [SerializeField] Transform swordPivot;
    [SerializeField] Vector3 restAngles = new Vector3(35f, 0f, 0f);
    [SerializeField] Vector3 raisedAngles = new Vector3(-70f, -45f, 0f);
    [SerializeField] Vector3 swungAngles = new Vector3(45f, 70f, 0f);

    [Header("Sound")]
    [SerializeField] AudioSource voice;
    [SerializeField] float soundVolume = 0.7f;

    NavMeshAgent agent;
    Health health;
    AudioClip raiseClip;
    AudioClip swingClip;

    Transform target;
    Health targetHealth;
    PlayerController targetController;

    Vector3 post;
    Quaternion postRotation;
    State state = State.Guard;
    float stateTime;
    float lastSensedTime = -999f;
    Vector3 lastKnownPosition;
    bool hitDone;

    public bool IsAlerted => state != State.Guard;
    public bool IsAttacking => state == State.WindUp || state == State.Swing;

    void Awake()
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
            voice.maxDistance = 25f;
        }
        voice.playOnAwake = false;
        raiseClip = ProceduralAudio.Draw();
        swingClip = ProceduralAudio.Swoosh();
    }

    void Start()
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
        lastSensedTime = Time.time;
        lastKnownPosition = target.position;
        if (state == State.Guard) SetState(State.Chase);
    }

    void Update()
    {
        stateTime += Time.deltaTime;
        bool targetAlive = target != null && (targetHealth == null || !targetHealth.IsDead);

        if (targetAlive && Senses())
        {
            lastSensedTime = Time.time;
            lastKnownPosition = target.position;
        }

        switch (state)
        {
            case State.Guard: UpdateGuard(targetAlive); break;
            case State.Chase: UpdateChase(targetAlive); break;
            case State.WindUp: UpdateWindUp(); break;
            case State.Swing: UpdateSwing(); break;
            case State.Recover: UpdateRecover(); break;
        }
    }

    bool Senses()
    {
        float distance = Vector3.Distance(transform.position, target.position);

        bool noisy = targetController != null && targetController.IsMakingNoise;
        if (noisy && distance <= hearingRange) return true;

        if (distance > sightRange) return false;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (Vector3.Angle(transform.forward, toTarget) > sightAngle * 0.5f) return false;

        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 targetEye = target.position + Vector3.up * 1.5f;
        if (Physics.Linecast(eye, targetEye, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == target || hit.transform.IsChildOf(target);
        }
        return true;
    }

    void UpdateGuard(bool targetAlive)
    {
        if (targetAlive && Time.time - lastSensedTime < 0.1f)
        {
            SetState(State.Chase);
            return;
        }

        agent.speed = returnSpeed;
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
        PoseSword(restAngles);
    }

    void UpdateChase(bool targetAlive)
    {
        if (!targetAlive || Time.time - lastSensedTime > memory)
        {
            SetState(State.Guard);
            return;
        }

        bool sensedNow = Time.time - lastSensedTime < 0.1f;
        float distance = FlatDistance(target.position);

        if (sensedNow && distance <= attackStartRange)
        {
            SetState(State.WindUp);
            return;
        }

        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.SetDestination(sensedNow ? target.position : lastKnownPosition);
        PoseSword(restAngles);
    }

    void UpdateWindUp()
    {
        FaceTarget();
        float t = Mathf.Clamp01(stateTime / windUpTime);
        PoseSword(Vector3.Lerp(restAngles, raisedAngles, Mathf.SmoothStep(0f, 1f, t)));

        if (t >= 1f)
        {
            hitDone = false;
            voice.PlayOneShot(swingClip, soundVolume);
            SetState(State.Swing);
        }
    }

    void UpdateSwing()
    {
        float t = Mathf.Clamp01(stateTime / swingTime);
        PoseSword(Vector3.Lerp(raisedAngles, swungAngles, t));

        if (!hitDone && t >= 0.5f)
        {
            hitDone = true;
            TryHit();
        }

        if (t >= 1f) SetState(State.Recover);
    }

    void UpdateRecover()
    {
        float t = Mathf.Clamp01(stateTime / recoverTime);
        PoseSword(Vector3.Lerp(swungAngles, restAngles, Mathf.SmoothStep(0f, 1f, t)));
        if (t >= 1f) SetState(State.Chase);
    }

    void TryHit()
    {
        if (target == null || targetHealth == null) return;
        if (FlatDistance(target.position) > attackRange) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        if (Vector3.Angle(transform.forward, toTarget) > attackArc * 0.5f) return;

        targetHealth.TakeDamage(damage);
    }

    void SetState(State next)
    {
        state = next;
        stateTime = 0f;

        if (next == State.WindUp)
        {
            agent.isStopped = true;
            if (agent.hasPath) agent.ResetPath();
            voice.PlayOneShot(raiseClip, soundVolume);
        }
    }

    void FaceTarget()
    {
        if (target == null) return;
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 delta = point - transform.position;
        delta.y = 0f;
        return delta.magnitude;
    }

    void PoseSword(Vector3 angles)
    {
        if (swordPivot != null) swordPivot.localRotation = Quaternion.Euler(angles);
    }
}
