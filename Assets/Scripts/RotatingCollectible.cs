using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class RotatingCollectible : MonoBehaviour
{
    private bool hasBeenCollected = false;

    [Header("Rotation Settings")]
    [SerializeField] private Vector3 rotationAxis = Vector3.up;
    [SerializeField] private float rotationSpeed = 90f; // degrees per second
    [SerializeField] private bool randomizeStartRotation = true;

    [Header("Collectible Settings")]
    [SerializeField] private string collectibleID = "Item1";
    [SerializeField] private bool useCollectionEffect = true;
    [SerializeField] private GameObject collectionEffectPrefab;
    [SerializeField] private AudioClip collectionSound;
    [SerializeField] private float volumeScale = 0.5f;

    [Header("Hover Effect")]
    [SerializeField] private bool useHoverEffect = true;
    [SerializeField] private float hoverHeight = 0.2f;
    [SerializeField] private float hoverSpeed = 1f;
    
    [Header("Win State Settings")]
    [SerializeField] private string victoryAnimationTrigger = "Victory";
    [SerializeField] private float delayBeforeUI = 2.0f;
    [SerializeField] private GameObject winScreenPanel;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private AudioClip victoryMusic;
    
    private Vector3 startPosition;
    private AudioSource audioSource;
    private AudioSource victoryAudioSource;
    
    private void Awake()
    {
        // Setup optional audio source
        if (collectionSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = collectionSound;
            audioSource.playOnAwake = false;
            audioSource.volume = volumeScale;
        }
        
        // Setup victory music source if needed
        if (victoryMusic != null)
        {
            victoryAudioSource = gameObject.AddComponent<AudioSource>();
            victoryAudioSource.clip = victoryMusic;
            victoryAudioSource.playOnAwake = false;
            victoryAudioSource.volume = 0.8f;
            victoryAudioSource.loop = false;
        }
        
        // Randomize initial rotation if needed
        if (randomizeStartRotation)
        {
            transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
        }
        
        // Store starting position for hover effect
        startPosition = transform.position;
        
        // Make sure win screen is initially hidden
        if (winScreenPanel != null)
        {
            winScreenPanel.SetActive(false);
        }
    }
    
    private void Start()
    {
        // Make sure the collectible has a trigger collider
        Collider col = GetComponent<Collider>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
        }
        
        // Setup main menu button listener if available
        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }
    }
    
    private void Update()
    {
        // Rotate the collectible
        transform.Rotate(rotationAxis, rotationSpeed * Time.deltaTime);
        
        // Apply hover effect if enabled
        if (useHoverEffect)
        {
            float hoverOffset = Mathf.Sin(Time.time * hoverSpeed) * hoverHeight;
            transform.position = startPosition + new Vector3(0, hoverOffset, 0);
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        if (hasBeenCollected) return;
hasBeenCollected = true;

        // Check if it's the player
        PlayerMovement playerMovement = other.GetComponent<PlayerMovement>();
        if (playerMovement != null)
        {
            // Trigger win state
            StartCoroutine(TriggerWinState(playerMovement, other.transform));
            
            // Play sound effect if available
            if (audioSource != null && collectionSound != null)
            {
                // Detach the audio source so it finishes playing after the object is destroyed
                audioSource.transform.SetParent(null);
                audioSource.Play();
                Destroy(audioSource.gameObject, collectionSound.length);
            }
            
            // Spawn collection effect if available
            if (useCollectionEffect && collectionEffectPrefab != null)
            {
                GameObject effect = Instantiate(collectionEffectPrefab, transform.position, Quaternion.identity);
                Destroy(effect, 2f); // Assuming effect lasts no more than 2 seconds
            }
            
            // Notify UI
            UICollectibleManager.Instance.ShowCollectibleUI(collectibleID);
            
            // Destroy the collectible
            // Hide rather than destroy so we can still play victory music if needed
            if (victoryAudioSource != null)
            {
                victoryAudioSource.transform.SetParent(null);
                victoryAudioSource.Play();
                Destroy(victoryAudioSource.gameObject, 60f); // Allow up to 60 seconds for victory music
                
                // Just hide the renderer instead of destroying the entire object
                Renderer[] renderers = GetComponentsInChildren<Renderer>();
                foreach (Renderer renderer in renderers)
                {
                    renderer.enabled = false;
                }
                
                // Disable the collider so it won't trigger again
                GetComponent<Collider>().enabled = false;
            }
            else
            {
                // If no victory music, we can just destroy the object
                Destroy(gameObject);
            }
        }
    }
    
    private IEnumerator TriggerWinState(PlayerMovement playerMovement, Transform playerTransform)
    {
        // Disable player movement but keep camera control active
        DisablePlayerMovement(playerMovement);
        
        // Get the animator component from the player
        Animator playerAnimator = playerTransform.GetComponentInChildren<Animator>();
        
        // Play victory animation if available
        if (playerAnimator != null)
        {
            playerAnimator.SetTrigger(victoryAnimationTrigger);
            Debug.Log("Playing victory animation!");
        }
        else
        {
            Debug.LogWarning("No Animator found on player - can't play victory animation!");
        }
        
        // Wait before showing UI
        yield return new WaitForSeconds(delayBeforeUI);
        
        // Show win screen UI
        if (winScreenPanel != null)
        {
            winScreenPanel.SetActive(true);
            
            // Add a slight fade-in effect if there's a canvas group
            CanvasGroup canvasGroup = winScreenPanel.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0;
                float timer = 0;
                float fadeDuration = 1.0f;
                
                while (timer < fadeDuration)
                {
                    canvasGroup.alpha = timer / fadeDuration;
                    timer += Time.deltaTime;
                    yield return null;
                }
                
                canvasGroup.alpha = 1;
            }
            
            // Make sure the main menu button is focused for keyboard/controller navigation
            if (mainMenuButton != null)
            {
                mainMenuButton.Select();
            }
        }
        else
        {
            Debug.LogWarning("No win screen panel assigned - can't show victory UI!");
        }
    }
    
    private void DisablePlayerMovement(PlayerMovement playerMovement)
    {
        // Use the PlayerMovement's public DisablePlayerMovement method
        // Since the method is defined inside PlayerMovement class, we can access it directly
        playerMovement.DisablePlayerMovement(playerMovement);
        
        // Ensure the cursor is unlocked and visible for UI interaction
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    
    private void GoToMainMenu()
    {
        // Load the main menu scene
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        
        // Or if you're using a game manager:
        // GameManager.Instance.LoadMainMenu();
    }
}