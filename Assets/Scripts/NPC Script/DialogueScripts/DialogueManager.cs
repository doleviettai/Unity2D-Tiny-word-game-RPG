using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class DialogueManager : MonoBehaviour
{
    [Header("UI References")]
    public CanvasGroup canvasGroup;
    public Image portrait;
    public TMP_Text actorName;
    public TMP_Text dialogueText;
    public Button[] choiceButtons;
    public Button closeButton;
    [SerializeField, Min(0f)] private float reentryCooldown = 0.15f;

    public static DialogueManager Instance { get; private set; }
    public bool isDialogueActive { get; private set; }

    private DialogueSO rootDialogue;
    private DialogueSO currentDialogue;
    private NPC_Talk currentNpc;
    private int dialogueIndex;
    private int dialogueStartFrame = -1;
    private float lastDialogueEndTime = float.NegativeInfinity;
    private bool dialogueCompleted;
    private bool choicesVisible;
    private bool closeChoiceVisible;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(transform.root.gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(transform.root.gameObject);
        SetDialogueVisible(false);
        ClearChoices();

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(EndDialogue);
            closeButton.onClick.AddListener(EndDialogue);
        }
    }

    private void Update()
    {
        if (!isDialogueActive || Time.frameCount == dialogueStartFrame) return;
        if (canvasGroup == null || !canvasGroup.gameObject.activeInHierarchy || canvasGroup.alpha < .5f)
        { CancelDialogue(); return; }

        if (Input.GetKeyDown(KeyCode.L)) EndDialogue();
        else if (Input.GetKeyDown(KeyCode.K)) AdvanceDialogue();
    }

    public bool CanStartDialogue()
    {
        return !isDialogueActive && GameplayModal.CanInteract &&
               Time.unscaledTime - lastDialogueEndTime >= reentryCooldown;
    }

    public void StartDialogue(DialogueSO dialogue, NPC_Talk npc)
    {
        if (!CanStartDialogue() || !IsValid(dialogue) || !dialogue.IsConditionMet())
            return;

        if (!GameplayModal.TryOpen(this, EndDialogue)) return;
        rootDialogue = dialogue;
        currentNpc = npc;
        dialogueCompleted = false;
        DisplayNode(dialogue);
    }

    public bool IsDialogueFor(NPC_Talk npc) => currentNpc == npc;

    public void AdvanceDialogue()
    {
        if (!isDialogueActive || currentDialogue == null) return;

        if (dialogueIndex < currentDialogue.lines.Length)
        {
            ShowCurrentLine();
            return;
        }

        if (HasOptions(currentDialogue))
        {
            if (!choicesVisible) ShowChoices();
            return;
        }

        if (!closeChoiceVisible)
        {
            ShowCloseChoice();
            return;
        }

        dialogueCompleted = true;
        EndDialogue();
    }

    private void DisplayNode(DialogueSO dialogue)
    {
        if (!IsValid(dialogue) || !dialogue.IsConditionMet())
        {
            Debug.LogWarning("Dialogue node is missing or its conditions are not met.", dialogue);
            return;
        }

        currentDialogue = dialogue;
        dialogueCompleted = false;
        dialogueIndex = 0;
        choicesVisible = false;
        closeChoiceVisible = false;
        isDialogueActive = true;
        dialogueStartFrame = Time.frameCount;
        ClearChoices();
        SetDialogueVisible(true);
        ShowCurrentLine();
    }

    private void ShowCurrentLine()
    {
        while (dialogueIndex < currentDialogue.lines.Length)
        {
            DialogueLine line = currentDialogue.lines[dialogueIndex++];
            if (line == null) continue;

            if (portrait != null)
                portrait.sprite = line.speaker != null ? line.speaker.portrait : null;
            if (actorName != null)
                actorName.text = line.speaker != null ? line.speaker.actorName : string.Empty;
            if (dialogueText != null)
                dialogueText.text = line.text ?? string.Empty;

            ClearChoices();
            return;
        }
    }

    private void ShowChoices()
    {
        ClearChoices();
        choicesVisible = true;
        closeChoiceVisible = false;

        int shown = 0;
        for (int i = 0; choiceButtons != null && i < choiceButtons.Length &&
             i < currentDialogue.options.Length; i++)
        {
            DialogueOption option = currentDialogue.options[i];
            Button button = choiceButtons[i];
            if (option == null || button == null) continue;

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = option.optionText ?? string.Empty;

            button.onClick.AddListener(() => ChooseOption(option.nextDialogue));
            button.gameObject.SetActive(true);
            shown++;
        }

        if (shown == 0)
        {
            dialogueCompleted = true;
            EndDialogue();
            return;
        }

        if (EventSystem.current != null && choiceButtons[0] != null)
            EventSystem.current.SetSelectedGameObject(choiceButtons[0].gameObject);
    }

    private void ShowCloseChoice()
    {
        ClearChoices();

        if (choiceButtons == null || choiceButtons.Length == 0 ||
            choiceButtons[0] == null)
        {
            dialogueCompleted = true;
            EndDialogue();
            return;
        }

        Button button = choiceButtons[0];
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = "Đóng (L)";

        closeChoiceVisible = true;
        dialogueCompleted = true;
        button.onClick.AddListener(EndDialogue);
        button.gameObject.SetActive(true);
    }

    private bool HasOptions(DialogueSO dialogue)
    {
        if (dialogue.options == null || choiceButtons == null) return false;
        int count = Mathf.Min(dialogue.options.Length, choiceButtons.Length);
        for (int i = 0; i < count; i++)
            if (dialogue.options[i] != null && choiceButtons[i] != null)
                return true;
        return false;
    }

    private static bool IsValid(DialogueSO dialogue)
    {
        return dialogue != null && dialogue.lines != null && dialogue.lines.Length > 0;
    }

    private void ChooseOption(DialogueSO nextDialogue)
    {
        if (nextDialogue == null)
        {
            dialogueCompleted = true;
            EndDialogue();
            return;
        }

        DisplayNode(nextDialogue);
    }

    public void EndDialogue()
    {
        if (!isDialogueActive) return;

        // Preserve the existing legacy conversations; explicit per-quest confirmation needs an acknowledged full read.
        if (!cancelling && !dialogueCompleted && currentDialogue != null && currentDialogue.confirmQuestOnEnd == null &&
            dialogueIndex >= currentDialogue.lines.Length && !HasOptions(currentDialogue))
            dialogueCompleted = true;
        DialogueSO endedDialogue = currentDialogue;
        bool wasCompleted = dialogueCompleted;
        if (wasCompleted && endedDialogue != null && endedDialogue.confirmQuestOnEnd != null)
            wasCompleted = QuestManager.Instance != null && currentNpc != null &&
                QuestManager.Instance.Confirm(endedDialogue.confirmQuestOnEnd, currentNpc.actor);

        if (wasCompleted && currentNpc != null)
        {
            currentNpc.MarkConversationCompleted(rootDialogue);
            GameManager.Instance?.DialogueHistory?.RecordNPC(currentNpc.actor);
        }

        isDialogueActive = false;
        dialogueIndex = 0;
        rootDialogue = null;
        currentDialogue = null;
        currentNpc = null;
        choicesVisible = false;
        closeChoiceVisible = false;
        lastDialogueEndTime = Time.unscaledTime;

        ClearChoices();
        SetDialogueVisible(false);
        GameplayModal.Release(this);

        if (wasCompleted && endedDialogue != null)
        {
            if (endedDialogue.turnInQuestOnEnd != null)
            {
                QuestEvents.OnQuestTurnInRequested?.Invoke(endedDialogue.turnInQuestOnEnd);
            }
            else if (endedDialogue.offerQuestOnEnd != null)
            {
                QuestEvents.OnQuestOfferRequested?.Invoke(endedDialogue.offerQuestOnEnd);
            }
        }
    }

    private bool cancelling;
    public void CancelDialogue()
    {
        cancelling = true;
        dialogueCompleted = false;
        EndDialogue();
        cancelling = false;
    }

    private void OnDisable()
    {
        CancelDialogue();
        GameplayModal.Release(this);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void ClearChoices()
    {
        if (choiceButtons == null) return;

        foreach (Button button in choiceButtons)
        {
            if (button == null) continue;
            button.onClick.RemoveAllListeners();
            button.gameObject.SetActive(false);
        }
    }

    private void SetDialogueVisible(bool visible)
    {
        if (canvasGroup == null) return;
        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = visible;
        canvasGroup.blocksRaycasts = visible;
    }
}
