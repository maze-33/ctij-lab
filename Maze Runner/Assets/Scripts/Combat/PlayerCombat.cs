using System;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] Transform viewHolder;
    [SerializeField] MeleeWeapon startingWeapon;
    [SerializeField] LayerMask hitMask = ~0;
    [SerializeField] float attackNoise = 0.6f;

    [Header("Ranged")]
    [SerializeField] int maxReserve = 60;
    [SerializeField] KeyCode reloadKey = KeyCode.R;
    [SerializeField] float shotVolume = 0.5f;
    [SerializeField] float flashTime = 0.05f;

    public MeleeWeapon Melee { get; private set; }
    public RangedWeapon Ranged { get; private set; }
    public bool RangedSelected { get; private set; }
    public Weapon Current => RangedSelected ? Ranged : Melee;
    public int Magazine { get; private set; }
    public int Reserve { get; private set; }
    public int MaxReserve => maxReserve;
    public bool IsReloading => reloadEnd > 0f;
    public float ReloadProgress => IsReloading && Ranged != null ? 1f - (reloadEnd - Time.time) / Ranged.reloadTime : 0f;
    public event Action<Weapon> WeaponChanged;

    PlayerController controller;
    AudioSource audioSource;
    Light muzzleFlash;
    AudioClip gunshot;
    AudioClip click;
    Transform view;
    Vector3 restPosition;
    Quaternion restRotation;
    float nextAttackTime;
    float swingTime = -1f;
    float kickTime = -1f;
    float reloadEnd;
    float flashUntil;
    bool wasCursorLocked;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (viewHolder == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) viewHolder = cam.transform;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        gunshot = ProceduralAudio.Gunshot();
        click = ProceduralAudio.Click();

        if (viewHolder != null)
        {
            GameObject flash = new GameObject("MuzzleFlash");
            flash.transform.SetParent(viewHolder, false);
            flash.transform.localPosition = new Vector3(0.2f, -0.12f, 0.7f);
            muzzleFlash = flash.AddComponent<Light>();
            muzzleFlash.type = LightType.Point;
            muzzleFlash.range = 8f;
            muzzleFlash.intensity = 3f;
            muzzleFlash.color = new Color(1f, 0.8f, 0.45f);
            muzzleFlash.enabled = false;
        }
    }

    void Start()
    {
        if (startingWeapon != null) Equip(startingWeapon);
    }

    void OnDisable()
    {
        CancelInvoke();
        swingTime = -1f;
        kickTime = -1f;
        reloadEnd = 0f;
        if (muzzleFlash != null) muzzleFlash.enabled = false;
        if (view != null) view.SetLocalPositionAndRotation(restPosition, restRotation);
    }

    void Update()
    {
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (cursorLocked && wasCursorLocked) HandleInput();
        wasCursorLocked = cursorLocked;

        UpdateReload();
        if (muzzleFlash != null) muzzleFlash.enabled = Time.time < flashUntil;
        AnimateView();
    }

    void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Select(false);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Select(true);
        if (Input.mouseScrollDelta.y != 0f) Select(!RangedSelected);

        if (RangedSelected)
        {
            if (Input.GetMouseButtonDown(0)) TryShoot();
            if (Input.GetKeyDown(reloadKey)) StartReload();
        }
        else if (Input.GetMouseButtonDown(0))
        {
            TryAttack();
        }
    }

    public void PickUp(Weapon weapon)
    {
        if (weapon is RangedWeapon ranged) EquipRanged(ranged);
        else if (weapon is MeleeWeapon melee) Equip(melee);
    }

    public void Equip(MeleeWeapon weapon)
    {
        Melee = weapon;
        RangedSelected = false;
        ShowCurrent();
    }

    public void EquipRanged(RangedWeapon weapon)
    {
        bool fresh = Ranged == null;
        Ranged = weapon;
        if (fresh) Magazine = weapon.magazineSize;
        Reserve = Mathf.Min(maxReserve, Reserve + weapon.startingAmmo);
        RangedSelected = true;
        ShowCurrent();
    }

    public bool AddAmmo(int amount)
    {
        if (Reserve >= maxReserve) return false;
        Reserve = Mathf.Min(maxReserve, Reserve + amount);
        return true;
    }

    void Select(bool ranged)
    {
        if (ranged && Ranged == null) return;
        if (ranged == RangedSelected) return;

        RangedSelected = ranged;
        ShowCurrent();
    }

    void ShowCurrent()
    {
        reloadEnd = 0f;
        swingTime = -1f;
        kickTime = -1f;

        if (view != null) Destroy(view.gameObject);
        view = null;

        Weapon weapon = Current;
        if (weapon != null && weapon.viewPrefab != null && viewHolder != null)
        {
            view = Instantiate(weapon.viewPrefab, viewHolder, false).transform;
            restPosition = view.localPosition;
            restRotation = view.localRotation;
        }

        nextAttackTime = Mathf.Max(nextAttackTime, Time.time + 0.15f);
        WeaponChanged?.Invoke(weapon);
    }

    void TryAttack()
    {
        if (Melee == null || Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + Melee.cooldown;
        swingTime = 0f;
        if (controller != null) controller.MakeNoise(attackNoise);

        Ray ray = new Ray(viewHolder.position, viewHolder.forward);
        if (Physics.SphereCast(ray, Melee.hitRadius, out RaycastHit hit, Melee.range, hitMask, QueryTriggerInteraction.Ignore))
        {
            Health target = hit.collider.GetComponentInParent<Health>();
            if (target != null && target.gameObject != gameObject) target.TakeDamage(Melee.damage);
        }
    }

    void TryShoot()
    {
        if (Ranged == null || IsReloading || Time.time < nextAttackTime) return;

        if (Magazine <= 0)
        {
            nextAttackTime = Time.time + 0.25f;
            if (Reserve > 0) StartReload();
            else audioSource.PlayOneShot(click, shotVolume * 0.6f);
            return;
        }

        Magazine--;
        nextAttackTime = Time.time + Ranged.fireInterval;
        kickTime = 0f;
        flashUntil = Time.time + flashTime;
        audioSource.PlayOneShot(gunshot, shotVolume);
        if (controller != null) controller.MakeNoise(Ranged.noise);

        if (Ranged.bulletPrefab != null)
        {
            Quaternion jitter = Quaternion.AngleAxis(UnityEngine.Random.Range(-Ranged.spread, Ranged.spread), viewHolder.up)
                              * Quaternion.AngleAxis(UnityEngine.Random.Range(-Ranged.spread, Ranged.spread), viewHolder.right);
            Vector3 direction = jitter * viewHolder.forward;
            Projectile bullet = Instantiate(Ranged.bulletPrefab, viewHolder.position, Quaternion.LookRotation(direction));
            bullet.Damage = Ranged.damage;
            bullet.Launch(direction * Ranged.bulletSpeed, gameObject, null);
        }

        if (Magazine == 0 && Reserve > 0) Invoke(nameof(StartReload), Ranged.fireInterval);
    }

    void StartReload()
    {
        if (!RangedSelected || Ranged == null || IsReloading) return;
        if (Magazine >= Ranged.magazineSize || Reserve <= 0) return;

        reloadEnd = Time.time + Ranged.reloadTime;
        audioSource.PlayOneShot(click, shotVolume * 0.6f);
    }

    void UpdateReload()
    {
        if (!IsReloading || Time.time < reloadEnd) return;

        reloadEnd = 0f;
        int amount = Mathf.Min(Ranged.magazineSize - Magazine, Reserve);
        Magazine += amount;
        Reserve -= amount;
    }

    void AnimateView()
    {
        if (view == null) return;

        if (RangedSelected)
        {
            AnimateGun();
            return;
        }

        if (swingTime < 0f) return;

        swingTime += Time.deltaTime;
        float t = swingTime / Melee.swingDuration;
        if (t >= 1f)
        {
            swingTime = -1f;
            view.SetLocalPositionAndRotation(restPosition, restRotation);
            return;
        }

        float amount = Mathf.Sin(t * Mathf.PI);
        view.localPosition = restPosition + Vector3.forward * (Melee.thrust * amount);
        view.localRotation = restRotation * Quaternion.Euler(Melee.swingAngle * amount, -Melee.swingAngle * 0.5f * amount, 0f);
    }

    void AnimateGun()
    {
        Vector3 position = restPosition;
        Quaternion rotation = restRotation;

        if (kickTime >= 0f)
        {
            kickTime += Time.deltaTime;
            float t = kickTime / Ranged.recoilDuration;
            if (t >= 1f)
            {
                kickTime = -1f;
            }
            else
            {
                float amount = 1f - t;
                position += Vector3.back * (Ranged.recoilKick * amount);
                rotation *= Quaternion.Euler(-Ranged.recoilAngle * amount, 0f, 0f);
            }
        }

        if (IsReloading)
        {
            float dip = Mathf.Sin(Mathf.Clamp01(ReloadProgress) * Mathf.PI);
            position += Vector3.down * (0.15f * dip);
            rotation *= Quaternion.Euler(35f * dip, 0f, 20f * dip);
        }

        view.SetLocalPositionAndRotation(position, rotation);
    }
}
