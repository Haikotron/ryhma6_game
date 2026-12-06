using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Objective Sounds")]
    public AudioClip routeStarted;
    public AudioClip correctStall;
    public AudioClip routeCompleted;
    public AudioClip wrongStall;
    public AudioClip gameOver;

    [Header("UI Sounds")]
    public AudioClip buttonClick;

    [Header("Timer Sounds")]
    public AudioClip timeTicking;

    private AudioSource audioSource;
    private AudioSource tickingSource;

    [Header("Individual Sound Volumes")]
    [Range(0f, 1f)] public float routeStartedVolume = 0.3f;
    [Range(0f, 1f)] public float correctStallVolume = 0.3f;
    [Range(0f, 1f)] public float routeCompletedVolume = 0.3f;
    [Range(0f, 1f)] public float wrongStallVolume = 0.3f;
    [Range(0f, 1f)] public float gameOverVolume = 0.3f;
    [Range(0f, 1f)] public float buttonClickVolume = 0.3f;
    [Range(0f, 1f)] public float tickingVolume = 0.3f;

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        audioSource = GetComponent<AudioSource>();

        if (audioSource == null) {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        tickingSource = gameObject.AddComponent<AudioSource>();
        tickingSource.loop = false;
        tickingSource.playOnAwake = false;
        tickingSource.spatialBlend = 0f;
    }

    public void PlayRouteStarted() {
        PlaySound(routeStarted, routeStartedVolume);
    }

    public void PlayCorrectStall() {
        PlaySound(correctStall, correctStallVolume);
    }

    public void PlayRouteCompleted() {
        PlaySound(routeCompleted, routeCompletedVolume);
    }

    public void PlayWrongStall() {
        PlaySound(wrongStall, wrongStallVolume);
    }

    public void PlayGameOver() {
        PlaySound(gameOver, gameOverVolume);
    }

    public void PlayButtonClick() {
        PlaySound(buttonClick, buttonClickVolume);
    }

    public void StartTicking() {
        if (timeTicking == null)
            return;

        tickingSource.PlayOneShot(timeTicking, tickingVolume);
    }

    private void PlaySound(AudioClip clip, float volume) {
        if (clip == null)
            return;

        audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void SetSFXVolume(float volume) {
        audioSource.volume = Mathf.Clamp01(volume);
        tickingSource.volume = Mathf.Clamp01(volume);
    }
}