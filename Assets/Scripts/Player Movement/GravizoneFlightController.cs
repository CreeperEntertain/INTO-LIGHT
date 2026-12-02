using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(Rigidbody), typeof(GroundSpring), typeof(MovementController))]
public class GravizoneFlightController : MonoBehaviour
{
    [Min(0.0f)] public float verticalSpeed = 4.0f;

    private Rigidbody body;
    private GroundSpring groundSpring;
    private PlayerInput inputSettings;

    private bool previousUseGravity;
    private bool previousGroundSpringEnabled;

    private readonly Dictionary<Collider, int> activeVolumes = new();


    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        groundSpring = GetComponent<GroundSpring>();
        inputSettings = GetComponent<MovementController>().inputSettings;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.isTrigger || other.GetComponent<GravizoneAdjuster>() == null)
            return;
        
        activeVolumes.TryGetValue(other, out int count);
        activeVolumes[other] = count + 1;
        if (activeVolumes.Count == 1)
            EnterFlightMode();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!activeVolumes.TryGetValue(other, out int count))
            return;
        if (count > 1)
            activeVolumes[other] = count - 1;
        else
            activeVolumes.Remove(other);
        if (activeVolumes.Count == 0)
            ExitFlightMode();
    }

    private void EnterFlightMode()
    {
        previousUseGravity = body.useGravity;
        previousGroundSpringEnabled = groundSpring.enabled;

        body.useGravity = false;
        groundSpring.ReleaseForJump();
        groundSpring.enabled = false;
    }

    private void ExitFlightMode()
    {
        body.useGravity = previousUseGravity;
        groundSpring.enabled = previousGroundSpringEnabled;
    }


    private void FixedUpdate()
    {
        if (activeVolumes.Count == 0 || GameState.IsPaused || inputSettings == null)
            return;
        
        float verticalInput =
            (inputSettings.Jump.IsPressed() ? 1.0f : 0.0f) -
            (inputSettings.Descend.IsPressed() ? 1.0f : 0.0f);
        Vector3 velocity = body.linearVelocity;
        velocity.y = verticalInput * verticalSpeed;
        body.linearVelocity = velocity;
    }

    private void OnDisable()
    {
        if (activeVolumes.Count > 0 && body != null && groundSpring != null)
            ExitFlightMode();
        activeVolumes.Clear();
    }
}
