using UnityEngine;

/// <summary>
/// Attached directly onto the player's camera object in gameplay scenes.
/// Observes horizontal movement speed on the parent controller and drives TimeManager activity timers.
/// </summary>
public class PlayerActivityMonitor : MonoBehaviour
{
    [SerializeField, Min(0f)] private float stillSpeedThreshold = 1.0f;

    private RigidbodyFpsController motor;
    private Rigidbody fallbackBody;

    private void Awake()
    {
        motor = GetComponentInParent<RigidbodyFpsController>();
        fallbackBody = motor == null ? GetComponentInParent<Rigidbody>() : null;
    }

    private void Update()
    {
        TimeManager tm = TimeManager.Instance;
        if (tm == null || !tm.isRunning || tm.IsDepleted || Time.deltaTime <= 0f)
            return;

        if (motor != null)
        {
            if (!motor.isActiveAndEnabled)
                return;

            TickHorizontalSpeed(tm, motor.Velocity);
            return;
        }

        if (fallbackBody != null)
            TickHorizontalSpeed(tm, fallbackBody.linearVelocity);
    }

    private void TickHorizontalSpeed(TimeManager tm, Vector3 vel)
    {
        float horizontalSqr = vel.x * vel.x + vel.z * vel.z;
        tm.TickActivity(Time.deltaTime, horizontalSqr >= stillSpeedThreshold * stillSpeedThreshold);
    }
}
