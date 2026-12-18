using System;
using UnityEngine;
using UnityEngine.InputSystem;

public interface IWeaponDamageable
{
    void TakeWeaponDamage(float damage);
}

public readonly struct WeaponAmmoState
{
    public WeaponDefinition Weapon { get; }
    public int InMagazine { get; }
    public int MagazineCapacity => Weapon != null ? Weapon.MagazineCapacity : 0;
    public int Reserve { get; }
    public bool IsReloading { get; }

    public WeaponAmmoState(WeaponDefinition weapon, int inMagazine, int reserve, bool isReloading)
    {
        Weapon = weapon;
        InMagazine = inMagazine;
        Reserve = reserve;
        IsReloading = isReloading;
    }
}

// Transfer the same runtime item between the inventory and the world.
internal sealed class WeaponItem
{
    public readonly WeaponDefinition Definition;
    public int Magazine;
    public int Reserve;
    public double NextShotAt;

    public WeaponItem(WeaponDefinition definition)
    {
        Definition = definition;
        Magazine = definition.MagazineCapacity;
        Reserve = definition.StartingReserve;
    }
}

[DefaultExecutionOrder(120)]
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class WeaponController : MonoBehaviour
{
    public const int InventoryCapacity = 3;
    const float DropSpawnDistance = 1.55f;
    const float DropThrowSpeed = 3f;

    [SerializeField] InputActionAsset inputActions;
    [SerializeField] Transform aim;
    [SerializeField] Transform viewModelMount;
    [SerializeField] LayerMask hitLayers = Physics.DefaultRaycastLayers;
    [SerializeField] WeaponDefinition[] loadout = Array.Empty<WeaponDefinition>();
    [SerializeField] bool requireLockedCursorForMouse = true;
    [SerializeField] float fireIntervalMultiplier = 1f;
    [SerializeField] bool autoReload = true;
    [SerializeField, Min(1f)] float bossHeadshotMultiplier = 1.5f;
    [SerializeField, Min(0f)] float killHealAmount = 15f;
    [SerializeField, Min(0f)] float headshotKillHealAmount = 25f;
    [SerializeField, Min(0f)] float bossHitHealPerShot = 1f;

    readonly RaycastHit[] hits = new RaycastHit[32];
    readonly WeaponItem[] slots = new WeaponItem[InventoryCapacity];
    WeaponItem equipped;
    GameObject activeViewModel;
    WeaponViewAnimator viewAnimator;
    FpsCameraRig cameraRig;
    RigidbodyFpsController fpsController;
    Health playerHealth;
    Vector3 mountRestPosition;
    Quaternion mountRestRotation;
    // Procedural 6-DOF spring-damper recoil + viewmodel motion state
    Vector3 camRecoil;      // (pitch, yaw, roll) degrees
    Vector3 camRecoilVel;
    Vector3 vmRecoilPos;    // local position offset (x, y, z)
    Vector3 vmRecoilPosVel;
    Vector3 vmRecoilRot;    // local euler offset (pitch, yaw, roll)
    Vector3 vmRecoilRotVel;
    Vector3 vmSwayPos;
    Vector3 vmSwayRot;
    float vmBobPhase;
    float vmLandDip;
    float vmLandDipVel;
    bool wasGroundedForView;
    float consecutiveShotHeat;
    AudioSource audioSource;
    InputActionMap weaponInput;
    InputAction fire;
    InputAction reload;
    InputAction nextWeapon;
    InputAction dropWeapon;
    double reloadCompleteAt = -1d;
    bool cursorWasLocked;
    bool waitingForFireRelease;
    bool dropRequested;
    int requestedSlot = -1;
    int enemyHitboxLayer;

    public int EquippedIndex { get; private set; } = -1;
    public int WeaponCount { get; private set; }
    public WeaponAmmoState Ammo => equipped == null ? default
        : new WeaponAmmoState(equipped.Definition, equipped.Magazine, equipped.Reserve, reloadCompleteAt >= 0d);
    public event Action<WeaponAmmoState> AmmoChanged;
    public event Action Fired;
    public event Action TargetHit;
    public event Action<bool, bool> HitConfirmed;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (inputActions == null || aim == null || viewModelMount == null)
        {
            Debug.LogError("Assign Input Actions, Aim and View Model Mount on the Weapon Controller.", this);
            enabled = false;
            return;
        }

        cameraRig = aim.GetComponentInParent<FpsCameraRig>();
        fpsController = GetComponentInParent<RigidbodyFpsController>() ?? FindFirstObjectByType<RigidbodyFpsController>();
        playerHealth = GetComponentInParent<Health>() ?? (fpsController != null ? fpsController.GetComponent<Health>() : null);
        mountRestPosition = viewModelMount.localPosition;
        mountRestRotation = viewModelMount.localRotation;
        enemyHitboxLayer = LayerMask.NameToLayer("Enemy");

        for (int i = 0; i < Mathf.Min(loadout.Length, InventoryCapacity); i++)
        {
            if (loadout[i] == null)
                continue;

            slots[i] = new WeaponItem(loadout[i]);
            WeaponCount++;
        }

        weaponInput = inputActions.FindActionMap("Weapons", throwIfNotFound: true).Clone();
        fire = weaponInput.FindAction("Fire", throwIfNotFound: true);
        reload = weaponInput.FindAction("Reload", throwIfNotFound: true);
        nextWeapon = weaponInput.FindAction("NextWeapon", throwIfNotFound: true);
        dropWeapon = weaponInput.FindAction("DropWeapon");
        if (dropWeapon == null)
        {
            dropWeapon = weaponInput.AddAction("DropWeapon", InputActionType.Button);
            dropWeapon.AddBinding("<Keyboard>/g");
            dropWeapon.AddBinding("<Gamepad>/dpad/down");
        }
    }

    void OnEnable()
    {
        if (weaponInput != null)
        {
            weaponInput.actionTriggered += HandleWeaponCommand;
            weaponInput.Enable();
        }

        cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
    }

    void Start()
    {
        if (equipped == null)
            EquipNext();
    }

    void OnDisable()
    {
        if (weaponInput != null)
        {
            weaponInput.actionTriggered -= HandleWeaponCommand;
            weaponInput.Disable();
        }

        dropRequested = false;
        requestedSlot = -1;
        waitingForFireRelease = false;
        ResetRecoil();
        if (CancelReload())
            PublishAmmo();
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (dt <= 0f) return;

        WeaponRecoilSettings settings = equipped != null ? equipped.Definition.Recoil : default;
        float returnSpeed = Mathf.Max(6f, settings.returnSpeed);
        float kickSpeed = Mathf.Max(14f, settings.kickSpeed);

        // Cool down sustained-fire heat between shots
        consecutiveShotHeat = Mathf.MoveTowards(consecutiveShotHeat, 0f, dt * 2.4f);

        // 1. Camera recoil spring (critically/slightly under-damped for punchy snap + smooth return)
        float camFreq = returnSpeed * 1.15f;
        StepSpring(ref camRecoil, ref camRecoilVel, Vector3.zero, camFreq, 0.80f, dt);

        // 2. Viewmodel position & rotation recoil springs (stiff & slightly bouncy like heavy steel)
        float vmPosFreq = Mathf.Clamp(kickSpeed * 0.62f, 14f, 34f);
        float vmRotFreq = Mathf.Clamp(kickSpeed * 0.56f, 12f, 30f);
        StepSpring(ref vmRecoilPos, ref vmRecoilPosVel, Vector3.zero, vmPosFreq, 0.62f, dt);
        StepSpring(ref vmRecoilRot, ref vmRecoilRotVel, Vector3.zero, vmRotFreq, 0.58f, dt);

        // 3. Subtle procedural sway, walk bob, and landing dip on viewmodel
        UpdateProceduralViewMotion(dt);

        ApplyProceduralPose();
    }

    static void StepSpring(ref Vector3 value, ref Vector3 velocity, Vector3 target, float omega, float dampingRatio, float dt)
    {
        Vector3 accel = (target - value) * (omega * omega) - velocity * (2f * dampingRatio * omega);
        velocity += accel * dt;
        value += velocity * dt;
        if (value.sqrMagnitude < 1e-7f && velocity.sqrMagnitude < 1e-7f)
        {
            value = Vector3.zero;
            velocity = Vector3.zero;
        }
    }

    void UpdateProceduralViewMotion(float dt)
    {
        float aimScale = (cameraRig != null && cameraRig.IsAiming) ? 0.28f : 1f;
        float swaySharp = 1f - Mathf.Exp(-12f * dt);

        Vector2 lookDelta = cameraRig != null ? cameraRig.LastLookDelta : Vector2.zero;
        Vector3 targetSwayPos = new Vector3(
            Mathf.Clamp(-lookDelta.x * 0.0022f, -0.022f, 0.022f),
            Mathf.Clamp(-lookDelta.y * 0.0020f, -0.018f, 0.018f),
            0f) * aimScale;
        Vector3 targetSwayRot = new Vector3(
            Mathf.Clamp(lookDelta.y * 0.55f, -3.5f, 3.5f),
            Mathf.Clamp(-lookDelta.x * 0.65f, -4.5f, 4.5f),
            Mathf.Clamp(-lookDelta.x * 0.45f, -3.5f, 3.5f)) * aimScale;

        Vector3 bobPos = Vector3.zero;
        Vector3 bobRot = Vector3.zero;
        if (fpsController != null)
        {
            bool grounded = fpsController.IsGrounded;
            if (grounded && !wasGroundedForView)
                vmLandDipVel -= 0.42f * aimScale;
            wasGroundedForView = grounded;

            Vector3 vel = fpsController.Velocity;
            float horizSpeed = new Vector2(vel.x, vel.z).magnitude;
            if (grounded && !fpsController.IsSliding && !fpsController.IsDashing && horizSpeed > 0.5f)
            {
                float speedFactor = Mathf.Clamp01(horizSpeed / 14f);
                vmBobPhase = Mathf.Repeat(vmBobPhase + dt * Mathf.Lerp(6.5f, 11.5f, speedFactor), Mathf.PI * 2f);
                float bobX = Mathf.Cos(vmBobPhase) * 0.0075f * speedFactor * aimScale;
                float bobY = Mathf.Abs(Mathf.Sin(vmBobPhase)) * -0.0095f * speedFactor * aimScale;
                bobPos = new Vector3(bobX, bobY, 0f);
                bobRot = new Vector3(Mathf.Sin(vmBobPhase * 2f) * 0.55f * speedFactor * aimScale, 0f, -Mathf.Cos(vmBobPhase) * 0.9f * speedFactor * aimScale);
            }
        }

        // Landing dip spring
        float dipAccel = -vmLandDip * 260f - vmLandDipVel * 18f;
        vmLandDipVel += dipAccel * dt;
        vmLandDip = Mathf.Clamp(vmLandDip + vmLandDipVel * dt, -0.045f, 0.02f);

        vmSwayPos = Vector3.Lerp(vmSwayPos, targetSwayPos + bobPos + Vector3.up * vmLandDip, swaySharp);
        vmSwayRot = Vector3.Lerp(vmSwayRot, targetSwayRot + bobRot + new Vector3(-vmLandDip * 95f, 0f, 0f), swaySharp);
    }

    void LateUpdate()
    {
        CompleteReload();

        int selection = requestedSlot;
        requestedSlot = -1;
        if (dropRequested)
        {
            dropRequested = false;
            if (TryDropEquipped())
                return;
        }
        if (selection >= 0)
            Equip(selection);
        else if (nextWeapon.WasPressedThisFrame())
            EquipNext();
        if (reload.WasPressedThisFrame())
            TryReload();

        bool fireHeld = fire.IsPressed();
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        bool cursorAllowsFire = !requireLockedCursorForMouse || fire.activeControl?.device is Gamepad
            || (cursorLocked && cursorWasLocked);
        cursorWasLocked = cursorLocked;
        waitingForFireRelease = fireHeld && (waitingForFireRelease || !cursorAllowsFire);

        // Cinemachine has already updated the rendered camera pose for this frame.
        if (equipped != null && cursorAllowsFire && !waitingForFireRelease
            && (fire.WasPressedThisFrame()
                || (equipped.Definition.FireMode == WeaponFireMode.Automatic && fireHeld)))
        {
            TryFire();
        }

        if (autoReload && equipped != null && reloadCompleteAt < 0d
            && equipped.Magazine == 0 && equipped.Reserve > 0
            && Time.timeAsDouble >= equipped.NextShotAt)
        {
            TryReload();
        }
    }

    public bool Equip(int index)
    {
        if (index < 0 || index >= slots.Length || slots[index] == null || index == EquippedIndex)
            return false;

        SetEquipped(index);
        return true;
    }

    void SetEquipped(int index)
    {
        CancelReload();
        ResetRecoil();
        EquippedIndex = index;
        equipped = index >= 0 ? slots[index] : null;
        if (activeViewModel != null)
        {
            activeViewModel.SetActive(false);
            Destroy(activeViewModel);
        }

        GameObject prefab = equipped != null ? equipped.Definition.ViewModel : null;
        activeViewModel = prefab != null ? Instantiate(prefab, viewModelMount, false) : null;
        viewAnimator = activeViewModel != null ? activeViewModel.GetComponentInChildren<WeaponViewAnimator>() : null;
        PublishAmmo();
    }

    bool EquipNext()
    {
        for (int offset = 1; offset <= slots.Length; offset++)
        {
            if (Equip((EquippedIndex + offset) % slots.Length))
                return true;
        }

        return false;
    }

    internal void TryPickUp(WeaponPickup pickup)
    {
        if (!isActiveAndEnabled || WeaponCount == InventoryCapacity)
            return;

        WeaponItem item = pickup.Take();
        if (item == null)
            return;

        int preferredSlot = item.Definition.Type switch
        {
            WeaponType.Pistol => 0,
            WeaponType.Shotgun => 1,
            WeaponType.Smg or WeaponType.AssaultRifle => 2,
            _ => -1
        };
        int index = preferredSlot >= 0 && slots[preferredSlot] == null ? preferredSlot : Array.IndexOf(slots, null);
        slots[index] = item;
        WeaponCount++;
        SetEquipped(index);
    }

    void HandleWeaponCommand(InputAction.CallbackContext context)
    {
        if (!context.performed)
            return;

        if (context.action == dropWeapon)
        {
            dropRequested = true;
            return;
        }

        requestedSlot = context.action.name switch
        {
            "SelectSlot1" => 0,
            "SelectSlot2" => 1,
            "SelectSlot3" => 2,
            _ => requestedSlot
        };
    }

    public bool TryDropEquipped()
    {
        if (!isActiveAndEnabled || equipped == null)
            return false;

        WeaponPickup prefab = equipped.Definition.PickupPrefab;
        if (prefab == null)
        {
            Debug.LogWarning($"{equipped.Definition.DisplayName} needs a pickup prefab for dropping.", equipped.Definition);
            return false;
        }

        Vector3 forward = Vector3.ProjectOnPlane(aim.forward, Vector3.up).normalized;
        if (forward == Vector3.zero)
            forward = transform.forward;

        Vector3 origin = Vector3.Lerp(transform.position, aim.position, 0.55f);
        float distance = GetDropDistance(origin, forward, prefab.HalfLength);
        Quaternion rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, 0f, 90f);
        WeaponPickup pickup = Instantiate(prefab, origin + forward * distance, rotation);
        float throwSpeed = DropThrowSpeed * (distance / DropSpawnDistance);
        pickup.InitializeDrop(equipped, this, forward * throwSpeed + Vector3.up * 0.55f);

        slots[EquippedIndex] = null;
        WeaponCount--;
        if (!EquipNext())
            SetEquipped(-1);
        return true;
    }

    float GetDropDistance(Vector3 origin, Vector3 forward, float halfLength)
    {
        const float clearance = 0.08f;
        float distance = DropSpawnDistance;
        int count = Physics.SphereCastNonAlloc(origin, clearance, forward, hits, DropSpawnDistance + halfLength,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            if (!hit.collider.transform.IsChildOf(transform))
                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - halfLength));
        }

        return distance;
    }

    public bool TryFire()
    {
        double now = Time.timeAsDouble;
        if (!isActiveAndEnabled || equipped == null || reloadCompleteAt >= 0d
            || equipped.Magazine == 0 || now < equipped.NextShotAt)
            return false;

        WeaponDefinition definition = equipped.Definition;
        equipped.Magazine--;
        equipped.NextShotAt = now + definition.ShotInterval * fireIntervalMultiplier;
        PlaySfx(definition.ShootSfx);
        viewAnimator?.PlayFire();

        Quaternion rotation = aim.rotation;
        Vector3 origin = aim.position;
        float spread = Mathf.Tan(definition.SpreadDegrees * Mathf.Deg2Rad);
        // The Animator can move enemy hitboxes between physics steps.
        Physics.SyncTransforms();
        bool shotHit = false;
        bool shotHeadshot = false;
        bool shotKill = false;
        bool shotHitBoss = false;
        float killHealTotal = 0f;
        for (int i = 0; i < definition.PelletsPerShot; i++)
        {
            Vector2 offset = spread > 0f ? UnityEngine.Random.insideUnitCircle * spread : Vector2.zero;
            Vector3 direction = rotation * new Vector3(offset.x, offset.y, 1f).normalized;
            if (ApplyHit(origin, direction, definition, out bool isHeadshot, out bool isKill, out bool isBossHit))
            {
                shotHit = true;
                shotHeadshot |= isHeadshot;
                shotKill |= isKill;
                shotHitBoss |= isBossHit;
                if (isKill)
                    killHealTotal += isHeadshot ? headshotKillHealAmount : killHealAmount;
            }
        }

        if (shotHit)
        {
            if (playerHealth == null)
                playerHealth = GetComponentInParent<Health>();

            if (killHealTotal > 0f)
                playerHealth?.Heal(killHealTotal);
            else if (shotHitBoss && bossHitHealPerShot > 0f)
                playerHealth?.Heal(bossHitHealPerShot);

            CombatFeelManager.TriggerHit(shotHeadshot, shotKill);
            HitConfirmed?.Invoke(shotHeadshot, shotKill);
            TargetHit?.Invoke();
        }

        if (definition.Type == WeaponType.Shotgun && fpsController != null)
            fpsController.TryBlastJump(new Ray(origin, aim.forward));

        // Procedural 6-DOF recoil impulse (camera pitch/yaw/roll + FOV punch + viewmodel kick/flip/roll)
        ApplyShotRecoilImpulse(definition);

        PublishAmmo();
        Fired?.Invoke();
        return true;
    }

    public bool TryReload()
    {
        if (!isActiveAndEnabled || equipped == null || reloadCompleteAt >= 0d || equipped.Reserve == 0
            || equipped.Magazine >= equipped.Definition.MagazineCapacity)
            return false;

        float duration = equipped.Definition.ReloadSeconds;
        reloadCompleteAt = Time.timeAsDouble + duration;
        PlaySfx(equipped.Definition.ReloadSfx);
        viewAnimator?.PlayReload(duration);
        PublishAmmo();
        return true;
    }

    void CompleteReload()
    {
        if (reloadCompleteAt < 0d || Time.timeAsDouble < reloadCompleteAt)
            return;

        int rounds = Mathf.Min(equipped.Definition.MagazineCapacity - equipped.Magazine, equipped.Reserve);
        equipped.Magazine += rounds;
        equipped.Reserve -= rounds;
        reloadCompleteAt = -1d;
        viewAnimator?.PlayIdle();
        PublishAmmo();
    }

    bool CancelReload()
    {
        if (reloadCompleteAt < 0d)
            return false;

        reloadCompleteAt = -1d;
        audioSource.Stop();
        viewAnimator?.PlayIdle();
        return true;
    }

    void ApplyShotRecoilImpulse(WeaponDefinition definition)
    {
        WeaponRecoilSettings s = definition.Recoil;
        float aimMult = (cameraRig != null && cameraRig.IsAiming) ? 0.62f : 1f;
        float maxStack = Mathf.Max(1f, s.maxStack);
        consecutiveShotHeat = Mathf.Min(consecutiveShotHeat + 0.45f, maxStack);
        float heatScale = 1f + 0.14f * Mathf.Clamp(consecutiveShotHeat - 0.45f, 0f, maxStack);

        float randYaw = UnityEngine.Random.Range(-1f, 1f);
        float randRollSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;

        // Instantaneous camera kick + upward/lateral spring velocity
        float pitchKick = s.cameraPitch * aimMult * heatScale;
        float yawKick = s.cameraYaw * randYaw * aimMult * heatScale;
        float camRollKick = s.viewModelRoll * 0.35f * randRollSign * aimMult;

        camRecoil.x = Mathf.Min(camRecoil.x + pitchKick * 0.45f, s.cameraPitch * maxStack);
        camRecoil.y = Mathf.Clamp(camRecoil.y + yawKick * 0.45f, -s.cameraYaw * maxStack, s.cameraYaw * maxStack);
        camRecoilVel.x += pitchKick * 11.5f;
        camRecoilVel.y += yawKick * 9.5f;
        camRecoilVel.z += camRollKick * 14f;

        // Viewmodel 3D kickback (-Z shove, slight upward snap, micro lateral rattle)
        float kickBack = s.kickbackDistance * aimMult;
        vmRecoilPos.z = Mathf.Max(vmRecoilPos.z - kickBack * 0.55f, -s.kickbackDistance * 2.2f);
        vmRecoilPosVel += new Vector3(
            UnityEngine.Random.Range(-0.14f, 0.14f) * kickBack * 12f,
            kickBack * 3.8f,
            -kickBack * 22f);

        // Viewmodel 3D muzzle flip (-X pitch up, randomized yaw, crisp roll twist)
        float vmPitch = s.viewModelPitch * aimMult * heatScale;
        float vmYaw = s.cameraYaw * 1.4f * randYaw * aimMult;
        float vmRoll = s.viewModelRoll * randRollSign * aimMult * UnityEngine.Random.Range(0.75f, 1.25f);
        vmRecoilRot.x = Mathf.Max(vmRecoilRot.x - vmPitch * 0.38f, -s.viewModelPitch * 2.3f);
        vmRecoilRotVel += new Vector3(-vmPitch * 16f, vmYaw * 12f, vmRoll * 18f);

        // Brief tactile FOV kickback so heavy guns (especially Auto Shotgun) feel thunderous
        if (cameraRig != null)
        {
            float fovPunch = definition.Type switch
            {
                WeaponType.Shotgun => -2.6f,
                WeaponType.Pistol => -1.35f,
                WeaponType.AssaultRifle or WeaponType.Smg => -0.95f,
                _ => -1.1f
            };
            cameraRig.AddHitFovPunch(fovPunch * aimMult);
        }

        ApplyProceduralPose();
    }

    void ApplyProceduralPose()
    {
        if (cameraRig != null)
        {
            cameraRig.WeaponRecoilAngles = new Vector2(camRecoil.x, camRecoil.y);
            cameraRig.WeaponRecoilRoll = camRecoil.z;
        }

        Vector3 localPos = mountRestPosition + mountRestRotation * (vmRecoilPos + vmSwayPos);
        Quaternion localRot = mountRestRotation * Quaternion.Euler(vmRecoilRot + vmSwayRot);
        viewModelMount.SetLocalPositionAndRotation(localPos, localRot);
    }

    internal void ResetRecoil()
    {
        camRecoil = camRecoilVel = Vector3.zero;
        vmRecoilPos = vmRecoilPosVel = Vector3.zero;
        vmRecoilRot = vmRecoilRotVel = Vector3.zero;
        vmSwayPos = vmSwayRot = Vector3.zero;
        vmLandDip = vmLandDipVel = consecutiveShotHeat = 0f;
        ApplyProceduralPose();
    }

    bool ApplyHit(Vector3 origin, Vector3 direction, WeaponDefinition definition, out bool isHeadshot, out bool isKill, out bool isBossHit)
    {
        isHeadshot = false;
        isKill = false;
        isBossHit = false;

        int count = Physics.RaycastNonAlloc(origin, direction, hits, definition.Range, hitLayers,
            QueryTriggerInteraction.Collide);

        float nearestWallDist = definition.Range;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            Collider col = hit.collider;
            if (col.transform.IsChildOf(transform) || col.isTrigger || col.GetComponentInParent<IWeaponDamageable>() != null)
                continue;

            if (hit.distance < nearestWallDist)
                nearestWallDist = hit.distance;
        }

        IWeaponDamageable nearestTarget = null;
        RaycastHit nearestHit = default;
        float nearestDist = nearestWallDist;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            Collider col = hit.collider;
            if (hit.distance > nearestDist || col.transform.IsChildOf(transform)
                || (col.isTrigger && col.gameObject.layer != enemyHitboxLayer))
                continue;

            IWeaponDamageable candidate = col.GetComponentInParent<IWeaponDamageable>();
            if (candidate == null)
                continue;

            nearestTarget = candidate;
            nearestHit = hit;
            nearestDist = hit.distance;
        }

        if (nearestTarget == null)
            return false;

        // Inspect all hits on the winning enemy before any wall so inner trigger hitboxes (head Hitbox / Barrel Hitbox)
        // are never masked by an outer enclosing CapsuleCollider.
        RaycastHit chosenHit = nearestHit;
        float bestHeadDist = nearestWallDist;
        bool hasHeadChildHitbox = false;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = hits[i];
            Collider col = hit.collider;
            if (hit.distance > nearestWallDist || col.transform.IsChildOf(transform)
                || (col.isTrigger && col.gameObject.layer != enemyHitboxLayer))
                continue;

            if (!ReferenceEquals(col.GetComponentInParent<IWeaponDamageable>(), nearestTarget))
                continue;

            if (IsNamedHeadCollider(col))
            {
                hasHeadChildHitbox = true;
                if (hit.distance <= bestHeadDist)
                {
                    bestHeadDist = hit.distance;
                    chosenHit = hit;
                    isHeadshot = true;
                }
            }
        }

        if (!isHeadshot && !hasHeadChildHitbox)
        {
            Collider hitCol = chosenHit.collider;
            string hitName = hitCol.name.ToLowerInvariant();
            bool isNamedNonHeadHitbox = hitName.Contains("body") || hitName.Contains("arm")
                || hitName.Contains("leg") || hitName.Contains("base");
            if (!isNamedNonHeadHitbox)
            {
                float topZone = hitCol is CapsuleCollider
                    ? Mathf.Min(0.48f, hitCol.bounds.size.y * 0.32f)
                    : hitCol.bounds.size.y * 0.32f;
                if (chosenHit.point.y >= hitCol.bounds.max.y - topZone)
                    isHeadshot = true;
            }
        }

        Component targetComponent = nearestTarget as Component;
        bool isBoss = IsBossTarget(targetComponent, nearestTarget);
        bool wasAlive = IsTargetAlive(nearestTarget);
        isBossHit = isBoss && wasAlive;

        float damage = definition.DamagePerPellet;
        if (isHeadshot)
            damage = isBoss ? definition.DamagePerPellet * bossHeadshotMultiplier : 100000f;

        chosenHit.collider.GetComponentInParent<EnemyHitImpact>()?.PlayAt(chosenHit.point, chosenHit.normal);
        nearestTarget.TakeWeaponDamage(damage);
        isKill = wasAlive && !IsTargetAlive(nearestTarget);
        return true;
    }

    static bool IsNamedHeadCollider(Collider col)
    {
        string n = col.name;
        return n.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0
            || n.IndexOf("barrel", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static bool IsBossTarget(Component comp, IWeaponDamageable target)
    {
        if (target is BossOverseer)
            return true;
        if (target is Health h && h.MaxHealth >= 300f)
            return true;
        if (target is EnemyBase eb && eb.health >= 300)
            return true;
        if (comp != null)
        {
            string n = comp.gameObject.name;
            if (n.IndexOf("boss", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("supervisor", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("overseer", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    static bool IsTargetAlive(IWeaponDamageable target)
    {
        if (target is Health h) return h.IsAlive;
        if (target is EnemyBase eb) return eb.health > 0;
        if (target is WeaponTestTarget wtt) return wtt.Health > 0f;
        return false;
    }

    void PlaySfx(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }

    void PublishAmmo() => AmmoChanged?.Invoke(Ammo);
}
