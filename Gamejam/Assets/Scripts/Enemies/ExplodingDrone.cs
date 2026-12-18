using UnityEngine;

/// <summary>
/// Fast hovering kamikaze drone built on drone.fbx.
/// Detects the player with line-of-sight, chases them down, arms with rapid red warning flashes,
/// and detonates for player Health damage + knockback + hit vignette.
/// Shooting it down before detonation destroys it safely and rewards the kill timer via EnemyBase.
/// </summary>
public class ExplodingDrone : EnemyBase
{
    [Header("Detection & Movement")]
    [SerializeField, Min(1f)] public float detectionRange = 26f;
    [SerializeField, Min(1f)] public float chaseSpeed = 6.2f;
    [SerializeField, Min(1f)] public float armingChaseSpeed = 7.8f;
    [SerializeField, Min(0.1f)] public float hoverAmplitude = 0.25f;
    [SerializeField, Min(0.1f)] public float hoverFrequency = 2.6f;
    [SerializeField, Min(0.5f)] public float preferredHeightAbovePlayer = 1.05f;
    [SerializeField] public LayerMask obstacleLayers = Physics.DefaultRaycastLayers;

    [Header("Explosion & Damage")]
    [SerializeField, Min(0.5f)] public float armDistance = 4.5f;
    [SerializeField, Min(0.5f)] public float detonateDistance = 2.1f;
    [SerializeField, Min(0.1f)] public float fuseDuration = 0.72f;
    [SerializeField, Min(1f)] public float explosionRadius = 5.2f;
    [SerializeField, Min(1f)] public float maxPlayerDamage = 35f;
    [SerializeField, Min(0f)] public float minPlayerDamage = 15f;
    [SerializeField, Min(0f)] public float explosionKnockback = 11f;
    [SerializeField] public GameObject explosionVfxPrefab;

