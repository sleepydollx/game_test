using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public class SanitySystem : MonoBehaviour
{
    [Header("Sanity Settings")]
    public float maxSanity = 100f;
    public float passiveDrainRate = 1f;
    public float darknessDrainRate = 5f;       
    public float monsterProximityDrain = 15f;  

    [Header("Hallucination Thresholds")]
    [Tooltip("Below this value, minor effects begin (blur, sounds)")]
    public float minorEffectThreshold = 75f;
    [Tooltip("Below this, major hallucinations trigger")]
    public float majorEffectThreshold = 40f;
    [Tooltip("Below this, severe effects & game-over risk")]
    public float criticalThreshold = 15f;

    [Header("Post Processing")]
    public Volume postProcessVolume;

    [Header("Audio")]
    public AudioSource sanityAudioSource;
    public AudioClip[] whisperClips;
    public AudioClip heartbeatClip;

    private float currentSanity;
    private Vignette vignette;
    private ChromaticAberration chromaticAberration;
    private LensDistortion lensDistortion;
    private float whisperTimer = 0f;
    private float nextWhisperTime = 10f;

    void Start()
    {
        currentSanity = maxSanity;

        // Grab post-processing effects if volume is assigned
        if (postProcessVolume != null)
        {
            postProcessVolume.profile.TryGet(out vignette);
            postProcessVolume.profile.TryGet(out chromaticAberration);
            postProcessVolume.profile.TryGet(out lensDistortion);
        }
    }

    void Update()
    {
        // Passive drain
        DrainSanity(passiveDrainRate * Time.deltaTime);

        UpdateVisualEffects();
        HandleAudioEffects();
    }

public class SanityEffects : MonoBehaviour
{
    [Header("References")]
    public Volume postProcessVolume;
    public SanitySystem sanitySystem;

    [Header("Blur Settings")]
    [Tooltip("Sanity value at which blur starts kicking in")]
    public float blurStartThreshold = 75f;

    [Tooltip("Sanity value at which blur is at full intensity")]
    public float blurMaxThreshold = 20f;

    [Tooltip("Max gaussian blur radius at lowest sanity")]
    public float maxBlurRadius = 18f;

    [Tooltip("How smoothly the blur transitions")]
    public float lerpSpeed = 3f;

    private DepthOfField _dof;
    private float _targetBlur;

    void Start()
    {
        if (postProcessVolume == null)
        {
            Debug.LogError("[SanityEffects] No Volume assigned!");
            return;
        }

        if (!postProcessVolume.profile.TryGet(out _dof))
        {
            Debug.LogError("[SanityEffects] No Depth of Field override found in Volume profile!");
            return;
        }

        // Make sure DOF is in Gaussian mode
        _dof.mode.value = DepthOfFieldMode.Gaussian;
        _dof.mode.overrideState = true;
    }

    void Update()
    {
        if (sanitySystem == null || _dof == null) return;

        float sanity = sanitySystem.CurrentSanity; // ← adjust to match your property name

        _targetBlur = CalculateBlur(sanity);

        // Smoothly lerp to target blur
        float current = _dof.gaussianEnd.value;
        _dof.gaussianEnd.value = Mathf.Lerp(current, _targetBlur, Time.deltaTime * lerpSpeed);
        _dof.gaussianEnd.overrideState = true;
    }

    float CalculateBlur(float sanity)
    {
        // No blur above threshold
        if (sanity >= blurStartThreshold) return 0f;

        // Full blur below max threshold
        if (sanity <= blurMaxThreshold) return maxBlurRadius;

        // Interpolate between thresholds
        float t = 1f - Mathf.InverseLerp(blurMaxThreshold, blurStartThreshold, sanity);
        return Mathf.Lerp(0f, maxBlurRadius, t);
    }
}

    public void DrainSanity(float amount)
    {
        currentSanity -= amount;
        currentSanity = Mathf.Clamp(currentSanity, 0f, maxSanity);

        if (currentSanity <= 0f)
            TriggerGameOver();
    }

    public void RestoreSanity(float amount)
    {
        currentSanity += amount;
        currentSanity = Mathf.Min(currentSanity, maxSanity);
    }

    void UpdateVisualEffects()
    {
        float t = 1f - (currentSanity / maxSanity); // 0 = sane, 1 = insane

        if (vignette != null)
            vignette.intensity.value = Mathf.Lerp(0.2f, 0.7f, t);

        if (chromaticAberration != null)
            chromaticAberration.intensity.value = Mathf.Lerp(0f, 1f, t);

        if (lensDistortion != null)
            lensDistortion.intensity.value = Mathf.Lerp(0f, -0.5f, t);
    }

    void HandleAudioEffects()
    {
        if (sanityAudioSource == null) return;

        // Play heartbeat when sanity is critical
        if (currentSanity <= criticalThreshold && !sanityAudioSource.isPlaying && heartbeatClip != null)
        {
            sanityAudioSource.clip = heartbeatClip;
            sanityAudioSource.loop = true;
            sanityAudioSource.Play();
        }

        // Random whispers at minor threshold
        if (currentSanity <= minorEffectThreshold && whisperClips.Length > 0)
        {
            whisperTimer += Time.deltaTime;
            if (whisperTimer >= nextWhisperTime)
            {
                int index = Random.Range(0, whisperClips.Length);
                sanityAudioSource.PlayOneShot(whisperClips[index], 0.4f);
                whisperTimer = 0f;
                nextWhisperTime = Random.Range(8f, 20f);
            }
        }
    }

    void TriggerGameOver()
    {
        Debug.Log("GAME OVER: Player lost their mind.");
        // Hook into your GameManager here:
        // GameManager.Instance.TriggerEnding(EndingType.Insanity);
    }

    public float GetSanityPercent() => currentSanity / maxSanity;
    public float GetCurrentSanity() => currentSanity;

    public SanityLevel GetSanityLevel()
    {
        if (currentSanity > minorEffectThreshold) return SanityLevel.Stable;
        if (currentSanity > majorEffectThreshold) return SanityLevel.Unstable;
        if (currentSanity > criticalThreshold)    return SanityLevel.Deteriorating;
        return SanityLevel.Critical;
    }
}

public enum SanityLevel { Stable, Unstable, Deteriorating, Critical }
