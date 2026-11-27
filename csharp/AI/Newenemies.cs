using UnityEngine;
using System.Collections;
public class TheWatcher : MonoBehaviour
{
    [Header("Detection")]
    public float awarenessRadius = 15f;
    public float eyeContactRadius = 8f;
    public float fieldOfView = 60f;

    [Header("Sanity Drain")]
    public float passiveDrainNearby = 2f;           public float eyeContactDrainRate = 25f;     // Drains fast when player looks at it
    public float maxEyeContactTime = 5f;        // After this, triggers a scare event

    [Header("Movement")]
    public bool canMove = false;
    public float moveSpeed = 0.5f;
    public float moveRadius = 3f;
    private Vector3 originPosition;

    [Header("Effects")]
    public AudioSource audioSource;
    public AudioClip watchingSound;
    public AudioClip scareSound;
    public GameObject warningVFX;   // e.g. pulsing red outline on the watcher

    [Header("Animation")]
    public Animator animator;

    private Transform player;
    private SanitySystem playerSanity;
    private Camera playerCamera;
    private float eyeContactTimer = 0f;
    private bool isLookingAtWatcher = false;
    private bool scareFired = false;
    private float moveTimer = 0f;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player != null)
        {
            playerSanity = player.GetComponent<SanitySystem>();
            playerCamera = player.GetComponentInChildren<Camera>();
        }

        originPosition = transform.position;
        if (warningVFX != null) warningVFX.SetActive(false);
    }

    void Update()
    {
        if (player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);

        // Always face the player slowly
        FacePlayer();

        if (dist <= awarenessRadius)
        {
            // Passive drain
            playerSanity?.DrainSanity(passiveDrainNearby * Time.deltaTime);

            // Check eye contact
            isLookingAtWatcher = IsPlayerLookingAtMe(dist);

            if (isLookingAtWatcher)
            {
                eyeContactTimer += Time.deltaTime;
                playerSanity?.DrainSanity(eyeContactDrainRate * Time.deltaTime);

                if (warningVFX != null) warningVFX.SetActive(true);
                PlayWatchingSound();

                if (eyeContactTimer >= maxEyeContactTime && !scareFired)
                    StartCoroutine(TriggerScareEvent());
            }
            else
            {
                eyeContactTimer = Mathf.Max(eyeContactTimer - Time.deltaTime * 2f, 0f);
                if (warningVFX != null) warningVFX.SetActive(false);
            }
        }

        if (canMove) HandlePatrolMove();
    }

    bool IsPlayerLookingAtMe(float dist)
    {
        if (playerCamera == null || dist > eyeContactRadius) return false;

        // Cast a ray from the player's camera toward this watcher
        Vector3 dirToWatcher = (transform.position - playerCamera.transform.position).normalized;
        float angle = Vector3.Angle(playerCamera.transform.forward, dirToWatcher);

        if (angle > fieldOfView / 2f) return false;

        // Check for obstructions
        RaycastHit hit;
        if (Physics.Raycast(playerCamera.transform.position, dirToWatcher, out hit, eyeContactRadius))
            return hit.transform == transform || hit.transform.IsChildOf(transform);

        return false;
    }

    void FacePlayer()
    {
        Vector3 dir = (player.position - transform.position);
        dir.y = 0;
        if (dir == Vector3.zero) return;
        Quaternion target = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 2f);
    }

    void HandlePatrolMove()
    {
        moveTimer -= Time.deltaTime;
        if (moveTimer <= 0f)
        {
            Vector3 offset = Random.insideUnitSphere * moveRadius;
            offset.y = 0;
            StartCoroutine(SlideToPosition(originPosition + offset));
            moveTimer = Random.Range(5f, 12f);
        }
    }

    IEnumerator SlideToPosition(Vector3 target)
    {
        float elapsed = 0f;
        Vector3 start = transform.position;
        float duration = Vector3.Distance(start, target) / moveSpeed;

        while (elapsed < duration)
        {
            transform.position = Vector3.Lerp(start, target, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.position = target;
    }

    IEnumerator TriggerScareEvent()
    {
        scareFired = true;
        eyeContactTimer = 0f;

        if (audioSource != null && scareSound != null)
            audioSource.PlayOneShot(scareSound);

        playerSanity?.DrainSanity(30f);

        if (animator != null) animator.SetTrigger("Scare");

        yield return new WaitForSeconds(3f);
        scareFired = false;
    }

    void PlayWatchingSound()
    {
        if (audioSource == null || watchingSound == null) return;
        if (!audioSource.isPlaying)
        {
            audioSource.clip = watchingSound;
            audioSource.loop = true;
            audioSource.Play();
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.2f);
        Gizmos.DrawWireSphere(transform.position, awarenessRadius);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, eyeContactRadius);
    }
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// THE MIMIC — Third enemy type. Disguises itself as an ordinary object.
/// Stays still until the player gets close, then reveals itself.
/// </summary>
public class TheMimic : MonoBehaviour
{
    [Header("Disguise")]
    public GameObject disguiseMesh;     // The "normal" object appearance (e.g. a chair)
    public GameObject trueMesh;         // The monster's true form
    public float revealDistance = 3f;
    public float revealDelay = 0.5f;

    [Header("After Reveal")]
    public float chaseSpeed = 7f;
    public float chaseDuration = 8f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip revealSound;
    public AudioClip chaseSound;

    private bool revealed = false;
    private Transform player;
    private SanitySystem playerSanity;
    private UnityEngine.AI.NavMeshAgent agent;

    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player")?.transform;
        playerSanity = player?.GetComponent<SanitySystem>();
        agent = GetComponent<UnityEngine.AI.NavMeshAgent>();

        if (trueMesh != null) trueMesh.SetActive(false);
        if (agent != null) agent.enabled = false;
    }

    void Update()
    {
        if (revealed || player == null) return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= revealDistance)
            StartCoroutine(Reveal());
    }

    IEnumerator Reveal()
    {
        revealed = true;

        yield return new WaitForSeconds(revealDelay);

        if (disguiseMesh != null) disguiseMesh.SetActive(false);
        if (trueMesh != null) trueMesh.SetActive(true);

        if (audioSource != null && revealSound != null)
            audioSource.PlayOneShot(revealSound);

        playerSanity?.DrainSanity(35f);

        // Chase!
        if (agent != null)
        {
            agent.enabled = true;
            agent.speed = chaseSpeed;

            if (audioSource != null && chaseSound != null)
            {
                audioSource.clip = chaseSound;
                audioSource.loop = true;
                audioSource.Play();
            }

            float elapsed = 0f;
            while (elapsed < chaseDuration && player != null)
            {
                agent.SetDestination(player.position);
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Give up — despawn or return to disguise
            agent.enabled = false;
            if (audioSource != null) audioSource.Stop();
            gameObject.SetActive(false);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, revealDistance);
    }
}