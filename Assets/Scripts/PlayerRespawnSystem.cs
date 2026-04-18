using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerRespawnSystem : MonoBehaviour
{
    [Header("Respawn Settings")]
    [SerializeField] private float fallThreshold = -50f; // Y position below which respawn is triggered
    [SerializeField] private float respawnDelay = 1.5f; // Time before respawning player
    [SerializeField] private float respawnBlinkRate = 0.2f; // Time between visibility toggles
    [SerializeField] private LayerMask respawnSurfaceMask; // Layers representing valid respawn surfaces
    
    [Header("Effects")]
    [SerializeField] private bool fadeScreenOnRespawn = true;
    [SerializeField] private GameObject fadeScreenPrefab;
    [SerializeField] private AudioClip respawnSound;
    [SerializeField] private GameObject respawnEffectPrefab;
    
    [System.Serializable]
    public class RespawnPoint
    {
        public Transform surfaceTransform; // Reference to the ground/platform
        public Vector3 respawnPosition; // Explicit respawn position
        public Quaternion respawnRotation = Quaternion.identity; // Optional rotation
        public string surfaceId; // Optional identifier for the surface
    }
    
    [Header("Respawn Points")]
    [SerializeField] private List<RespawnPoint> respawnPoints = new List<RespawnPoint>();
    [SerializeField] private Transform defaultRespawnPoint; // Fallback if no close respawn point is found
    [SerializeField] private float respawnPointSearchRadius = 100f; // How far to look for respawn points
    
    private PlayerMovement playerMovement;
    private CharacterController characterController;
    private Transform playerTransform;
    private Vector3 lastValidPosition;
    private bool isRespawning = false;
    private RespawnPoint lastRespawnPoint;
    private Renderer[] playerRenderers;
    private List<Material> playerMaterials = new List<Material>();
    
    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        characterController = GetComponent<CharacterController>();
        playerTransform = transform;
        
        // Store all the player's renderers for blinking effect
        playerRenderers = GetComponentsInChildren<Renderer>();
        
        // Cache materials for blinking effect
        foreach (Renderer renderer in playerRenderers)
        {
            playerMaterials.AddRange(renderer.materials);
        }
        
        // If no default respawn point, create one at start position
        if (defaultRespawnPoint == null)
        {
            GameObject defaultPoint = new GameObject("Default Respawn Point");
            defaultPoint.transform.position = transform.position;
            defaultRespawnPoint = defaultPoint.transform;
        }
    }
    
    private void Start()
    {
        // Store initial position as first valid position
        lastValidPosition = playerTransform.position;
        
        // Attempt to find the closest respawn point at game start
        FindClosestRespawnPoint();
    }
    
    private void Update()
    {
        // Skip checks if already respawning
        if (isRespawning)
            return;
            
        // Check if player has fallen below threshold
        if (playerTransform.position.y < fallThreshold)
        {
            TriggerRespawn();
            return;
        }
        
        // Check if player is grounded or on a valid surface
        bool isOnValidSurface = Physics.CheckSphere(
            playerTransform.position + Vector3.down * 0.1f, 
            0.5f, 
            respawnSurfaceMask
        );
        
        // Update last valid position if on a valid surface
        if (isOnValidSurface)
        {
            lastValidPosition = playerTransform.position;
            
            // Try to find the closest respawn point
            FindClosestRespawnPoint();
        }
    }
    
    private void FindClosestRespawnPoint()
    {
        if (respawnPoints.Count == 0)
            return;
            
        float closestDistance = respawnPointSearchRadius;
        RespawnPoint closest = null;
        
        foreach (RespawnPoint point in respawnPoints)
        {
            if (point.surfaceTransform != null)
            {
                float distance = Vector3.Distance(
                    playerTransform.position, 
                    point.surfaceTransform.position
                );
                
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = point;
                }
            }
        }
        
        if (closest != null)
        {
            lastRespawnPoint = closest;
        }
    }
    
    public void TriggerRespawn()
    {
        if (isRespawning)
            return;
            
        isRespawning = true;
        
        // Forcefully stop all player movement
        if (playerMovement != null)
        {
            playerMovement.velocity = Vector3.zero;
            playerMovement.enabled = false;
        }
        
        // Disable character controller
        if (characterController != null)
        {
            characterController.enabled = false;
        }
        
        // Start respawn sequence with delay
        StartCoroutine(RespawnSequence());
    }
    
    private IEnumerator RespawnSequence()
    {
        // Store current position for effects
        Vector3 deathPosition = transform.position;
        
        // Play respawn effect at fall position if available
        if (respawnEffectPrefab != null)
        {
            Instantiate(respawnEffectPrefab, deathPosition, Quaternion.identity);
        }
        
        // Create fade effect if enabled
        GameObject fadeScreen = null;
        if (fadeScreenOnRespawn && fadeScreenPrefab != null)
        {
            fadeScreen = Instantiate(fadeScreenPrefab);
            CanvasGroup fadeCanvasGroup = fadeScreen.GetComponent<CanvasGroup>();
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 0;
                
                // Fade in
                float elapsed = 0;
                float fadeDuration = respawnDelay * 0.4f;
                while (elapsed < fadeDuration)
                {
                    fadeCanvasGroup.alpha = elapsed / fadeDuration;
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                fadeCanvasGroup.alpha = 1;
            }
        }
        
        // Blink player model during wait time
        float respawnTimer = 0;
        bool isVisible = false;
        
        while (respawnTimer < respawnDelay)
        {
            // Toggle visibility
            if (respawnTimer % respawnBlinkRate < 0.01f)
            {
                isVisible = !isVisible;
                
                // Toggle renderers
                foreach (Renderer renderer in playerRenderers)
                {
                    renderer.enabled = isVisible;
                }
            }
            
            respawnTimer += Time.deltaTime;
            yield return null;
        }
        
        // Ensure player is visible
        foreach (Renderer renderer in playerRenderers)
        {
            renderer.enabled = true;
        }
        
        // Determine respawn position
        Vector3 respawnPosition;
        Quaternion respawnRotation = Quaternion.identity;
        
        if (lastRespawnPoint != null)
        {
            // Use specific respawn point
            respawnPosition = lastRespawnPoint.respawnPosition;
            respawnRotation = lastRespawnPoint.respawnRotation;
        }
        else if (defaultRespawnPoint != null)
        {
            // Use default respawn point
            respawnPosition = defaultRespawnPoint.position;
            respawnRotation = defaultRespawnPoint.rotation;
        }
        else
        {
            // Use last valid position as fallback
            respawnPosition = lastValidPosition;
        }
        
        // Ensure we're high enough to not clip into ground
        respawnPosition.y += 0.5f;
        
        Debug.Log("Teleporting player to: " + respawnPosition);
        
        // FORCED TELEPORTATION TECHNIQUE:
        // 1. Completely disable CharacterController
        if (characterController != null)
        {
            characterController.enabled = false;
        }
        
        // 2. Set transform directly
        transform.position = respawnPosition;
        transform.rotation = respawnRotation;
        
        // 3. Wait a frame to let Unity update physics
        yield return new WaitForFixedUpdate();
        
        // Reset player velocity in the PlayerMovement script
        if (playerMovement != null)
        {
            playerMovement.velocity = Vector3.zero;
        }
        
        // 4. Re-enable the CharacterController
        if (characterController != null)
        {
            characterController.enabled = true;
        }
        
        // 5. Wait another frame
        yield return new WaitForFixedUpdate();
        
        // 6. Re-enable PlayerMovement
        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }
        
        // Play respawn sound
        if (respawnSound != null)
        {
            AudioSource.PlayClipAtPoint(respawnSound, respawnPosition);
        }
        
        // Fade out screen if we have one
        if (fadeScreen != null)
        {
            CanvasGroup fadeCanvasGroup = fadeScreen.GetComponent<CanvasGroup>();
            if (fadeCanvasGroup != null)
            {
                float elapsed = 0;
                float fadeDuration = 0.5f;
                while (elapsed < fadeDuration)
                {
                    fadeCanvasGroup.alpha = 1 - (elapsed / fadeDuration);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
            
            Destroy(fadeScreen);
        }
        
        // Reset respawning flag
        isRespawning = false;
        
        Debug.Log("Player respawn complete");
    }
    
    // Public method to add a respawn point at runtime
    public void AddRespawnPoint(Transform surface, Vector3 respawnPos, string id = "")
    {
        RespawnPoint newPoint = new RespawnPoint
        {
            surfaceTransform = surface,
            respawnPosition = respawnPos,
            respawnRotation = Quaternion.identity,
            surfaceId = id
        };
        
        respawnPoints.Add(newPoint);
    }
    
    // Public method to set a specific respawn point by ID
    public void SetRespawnPointById(string id)
    {
        foreach (RespawnPoint point in respawnPoints)
        {
            if (point.surfaceId == id)
            {
                lastRespawnPoint = point;
                break;
            }
        }
    }
    
    // Optional: Visualize respawn points in editor
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        
        // Draw fall threshold plane
        Gizmos.DrawLine(
            new Vector3(-100, fallThreshold, -100),
            new Vector3(100, fallThreshold, -100)
        );
        Gizmos.DrawLine(
            new Vector3(-100, fallThreshold, 100),
            new Vector3(100, fallThreshold, 100)
        );
        Gizmos.DrawLine(
            new Vector3(-100, fallThreshold, -100),
            new Vector3(-100, fallThreshold, 100)
        );
        Gizmos.DrawLine(
            new Vector3(100, fallThreshold, -100),
            new Vector3(100, fallThreshold, 100)
        );
        
        // Draw respawn points
        foreach (RespawnPoint point in respawnPoints)
        {
            if (point.surfaceTransform != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawSphere(point.respawnPosition, 0.5f);
                Gizmos.DrawLine(point.surfaceTransform.position, point.respawnPosition);
            }
        }
    }
}