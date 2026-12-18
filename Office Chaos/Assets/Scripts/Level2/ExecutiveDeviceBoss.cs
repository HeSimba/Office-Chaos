using System.Collections;
using UnityEngine;

/// <summary>
/// Static office-device boss for Level 2 ("EXECUTIVE COOLER"):
/// - Stays anchored in place (static device), with Left & Right turrets mounted up near its head
///   that track the player and fire alternating damage laser bursts.
/// - Periodically telegraphs, lifts itself straight up off the floor, and slams itself back down
///   to unleash an expanding floor shockwave ring (via BossShockwave).
/// - Escalates across 3 phases (100% / 66% / 33% HP): faster turret volleys & shorter slam cooldowns.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Health))]
public sealed class ExecutiveDeviceBoss : MonoBehaviour
{
    [Header("Rig References")]
    [SerializeField] private Transform bodyRoot;
    [SerializeField] private Transform leftTurretPivot;
    [SerializeField] private Transform leftMuzzle;
    [SerializeField] private Transform rightTurretPivot;
    [SerializeField] private Transform rightMuzzle;
    [SerializeField] private Transform shockwaveOrigin;
    [SerializeField] private Light coreLight;
    [SerializeField] private BossShockwave shockwave;

    [Header("Turret Attack (Left & Right Head Turrets)")]
    [SerializeField] private EnemyLaserProjectile laserPrefab;
    [SerializeField] private AudioClip laserShotSfx;
    [SerializeField] private LayerMask sightLayers = Physics.DefaultRaycastLayers;
    [SerializeField, Min(0.1f)] private float turretFireInterval = 1.05f;
    [SerializeField, Min(0f)] private float turretLaserDamage = 10f;
    [SerializeField, Min(30f)] private float turretTurnSpeed = 240f;

    [Header("Self-Slam Shockwave Attack")]
    [SerializeField, Min(1.5f)] private float slamInterval = 6.2f;
    [SerializeField, Min(0.5f)] private float slamLiftHeight = 2.85f;
    [SerializeField, Min(0.2f)] private float slamRiseDuration = 0.78f;
    [SerializeField, Min(0.05f)] private float slamHoverDuration = 0.84f;
    [SerializeField, Min(0.05f)] private float slamDropDuration = 0.16f;
    [SerializeField, Min(0.1f)] private float slamRecoverDuration = 0.42f;
    [SerializeField] private Color idleCoreColor = new Color(1.0f, 0.36f, 0.14f);
    [SerializeField] private Color slamChargeColor = new Color(1.0f, 0.80f, 0.12f);
    [SerializeField] private Color slamImpactColor = new Color(1.0f, 0.14f, 0.10f);

    [Header("Phase Thresholds")]
    [SerializeField, Range(0.1f, 0.95f)] private float phase2Threshold = 0.66f;
    [SerializeField, Range(0.05f, 0.90f)] private float phase3Threshold = 0.33f;

    private Health selfHealth;
    private Health playerHealth;
    private Collider playerCollider;
    private AudioSource audioSource;
    private Vector3 bodyRestLocalPos;
    private Vector3 bodyRestLocalScale;
    private int currentPhase = 1;
    private bool isSlamming;
    private bool fireLeftNext = true;
    private float nextTurretShotAt;
    private float nextSlamAt;
    private Coroutine slamRoutine;

    private void Awake()
    {
        selfHealth = GetComponent<Health>();
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0.7f;
        }

