using UnityEngine;

public class NPC_Talk : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;
    public Animator interactAnim;
    public DialogueSO dialogueSO;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponentInChildren<Animator>();
    }

    private void OnEnable()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.isKinematic = true;
        }

        if (anim != null)
            anim.Play("Idle");

        if (interactAnim != null)
            interactAnim.Play("Open");
    }

    private void OnDisable()
    {
        if (rb != null)
            rb.isKinematic = false;

        if (interactAnim != null)
            interactAnim.Play("Close");
    }

    public void Update()
    {
        if (Input.GetButtonDown("Interact"))
        {
            if (DialogueManager.Instance.isDialogueActive)
            {
                DialogueManager.Instance.AdvanceDialogue();
            }
            else
            {
                DialogueManager.Instance.StartDialogue(dialogueSO);
            }
               
        }
        

        //DialogueManager manager = DialogueManager.Instance;
        //if (manager == null)
        //{
        //    Debug.LogError("No DialogueManager exists in the scene.", this);
        //    return;
        //}

        //// The NPC's local dialogue can be left empty when the manager has a
        //// default dialogue assigned in the scene.
        //if (!manager.isDialogueActive)
        //    manager.StartDialogue(dialogueSO);
    }
}
