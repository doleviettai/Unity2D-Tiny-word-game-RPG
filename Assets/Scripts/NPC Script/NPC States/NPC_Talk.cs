using System.Collections.Generic;
using UnityEngine;

public class NPC_Talk : MonoBehaviour
{
    public Animator interactAnim;
    public List<DialogueSO> conversations = new List<DialogueSO>();
    public DialogueSO currentConversation;
    public ActorSO actor;
    public bool useConversationOrder;

    private Rigidbody2D body;
    private RigidbodyType2D originalBodyType;
    private Animator npcAnimator;
    private bool playerInRange;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        npcAnimator = GetComponentInChildren<Animator>();
        if (body != null) originalBodyType = body.bodyType;
    }

    private void Start()
    {
        QuestEvents.OnQuestAccepted += OnQuestAccepted_RemoveOfferings;
    }

    private void OnDestroy()
    {
        QuestEvents.OnQuestAccepted -= OnQuestAccepted_RemoveOfferings;
    }

    private void OnEnable()
    {
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
        }

        if (npcAnimator != null && npcAnimator.isActiveAndEnabled) npcAnimator.Play("Idle");
        UpdateInteractIcon();
    }

    private void OnDisable()
    {
        if (body != null) body.bodyType = originalBodyType;
        if (interactAnim != null && interactAnim.isActiveAndEnabled) interactAnim.Play("Close");
    }

    private void OnQuestAccepted_RemoveOfferings(QuestSO acceptedQuest)
    {
        if (acceptedQuest == null || conversations == null) return;

        for (int i = conversations.Count - 1; i >= 0; i--)
        {
            DialogueSO convo = conversations[i];
            if (convo == null) continue;

            if (HasQuestOffer(convo, acceptedQuest, new HashSet<DialogueSO>()))
            {
                if (currentConversation == convo)
                    currentConversation = null;
                conversations.RemoveAt(i);
            }
        }
    }

    private static bool HasQuestOffer(DialogueSO dialogue, QuestSO targetQuest, HashSet<DialogueSO> visited)
    {
        if (dialogue == null || !visited.Add(dialogue)) return false;
        if (dialogue.offerQuestOnEnd == targetQuest) return true;

        if (dialogue.options != null)
        {
            foreach (DialogueOption opt in dialogue.options)
            {
                if (opt != null && HasQuestOffer(opt.nextDialogue, targetQuest, visited))
                    return true;
            }
        }
        return false;
    }

    public void SetPlayerInRange(bool inRange)
    {
        playerInRange = inRange;
        UpdateInteractIcon();

        GameManager game = GameManager.Instance;
        if (!inRange && game != null && game.Dialogue != null &&
            game.Dialogue.IsDialogueFor(this))
            game.Dialogue.CancelDialogue();
    }

    private void Update()
    {
        if (!playerInRange || !Input.GetKeyDown(KeyCode.K)) return;

        GameManager game = GameManager.Instance;
        if (game == null || game.Dialogue == null)
        {
            Debug.LogError("GameManager or DialogueManager is missing.", this);
            return;
        }

        if (!game.Dialogue.CanStartDialogue()) return;

        currentConversation = GetAvailableConversation();
        if (currentConversation == null)
        {
            Debug.LogWarning($"No available conversation for {name}.", this);
            return;
        }

        game.Dialogue.StartDialogue(currentConversation, this);
    }

    private DialogueSO GetAvailableConversation()
    {
        if (conversations == null) return null;

        if (useConversationOrder)
            foreach (var dialogue in conversations)
                if (IsAvailable(dialogue)) return dialogue;

        DialogueSO best = null;
        int bestPriority = 0;

        // Quest completion gates outrank item, location, and NPC gates; later list entries win ties.
        for (int i = conversations.Count - 1; i >= 0; i--)
        {
            DialogueSO dialogue = conversations[i];
            if (dialogue == null || dialogue.lines == null || dialogue.lines.Length == 0)
                continue;

            if (!dialogue.IsConditionMet())
            {
                if (dialogue.HasRequirements)
                    Debug.Log($"'{dialogue.name}' still locked; missing: " +
                              dialogue.GetMissingRequirements(), this);
                continue;
            }

            int priority = dialogue.GatePriority;
            if (priority > bestPriority)
            {
                best = dialogue;
                bestPriority = priority;
            }
        }

        if (best != null) return best;

        foreach (DialogueSO dialogue in conversations)
            if (IsAvailable(dialogue) && !dialogue.HasRequirements)
                return dialogue;

        return null;
    }

    private static bool IsAvailable(DialogueSO dialogue)
    {
        return dialogue != null && dialogue.lines != null &&
               dialogue.lines.Length > 0 && dialogue.IsConditionMet();
    }

    public void MarkConversationCompleted(DialogueSO dialogue)
    {
        if (dialogue == null || conversations == null) return;

        if (dialogue.removeAfterPlay)
            conversations.RemoveAll(item => item == dialogue);

        if (dialogue.removeTheseOnPlay != null)
            foreach (DialogueSO oldDialogue in dialogue.removeTheseOnPlay)
                if (oldDialogue != null)
                    conversations.RemoveAll(item => item == oldDialogue);

        if (currentConversation != null && !conversations.Contains(currentConversation))
            currentConversation = null;
    }

    private void UpdateInteractIcon()
    {
        if (interactAnim != null && interactAnim.isActiveAndEnabled)
            interactAnim.Play(playerInRange ? "Open" : "Close");
    }
}