    [Header("Visuals (Optional)")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Light warningLight;
    [SerializeField] private Renderer coreRenderer;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private Transform player;
    private Health playerHealth;
    private PlayerHitReceiver playerHits;
    private MaterialPropertyBlock coreMpb;
    private Vector3 visualBaseScale = Vector3.one;
    private float spawnY;
    private float hoverPhase;
    private bool alerted;
    private bool arming;
    private float fuseTimer;
    private bool selfDetonated;

    protected override void Awake()
    {
        base.Awake();
        spawnY = transform.position.y;
        hoverPhase = Random.Range(0f, Mathf.PI * 2f);
        coreMpb = new MaterialPropertyBlock();

        if (visualRoot == null)
            visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
        visualBaseScale = visualRoot.localScale;

        if (warningLight != null)
        {
            warningLight.color = new Color(1f, 0.22f, 0.08f);
            warningLight.intensity = 2.2f;
        }
    }

    private void Start()
    {
        RigidbodyFpsController fps = FindFirstObjectByType<RigidbodyFpsController>();
        if (fps != null)
        {
            player = fps.transform;
            playerHealth = fps.GetComponent<Health>();
            playerHits = fps.GetComponent<PlayerHitReceiver>();
        }
    }

    private void Update()
    {
        if (isDead) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (player == null)
        {
            HoverInPlace();
            return;
        }

        Vector3 targetPos = player.position + Vector3.up * preferredHeightAbovePlayer;
        Vector3 toTarget = targetPos - transform.position;
        float dist = toTarget.magnitude;

        if (!alerted)
        {
            HoverInPlace();
            if (dist <= detectionRange && HasLineOfSight(targetPos))
                alerted = true;
            else
                return;
        }

        // Face player horizontally and tilt forward into movement
        Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
        if (flatDir.sqrMagnitude > 0.001f)
        {
            Quaternion look = Quaternion.LookRotation(flatDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, 10f * dt);
        }

        if (!arming && dist <= armDistance)
        {
            arming = true;
            fuseTimer = fuseDuration;
        }

        // Move toward player with light obstacle slide
        if (dist > 0.25f)
        {
            Vector3 moveDir = toTarget / dist;
            float speed = arming ? armingChaseSpeed : chaseSpeed;
            float step = speed * dt;

            if (!Physics.SphereCast(transform.position, 0.42f, moveDir, out RaycastHit hit, step + 0.35f,
                    obstacleLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.transform.IsChildOf(player)
                || hit.collider.transform.IsChildOf(transform))
            {
                transform.position += moveDir * step;
            }
            else
            {
                // Slide along obstacle normal + slight upward lift to clear desks/cover
                Vector3 slide = Vector3.ProjectOnPlane(moveDir, hit.normal);
                slide.y = Mathf.Max(slide.y, 0.35f);
                if (slide.sqrMagnitude > 0.001f)
                    transform.position += slide.normalized * (step * 0.85f);
            }
        }

        // Subtle bob & warning pulse
        UpdateVisualPulse(dt);

        if (arming)
        {
            fuseTimer -= dt;
            if (fuseTimer <= 0f || dist <= detonateDistance)
                SelfDetonate();
        }
    }

    private void HoverInPlace()
    {
        Vector3 p = transform.position;
        p.y = spawnY + Mathf.Sin(Time.time * hoverFrequency + hoverPhase) * hoverAmplitude;
        transform.position = p;
        UpdateVisualPulse(Time.deltaTime);
    }

    private void UpdateVisualPulse(float dt)
    {
        if (arming)
        {
            float t = 1f - Mathf.Clamp01(fuseTimer / Mathf.Max(0.05f, fuseDuration));
            float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(18f, 44f, t));
            if (visualRoot != null && visualRoot != transform)
                visualRoot.localScale = visualBaseScale * (1f + 0.16f * t + 0.06f * flash);
            if (warningLight != null)
            {
                warningLight.color = Color.Lerp(new Color(1f, 0.2f, 0.05f), new Color(1f, 0.85f, 0.3f), flash);
                warningLight.intensity = Mathf.Lerp(4f, 12f, flash);
            }
            ApplyCoreGlow(Color.Lerp(new Color(1f, 0.12f, 0.04f), new Color(1f, 0.9f, 0.35f), flash), 3.5f + 4f * flash);
        }
        else
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (alerted ? 9f : 3.5f) + hoverPhase);
            if (warningLight != null)
            {
                warningLight.color = new Color(1f, 0.18f, 0.06f);
                warningLight.intensity = alerted ? Mathf.Lerp(2.2f, 5.2f, pulse) : Mathf.Lerp(1.0f, 2.2f, pulse);
            }
            ApplyCoreGlow(new Color(1f, 0.16f, 0.06f), alerted ? 2.6f : 1.4f);
        }
    }

    private void ApplyCoreGlow(Color color, float emissionMult)
    {
        if (coreRenderer == null) return;
        coreRenderer.GetPropertyBlock(coreMpb);
        coreMpb.SetColor(BaseColorId, color);
        coreMpb.SetColor(EmissionColorId, color * emissionMult);
        coreRenderer.SetPropertyBlock(coreMpb);
    }

    private bool HasLineOfSight(Vector3 targetPos)
    {
        Vector3 dir = targetPos - transform.position;
        float dist = dir.magnitude;
        if (dist <= 0.1f) return true;

        int mask = obstacleLayers & ~(1 << LayerMask.NameToLayer("Enemy")) & ~(1 << 2);
        if (Physics.Raycast(transform.position, dir / dist, out RaycastHit hit, dist, mask, QueryTriggerInteraction.Ignore))
            return hit.collider.transform.IsChildOf(player);
        return true;
    }

    public override void TakeHit(int damage)
    {
        alerted = true;
        base.TakeHit(damage);
    }

    private void SelfDetonate()
    {
        if (isDead) return;
        isDead = true;
        selfDetonated = true;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        SpawnExplosionVfx();

        if (player != null)
        {
            float dist = Vector3.Distance(transform.position, player.position + Vector3.up * 0.9f);
            if (dist <= explosionRadius)
            {
                float falloff = 1f - Mathf.Clamp01((dist - 1.5f) / Mathf.Max(0.5f, explosionRadius - 1.5f));
                float dmg = Mathf.Lerp(minPlayerDamage, maxPlayerDamage, falloff);

                if (playerHealth != null && playerHealth.IsAlive)
                    playerHealth.TakeDamage(dmg);

                if (playerHits != null)
                {
                    playerHits.HitByRanged(0f);
                    playerHits.HitByTurret(transform.position, explosionKnockback * Mathf.Lerp(0.5f, 1f, falloff));
                }
            }
        }

        Destroy(gameObject);
    }

    protected override void OnDeathEffect()
    {
        if (!selfDetonated)
            SpawnExplosionVfx();
    }

    private void SpawnExplosionVfx()
    {
        GameObject prefab = explosionVfxPrefab != null ? explosionVfxPrefab : deathVfxPrefab;
        if (prefab == null) return;

        GameObject fx = Instantiate(prefab, transform.position, Quaternion.identity);
        Destroy(fx, 3.5f);
    }
}
