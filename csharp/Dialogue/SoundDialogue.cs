using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ============================================================
//  UPDATED DIALOGUE SYSTEM — WITH PER-LINE SOUND EFFECTS
//
//  Each DialogueLine now has:
//    speakerName  — who is talking
//    text         — what they say
//    voiceClip    — a sound that plays when this line starts
//    soundEffect  — an extra sound effect (gasp, door slam, etc.)
//    typingSound  — override the default typing sound for this line
//    pauseBefore  — seconds of silence before this line plays
// ============================================================


// ── UPDATED DATA STRUCTURES ───────────────────────────────────────────────────

[System.Serializable]
public class DialogueLine
{
    [Header("Speaker")]
    public string speakerName = "";

    [Header("Text")]
    [TextArea(2, 5)]
    public string text = "";

    [Header("Sound Effects")]
    [Tooltip("Voice clip that plays at the start of this line (e.g. a gasp, grunt, scream)")]
    public AudioClip voiceClip;

    [Tooltip("Extra sound effect played at the same time as the voice (e.g. door slam, thunder)")]
    public AudioClip soundEffect;

    [Tooltip("Overrides the default typing sound just for this line. Leave empty to use default.")]
    public AudioClip customTypingSound;

    [Tooltip("Seconds of silence before this line appears. Good for dramatic pauses.")]
    public float pauseBefore = 0f;

    [Tooltip("Volume for the voice clip (0 to 1)")]
    [Range(0f, 1f)]
    public float voiceVolume = 1f;

    [Tooltip("Volume for the sound effect (0 to 1)")]
    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    [Header("Choices (optional)")]
    public DialogueChoice[] choices;
}

[System.Serializable]
public class DialogueChoice
{
    public string choiceText;
    public DialogueLine[] branchLines;
    public UnityEngine.Events.UnityEvent onSelect;
}

[CreateAssetMenu(fileName = "NewDialogue", menuName = "Horror/Dialogue Sequence")]
public class DialogueSequence : ScriptableObject
{
    public string sequenceId;
    public DialogueLine[] lines;
}


// ── UPDATED DIALOGUE MANAGER ──────────────────────────────────────────────────

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI")]
    public GameObject dialoguePanel;
    public UnityEngine.UI.Text speakerNameLabel;
    public UnityEngine.UI.Text dialogueBodyLabel;
    public UnityEngine.UI.Button continueButton;
    public GameObject choicePanel;
    public UnityEngine.UI.Button[] choiceButtons;

    [Header("Typewriter")]
    public float typeSpeed = 0.04f;

    [Header("Audio Sources")]
    [Tooltip("Plays the typing tick sound")]
    public AudioSource typingAudioSource;

    [Tooltip("Plays the speaker's voice clip")]
    public AudioSource voiceAudioSource;

    [Tooltip("Plays sound effects (door slams, thunder, etc.)")]
    public AudioSource sfxAudioSource;

    [Header("Default Sounds")]
    [Tooltip("Default typing tick — used unless a line overrides it")]
    public AudioClip defaultTypingSound;

    private Queue<DialogueLine> lineQueue = new Queue<DialogueLine>();
    private bool isTyping = false;
    private bool skipRequested = false;
    private System.Action onDialogueEnd;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    public void StartDialogue(DialogueSequence sequence, System.Action onEnd = null)
    {
        lineQueue.Clear();
        foreach (var line in sequence.lines)
            lineQueue.Enqueue(line);

        onDialogueEnd = onEnd;

        if (dialoguePanel != null) dialoguePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        DisplayNextLine();
    }

    public void DisplayNextLine()
    {
        if (isTyping) { skipRequested = true; return; }
        if (lineQueue.Count == 0) { EndDialogue(); return; }

        DialogueLine line = lineQueue.Dequeue();

        if (speakerNameLabel != null)
            speakerNameLabel.text = line.speakerName;

        StartCoroutine(PlayLine(line));
    }

    IEnumerator PlayLine(DialogueLine line)
    {
        isTyping = true;
        skipRequested = false;

        // 1. Pause before line (dramatic silence)
        if (line.pauseBefore > 0f)
            yield return new WaitForSecondsRealtime(line.pauseBefore);

        // 2. Play voice clip at the START of the line
        if (line.voiceClip != null && voiceAudioSource != null)
            voiceAudioSource.PlayOneShot(line.voiceClip, line.voiceVolume);

        // 3. Play sound effect at the START of the line
        if (line.soundEffect != null && sfxAudioSource != null)
            sfxAudioSource.PlayOneShot(line.soundEffect, line.sfxVolume);

        // 4. Pick typing sound — custom or default
        AudioClip activeTypingSound = line.customTypingSound != null
            ? line.customTypingSound
            : defaultTypingSound;

        // 5. Typewriter effect
        if (dialogueBodyLabel != null) dialogueBodyLabel.text = "";

        foreach (char c in line.text)
        {
            if (skipRequested)
            {
                // Skip to full text immediately
                if (dialogueBodyLabel != null) dialogueBodyLabel.text = line.text;

                // Still play voice if skipping past it
                if (line.voiceClip != null && voiceAudioSource != null
                    && !voiceAudioSource.isPlaying)
                    voiceAudioSource.PlayOneShot(line.voiceClip, line.voiceVolume);

                break;
            }

            if (dialogueBodyLabel != null) dialogueBodyLabel.text += c;

            // Play typing tick on each character (skip spaces)
            if (c != ' ' && activeTypingSound != null && typingAudioSource != null)
                typingAudioSource.PlayOneShot(activeTypingSound, 0.15f);

            yield return new WaitForSecondsRealtime(typeSpeed);
        }

        isTyping = false;

        // Show choices if this line has them
        if (line.choices != null && line.choices.Length > 0)
            ShowChoices(line.choices);
    }

    // ── Choices ───────────────────────────────────────────────────────────────

    void ShowChoices(DialogueChoice[] choices)
    {
        if (choicePanel != null) choicePanel.SetActive(true);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            if (i < choices.Length)
            {
                choiceButtons[i].gameObject.SetActive(true);
                int idx = i;
                choiceButtons[i].GetComponentInChildren<UnityEngine.UI.Text>().text = choices[i].choiceText;
                choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => SelectChoice(choices[idx]));
            }
            else
            {
                choiceButtons[i].gameObject.SetActive(false);
            }
        }
    }

    void SelectChoice(DialogueChoice choice)
    {
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(true);

        if (choice.branchLines != null)
            foreach (var line in choice.branchLines)
                lineQueue.Enqueue(line);

        choice.onSelect?.Invoke();
        DisplayNextLine();
    }

    // ── End ───────────────────────────────────────────────────────────────────

    void EndDialogue()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);

        // Stop any lingering audio
        voiceAudioSource?.Stop();
        typingAudioSource?.Stop();

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        onDialogueEnd?.Invoke();
    }
}


