using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(200)]
[RequireComponent(typeof(Rigidbody), typeof(GroundSpring), typeof(MovementController))]
[RequireComponent(typeof(CapsuleCollider))]
public class GravizoneFlightController : MonoBehaviour
{
    [Min(0.0f)] public float verticalSpeed = 4.0f;
    [Min(0.0f)] public float collisionSkin = 0.02f;

    private Rigidbody body;
    private CapsuleCollider playerCollider;
    private GroundSpring groundSpring;
    private PlayerInput inputSettings;

    private bool previousUseGravity;
    private bool previousGroundSpringEnabled;
    private CollisionDetectionMode previousCollisionDetectionMode;
    private bool isFlying;

    private readonly HashSet<BoxCollider> candidateVolumes = new();
    private readonly List<BoxCollider> staleVolumes = new();
    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];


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
        previousGroundSpringEnabled = groundSpring.enabled;
        previousCollisionDetectionMode = body.collisionDetectionMode;

        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        groundSpring.ReleaseForJump();
        groundSpring.enabled = false;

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
        groundSpring.enabled = previousGroundSpringEnabled;
    }


    private void FixedUpdate()
    {
        UpdateFlightMode();
        if (!isFlying || GameState.IsPaused || inputSettings == null)
            return;

        float verticalInput =
            (inputSettings.Jump.IsPressed() ? 1.0f : 0.0f) -
            (inputSettings.Descend.IsPressed() ? 1.0f : 0.0f);

        if (verticalInput != 0.0f)
        {
            Vector3 direction = verticalInput > 0.0f ? Vector3.up : Vector3.down;
            if (IsVerticalPathBlocked(direction))
                verticalInput = 0.0f;
        }

        Vector3 velocity = body.linearVelocity;
        velocity.y = verticalInput * verticalSpeed;
        body.linearVelocity = velocity;
    }


    private bool IsVerticalPathBlocked(Vector3 direction)
    {
        Bounds bounds = playerCollider.bounds;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
        float segment = Mathf.Max(0.0f, bounds.extents.y - radius);

        Vector3 axis = playerCollider.transform.up;
        Vector3 point1 = bounds.center + axis * segment;
        Vector3 point2 = bounds.center - axis * segment;

        float castDistance = verticalSpeed * Time.fixedDeltaTime + collisionSkin;

        int hitCount = Physics.CapsuleCastNonAlloc(
            point1,
            point2,
            radius,
            direction,
            hitBuffer,
            castDistance,
            ~0,
            QueryTriggerInteraction.Ignore
        );
        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = hitBuffer[i].collider;
            if (hitCollider == null)
                continue;
            if (hitCollider.attachedRigidbody == body || hitCollider.transform.IsChildOf(transform))
                continue;
            return true;
        }
        return false;
    }


    private void OnDisable()
    {
        if (isFlying && body != null && groundSpring != null)
            ExitFlightMode();
        candidateVolumes.Clear();
    }
}