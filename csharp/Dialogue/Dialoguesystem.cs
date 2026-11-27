using UnityEngine;
using System.Collections;
using System.Collections.Generic;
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

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip typingSound;
    public AudioClip[] voiceClips;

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

    // ── Public API ─────────────────────────────────────────────────────────────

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

        StartCoroutine(TypeLine(line));
    }

    IEnumerator TypeLine(DialogueLine line)
    {
        isTyping = true;
        skipRequested = false;

        if (dialogueBodyLabel != null) dialogueBodyLabel.text = "";

        foreach (char c in line.text)
        {
            if (skipRequested)
            {
                if (dialogueBodyLabel != null) dialogueBodyLabel.text = line.text;
                break;
            }

            if (dialogueBodyLabel != null) dialogueBodyLabel.text += c;

            if (typingSound != null && audioSource != null && c != ' ')
                audioSource.PlayOneShot(typingSound, 0.15f);

            yield return new WaitForSecondsRealtime(typeSpeed);
        }

        isTyping = false;

        if (line.choices != null && line.choices.Length > 0)
            ShowChoices(line.choices);
    }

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
                choiceButtons[i].onClick.RemoveAllListeners ();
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

    void EndDialogue()
    {
        if (dialoguePanel != null) dialoguePanel.SetActive(false);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        onDialogueEnd?.Invoke();
    }
}

[System.Serializable]
public class DialogueLine
{
    public string speakerName;
    [TextArea(2, 5)]
    public string text;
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

public class DialogueTrigger : MonoBehaviour
{
    public DialogueSequence sequence;
    public bool oneTime = true;
    private bool triggered = false;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || (oneTime && triggered)) return;
        triggered = true;
        DialogueManager.Instance?.StartDialogue(sequence);
    }
}