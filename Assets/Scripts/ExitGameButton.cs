using UnityEngine;
using UnityEngine.UI;

public class ExitGameButton : MonoBehaviour
{
    [Header("Button Configuration")]
    [SerializeField] private Button exitButton; // Reference to the button
    [SerializeField] private bool showConfirmation = false;
    [SerializeField] private GameObject confirmationPanel;
    [SerializeField] private AudioClip clickSound;
    
    [Header("Optional Effects")]
    [SerializeField] private float exitDelay = 0.5f;
    [SerializeField] private Animator exitAnimator;
    [SerializeField] private string animationTriggerName = "ExitGame";
    
    private AudioSource audioSource;
    
    private void Awake()
    {
        // Get button component if not assigned
        if (exitButton == null)
        {
            exitButton = GetComponent<Button>();
        }
        
        // Set up audio source if needed
        if (clickSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = clickSound;
            audioSource.playOnAwake = false;
        }
        
        // If using confirmation but no panel assigned, disable confirmation
        if (showConfirmation && confirmationPanel == null)
        {
            Debug.LogWarning("Confirmation enabled but no panel assigned. Disabling confirmation.");
            showConfirmation = false;
        }
        
        // Hide confirmation panel at start if it exists
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
    }
    
    private void Start()
    {
        if (exitButton != null)
        {
            // Add click listener
            exitButton.onClick.AddListener(OnExitButtonClicked);
        }
        else
        {
            Debug.LogError("No Button component found on " + gameObject.name);
        }
    }
    
    public void OnExitButtonClicked()
    {
        // Play sound if assigned
        if (audioSource != null && clickSound != null)
        {
            audioSource.Play();
        }
        
        if (showConfirmation && confirmationPanel != null)
        {
            // Show confirmation panel instead of exiting immediately
            confirmationPanel.SetActive(true);
        }
        else
        {
            // Exit the game directly
            ExitGame();
        }
    }
    
    public void ConfirmExit()
    {
        // For use with confirmation panel's "Yes" button
        ExitGame();
    }
    
    public void CancelExit()
    {
        // For use with confirmation panel's "No" button
        if (confirmationPanel != null)
        {
            confirmationPanel.SetActive(false);
        }
    }
    
    private void ExitGame()
    {
        // If we have an exit animation, play it first
        if (exitAnimator != null && !string.IsNullOrEmpty(animationTriggerName))
        {
            exitAnimator.SetTrigger(animationTriggerName);
            Invoke("QuitApplication", exitDelay);
        }
        else
        {
            // Exit immediately
            QuitApplication();
        }
    }
    
    private void QuitApplication()
    {
        #if UNITY_EDITOR
        // If in editor, stop play mode
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        // If in built game, exit application
        Application.Quit();
        #endif
        
        Debug.Log("Game exited!");
    }
}