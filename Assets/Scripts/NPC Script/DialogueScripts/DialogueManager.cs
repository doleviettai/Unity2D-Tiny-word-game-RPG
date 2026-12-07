using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("UI References")]
    public CanvasGroup canvasGroup;
    public Image portrait;
    public TMP_Text actorName;
    public TMP_Text dialogueText;
    public Button[] choiceButtons;
    public Button closeButton;

    public bool isDialogueActive { get; private set; }

    private DialogueSO currentDialogue;
    private NPC_Talk currentNpc;
    private int dialogueIndex;
    private int dialogueStartFrame = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        SetDialogueVisible(false);
        ClearChoices();
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(EndDialogue);
            closeButton.onClick.AddListener(EndDialogue);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!isDialogueActive || Time.frameCount == dialogueStartFrame) return;
        if (Input.GetKeyDown(KeyCode.L)) EndDialogue();
        else if (Input.GetKeyDown(KeyCode.K)) AdvanceDialogue();
    }

    public void StartDialogue(DialogueSO dialogueSO)
    {
        StartDialogue(dialogueSO, null);
    }

    public void StartDialogue(DialogueSO dialogueSO, NPC_Talk npc)
    {
        if (dialogueSO == null)
        {
            Debug.LogWarning("Cannot start dialogue: no DialogueSO is assigned.", this);
            return;
        }
        if (dialogueSO.lines == null || dialogueSO.lines.Length == 0)
        {
            Debug.LogWarning("Cannot start dialogue: this DialogueSO has no lines.", dialogueSO);
            return;
        }

        currentDialogue = dialogueSO;
        currentNpc = npc;
        dialogueIndex = 0;
        isDialogueActive = true;
        dialogueStartFrame = Time.frameCount;
        ClearChoices();
        SetDialogueVisible(true);
        ShowCurrentLine();
    }

    public bool IsDialogueFor(NPC_Talk npc)
    {
        return currentNpc == npc;
    }

    public void AdvanceDialogue()
    {
        if (!isDialogueActive || currentDialogue == null) return;
        if (dialogueIndex < currentDialogue.lines.Length)
        {
            ShowCurrentLine();
            return;
        }
        ShowChoices();
    }

    private void ShowCurrentLine()
    {
        if (dialogueIndex >= currentDialogue.lines.Length) return;
        DialogueLine line = currentDialogue.lines[dialogueIndex++];
        if (line == null) return;
        if (portrait != null) portrait.sprite = line.speaker != null ? line.speaker.portrait : null;
        if (actorName != null) actorName.text = line.speaker != null ? line.speaker.actorName : string.Empty;
        if (dialogueText != null) dialogueText.text = line.text ?? string.Empty;
        ClearChoices();
    }

    public void EndDialogue()
    {
        if (!isDialogueActive) return;
        isDialogueActive = false;
        dialogueIndex = 0;
        currentDialogue = null;
        currentNpc = null;
        ClearChoices();
        SetDialogueVisible(false);
    }

    private void ShowChoices()
    {
        ClearChoices();
        if (currentDialogue.options == null || currentDialogue.options.Length == 0 || choiceButtons == null || choiceButtons.Length == 0)
        {
            ShowEndButton();
            return;
        }

        int count = Mathf.Min(currentDialogue.options.Length, choiceButtons.Length);
        for (int i = 0; i < count; i++)
        {
            DialogueOption option = currentDialogue.options[i];
            Button button = choiceButtons[i];
            if (button == null) continue;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = option != null ? option.optionText : string.Empty;
            DialogueSO next = option != null ? option.nextDialogue : null;
            button.onClick.AddListener(() => ChooseOption(next));
            button.gameObject.SetActive(true);
        }
    }

    private void ShowEndButton()
    {
        if (choiceButtons == null || choiceButtons.Length == 0 || choiceButtons[0] == null) return;
        Button button = choiceButtons[0];
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = "Đóng";
        button.onClick.AddListener(EndDialogue);
        button.gameObject.SetActive(true);
    }

    private void ChooseOption(DialogueSO nextDialogue)
    {
        if (nextDialogue == null)
        {
            EndDialogue();
            return;
        }
        StartDialogue(nextDialogue, currentNpc);
    }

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



