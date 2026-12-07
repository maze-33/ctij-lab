using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] float damage = 10f;
    [SerializeField] float radius = 0.15f;
    [SerializeField] float gravity = 0f;
    [SerializeField] float lifetime = 5f;
    [SerializeField] LayerMask hitMask = ~0;
    [SerializeField] GameObject impactPrefab;
    [SerializeField] bool impactOnGround;
    [SerializeField] float impactVolume = 0.6f;

    public float Gravity => gravity;
    public float Damage
    {
        get => damage;
        set => damage = value;
    }

    Vector3 velocity;
    GameObject owner;
    float dieAt;
    AudioClip impactClip;

    public void Launch(Vector3 initialVelocity, GameObject shooter, AudioClip impactSound)
    {
        velocity = initialVelocity;
        owner = shooter;
        impactClip = impactSound;
        dieAt = Time.time + lifetime;
        if (velocity.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(velocity);
    }

    void Update()
    {
        if (Time.time >= dieAt)
        {
            Destroy(gameObject);
            return;
        }

        float dt = Time.deltaTime;
        velocity += Vector3.up * (gravity * dt);
        Vector3 step = velocity * dt;
        float distance = step.magnitude;

        if (distance > 0f && FindHit(step / distance, distance, out RaycastHit hit))
        {
            Impact(hit);
            return;
        }

        transform.position += step;
        if (velocity.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(velocity);
    }

    bool FindHit(Vector3 direction, float distance, out RaycastHit closest)
    {
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, radius, direction, distance, hitMask, QueryTriggerInteraction.Ignore);
        closest = default;
        float best = float.MaxValue;

        foreach (RaycastHit hit in hits)
        {
            if (owner != null && hit.collider.transform.IsChildOf(owner.transform)) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                closest = hit;
            }
        }
        return best < float.MaxValue;
    }

    void Impact(RaycastHit hit)
    {
        Health health = hit.collider.GetComponentInParent<Health>();
        if (health != null && (owner == null || health.gameObject != owner)) health.TakeDamage(damage);

        Vector3 point = hit.point;
        if (impactClip != null) AudioSource.PlayClipAtPoint(impactClip, point, impactVolume);

        if (impactPrefab != null)
        {
            if (impactOnGround) point = GroundBelow(point + hit.normal * 0.4f + Vector3.up * 0.2f, point);
            Instantiate(impactPrefab, point, Quaternion.identity);
        }

        Destroy(gameObject);
    }

    Vector3 GroundBelow(Vector3 from, Vector3 fallback)
    {
        RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, 8f, hitMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Vector3 result = fallback;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<Health>() != null) continue;
            if (hit.normal.y < 0.7f) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                result = hit.point;
            }
        }
        return result;
    }
}
