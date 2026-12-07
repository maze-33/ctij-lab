using System;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] Transform viewHolder;
    [SerializeField] MeleeWeapon startingWeapon;
    [SerializeField] LayerMask hitMask = ~0;
    [SerializeField] float attackNoise = 0.6f;

    public MeleeWeapon Current { get; private set; }
    public event Action<MeleeWeapon> WeaponChanged;

    PlayerController controller;
    Transform view;
    Vector3 restPosition;
    Quaternion restRotation;
    float nextAttackTime;
    float swingTime = -1f;
    bool wasCursorLocked;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (viewHolder == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) viewHolder = cam.transform;
        }
    }

    void Start()
    {
        if (startingWeapon != null) Equip(startingWeapon);
    }

    void OnDisable()
    {
        swingTime = -1f;
        if (view != null) view.SetLocalPositionAndRotation(restPosition, restRotation);
    }

    void Update()
    {
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (cursorLocked && wasCursorLocked && Input.GetMouseButtonDown(0)) TryAttack();
        wasCursorLocked = cursorLocked;

        AnimateSwing();
    }

    public void Equip(MeleeWeapon weapon)
    {
        Current = weapon;

        if (view != null) Destroy(view.gameObject);
        view = null;

        if (weapon.viewPrefab != null && viewHolder != null)
        {
            view = Instantiate(weapon.viewPrefab, viewHolder, false).transform;
            restPosition = view.localPosition;
            restRotation = view.localRotation;
        }

        swingTime = -1f;
        WeaponChanged?.Invoke(weapon);
    }

    void TryAttack()
    {
        if (Current == null || Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + Current.cooldown;
        swingTime = 0f;
        if (controller != null) controller.MakeNoise(attackNoise);

        Ray ray = new Ray(viewHolder.position, viewHolder.forward);
        if (Physics.SphereCast(ray, Current.hitRadius, out RaycastHit hit, Current.range, hitMask, QueryTriggerInteraction.Ignore))
        {
            Health target = hit.collider.GetComponentInParent<Health>();
            if (target != null && target.gameObject != gameObject) target.TakeDamage(Current.damage);
        }
    }

    void AnimateSwing()
    {
        if (view == null || swingTime < 0f) return;

        swingTime += Time.deltaTime;
        float t = swingTime / Current.swingDuration;
        if (t >= 1f)
        {
            swingTime = -1f;
            view.SetLocalPositionAndRotation(restPosition, restRotation);
            return;
        }

        float amount = Mathf.Sin(t * Mathf.PI);
        view.localPosition = restPosition + Vector3.forward * (Current.thrust * amount);
        view.localRotation = restRotation * Quaternion.Euler(Current.swingAngle * amount, -Current.swingAngle * 0.5f * amount, 0f);
    }
}
