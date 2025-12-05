using System.Diagnostics;
using System;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Random = UnityEngine.Random;

public class LogSplitter : MonoBehaviour
{
    [Header("Log Parameters")]
    public GameObject logHalfPrefab;
    public float splitForceThreshold = 3f;
    public float stickForceThreshold = 1f;
    public bool canBeSplit = true;

    [Header("Visual Effects")]
    public GameObject splitEffect;
    public AudioClip splitSound;
    public AudioClip hitSound;

    [Header("Debug")]
    public bool showDebugInfo = true;

    private AudioSource audioSource;
    private bool isSplit = false;
    private GameObject stuckAxe = null;
    private FixedJoint currentJoint = null;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        if (logHalfPrefab == null)
        {
            Debug.LogError("LogHalfPrefab is NULL! Please assign it in the Inspector!");
        }
        else
        {
            Debug.Log($"LogHalfPrefab is assigned: {logHalfPrefab.name}");
        }
    }

    void Update()
    {
        // Check if stuck axe joint was destroyed (e.g., axe was pulled out)
        if (stuckAxe != null && currentJoint == null)
        {
            if (showDebugInfo)
            {
                Debug.Log("Joint destroyed, clearing stuckAxe reference");
            }
            stuckAxe = null;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        AxeController axe = collision.gameObject.GetComponent<AxeController>();

        if (axe != null && !isSplit && !axe.IsStuck() && canBeSplit)
        {
            float impactForce = axe.GetImpactForce();
            Vector3 impactPoint = collision.contacts[0].point;
            Vector3 impactVelocity = axe.GetImpactVelocity();

            if (showDebugInfo)
            {
                Debug.Log($"=== HIT === Force: {impactForce:F2}, Threshold: {splitForceThreshold}");
            }

            if (impactForce >= splitForceThreshold)
            {
                SplitLog(impactPoint, impactVelocity);
            }
            else if (impactForce >= stickForceThreshold)
            {
                StickAxe(axe, impactForce);
            }
        }
        else if (axe != null && !canBeSplit && showDebugInfo)
        {
            Debug.Log("This log piece is too small to split further");
        }
        else if (axe != null && axe.IsStuck() && showDebugInfo)
        {
            Debug.Log("Axe is already stuck somewhere else");
        }
    }

    void SplitLog(Vector3 splitPoint, Vector3 impactVelocity)
    {
        isSplit = true;

        if (showDebugInfo)
        {
            Debug.Log(">>> LOG SPLIT SUCCESS <<<");
        }

        if (splitSound != null)
            audioSource.PlayOneShot(splitSound);

        if (splitEffect != null)
            Instantiate(splitEffect, splitPoint, Quaternion.identity);

        if (logHalfPrefab != null)
        {
            Vector3 logCenter = transform.position;
            Quaternion logRotation = transform.rotation;
            Vector3 splitDirection = transform.right;

            Vector3 leftPos = logCenter - splitDirection * 0.08f;
            GameObject leftHalf = Instantiate(logHalfPrefab, leftPos, logRotation);

            LogSplitter leftSplitter = leftHalf.GetComponent<LogSplitter>();
            if (leftSplitter != null)
            {
                leftSplitter.canBeSplit = false;
                leftSplitter.showDebugInfo = showDebugInfo;
            }

            Rigidbody leftRb = leftHalf.GetComponent<Rigidbody>();
            if (leftRb != null)
            {
                leftRb.linearVelocity = Vector3.zero;
                leftRb.angularVelocity = Vector3.zero;
                leftRb.AddForce((-splitDirection * 1.5f + Vector3.up * 0.5f), ForceMode.Impulse);
                leftRb.AddTorque(new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f)), ForceMode.Impulse);
            }

            if (showDebugInfo)
            {
                Debug.Log($"Left half created at {leftPos}");
            }

            Vector3 rightPos = logCenter + splitDirection * 0.08f;
            GameObject rightHalf = Instantiate(logHalfPrefab, rightPos, logRotation);

            LogSplitter rightSplitter = rightHalf.GetComponent<LogSplitter>();
            if (rightSplitter != null)
            {
                rightSplitter.canBeSplit = false;
                rightSplitter.showDebugInfo = showDebugInfo;
            }

            Rigidbody rightRb = rightHalf.GetComponent<Rigidbody>();
            if (rightRb != null)
            {
                rightRb.linearVelocity = Vector3.zero;
                rightRb.angularVelocity = Vector3.zero;
                rightRb.AddForce((splitDirection * 1.5f + Vector3.up * 0.5f), ForceMode.Impulse);
                rightRb.AddTorque(new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f)), ForceMode.Impulse);
            }

            if (showDebugInfo)
            {
                Debug.Log($"Right half created at {rightPos}");
            }
        }
        else
        {
            Debug.LogError("LogHalfPrefab is NOT assigned in inspector!");
        }

        Destroy(gameObject, 0.2f);
    }

    void StickAxe(AxeController axe, float force)
    {
        if (hitSound != null)
            audioSource.PlayOneShot(hitSound);

        if (showDebugInfo)
        {
            Debug.Log($"Axe stuck with force: {force:F2}");
            Debug.Log($"stuckAxe null? {stuckAxe == null}, currentJoint null? {currentJoint == null}");
        }

        // CRITICAL FIX: Check if we can stick (no other axe stuck OR joint was destroyed)
        if (stuckAxe == null || currentJoint == null)
        {
            stuckAxe = axe.gameObject;

            float penetrationDepth = Mathf.Lerp(0.02f, 0.15f, force / splitForceThreshold);

            Vector3 penetrationOffset = Vector3.down * penetrationDepth;
            axe.transform.position += penetrationOffset;

            FixedJoint joint = gameObject.AddComponent<FixedJoint>();
            joint.connectedBody = axe.axeRigidbody;
            joint.breakForce = Mathf.Infinity;
            joint.breakTorque = Mathf.Infinity;
            joint.enableCollision = false;

            // Store joint reference
            currentJoint = joint;

            Collider logCollider = GetComponent<Collider>();
            Collider[] axeColliders = axe.GetComponentsInChildren<Collider>();
            foreach (Collider axeCol in axeColliders)
            {
                if (logCollider != null && axeCol != null)
                {
                    Physics.IgnoreCollision(logCollider, axeCol, true);
                }
            }

            axe.SetStuck(gameObject, joint);

            axe.axeRigidbody.linearVelocity = Vector3.zero;
            axe.axeRigidbody.angularVelocity = Vector3.zero;

            if (showDebugInfo)
            {
                Debug.Log($"Axe penetrated {penetrationDepth:F3}m into log");
            }
        }
        else if (showDebugInfo)
        {
            Debug.LogWarning("Another axe is already stuck or joint still exists!");
        }
    }
}