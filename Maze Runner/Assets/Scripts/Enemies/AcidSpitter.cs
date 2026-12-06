using UnityEngine;

public class AcidSpitter : RangedEnemy
{
    [Header("Acid")]
    [SerializeField] Projectile acidPrefab;
    [SerializeField] Transform chargeVisual;
    [SerializeField] float chargeTime = 0.7f;
    [SerializeField] float reloadTime = 3.5f;
    [SerializeField] float firstShotDelay = 0.6f;
    [SerializeField] float flightTimePerMeter = 0.06f;
    [SerializeField] float minFlightTime = 0.5f;
    [SerializeField] float maxFlightTime = 1.1f;
    [SerializeField] float soundVolume = 0.7f;

    AudioClip gurgle;
    AudioClip splat;
    Vector3 chargeScale;
    bool charging;
    float chargeStart;
    float nextShotTime;
    bool wasAlerted;

    public bool IsCharging => charging;

    protected override void Awake()
    {
        base.Awake();
        gurgle = ProceduralAudio.Gurgle();
        splat = ProceduralAudio.Splat();

        if (chargeVisual != null)
        {
            chargeScale = chargeVisual.localScale;
            chargeVisual.gameObject.SetActive(false);
        }
    }

    protected override void UpdateAttack(bool canShoot)
    {
        if (!wasAlerted)
        {
            wasAlerted = true;
            nextShotTime = Mathf.Max(nextShotTime, Time.time + firstShotDelay);
        }

        if (charging)
        {
            float t = Mathf.Clamp01((Time.time - chargeStart) / chargeTime);
            if (chargeVisual != null) chargeVisual.localScale = chargeScale * t;

            if (t >= 1f)
            {
                StopCharge();
                Spit();
                nextShotTime = Time.time + reloadTime;
            }
            return;
        }

        if (canShoot && Time.time >= nextShotTime && acidPrefab != null)
        {
            charging = true;
            chargeStart = Time.time;
            HoldPosition = true;
            if (chargeVisual != null)
            {
                chargeVisual.localScale = Vector3.zero;
                chargeVisual.gameObject.SetActive(true);
            }
            voice.PlayOneShot(gurgle, soundVolume);
        }
    }

    protected override void OnLostTarget()
    {
        wasAlerted = false;
        StopCharge();
    }

    void StopCharge()
    {
        charging = false;
        HoldPosition = false;
        if (chargeVisual != null) chargeVisual.gameObject.SetActive(false);
    }

    void Spit()
    {
        if (target == null) return;

        Vector3 from = MuzzlePosition;
        Vector3 delta = target.position + Vector3.up * 0.3f - from;
        float flat = new Vector2(delta.x, delta.z).magnitude;
        float time = Mathf.Clamp(0.3f + flat * flightTimePerMeter, minFlightTime, maxFlightTime);
        float gravity = acidPrefab.Gravity;

        Vector3 velocity = delta / time - Vector3.up * (0.5f * gravity * time);
        Fire(acidPrefab, velocity, splat);
    }
}
