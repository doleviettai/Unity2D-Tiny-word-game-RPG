using UnityEngine;

public class NPC : MonoBehaviour
{
    public enum NPCState { Default, Idle, Patrol, Wander, Talk }

    public NPCState currentState = NPCState.Patrol;
    private NPCState defaultState;

    public NPC_Patrol patrol;
    public NPC_Wander wander;
    public NPC_Talk talk;

    private void Awake()
    {
        defaultState = currentState;
    }

    private void Start()
    {
        SwitchState(currentState);
    }

    public void SwitchState(NPCState newState)
    {
        currentState = newState;
        if (patrol != null) patrol.enabled = newState == NPCState.Patrol;
        if (wander != null) wander.enabled = newState == NPCState.Wander;
        if (talk != null) talk.enabled = newState == NPCState.Talk;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        SwitchState(NPCState.Talk);
        if (talk != null) talk.SetPlayerInRange(true);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;
        if (talk != null) talk.SetPlayerInRange(false);
        SwitchState(defaultState);
    }
}


