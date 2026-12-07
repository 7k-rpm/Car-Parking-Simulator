using UnityEngine;
using System;
using System.Collections.Generic;
using System.Collections;
using System.Runtime.CompilerServices;

public class CarController : MonoBehaviour
{
     public enum ControlMode
     {
        keyboard,Buttons
    };
    public enum Axel
    {
        front, rear
    };
    [Serializable]
    public struct Wheel
    {
        public GameObject wheel;
        public WheelCollider wheelCollider;
        public Axel axel;
    }
    public ControlMode control;
    public float maxAcceleration = 20f;
    public float brakeAcceleration = 200000;

    public float turnSensitivity = 1.2f;
    public float maxSteerAngle = 30f;

    public Vector3 centerOfMass;
    public List<Wheel> wheels;
    float moveInput;
    float steerInput;
    private Rigidbody carRB;
    public float driftStiffness = 0.3f; // lower = more slide. Try 0.2-0.5

    private Dictionary<WheelCollider, WheelFrictionCurve> originalRearFriction = new Dictionary<WheelCollider, WheelFrictionCurve>();

    public float brakeTorqueAmount = 3000f;    //formaking the car stop instead of fighting with the forward momentum
    private float forwardSpeed;
    public float counterSteerStrength = 0.5f;  // 0 = no assist, 1 = full
public float driftAssistMaxAngle = 25f;    // cap on how much correction is added
public float minAssistSpeed = 3f;   
    private void Start()
    {
        carRB = GetComponent<Rigidbody>();
        carRB.centerOfMass = centerOfMass;
        // Store each rear wheel's original sideways friction so we can restore it later
        foreach (var wheel in wheels)
        {
            if (wheel.axel == Axel.rear)
            {
                originalRearFriction[wheel.wheelCollider] = wheel.wheelCollider.sidewaysFriction;
            }
        }
    }
    private void Update()
    {
        GetInputs();
    }
    private void FixedUpdate()
    {
        Move();
        Steer();

        Handbrake();
        UpdateAllWheels();
    }
    public void MoveInput(float input)
    {
        moveInput = input;
    }
    public void SteerInput(float input)
    {
        steerInput = input;
    }
    void GetInputs()
    {
        if (control == ControlMode.keyboard)
        {
            moveInput = Input.GetAxis("Vertical");
            steerInput = Input.GetAxis("Horizontal");
        }
    }

    void Move()
    {
        forwardSpeed = transform.InverseTransformDirection(carRB.linearVelocity).z;

        bool wantsReverse = moveInput < 0;
        bool wantsForward = moveInput > 0;

        bool stillMovingForward = forwardSpeed > 0.5f;
        bool stillMovingBackward = forwardSpeed < -0.5f;

        if (wantsReverse && stillMovingForward)
        {
            // S pressed while still rolling forward: brake instead of reversing
            foreach (var wheel in wheels)
            {
                wheel.wheelCollider.motorTorque = 0;
                wheel.wheelCollider.brakeTorque = brakeTorqueAmount;
            }
        }
        else if (wantsForward && stillMovingBackward)
        {
            // W pressed while still rolling backward: brake instead of accelerating forward
            foreach (var wheel in wheels)
            {
                wheel.wheelCollider.motorTorque = 0;
                wheel.wheelCollider.brakeTorque = brakeTorqueAmount;
            }
        }
        else
        {
            // Normal acceleration/reverse/coast
            foreach (var wheel in wheels)
            {
                wheel.wheelCollider.brakeTorque = 0;
                wheel.wheelCollider.motorTorque = moveInput * 600 * maxAcceleration;
            }
        }
    }
    //void Move()
    //{
    //       foreach(var wheel in wheels)
    //       {
    //           wheel.wheelCollider.motorTorque = moveInput *600* maxAcceleration*Time.deltaTime;
    //       }
    //}
    void Steer()
    {
        float playerSteer = steerInput * turnSensitivity * maxSteerAngle;
        float assist = 0f;

        bool drifting = Input.GetKey(KeyCode.Space);
        float speed = carRB.linearVelocity.magnitude;

        if (drifting && speed > minAssistSpeed && forwardSpeed > 0f)
        {
            // Angle between the car's nose and its actual travel direction
            float slipAngle = Vector3.SignedAngle(transform.forward, carRB.linearVelocity, Vector3.up);
            assist = Mathf.Clamp(slipAngle, -driftAssistMaxAngle, driftAssistMaxAngle) * counterSteerStrength;
        }

        float target = Mathf.Clamp(playerSteer + assist, -maxSteerAngle, maxSteerAngle);

        foreach (var wheel in wheels)
        {
            if (wheel.axel == Axel.front)
            {
                wheel.wheelCollider.steerAngle = Mathf.Lerp(wheel.wheelCollider.steerAngle, target, 0.6f);
            }
        }
    }
    //void Steer()
    //{
    //    foreach(var wheel in wheels)
    //    {
    //        if(wheel.axel == Axel.front)
    //        {
    //            //wheel.wheelCollider.steerAngle = steerInput * maxSteerAngle;
    //            var steerAngle = steerInput * turnSensitivity*maxSteerAngle;
    //            wheel.wheelCollider.steerAngle = Mathf.Lerp(wheel.wheelCollider.steerAngle, steerAngle,0.6f);
    //        }
    //    }
    //}
    //brakes wont give drift fee;l
    //void Brake()
    //{
    //    if (Input.GetKey(KeyCode.Space) || moveInput == 0)
    //    {
    //        foreach (var wheel in wheels)
    //        {
    //            wheel.wheelCollider.brakeTorque = 3000*brakeAcceleration * Time.deltaTime;
    //        }
    //    }
    //    else
    //    {
    //        foreach (var wheel in wheels)
    //        {
    //            wheel.wheelCollider.brakeTorque = 0;
    //        }
    //    }
    //}
    void Handbrake()
    {
        bool handbrakeActive = Input.GetKey(KeyCode.Space);

        foreach (var wheel in wheels)
        {
            if (wheel.axel == Axel.rear)
            {
                if (handbrakeActive)
                {
                    WheelFrictionCurve drift = originalRearFriction[wheel.wheelCollider];
                    drift.stiffness = driftStiffness; // reduced grip = slide for proper drift feel/personal experience
                    wheel.wheelCollider.sidewaysFriction = drift;
                }
                else
                {
                    wheel.wheelCollider.sidewaysFriction = originalRearFriction[wheel.wheelCollider];
                }
            }
        }
    }
    void UpdateWheel(Wheel wheel)
    {
        Vector3 pos;
        Quaternion rot;
        wheel.wheelCollider.GetWorldPose(out pos, out rot);
        wheel.wheel.transform.position = pos;
        wheel.wheel.transform.rotation = rot;
    }

    void UpdateAllWheels()
    {
        foreach (var wheel in wheels)
        {
            UpdateWheel(wheel);
        }
    }
}

