using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BouncePad : MonoBehaviour
{
    [Header("Bounce Settings")]
    [SerializeField] private float bounceForce = 15f;
    [SerializeField] private float bounceMultiplier = 1.5f; // Multiplies the player's jump force
    [SerializeField] private AnimationCurve bounceCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    //[SerializeField] private float bounceDecayTime = 0.5f; // Time before bounce effect starts to decrease
    
    [Header("Visual Feedback")]
    [SerializeField] private bool useVisualFeedback = true;
    [SerializeField] private float squashAmount = 0.3f;
    [SerializeField] private float stretchAmount = 0.2f;
    [SerializeField] private float animationDuration = 0.4f;
    
    [Header("Sound")]
    [SerializeField] private AudioClip bounceSound;
    [SerializeField] private float volumeScale = 0.5f;
    
    private AudioSource audioSource;
    private Vector3 originalScale;
    private bool isAnimating = false;
    
    private void Awake()
    {
        // Make sure we have a collider and it's set as a trigger
        Collider col = GetComponent<Collider>();
        if (!col.isTrigger)
        {
            Debug.LogWarning("BouncePad collider should be set as a trigger. Setting now.");
            col.isTrigger = true;
        }
        
        originalScale = transform.localScale;
        
        // Set up audio source if we have a bounce sound
        if (bounceSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.clip = bounceSound;
            audioSource.playOnAwake = false;
            audioSource.volume = volumeScale;
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        // Check if the colliding object is the player
        PlayerMovement playerMovement = other.GetComponent<PlayerMovement>();
        if (playerMovement != null)
        {
            // Only bounce if the player is moving downward (landing on the pad)
            if (playerMovement.velocity.y <= 0)
            {
                ApplyBounce(playerMovement);
                if (useVisualFeedback)
                {
                    PlayBounceAnimation();
                }
                
                if (bounceSound != null && audioSource != null)
                {
                    audioSource.Play();
                }
            }
        }
    }
    
    private void ApplyBounce(PlayerMovement playerMovement)
    {
        // Calculate bounce force - either fixed or relative to player's jump force
        float jumpForceFromPlayer = playerMovement.jumpForce;
        float finalBounceForce = bounceForce;
        
        // If we want to use relative bounce (based on player's jump force)
        if (bounceMultiplier > 0)
        {
            finalBounceForce = Mathf.Sqrt(jumpForceFromPlayer * 2f * playerMovement.gravity) * bounceMultiplier;
        }
        
        // Apply the bounce velocity to the player
        playerMovement.velocity.y = finalBounceForce;
        
        // If the player has an animator, trigger jump animation
        Animator playerAnimator = playerMovement.GetComponentInChildren<Animator>();
        if (playerAnimator != null)
        {
            playerAnimator.SetBool("isJumping", true);
        }
    }
    
    private void PlayBounceAnimation()
    {
        if (!isAnimating)
        {
            isAnimating = true;
            StopAllCoroutines();
            StartCoroutine(AnimateBounce());
        }
    }
    
    private System.Collections.IEnumerator AnimateBounce()
    {
        // Initial squash
        float elapsed = 0f;
        float halfDuration = animationDuration * 0.4f;
        
        // Squash phase
        while (elapsed < halfDuration)
        {
            float t = elapsed / halfDuration;
            float curveValue = bounceCurve.Evaluate(t);
            
            transform.localScale = new Vector3(
                originalScale.x * (1 + squashAmount * curveValue),
                originalScale.y * (1 - squashAmount * curveValue),
                originalScale.z * (1 + squashAmount * curveValue)
            );
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // Stretch phase
        elapsed = 0f;
        while (elapsed < halfDuration * 1.5f)
        {
            float t = elapsed / (halfDuration * 1.5f);
            float curveValue = bounceCurve.Evaluate(t);
            
            transform.localScale = new Vector3(
                originalScale.x * (1 - stretchAmount * (1 - curveValue)),
                originalScale.y * (1 + stretchAmount * (1 - curveValue)),
                originalScale.z * (1 - stretchAmount * (1 - curveValue))
            );
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // Return to original scale
        transform.localScale = originalScale;
        isAnimating = false;
    }
    
    // Optional: Add a visual gizmo to make it easier to identify bounce pads in the editor
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0, 1, 0.5f, 0.5f); // Cyan-green
        
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            // Draw bounds with a slight upward arrow to indicate bounce direction
            Bounds bounds = col.bounds;
            Gizmos.DrawCube(bounds.center, bounds.size);
            
            Vector3 center = bounds.center;
            Vector3 top = center + Vector3.up * bounds.extents.y;
            Gizmos.DrawLine(top, top + Vector3.up * bounds.size.y * 0.5f);
            
            // Draw arrow head
            Vector3 arrowTop = top + Vector3.up * bounds.size.y * 0.5f;
            Gizmos.DrawLine(arrowTop, arrowTop + new Vector3(0.2f, -0.3f, 0));
            Gizmos.DrawLine(arrowTop, arrowTop + new Vector3(-0.2f, -0.3f, 0));
        }
    }
}