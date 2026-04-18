using UnityEngine;
using UnityEngine.UI;

public class SoundController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Button soundButton;
    [SerializeField] private GameObject volumeSliderContainer;
    [SerializeField] private Slider volumeSlider;
    
    [Header("Audio Settings")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] [Range(0f, 1f)] private float defaultVolume = 0.75f;
    [SerializeField] private bool saveBetweenSessions = true;
    [SerializeField] private string volumePrefsKey = "MusicVolume";
    
    [Header("Animation")]
    [SerializeField] private bool useAnimation = true;
    [SerializeField] private float animationDuration = 0.25f;
    [SerializeField] private AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private bool isSliderVisible = false;
    
    private void Awake()
    {
        // Initialize references if not set
        if (soundButton == null)
        {
            soundButton = GetComponent<Button>();
        }
        
        if (musicSource == null)
        {
            // Try to find a music source in the scene
            musicSource = FindFirstObjectByType<AudioSource>();
            if (musicSource == null)
            {
                Debug.LogWarning("No AudioSource assigned or found in scene. Creating one.");
                GameObject musicObj = new GameObject("Music Source");
                musicSource = musicObj.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.playOnAwake = true;
            }
        }
        
        // Check if we have all necessary components
        if (volumeSlider == null)
        {
            Debug.LogError("Volume Slider is not assigned! Please assign it in the inspector.");
        }
        
        if (volumeSliderContainer == null && volumeSlider != null)
        {
            volumeSliderContainer = volumeSlider.gameObject;
        }
    }
    
    private void Start()
    {
        // Hide slider at start
        if (volumeSliderContainer != null)
        {
            volumeSliderContainer.SetActive(false);
        }
        
        // Load or set default volume
        float startVolume = defaultVolume;
        if (saveBetweenSessions && PlayerPrefs.HasKey(volumePrefsKey))
        {
            startVolume = PlayerPrefs.GetFloat(volumePrefsKey);
        }
        
        // Set initial volume
        SetVolume(startVolume);
        if (volumeSlider != null)
        {
            volumeSlider.value = startVolume;
        }
        
        // Add button listener
        if (soundButton != null)
        {
            soundButton.onClick.AddListener(ToggleVolumeSlider);
        }
        
        // Add slider listener
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }
    }
    
    private void ToggleVolumeSlider()
    {
        if (volumeSliderContainer == null) return;
        
        isSliderVisible = !isSliderVisible;
        
        if (useAnimation)
        {
            if (isSliderVisible)
            {
                volumeSliderContainer.SetActive(true);
                StartCoroutine(AnimateSlider(0f, 1f));
            }
            else
            {
                StartCoroutine(AnimateSlider(1f, 0f, () => volumeSliderContainer.SetActive(false)));
            }
        }
        else
        {
            volumeSliderContainer.SetActive(isSliderVisible);
        }
    }
    
    private void SetVolume(float volume)
    {
        if (musicSource != null)
        {
            musicSource.volume = volume;
        }
        
        // Save volume if enabled
        if (saveBetweenSessions)
        {
            PlayerPrefs.SetFloat(volumePrefsKey, volume);
            PlayerPrefs.Save();
        }
    }
    
    private System.Collections.IEnumerator AnimateSlider(float startAlpha, float endAlpha, System.Action onComplete = null)
    {
        CanvasGroup canvasGroup = volumeSliderContainer.GetComponent<CanvasGroup>();
        
        // Add CanvasGroup if it doesn't exist
        if (canvasGroup == null)
        {
            canvasGroup = volumeSliderContainer.AddComponent<CanvasGroup>();
        }
        
        // Set initial alpha
        canvasGroup.alpha = startAlpha;
        
        // Animate over time
        float elapsedTime = 0f;
        while (elapsedTime < animationDuration)
        {
            float normalizedTime = elapsedTime / animationDuration;
            float curveValue = animationCurve.Evaluate(normalizedTime);
            
            // Apply interpolated alpha value
            canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, curveValue);
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Ensure final alpha is set
        canvasGroup.alpha = endAlpha;
        
        // Call completion callback if provided
        if (onComplete != null)
        {
            onComplete();
        }
    }
    
    // Public method to set volume from external scripts
    public void SetMusicVolume(float volume)
    {
        if (volumeSlider != null)
        {
            volumeSlider.value = volume;
        }
        else
        {
            SetVolume(volume);
        }
    }
    
    // Public method to get current volume
    public float GetMusicVolume()
    {
        return musicSource != null ? musicSource.volume : 0f;
    }
    
    // Public method to toggle mute
    public void ToggleMute()
    {
        if (musicSource != null)
        {
            musicSource.mute = !musicSource.mute;
        }
    }
}