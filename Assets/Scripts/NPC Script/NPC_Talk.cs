using UnityEngine;

public class NPC_Talk : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;
    private NPC npc;
    private bool playerInRange;

    public Animator interactAnim;
    public DialogueSO dialogueSO;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
        npc = GetComponent<NPC>();
    }

    private void OnEnable()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.isKinematic = true;
        }
        if (anim != null) anim.Play("Idle");
        if (interactAnim != null) interactAnim.Play(playerInRange ? "Open" : "Close");
    }

    private void OnDisable()
    {
        if (rb != null) rb.isKinematic = false;
        if (interactAnim != null) interactAnim.Play("Close");
    }

    public void SetPlayerInRange(bool inRange)
    {
        playerInRange = inRange;
        if (interactAnim != null) interactAnim.Play(inRange ? "Open" : "Close");
        if (!inRange && DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueFor(this))
            DialogueManager.Instance.EndDialogue();
    }

    private void Update()
    {
        if (!playerInRange || !Input.GetKeyDown(KeyCode.K)) return;

        DialogueManager manager = DialogueManager.Instance;
        if (manager == null)
        {
            Debug.LogError("No DialogueManager exists in the scene.", this);
            return;
        }

        if (manager.isDialogueActive) return;

        manager.StartDialogue(dialogueSO, this);
    }
}

