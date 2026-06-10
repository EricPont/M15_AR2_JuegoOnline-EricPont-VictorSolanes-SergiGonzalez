using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(GroundDetector))]
public class CharacterMover : NetworkBehaviour
{
    public Camera cam;

    [Header("Movement")]
    public float movementAcceleration;
    public float movementDeceleration;
    public float speedMovement;
    public float speedTurn;
    public Transform cameraFollow;

    [Header("Jump")]
    public float jumpForce;

    [Header("Air Control")]
    public float airSpeedFollowup = 1f;

    Vector3 currentMov;

    Rigidbody rb;
    GroundDetector gd;

    float airSpeedFollowupCurrent;

    public Vector3 velocity { get; private set; }
    public float velocityAngular { get; private set; }
    public Vector3 velocityAxis { get; private set; }

    Quaternion velocityRotation;
    Vector3 lastPos;
    Quaternion lastRot;

    void Start()
    {
        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        cam = Camera.main;

        ObjectFollower follower = cam.GetComponentInParent<ObjectFollower>();

        if (follower != null)
        {
            follower.follow = cameraFollow;
        }

        CameraController camCon = cam.GetComponentInParent<CameraController>();

        if (camCon != null)
        {
            camCon.cm = this;
        }

        rb = GetComponent<Rigidbody>();
        gd = GetComponent<GroundDetector>();

        gd.groundedUp.AddListener(DroppedOff);

        lastPos = transform.position;
        lastRot = transform.rotation;
    }

    void Update()
    {
        if (!IsOwner) return;

        if (gd.grounded && InputManager.actions.Player.Jump.WasPressedThisFrame())
        {
            rb.linearVelocity = transform.up * jumpForce;
        }
    }

    void FixedUpdate()
    {
        if (!IsOwner) return;

        Velocity();
        Movement();

        lastPos = transform.position;
        lastRot = transform.rotation;
    }

    void Velocity()
    {
        velocity = transform.InverseTransformDirection(
            (transform.position - lastPos) / Time.fixedDeltaTime
        );

        velocityRotation = Quaternion.Inverse(lastRot) * transform.rotation;

        float _velocityAngular;
        Vector3 _velocityAxis;

        velocityRotation.ToAngleAxis(out _velocityAngular, out _velocityAxis);

        velocityAngular = _velocityAngular / Time.fixedDeltaTime;
        velocityAxis = _velocityAxis;

        if (Vector3.Dot(velocityAxis, transform.up) < 0)
        {
            velocityAngular *= -1;
        }

        airSpeedFollowupCurrent = Mathf.Clamp(
            airSpeedFollowupCurrent + Time.fixedDeltaTime,
            0,
            airSpeedFollowup
        );
    }

    void Movement()
    {
        if (!gd.grounded) return;

        Vector2 input = InputManager.actions.Player.Move.ReadValue<Vector2>();

        float magnitude = Mathf.Clamp01(input.magnitude);

        Vector3 mov = Vector3.zero;

        if (magnitude > 0)
        {
            Vector3 movForward = cam.transform.forward * input.y;
            Vector3 movRight = cam.transform.right * input.x;

            mov = movForward + movRight;

            mov.y = 0;

            mov = mov.normalized * magnitude;
        }

        Debug.DrawRay(transform.position, mov, Color.yellow);

        if (magnitude > currentMov.magnitude)
        {
            currentMov = Vector3.Lerp(
                currentMov,
                mov,
                movementAcceleration * Time.fixedDeltaTime
            );
        }
        else
        {
            currentMov = Vector3.Lerp(
                currentMov,
                mov,
                movementDeceleration * Time.fixedDeltaTime
            );
        }

        Debug.DrawRay(transform.position, currentMov, Color.green);

        Quaternion rot =
            currentMov.magnitude > 0.01f
            ? Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(currentMov),
                speedTurn * Time.fixedDeltaTime
            )
            : transform.rotation;

        rb.Move(
            rb.position + currentMov * speedMovement * Time.fixedDeltaTime,
            rot
        );
    }

    void DroppedOff()
    {
        if (airSpeedFollowupCurrent > 0)
        {
            rb.linearVelocity += transform.TransformDirection(
                velocity * airSpeedFollowupCurrent - rb.linearVelocity
            );
        }

        airSpeedFollowupCurrent = 0;
    }
}