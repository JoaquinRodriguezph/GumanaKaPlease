using UnityEngine;

public class PlatformTriggerHandler : MonoBehaviour
{
    private Transform playerTransform;
    private CharacterController playerController;
    private Vector3 lastPosition;
    
    private void Start()
    {
        lastPosition = transform.position;
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Store references and make player a child of the platform
            playerTransform = other.transform;
            playerController = other.GetComponent<CharacterController>();
            playerTransform.SetParent(transform);
        }
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && other.transform == playerTransform)
        {
            // Remove from hierarchy and clear references
            playerTransform.SetParent(null);
            playerTransform = null;
            playerController = null;
        }
    }
    
    private void FixedUpdate()
    {
        // Calculate movement delta
        Vector3 platformDelta = transform.position - lastPosition;
        lastPosition = transform.position;
        
        // Apply to player if they're on the platform
        if (playerTransform != null && playerController != null)
        {
            playerController.Move(platformDelta);
        }
    }
}