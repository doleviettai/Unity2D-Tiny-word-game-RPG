using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("UI References")]
    public CanvasGroup canvasGroup;
    public Image portrait;
    public TMP_Text actorName;
    public TMP_Text dialogueText;

    [Header("Default Dialogue")]
    // Kept public so the dialogue already assigned in the scene remains valid.
    public DialogueSO currentDialogue;

    public bool isDialogueActive;

    private DialogueSO activeDialogue;
    private int dialogueIndex;
    private int dialogueStartedFrame = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SetDialogueVisible(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (isDialogueActive && Time.frameCount != dialogueStartedFrame && Input.GetButtonDown("Interact"))
            AdvanceDialogue();
    }

    public void StartDialogue(DialogueSO dialogueSO)
    {
        if (isDialogueActive)
            return;

        if (dialogueSO == null)
            dialogueSO = currentDialogue;

        if (dialogueSO == null)
        {
            Debug.LogWarning("No dialogue is assigned to this NPC or the DialogueManager.", this);
            return;
        }

        if (dialogueSO.lines == null || dialogueSO.lines.Length == 0)
        {
            Debug.LogWarning($"Dialogue '{dialogueSO.name}' has no lines.", dialogueSO);
            return;
        }

        if (portrait == null || actorName == null || dialogueText == null)
        {
            Debug.LogError("DialogueManager is missing one or more UI references.", this);
            return;
        }

        activeDialogue = dialogueSO;
        dialogueIndex = 0;
        dialogueStartedFrame = Time.frameCount;
        isDialogueActive = true;
        ShowDialogue();
    }

    public void AdvanceDialogue()
    {
        if (!isDialogueActive || activeDialogue == null)
            return;

        if (dialogueIndex < activeDialogue.lines.Length)
        {
            ShowDialogue();
        }
        else
        {
            EndDialogue();
        }
    }

    private void EndDialogue()
    {
        activeDialogue = null;
        dialogueIndex = 0;
        isDialogueActive = false;
        SetDialogueVisible(false);
    }

    private void ShowDialogue()
    {
        if (activeDialogue == null || dialogueIndex < 0 || dialogueIndex >= activeDialogue.lines.Length)
        {
            EndDialogue();
            return;
        }

        DialogueLine line = activeDialogue.lines[dialogueIndex];
        if (line == null || line.speaker == null)
        {
            Debug.LogError($"Dialogue line {dialogueIndex} has no speaker assigned.", activeDialogue);
            EndDialogue();
            return;
        }

        portrait.sprite = line.speaker.portrait;
        actorName.text = line.speaker.actorName;

        dialogueText.text = line.text ?? string.Empty;

        dialogueIndex++;
        SetDialogueVisible(true);
    }

    private void SetDialogueVisible(bool visible)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
            return;
        }

        // Existing scene UI may not have a CanvasGroup assigned.
        if (portrait != null) portrait.enabled = visible;
        if (actorName != null) actorName.enabled = visible;
        if (dialogueText != null) dialogueText.enabled = visible;
    }
}
