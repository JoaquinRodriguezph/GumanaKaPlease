using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UICollectibleManager : MonoBehaviour
{
    // Singleton instance
    public static UICollectibleManager Instance { get; private set; }
    
    [System.Serializable]
    public class CollectibleUIElement
    {
        public string collectibleID;
        public GameObject uiContainer;
        public Image collectibleImage;
        public Button collectibleButton;
        [TextArea]
        public string description;
    }
    
    [Header("UI Settings")]
    [SerializeField] private List<CollectibleUIElement> collectibleElements = new List<CollectibleUIElement>();
    [SerializeField] private float fadeInDuration = 0.5f;
    [SerializeField] private AnimationCurve fadeInCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private AudioClip uiAppearSound;
    
    [Header("Selection Feedback")]
    [SerializeField] private Color selectedColor = new Color(1f, 0.9f, 0.2f);
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float pulseScale = 0.1f;
    
    private HashSet<string> collectedItems = new HashSet<string>();
    private AudioSource audioSource;
    
    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        // Setup audio source
        if (uiAppearSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.clip = uiAppearSound;
        }
        
        // Hide all collectible UI elements at start
        HideAllCollectibles();
    }
    
    private void HideAllCollectibles()
    {
        foreach (var element in collectibleElements)
        {
            if (element.uiContainer != null)
            {
                element.uiContainer.SetActive(false);
            }
            
            // Setup button click listener
            if (element.collectibleButton != null)
            {
                string id = element.collectibleID; // Local copy for closure
                element.collectibleButton.onClick.AddListener(() => OnCollectibleButtonClicked(id));
            }
        }
    }
    
    public void ShowCollectibleUI(string collectibleID)
    {
        // Find the matching UI element
        CollectibleUIElement element = collectibleElements.Find(e => e.collectibleID == collectibleID);
        
        if (element != null && element.uiContainer != null)
        {
            // Mark as collected
            collectedItems.Add(collectibleID);
            
            // Show the UI element
            element.uiContainer.SetActive(true);
            
            // Start fade-in animation
            StartCoroutine(FadeInElement(element));
            
            // Play sound if available
            if (audioSource != null && uiAppearSound != null)
            {
                audioSource.Play();
            }
        }
        else
        {
            Debug.LogWarning($"UI element for collectible ID '{collectibleID}' not found!");
        }
    }
    
    private System.Collections.IEnumerator FadeInElement(CollectibleUIElement element)
    {
        CanvasGroup canvasGroup = element.uiContainer.GetComponent<CanvasGroup>();
        
        // Add CanvasGroup if it doesn't exist
        if (canvasGroup == null)
        {
            canvasGroup = element.uiContainer.AddComponent<CanvasGroup>();
        }
        
        // Start from transparent
        canvasGroup.alpha = 0f;
        
        // Store original scale
        Vector3 originalScale = element.uiContainer.transform.localScale;
        Vector3 startScale = originalScale * 0.7f;
        element.uiContainer.transform.localScale = startScale;
        
        // Fade in over time
        float elapsedTime = 0f;
        while (elapsedTime < fadeInDuration)
        {
            float normalizedTime = elapsedTime / fadeInDuration;
            float curveValue = fadeInCurve.Evaluate(normalizedTime);
            
            // Apply alpha and scale
            canvasGroup.alpha = curveValue;
            element.uiContainer.transform.localScale = Vector3.Lerp(startScale, originalScale, curveValue);
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Ensure we end at fully visible
        canvasGroup.alpha = 1f;
        element.uiContainer.transform.localScale = originalScale;
    }
    
    private void OnCollectibleButtonClicked(string collectibleID)
    {
        // Find the relevant element
        CollectibleUIElement element = collectibleElements.Find(e => e.collectibleID == collectibleID);
        
        if (element != null)
        {
            // Do something with the clicked collectible
            Debug.Log($"Collectible {collectibleID} was clicked: {element.description}");
            
            // Example: Show/hide description, play animation, etc.
            StartCoroutine(PulseElement(element));
        }
    }
    
    private System.Collections.IEnumerator PulseElement(CollectibleUIElement element)
    {
        if (element.collectibleImage != null)
        {
            Vector3 originalScale = element.collectibleImage.transform.localScale;
            
            // Change color
            Color originalColor = element.collectibleImage.color;
            element.collectibleImage.color = selectedColor;
            
            // Pulse animation
            float elapsed = 0f;
            float duration = 0.5f;
            
            while (elapsed < duration)
            {
                float scale = 1f + Mathf.Sin(elapsed * pulseSpeed * Mathf.PI) * pulseScale;
                element.collectibleImage.transform.localScale = originalScale * scale;
                
                elapsed += Time.deltaTime;
                yield return null;
            }
            
            // Reset to original state
            element.collectibleImage.transform.localScale = originalScale;
            element.collectibleImage.color = originalColor;
        }
    }
    
    // Helper method to check if an item has been collected
    public bool HasCollected(string collectibleID)
    {
        return collectedItems.Contains(collectibleID);
    }
    
    // Helper method to get the count of collected items
    public int GetCollectedCount()
    {
        return collectedItems.Count;
    }
}