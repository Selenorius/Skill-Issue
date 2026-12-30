using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Displays a full-screen startup splash overlay (matching Page 1 of the GDD),
/// rotates an optional loading spinner, holds briefly, and fades out smoothly.
/// Attach this to a SplashOverlay Panel placed as the LAST child of AppCanvas.
/// Uses IPointerClickHandler so tap-to-skip works with both Old and New Unity Input Systems.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class SplashScreenController : MonoBehaviour, IPointerClickHandler
{
    [Header("Timing (Seconds)")]
    [SerializeField] private float holdDuration = 1.4f;
    [SerializeField] private float fadeDuration = 0.5f;

    [Header("Optional Spinner")]
    [SerializeField] private RectTransform spinnerTransform;
    [SerializeField] private float spinnerSpeed = -180f; // Negative = clockwise

    [Header("Behavior")]
    [SerializeField] private bool allowTapToSkip = true;

    private CanvasGroup _canvasGroup;
    private float _timer;
    private bool _isFading;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
        _canvasGroup.alpha = 1f;
        _canvasGroup.interactable = true;
        _canvasGroup.blocksRaycasts = true;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (spinnerTransform != null)
        {
            spinnerTransform.Rotate(0f, 0f, spinnerSpeed * dt);
        }

        if (!_isFading)
        {
            _timer += dt;
            if (_timer >= holdDuration)
            {
                StartFade();
            }
            return;
        }

        if (fadeDuration <= 0f)
        {
            FinishSplash();
            return;
        }

        _timer += dt;
        float progress = Mathf.Clamp01(_timer / fadeDuration);
        _canvasGroup.alpha = 1f - progress;

        if (progress >= 1f)
        {
            FinishSplash();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (allowTapToSkip && !_isFading)
        {
            StartFade();
        }
    }

    private void StartFade()
    {
        _isFading = true;
        _timer = 0f;
        // Let clicks pass through to the game as soon as fade-out starts.
        _canvasGroup.blocksRaycasts = false;
    }

    private void FinishSplash()
    {
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;
        _canvasGroup.blocksRaycasts = false;
        gameObject.SetActive(false);
    }
}