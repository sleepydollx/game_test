using UnityEngine;
using System.Collections;
public class HallucinationSpawner : MonoBehaviour
{
    [Header("Spawning")]
    public GameObject[] hallucinationPrefabs; 
    public float spawnRadius = 10f;
    public float minInterval = 15f;
    public float maxInterval = 40f;
    public float sanityThresholdToSpawn = 60f;

    [Header("Fade")]
    public float fadeInTime = 1.5f;
    public float lingerTime = 4f;
    public float fadeOutTime = 2f;

    [Header("Audio")]
    public AudioSource ambientSource;
    public AudioClip[] ambientHorrorClips;

    private SanitySystem playerSanity;
    private Transform player;
    private float spawnTimer;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        playerSanity = player?.GetComponent<SanitySystem>();
        spawnTimer = Random.Range(minInterval, maxInterval);

        if (ambientSource != null && ambientHorrorClips.Length > 0)
            StartCoroutine(PlayAmbientLoop());
    }

    void Update()
    {
        if (playerSanity == null || player == null) return;
        if (playerSanity.GetCurrentSanity() > sanityThresholdToSpawn) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnHallucination();
            spawnTimer = Random.Range(minInterval, maxInterval);

            // Hallucinations spawn more often at low sanity
            float sanityFactor = playerSanity.GetSanityPercent();
            spawnTimer *= Mathf.Lerp(0.3f, 1f, sanityFactor);
        }
    }

    void SpawnHallucination()
    {
        if (hallucinationPrefabs.Length == 0) return;

        // Pick a random spot around the player (not too close)
        Vector3 offset = Random.insideUnitSphere * spawnRadius;
        offset.y = 0;
        Vector3 spawnPos = player.position + offset.normalized * Random.Range(4f, spawnRadius);

        GameObject prefab = hallucinationPrefabs[Random.Range(0, hallucinationPrefabs.Length)];
        GameObject h = Instantiate(prefab, spawnPos, Quaternion.identity);

        // Face the player
        h.transform.LookAt(new Vector3(player.position.x, h.transform.position.y, player.position.z));

        StartCoroutine(FadeHallucination(h));
    }

    IEnumerator FadeHallucination(GameObject obj)
    {
        Renderer rend = obj.GetComponentInChildren<Renderer>();
        if (rend == null) { Destroy(obj, lingerTime); yield break; }

        Material mat = rend.material;
        Color col = mat.color;

        // Fade in
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.deltaTime;
            col.a = Mathf.Lerp(0f, 1f, t / fadeInTime);
            mat.color = col;
            yield return null;
        }

        yield return new WaitForSeconds(lingerTime);

        // Fade out
        t = 0f;
        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            col.a = Mathf.Lerp(1f, 0f, t / fadeOutTime);
            mat.color = col;
            yield return null;
        }

        Destroy(obj);
    }

    IEnumerator PlayAmbientLoop()
    {
        while (true)
        {
            float waitTime = Random.Range(20f, 60f);
            yield return new WaitForSeconds(waitTime);

            if (playerSanity != null && playerSanity.GetCurrentSanity() < sanityThresholdToSpawn)
            {
                AudioClip clip = ambientHorrorClips[Random.Range(0, ambientHorrorClips.Length)];
                ambientSource.PlayOneShot(clip, Random.Range(0.3f, 0.7f));
            }
        }
    }
}


public class JumpscareZone : MonoBehaviour
{
    [Header("Jumpscare")]
    public GameObject jumpscareObject;  // A face, figure, or image that pops up
    public float displayTime = 0.6f;
    public float sanityDrain = 20f;
    public bool oneTime = true;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip jumpscareSound;

    private bool triggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (oneTime && triggered) return;

        triggered = true;
        StartCoroutine(TriggerJumpscare(other.gameObject));
    }

    IEnumerator TriggerJumpscare(GameObject player)
    {
        if (jumpscareObject != null) jumpscareObject.SetActive(true);
        if (audioSource != null && jumpscareSound != null)
            audioSource.PlayOneShot(jumpscareSound);

        SanitySystem sanity = player.GetComponent<SanitySystem>();
        if (sanity != null) sanity.DrainSanity(sanityDrain);

        yield return new WaitForSeconds(displayTime);

        if (jumpscareObject != null) jumpscareObject.SetActive(false);
    }
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// Makes an object flicker or animate to create environmental horror tension.
/// Works on lights, meshes, and particle systems.
/// </summary>
public class EnvironmentHorrorEffect : MonoBehaviour
{
    public enum EffectType { LightFlicker, ObjectFlicker, RandomSound, SlowRotate }

    [Header("Effect")]
    public EffectType effectType = EffectType.LightFlicker;
    public float intensity = 1f;

    [Header("Light Flicker")]
    public Light targetLight;
    public float minIntensity = 0.3f;
    public float maxIntensity = 1.8f;

    [Header("Random Sound")]
    public AudioSource audioSource;
    public AudioClip[] soundClips;
    public float soundInterval = 30f;
    private float soundTimer;

    [Header("Rotation")]
    public float rotationSpeed = 5f;

    void Start()
    {
        soundTimer = soundInterval;
    }

    void Update()
    {
        switch (effectType)
        {
            case EffectType.LightFlicker:
                if (targetLight != null)
                    targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, Mathf.PerlinNoise(Time.time * 10f * intensity, 0f));
                break;

            case EffectType.ObjectFlicker:
                float noise = Mathf.PerlinNoise(Time.time * 8f * intensity, 42f);
                gameObject.SetActive(noise > 0.5f);
                break;

            case EffectType.RandomSound:
                soundTimer -= Time.deltaTime;
                if (soundTimer <= 0f && soundClips.Length > 0 && audioSource != null)
                {
                    audioSource.PlayOneShot(soundClips[Random.Range(0, soundClips.Length)], intensity);
                    soundTimer = soundInterval + Random.Range(-5f, 10f);
                }
                break;

            case EffectType.SlowRotate:
                transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
                break;
        }
    }
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// A checkpoint/safe room that restores sanity when the player enters.
/// Triggers only once per visit.
/// </summary>
public class SafeRoom : MonoBehaviour
{
    [Header("Safe Room")]
    public float sanityRestoreAmount = 30f;
    public float restoreSpeed = 5f;
    public AudioClip safeRoomAmbience;
    public Light roomLight;

    private bool playerInside = false;
    private SanitySystem playerSanity;
    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (!playerInside || playerSanity == null) return;
        playerSanity.RestoreSanity(restoreSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playerInside = true;
        playerSanity = other.GetComponent<SanitySystem>();

        if (audioSource != null && safeRoomAmbience != null)
        {
            audioSource.clip = safeRoomAmbience;
            audioSource.loop = true;
            audioSource.Play();
        }

        if (roomLight != null)
            roomLight.intensity = 2f;

        Debug.Log("[SafeRoom] Player entered a safe room.");
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        playerInside = false;
        playerSanity = null;

        if (audioSource != null) audioSource.Stop();
        if (roomLight != null) roomLight.intensity = 0.8f;
    }
}
