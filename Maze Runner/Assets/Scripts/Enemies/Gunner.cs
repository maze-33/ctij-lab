using UnityEngine;

public class Gunner : RangedEnemy
{
    enum GunState { Ready, Aiming, Firing, Reloading }

    [Header("Gun")]
    [SerializeField] Projectile bulletPrefab;
    [SerializeField] int magazineSize = 3;
    [SerializeField] float aimTime = 0.45f;
    [SerializeField] float shotInterval = 0.3f;
    [SerializeField] float reloadTime = 2.2f;
    [SerializeField] float bulletSpeed = 30f;
    [SerializeField] float spread = 2f;
    [SerializeField] float repositionDistance = 3f;

    [Header("Effects")]
    [SerializeField] LineRenderer aimLine;
    [SerializeField] Light muzzleFlash;
    [SerializeField] float flashTime = 0.05f;
    [SerializeField] float soundVolume = 0.6f;

    GunState gunState = GunState.Ready;
    float stateEnd;
    float nextShot;
    int shotsLeft;
    float flashUntil;
    AudioClip gunshot;
    AudioClip click;

    public int ShotsFired { get; private set; }
    public bool IsReloading => gunState == GunState.Reloading;

    protected override void Awake()
    {
        base.Awake();
        gunshot = ProceduralAudio.Gunshot();
        click = ProceduralAudio.Click();
        if (aimLine != null) aimLine.enabled = false;
        if (muzzleFlash != null) muzzleFlash.enabled = false;
    }

    protected override void UpdateAttack(bool canShoot)
    {
        if (muzzleFlash != null) muzzleFlash.enabled = Time.time < flashUntil;

        switch (gunState)
        {
            case GunState.Ready:
                if (canShoot && bulletPrefab != null)
                {
                    gunState = GunState.Aiming;
                    stateEnd = Time.time + aimTime;
                    HoldPosition = true;
                    SetAimLine(true);
                }
                break;

            case GunState.Aiming:
                if (!canShoot)
                {
                    StartReload(reloadTime * 0.4f);
                    break;
                }
                UpdateAimLine();
                if (Time.time >= stateEnd)
                {
                    gunState = GunState.Firing;
                    shotsLeft = magazineSize;
                    nextShot = Time.time;
                }
                break;

            case GunState.Firing:
                if (!canShoot)
                {
                    StartReload(reloadTime);
                    break;
                }
                UpdateAimLine();
                if (Time.time >= nextShot)
                {
                    Shoot();
                    shotsLeft--;
                    nextShot = Time.time + shotInterval;
                    if (shotsLeft <= 0) StartReload(reloadTime);
                }
                break;

            case GunState.Reloading:
                if (Time.time >= stateEnd) gunState = GunState.Ready;
                break;
        }
    }

    protected override void OnLostTarget()
    {
        gunState = GunState.Ready;
        HoldPosition = false;
        SetAimLine(false);
        if (muzzleFlash != null) muzzleFlash.enabled = false;
    }

    void StartReload(float duration)
    {
        gunState = GunState.Reloading;
        stateEnd = Time.time + duration;
        HoldPosition = false;
        SetAimLine(false);
        voice.PlayOneShot(click, soundVolume);
        Reposition(repositionDistance);
    }

    void Shoot()
    {
        if (target == null) return;

        Vector3 direction = (TargetAimPoint - MuzzlePosition).normalized;
        Quaternion jitter = Quaternion.AngleAxis(Random.Range(-spread, spread), Vector3.up)
                          * Quaternion.AngleAxis(Random.Range(-spread, spread), transform.right);
        Fire(bulletPrefab, jitter * direction * bulletSpeed, null);

        ShotsFired++;
        flashUntil = Time.time + flashTime;
        voice.PlayOneShot(gunshot, soundVolume);
    }

    void SetAimLine(bool on)
    {
        if (aimLine == null) return;
        aimLine.enabled = on;
        if (on) UpdateAimLine();
    }

    void UpdateAimLine()
    {
        if (aimLine == null || target == null) return;
        aimLine.SetPosition(0, MuzzlePosition);
        aimLine.SetPosition(1, TargetAimPoint);
    }
}
