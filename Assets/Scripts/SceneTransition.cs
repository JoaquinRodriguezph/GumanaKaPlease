using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class SceneTransition : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string sceneToLoad = ""; // Name of the scene to load
    [SerializeField] private bool useSceneIndex = false; // If true, will use sceneIndex instead of sceneName
    [SerializeField] private int sceneIndex = 0; // Index of the scene to load
    
    [Header("Transition Settings")]
    [SerializeField] private bool useTransitionEffect = false;
    [SerializeField] private float transitionDelay = 0.5f;
    [SerializeField] private Animator transitionAnimator; // Optional animator for fancy transitions
    [SerializeField] private string triggerParameterName = "StartTransition";
    
    [Header("Button Configuration")]
    [SerializeField] private Button button; // Reference to the button
    [SerializeField] private bool disableButtonAfterClick = true;
    [SerializeField] private AudioClip clickSound;

    private AudioSource audioSource;
    
    private void Awake()
    {
        // Get button component if not assigned
        if (button == null)
        {
            button = GetComponent<Button>();
        }
        
        // Setup click sound if provided
        if (clickSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = clickSound;
            audioSource.playOnAwake = false;
        }
    }
    
    private void Start()
    {
        if (button != null)
        {
            // Add click listener
            button.onClick.AddListener(OnButtonClick);
        }
        else
        {
            Debug.LogError("No Button component found on " + gameObject.name);
        }
        
        // Check if scene exists
        if (!useSceneIndex && !string.IsNullOrEmpty(sceneToLoad))
        {
            bool sceneExists = false;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
                string sceneName = System.IO.Path.GetFileNameWithoutExtension(scenePath);
                if (sceneName == sceneToLoad)
                {
                    sceneExists = true;
                    break;
                }
            }
            
            if (!sceneExists)
            {
                Debug.LogWarning("Scene '" + sceneToLoad + "' is not in the build settings. Make sure to add it!");
            }
        }
    }
    
    public void OnButtonClick()
    {
        // Play sound if available
        if (audioSource != null && clickSound != null)
        {
            audioSource.Play();
        }
        
        // Disable button to prevent multiple clicks
        if (disableButtonAfterClick && button != null)
        {
            button.interactable = false;
        }
        
        if (useTransitionEffect && transitionAnimator != null)
        {
            // Start transition animation
            transitionAnimator.SetTrigger(triggerParameterName);
            
            // Load scene after delay
            Invoke("LoadScene", transitionDelay);
        }
        else
        {
            // Load scene immediately
            LoadScene();
        }
    }
    
    private void LoadScene()
    {
        try
        {
            if (useSceneIndex)
            {
                SceneManager.LoadScene(sceneIndex);
            }
            else
            {
                SceneManager.LoadScene(sceneToLoad);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to load scene: " + e.Message);
            
            // Re-enable button if there was an error
            if (button != null)
            {
                button.interactable = true;
            }
        }
    }
    
    // Public method to set the scene name at runtime if needed
    public void SetSceneToLoad(string sceneName)
    {
        sceneToLoad = sceneName;
        useSceneIndex = false;
    }
    
    // Public method to set the scene index at runtime if needed
    public void SetSceneIndex(int index)
    {
        sceneIndex = index;
        useSceneIndex = true;
    }
}