// ── EXAMPLE: Dialogue with sound effects assigned in code ─────────────────────
// You can also assign these in the Unity Inspector on a ScriptableObject.

public static class SoundDialogueExamples
{
    // HOW TO USE IN CODE:
    // Drag your AudioClip assets into Resources/Audio/ folder
    // Then load them like this, or just assign them in the Inspector

    public static DialogueSequence DianaAndIrmaExample()
    {
        var seq = ScriptableObject.CreateInstance<DialogueSequence>();
        seq.sequenceId = "diana_irma_scene";
        seq.lines = new DialogueLine[]
        {
            new DialogueLine
            {
                speakerName = "Diana",
                text = "Irma? What the hell you're doing here?",
                // ↓ Drag your AudioClip in the Inspector, or load it here:
                voiceClip    = null,   // e.g. Resources.Load<AudioClip>("Audio/Diana_Shocked")
                soundEffect  = null,   // e.g. Resources.Load<AudioClip>("Audio/DoorCreak")
                pauseBefore  = 0f,
                voiceVolume  = 1f,
            },
            new DialogueLine
            {
                speakerName = "Diana",
                text = "You can always talk to me, you know?",
                voiceClip    = null,   // Diana's gentle voice clip
                soundEffect  = null,
                pauseBefore  = 0.5f,   // half second pause before this line
                voiceVolume  = 0.8f,
            },
            new DialogueLine
            {
                speakerName = "Irma",
                text = "I don't need your fake ass sympathy. I need to find a way out of here.",
                voiceClip    = null,   // Irma's angry voice clip
                soundEffect  = null,   // e.g. a chair scraping sound
                pauseBefore  = 0f,
                voiceVolume  = 1f,
            },
            new DialogueLine
            {
                speakerName = "Diana",
                text = "I know. But you have to be careful. This place isn't safe.",
                voiceClip    = null,
                soundEffect  = null,   // e.g. distant thunder sfx
                pauseBefore  = 0.3f,
                voiceVolume  = 0.9f,
            },
            new DialogueLine
            {
                speakerName = "Diana",
                text = "There are things in this house. Things that want to hurt you.",
                voiceClip    = null,
                soundEffect  = null,   // e.g. a low rumble or heartbeat
                pauseBefore  = 1f,     // long dramatic pause before this warning
                voiceVolume  = 1f,
            },
        };
        return seq;
    }
}