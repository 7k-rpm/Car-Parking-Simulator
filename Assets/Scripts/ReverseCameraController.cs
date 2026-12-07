
using UnityEngine;

public class ReverseCameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Rigidbody carRigidbody;
    [SerializeField] private Transform cameraTarget;

    [Header("Settings")]
    [SerializeField] private float reverseThreshold = 0.5f;
    [SerializeField] private float smoothTime = 0.35f;

    private float targetYaw = 0f;
    private float currentYaw;
    private float yawVelocity;

    private void Start()
    {
        if (cameraTarget != null)
        {
            currentYaw = cameraTarget.localEulerAngles.y;
        }
    }

    private void LateUpdate()
    {
        if (carRigidbody == null || cameraTarget == null)
            return;

        Vector3 localVelocity =
            transform.InverseTransformDirection(carRigidbody.linearVelocity);

        bool movingBackward = localVelocity.z < -reverseThreshold;

        targetYaw = movingBackward ? 180f : 0f;

        currentYaw = Mathf.SmoothDampAngle(
            currentYaw,
            targetYaw,
            ref yawVelocity,
            smoothTime
        );

        cameraTarget.localRotation =
            Quaternion.Euler(0f, currentYaw, 0f);
    }
}
