using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = UnityEngine.Random;

public class AxeController : MonoBehaviour
{
    [Header("Axe Physics")]
    public Rigidbody axeRigidbody;
    public Transform handleCenter;
    public Transform bladeCollider;

    [Header("Impact Parameters")]
    public float minSplitForce = 5f;
    public float maxPenetrationDepth = 0.3f;

    [Header("Auto Pull Out Settings")]
    public float autoPullForce = 5f;
    public float pullOutForceThreshold = 40f;

    private Vector3 lastVelocity;
    private Vector3 lastPosition;
    private bool isStuck = false;
    private GameObject stuckLog = null;
    private Joint stuckJoint = null;

    void Start()
    {
        if (handleCenter != null)
        {
            axeRigidbody.centerOfMass = transform.InverseTransformPoint(handleCenter.position);
        }

        lastPosition = transform.position;
    }

    void FixedUpdate()
    {
        // Calculate velocity from position change (works even when held)
        Vector3 currentPosition = transform.position;
        Vector3 velocityFromMovement = (currentPosition - lastPosition) / Time.fixedDeltaTime;

        // Use the greater of the two velocities
        if (velocityFromMovement.magnitude > axeRigidbody.linearVelocity.magnitude)
        {
            lastVelocity = velocityFromMovement;
        }
        else
        {
            lastVelocity = axeRigidbody.linearVelocity;
        }

        lastPosition = currentPosition;

        // Auto pull out when pulling upward with enough force
        if (isStuck)
        {
            // CRITICAL: Reset stuck state if joint was destroyed
            if (stuckJoint == null || stuckLog == null)
            {
                Debug.Log(">>> AUTO-RESET: Joint or Log is null, clearing stuck state <<<");
                Debug.Log($"Joint null? {stuckJoint == null}, Log null? {stuckLog == null}");
                isStuck = false;
                stuckLog = null;
                stuckJoint = null;

                // Re-enable all collisions just in case
                Collider[] axeColliders = GetComponentsInChildren<Collider>();
                foreach (Collider axeCol in axeColliders)
                {
                    axeCol.enabled = true;
                }

                return;
            }

            // Check if pulling upward with sufficient force
            float upwardForce = lastVelocity.y * axeRigidbody.mass;
            if (upwardForce > pullOutForceThreshold)
            {
                Debug.Log($"Pull force threshold reached: {upwardForce:F2} > {pullOutForceThreshold}");
                PullOutAxe();
            }
        }
    }

    public float GetImpactForce()
    {
        // Use velocity magnitude for force calculation
        float velocity = lastVelocity.magnitude;
        return velocity * axeRigidbody.mass;
    }

    public Vector3 GetImpactVelocity()
    {
        return lastVelocity;
    }

    public void SetStuck(GameObject log, Joint joint)
    {
        Debug.Log($">>> SetStuck called! Log: {log.name}, Joint: {joint != null} <<<");
        Debug.Log($"Previous state - isStuck: {isStuck}, stuckLog: {stuckLog != null}, stuckJoint: {stuckJoint != null}");

        isStuck = true;
        stuckLog = log;
        stuckJoint = joint;

        Debug.Log("Axe stuck! Pull upward with force to extract.");
    }

    void PullOutAxe()
    {
        if (isStuck)
        {
            // Re-enable collisions
            if (stuckLog != null)
            {
                Collider logCollider = stuckLog.GetComponent<Collider>();
                Collider[] axeColliders = GetComponentsInChildren<Collider>();
                foreach (Collider axeCol in axeColliders)
                {
                    if (logCollider != null && axeCol != null)
                    {
                        Physics.IgnoreCollision(logCollider, axeCol, false);
                    }
                }
            }

            if (stuckJoint != null)
            {
                Destroy(stuckJoint);
            }

            isStuck = false;
            stuckLog = null;
            stuckJoint = null;

            axeRigidbody.AddForce(Vector3.up * autoPullForce, ForceMode.Impulse);

            Debug.Log("Axe pulled out!");
        }
    }

    public bool IsStuck()
    {
        // Extra validation
        if (isStuck && (stuckJoint == null || stuckLog == null))
        {
            Debug.LogWarning("IsStuck() called but joint/log is null! Forcing reset.");
            isStuck = false;
            stuckLog = null;
            stuckJoint = null;
        }

        return isStuck;
    }
}