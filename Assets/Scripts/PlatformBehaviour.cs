using UnityEngine;

public class PlatformBehaviour : MonoBehaviour
{
    public Transform startPoint;
    public Transform endPoint;
    public float travelTime = 5f;
    
    private Rigidbody rb;
    private Transform playerTransform;
    private CharacterController playerController;
    private Vector3 lastPlayerLocalPosition;
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;
        }
        
        // Ensure we have start and end points
        if (startPoint == null)
        {
            startPoint = new GameObject(name + "_Start").transform;
            startPoint.position = transform.position;
        }
        
        if (endPoint == null)
        {
            endPoint = new GameObject(name + "_End").transform;
            endPoint.position = transform.position + Vector3.forward * 5f;
        }
    }
    
    void FixedUpdate()
    {
        // Calculate platform position using cosine for smooth back and forth
        Vector3 currentPosition = Vector3.Lerp(startPoint.position, endPoint.position,
            Mathf.Cos(Time.time / travelTime * Mathf.PI * 2) * -0.5f + 0.5f);
        
        // Move the platform
        rb.MovePosition(currentPosition);
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // Get reference to player
            playerTransform = other.transform;
            playerController = other.GetComponent<CharacterController>();
            
            if (playerController != null)
            {
                // Temporarily disable character controller
                playerController.enabled = false;
                
                // Store original local position
                lastPlayerLocalPosition = playerTransform.position - transform.position;
                
                // Make player a child of platform
                playerTransform.SetParent(transform);
            }
        }
    }
    
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && other.transform == playerTransform)
        {
            if (playerController != null)
            {
                // Unparent the player
                playerTransform.SetParent(null);
                
                // Re-enable character controller
                playerController.enabled = true;
            }
            
            playerTransform = null;
            playerController = null;
        }
    }
    
    void LateUpdate()
    {
        // Special handling for Character Controller while being a child
        if (playerTransform != null && playerController != null && !playerController.enabled)
        {
            // Handle any player-specific movement logic here if needed
            // For example, apply gravity or other effects while the controller is disabled
        }
    }
}