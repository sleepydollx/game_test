using UnityEngine;

/// <summary>
/// Base class for all interactable objects (doors, items, notes, switches).
/// Attach to any object the player should be able to interact with (press E).
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    [Header("Interaction")]
    public string promptText = "Press E to interact";
    public float interactRange = 2.5f;
    public bool oneTimeUse = false;

    protected bool hasBeenUsed = false;
    protected bool playerInRange = false;

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(KeyCode.E) && (!oneTimeUse || !hasBeenUsed))
        {
            Interact();
            if (oneTimeUse) hasBeenUsed = true;
        }
    }

    protected abstract void Interact();

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            InteractionPromptUI.Instance?.Show(promptText);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            InteractionPromptUI.Instance?.Hide();
        }
    }

    public bool CanInteract() => !oneTimeUse || !hasBeenUsed;
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// A door that can be opened/closed by pressing E.
/// </summary>
public class DoorInteractable : Interactable
{
    [Header("Door")]
    public float openAngle = 90f;
    public float openSpeed = 3f;
    public bool isOpen = false;
    public bool isLocked = false;
    public string requiredKeyName = "";

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip openClip;
    public AudioClip lockedClip;
    public AudioClip closeClip;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private bool isMoving = false;

    void Start()
    {
        closedRotation = transform.localRotation;
        openRotation = Quaternion.Euler(transform.localEulerAngles + new Vector3(0, openAngle, 0));
        promptText = "Press E to open door";
    }

    protected override void Interact()
    {
        if (isLocked)
        {
            // Check player inventory for key
            PlayerInventory inv = FindObjectOfType<PlayerInventory>();
            if (inv != null && inv.HasItem(requiredKeyName))
            {
                isLocked = false;
                ToggleDoor();
            }
            else
            {
                PlayClip(lockedClip);
                Debug.Log("[Door] Locked. Need: " + requiredKeyName);
            }
            return;
        }

        ToggleDoor();
    }

    void ToggleDoor()
    {
        isOpen = !isOpen;
        promptText = isOpen ? "Press E to close door" : "Press E to open door";
        PlayClip(isOpen ? openClip : closeClip);
        StopAllCoroutines();
        StartCoroutine(AnimateDoor(isOpen ? openRotation : closedRotation));

        // Alert nearby enemies
        EnemyAI[] enemies = FindObjectsOfType<EnemyAI>();
        foreach (var e in enemies)
            e.HearSound(transform.position, 1.2f);
    }

    System.Collections.IEnumerator AnimateDoor(Quaternion target)
    {
        while (Quaternion.Angle(transform.localRotation, target) > 0.5f)
        {
            transform.localRotation = Quaternion.Lerp(transform.localRotation, target, openSpeed * Time.deltaTime);
            yield return null;
        }
        transform.localRotation = target;
    }

    void PlayClip(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// A readable note/journal page the player can pick up.
/// Restores a small amount of sanity (story as comfort mechanic).
/// </summary>
public class NoteInteractable : Interactable
{
    [Header("Note")]
    [TextArea(3, 8)]
    public string noteContent = "Enter your note text here...";
    public string noteTitle = "Torn Page";
    public float sanityRestore = 5f;

    void Start()
    {
        oneTimeUse = true;
        promptText = $"Press E to read note";
    }

    protected override void Interact()
    {
        NoteUI.Instance?.ShowNote(noteTitle, noteContent);

        SanitySystem sanity = FindObjectOfType<SanitySystem>();
        if (sanity != null && sanityRestore > 0)
            sanity.RestoreSanity(sanityRestore);

        gameObject.SetActive(false);
    }
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// Minimal UI manager for showing interaction prompts.
/// Attach to a UI Text or TMP component on your Canvas.
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    public static InteractionPromptUI Instance { get; private set; }
    public UnityEngine.UI.Text promptLabel;

    void Awake()
    {
        Instance = this;
        Hide();
    }

    public void Show(string text)
    {
        if (promptLabel != null) { promptLabel.text = text; promptLabel.enabled = true; }
    }

    public void Hide()
    {
        if (promptLabel != null) promptLabel.enabled = false;
    }
}


// ──────────────────────────────────────────────────────────────────────────────


/// <summary>
/// Simple UI for displaying note text. Attach to a Canvas panel.
/// </summary>
public class NoteUI : MonoBehaviour
{
    public static NoteUI Instance { get; private set; }

    public GameObject notePanel;
    public UnityEngine.UI.Text titleLabel;
    public UnityEngine.UI.Text bodyLabel;

    void Awake()
    {
        Instance = this;
        if (notePanel != null) notePanel.SetActive(false);
    }

    void Update()
    {
        if (notePanel != null && notePanel.activeSelf && Input.GetKeyDown(KeyCode.E))
            CloseNote();
    }

    public void ShowNote(string title, string body)
    {
        if (titleLabel != null) titleLabel.text = title;
        if (bodyLabel  != null) bodyLabel.text  = body;
        if (notePanel  != null) notePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void CloseNote()
    {
        if (notePanel != null) notePanel.SetActive(false);
        Time.timeScale = 1f;
    }
}