        if (bodyRoot != null)
        {
            bodyRestLocalPos = bodyRoot.localPosition;
            bodyRestLocalScale = bodyRoot.localScale;
        }
    }

    private void OnEnable()
    {
        ResolvePlayer();
        if (selfHealth != null)
        {
            selfHealth.HealthChanged += HandleHealthChanged;
            selfHealth.Died += HandleDied;
        }

        currentPhase = 1;
        isSlamming = false;
        nextTurretShotAt = Time.time + 0.9f;
        nextSlamAt = Time.time + 3.4f;

        if (bodyRoot != null)
        {
            bodyRoot.localPosition = bodyRestLocalPos;
            bodyRoot.localScale = bodyRestLocalScale;
        }
        SetCoreLight(idleCoreColor, 8f);
    }

    private void OnDisable()
    {
        if (selfHealth != null)
        {
            selfHealth.HealthChanged -= HandleHealthChanged;
            selfHealth.Died -= HandleDied;
        }

        if (slamRoutine != null)
        {
            StopCoroutine(slamRoutine);
            slamRoutine = null;
        }
        isSlamming = false;
        shockwave?.StopShockwave();
    }

    private void Update()
    {
        if (selfHealth == null || !selfHealth.IsAlive) return;
        if (playerHealth == null || !playerHealth.IsAlive)
        {
            ResolvePlayer();
            if (playerHealth == null || !playerHealth.IsAlive) return;
        }

        Vector3 targetPoint = GetPlayerAimPoint();

        // Both Left & Right head turrets continuously track the player
        AimTurret(leftTurretPivot, targetPoint);
        AimTurret(rightTurretPivot, targetPoint);

        // Subtle idle hum hover vibration when not slamming
        if (!isSlamming && bodyRoot != null)
        {
            float hum = Mathf.Sin(Time.time * 4.5f) * 0.035f;
            bodyRoot.localPosition = bodyRestLocalPos + Vector3.up * hum;
        }

        // Fire alternating bursts (or dual burst in Phase 3!) from Left & Right head turrets
        if (!isSlamming && Time.time >= nextTurretShotAt)
        {
            FireHeadTurrets(targetPoint);
            float rateMult = currentPhase == 3 ? 0.62f : (currentPhase == 2 ? 0.80f : 1.0f);
            nextTurretShotAt = Time.time + turretFireInterval * rateMult;
        }

        // Trigger Self-Slam Shockwave attack
        if (!isSlamming && Time.time >= nextSlamAt)
        {
            slamRoutine = StartCoroutine(SelfSlamRoutine());
        }
    }

    private void ResolvePlayer()
    {
        RigidbodyFpsController fps = FindAnyObjectByType<RigidbodyFpsController>();
        if (fps != null)
        {
            playerHealth = fps.GetComponent<Health>();
            playerCollider = fps.GetComponent<Collider>();
        }
    }

    private Vector3 GetPlayerAimPoint()
    {
        if (playerCollider != null)
            return playerCollider.bounds.center + Vector3.up * 0.15f;
        return playerHealth.transform.position + Vector3.up * 0.9f;
    }

    private void AimTurret(Transform pivot, Vector3 worldTarget)
    {
        if (pivot == null) return;
        Vector3 dir = worldTarget - pivot.position;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion desired = Quaternion.LookRotation(dir.normalized, Vector3.up);
        pivot.rotation = Quaternion.RotateTowards(pivot.rotation, desired, turretTurnSpeed * Time.deltaTime);
    }

    private void FireHeadTurrets(Vector3 targetPoint)
    {
        if (laserPrefab == null || playerHealth == null) return;

        if (currentPhase >= 3)
        {
            // Phase 3: both head turrets fire together!
            FireSingleMuzzle(leftMuzzle, targetPoint);
            FireSingleMuzzle(rightMuzzle, targetPoint);
        }
        else
        {
            Transform activeMuzzle = fireLeftNext ? leftMuzzle : rightMuzzle;
            fireLeftNext = !fireLeftNext;
            FireSingleMuzzle(activeMuzzle, targetPoint);
        }
    }

    private void FireSingleMuzzle(Transform muzzle, Vector3 targetPoint)
    {
        if (muzzle == null) return;
        Vector3 dir = (targetPoint - muzzle.position).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = muzzle.forward;

        EnemyLaserProjectile proj = Instantiate(laserPrefab, muzzle.position, Quaternion.LookRotation(dir));
        proj.LaunchDamage(transform, playerHealth, turretLaserDamage, sightLayers);

        if (laserShotSfx != null && audioSource != null)
            audioSource.PlayOneShot(laserShotSfx, 0.75f);
    }

    private IEnumerator SelfSlamRoutine()
    {
        isSlamming = true;
        Vector3 floorOrigin = shockwaveOrigin != null ? shockwaveOrigin.position : transform.position;

        // 1. Charge & Rise straight up into the air (telegraphing the slam!)
        SetCoreLight(slamChargeColor, 16f);
        float elapsed = 0f;
        while (elapsed < slamRiseDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slamRiseDuration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            if (bodyRoot != null)
            {
                float jitterX = Mathf.Sin(elapsed * 55f) * 0.06f * t;
                bodyRoot.localPosition = bodyRestLocalPos + new Vector3(jitterX, slamLiftHeight * ease, 0f);
                // Slight vertical stretch as it lifts
                bodyRoot.localScale = new Vector3(
                    bodyRestLocalScale.x * Mathf.Lerp(1f, 0.94f, ease),
                    bodyRestLocalScale.y * Mathf.Lerp(1f, 1.07f, ease),
                    bodyRestLocalScale.z * Mathf.Lerp(1f, 0.94f, ease));
            }
            yield return null;
        }

        // Start shockwave telegraph ring on the floor while boss hangs at apex
        if (shockwave != null)
            shockwave.TriggerShockwave(floorOrigin);

        // 2. Dramatic apex hang (slamHoverDuration + slamDropDuration = 1.0s, synced to BossShockwave telegraph!)
        elapsed = 0f;
        while (elapsed < slamHoverDuration)
        {
            elapsed += Time.deltaTime;
            if (bodyRoot != null)
            {
                float shake = Mathf.Sin(elapsed * 75f) * 0.08f;
                bodyRoot.localPosition = bodyRestLocalPos + new Vector3(shake, slamLiftHeight, 0f);
            }
            yield return null;
        }

        // 3. Violent Slam straight down into the floor!
        SetCoreLight(slamImpactColor, 26f);
        elapsed = 0f;
        while (elapsed < slamDropDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slamDropDuration);
            float dropEase = t * t * t;
            if (bodyRoot != null)
            {
                bodyRoot.localPosition = bodyRestLocalPos + Vector3.up * Mathf.Lerp(slamLiftHeight, -0.06f, dropEase);
                bodyRoot.localScale = new Vector3(
                    bodyRestLocalScale.x * Mathf.Lerp(0.94f, 1.14f, dropEase),
                    bodyRestLocalScale.y * Mathf.Lerp(1.07f, 0.84f, dropEase),
                    bodyRestLocalScale.z * Mathf.Lerp(0.94f, 1.14f, dropEase));
            }
            yield return null;
        }

        // Impact squash & camera FOV punch feel if player is nearby
        FpsCameraRig camRig = FindAnyObjectByType<FpsCameraRig>();
        camRig?.AddHitFovPunch(-3.2f);

        // 4. Elastic squash-and-stretch recovery back to resting static posture
        elapsed = 0f;
        while (elapsed < slamRecoverDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / slamRecoverDuration);
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            if (bodyRoot != null)
            {
                bodyRoot.localPosition = Vector3.Lerp(bodyRestLocalPos + Vector3.down * 0.06f, bodyRestLocalPos, smooth);
                bodyRoot.localScale = Vector3.Lerp(
                    new Vector3(bodyRestLocalScale.x * 1.14f, bodyRestLocalScale.y * 0.84f, bodyRestLocalScale.z * 1.14f),
                    bodyRestLocalScale,
                    smooth);
            }
            SetCoreLight(Color.Lerp(slamImpactColor, idleCoreColor, smooth), Mathf.Lerp(26f, 8f, smooth));
            yield return null;
        }

        if (bodyRoot != null)
        {
            bodyRoot.localPosition = bodyRestLocalPos;
            bodyRoot.localScale = bodyRestLocalScale;
        }

        float cooldownMult = currentPhase == 3 ? 0.68f : (currentPhase == 2 ? 0.82f : 1.0f);
        nextSlamAt = Time.time + slamInterval * cooldownMult;
        nextTurretShotAt = Time.time + 0.55f;
        isSlamming = false;
        slamRoutine = null;
    }

    private void HandleHealthChanged(float current, float max)
    {
        if (max <= 0f) return;
        float ratio = current / max;
        if (currentPhase < 2 && ratio <= phase2Threshold)
            currentPhase = 2;
        if (currentPhase < 3 && ratio <= phase3Threshold)
            currentPhase = 3;
    }

    private void HandleDied()
    {
        if (slamRoutine != null)
        {
            StopCoroutine(slamRoutine);
            slamRoutine = null;
        }
        isSlamming = false;
        shockwave?.StopShockwave();
        gameObject.SetActive(false);
    }

    private void SetCoreLight(Color color, float intensity)
    {
        if (coreLight == null) return;
        coreLight.color = color;
        coreLight.intensity = intensity;
    }
}
