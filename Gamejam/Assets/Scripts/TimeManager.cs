using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Activity-based time manager driven by PlayerActivityMonitor.
/// Tracks STILL (keep moving) and KILL (get a kill within 10s) countdowns;
/// either hitting zero triggers depletion. During an active boss fight the
/// kill countdown is paused and kept full.
/// Preserves legacy serialized fields and public API for scene/enemy compatibility.
/// </summary>
[DefaultExecutionOrder(-50)]
public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Legacy Time Budget (Unused)")]
    public float startTime = 10f;
    public float maxTime = 90f;
    public float drainRate = 1f;
    public bool isRunning = true;

    [Header("Activity Timers")]
    [SerializeField, Min(0.1f)] public float stillTimeLimit = 4.0f;
    [SerializeField, Min(0.1f)] public float killTimeLimit = 10.0f;

    private readonly HashSet<object> activeBossFights = new HashSet<object>();
    private float stillRemaining;
    private float killRemaining;
    private bool depleted;
    private int lastActivityTickFrame = -1;

    public bool IsBossFightActive => activeBossFights.Count > 0;
    public float StillNormalized => stillTimeLimit > 0f ? Mathf.Clamp01(stillRemaining / stillTimeLimit) : 0f;
    public float KillNormalized => IsBossFightActive ? 1f : (killTimeLimit > 0f ? Mathf.Clamp01(killRemaining / killTimeLimit) : 0f);
    public float Normalized => IsBossFightActive ? StillNormalized : Mathf.Min(StillNormalized, KillNormalized);
    public bool IsDepleted => depleted;
    public string LowerCueLabel => (!IsBossFightActive && KillNormalized < StillNormalized) ? "KILL" : "MOVE";
    public string LoseReason { get; private set; } = "OUT OF TIME";

    /// <summary>Parameters: (normalized 0..1, deltaSeconds). Positive = gain, negative = loss.</summary>
    public event Action<float, float> OnTimeChanged;
    public event Action OnTimeDepleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        ResetTimer();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        // Fallback tick for scenes without a PlayerActivityMonitor (e.g. Level 4).
        if (lastActivityTickFrame == Time.frameCount) return;
        if (!isRunning || depleted || Time.deltaTime <= 0f) return;

        TickKillTimer(Time.deltaTime);
    }

    /// <summary>Called by PlayerActivityMonitor during active gameplay frames.</summary>
    public void TickActivity(float dt, bool isMoving)
    {
        if (!isRunning || depleted || dt <= 0f) return;

        lastActivityTickFrame = Time.frameCount;

        stillRemaining = isMoving
            ? stillTimeLimit
            : Mathf.Max(0f, stillRemaining - dt);

        if (IsBossFightActive)
            killRemaining = killTimeLimit;
        else
            killRemaining = Mathf.Max(0f, killRemaining - dt);

        float norm = Normalized;
        OnTimeChanged?.Invoke(norm, 0f);

        if (stillRemaining <= 0f)
            TriggerDepleted("KEEP MOVING");
        else if (!IsBossFightActive && killRemaining <= 0f)
            TriggerDepleted("GET A KILL");
    }

    private void TickKillTimer(float dt)
    {
        if (IsBossFightActive)
        {
            killRemaining = killTimeLimit;
            OnTimeChanged?.Invoke(Normalized, 0f);
            return;
        }

        killRemaining = Mathf.Max(0f, killRemaining - dt);
        OnTimeChanged?.Invoke(Normalized, 0f);

        if (killRemaining <= 0f)
            TriggerDepleted("GET A KILL");
    }

    /// <summary>Pauses and refills the kill countdown while fighting a boss.</summary>
    public void BeginBossFight(object bossSource)
    {
        if (bossSource == null) return;
        activeBossFights.Add(bossSource);
        killRemaining = killTimeLimit;
        OnTimeChanged?.Invoke(Normalized, 0f);
    }

    /// <summary>Resumes the kill countdown (starting full) when a boss fight ends.</summary>
    public void EndBossFight(object bossSource)
    {
        if (bossSource == null) return;
        if (!activeBossFights.Remove(bossSource)) return;
        killRemaining = killTimeLimit;
        OnTimeChanged?.Invoke(Normalized, 0f);
    }

    /// <summary>Refills the kill timer to full on enemy kills.</summary>
    public void NotifyKill(float rewardSeconds = 0f)
    {
        if (depleted) return;

        stillRemaining = stillTimeLimit;
        killRemaining = killTimeLimit;
        OnTimeChanged?.Invoke(Normalized, rewardSeconds > 0f ? rewardSeconds : killTimeLimit);
    }

    /// <summary>Refills both STILL and KILL timers to full (used on kills, orbs, and rewards).</summary>
    public void AddTime(float seconds)
    {
        if (depleted || seconds <= 0f) return;

        stillRemaining = stillTimeLimit;
        killRemaining = killTimeLimit;
        OnTimeChanged?.Invoke(Normalized, seconds);
    }

    /// <summary>Shortens active timers by seconds (used by hazards/ranged hits).</summary>
    public void RemoveTime(float seconds)
    {
        if (depleted || seconds <= 0f) return;

        stillRemaining = Mathf.Max(0f, stillRemaining - seconds);
        if (!IsBossFightActive)
            killRemaining = Mathf.Max(0f, killRemaining - seconds);
        OnTimeChanged?.Invoke(Normalized, -seconds);

        if (stillRemaining <= 0f)
            TriggerDepleted("KEEP MOVING");
        else if (!IsBossFightActive && killRemaining <= 0f)
            TriggerDepleted("GET A KILL");
    }

    public void StartTimer()
    {
        if (!depleted) isRunning = true;
    }

    public void StopTimer()
    {
        isRunning = false;
    }

    public void ResetTimer()
    {
        stillTimeLimit = Mathf.Max(0.1f, stillTimeLimit);
        killTimeLimit = Mathf.Max(0.1f, killTimeLimit);
        stillRemaining = stillTimeLimit;
        killRemaining = killTimeLimit;
        depleted = false;
        LoseReason = "OUT OF TIME";
        OnTimeChanged?.Invoke(Normalized, 0f);
    }

    private void TriggerDepleted(string reason)
    {
        if (depleted) return;
        depleted = true;
        isRunning = false;
        LoseReason = reason;
        OnTimeDepleted?.Invoke();
    }
}
