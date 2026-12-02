using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(Rigidbody), typeof(GroundSpring), typeof(MovementController))]
[RequireComponent(typeof(CapsuleCollider))]
public class GravizoneFlightController : MonoBehaviour
{
    [Min(0.0f)] public float verticalSpeed = 4.0f;
    [Min(0.0f)] public float verticalAcceleration = 12.0f;

    private Rigidbody body;
    private CapsuleCollider playerCollider;
    private GroundSpring groundSpring;
    private PlayerInput inputSettings;

    private bool previousUseGravity;
    private CollisionDetectionMode previousCollisionDetectionMode;
    private bool isFlying;

    private readonly HashSet<BoxCollider> candidateVolumes = new();
    private readonly List<BoxCollider> staleVolumes = new();


    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        playerCollider = GetComponent<CapsuleCollider>();
        groundSpring = GetComponent<GroundSpring>();
        inputSettings = GetComponent<MovementController>().inputSettings;
    }


    private void OnTriggerEnter(Collider other)
        => RegisterVolume(other);

    private void OnTriggerStay(Collider other)
        => RegisterVolume(other);

    private void RegisterVolume(Collider other)
    {
        if (!other.isTrigger || other.GetComponent<GravizoneAdjuster>() == null)
            return;
        if (other is BoxCollider volume)
            candidateVolumes.Add(volume);
    }


    private void UpdateFlightMode()
    {
        bool insideVolume = false;
        staleVolumes.Clear();
        foreach (BoxCollider volume in candidateVolumes)
        {
            if (volume == null || !volume.enabled || !volume.gameObject.activeInHierarchy)
            {
                staleVolumes.Add(volume);
                continue;
            }
            if (Physics.ComputePenetration(
                playerCollider,
                playerCollider.transform.position,
                playerCollider.transform.rotation,
                volume,
                volume.transform.position,
                volume.transform.rotation,
                out _,
                out _
            ))
                insideVolume = true;
            else
                staleVolumes.Add(volume);
        }
        foreach (BoxCollider volume in staleVolumes)
            candidateVolumes.Remove(volume);
        if (insideVolume && !isFlying)
            EnterFlightMode();
        else if (!insideVolume && isFlying)
            ExitFlightMode();
    }


    private void EnterFlightMode()
    {
        previousUseGravity = body.useGravity;
        previousCollisionDetectionMode = body.collisionDetectionMode;

        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        groundSpring.SetFlightGroundedOverride(true);

        isFlying = true;
    }

    private void ExitFlightMode()
    {
        isFlying = false;

        Vector3 velocity = body.linearVelocity;
        velocity.y = 0.0f;
        body.linearVelocity = velocity;

        body.useGravity = previousUseGravity;
        body.collisionDetectionMode = previousCollisionDetectionMode;
        groundSpring.SetFlightGroundedOverride(false);
    }


    private void FixedUpdate()
    {
        UpdateFlightMode();
        if (!isFlying || GameState.IsPaused || inputSettings == null)
            return;

        float verticalInput =
            (inputSettings.Jump.IsPressed() ? 1.0f : 0.0f) -
            (inputSettings.Descend.IsPressed() ? 1.0f : 0.0f);

        float targetVerticalSpeed = verticalInput * verticalSpeed;

        Vector3 velocity = body.linearVelocity;
        velocity.y = Mathf.MoveTowards(velocity.y, targetVerticalSpeed, verticalAcceleration * Time.fixedDeltaTime);
        body.linearVelocity = velocity;
    }

    private void OnDisable()
    {
        if (isFlying && body != null && groundSpring != null)
            ExitFlightMode();
        candidateVolumes.Clear();
    }
}