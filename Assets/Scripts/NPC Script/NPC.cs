using System.Collections.Generic;
using UnityEngine;

public class NPC : MonoBehaviour
{
    public enum NPCState { Default, Idle, Patrol, Wander, Talk }

    public NPCState currentState = NPCState.Patrol;
    [SerializeField] private NPCState defaultState;

    public NPC_Patrol patrol;
    public NPC_Wander wander;
    public NPC_Talk talk;

    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();

    private void Awake()
    {
        if (patrol == null) patrol = GetComponent<NPC_Patrol>();
        if (wander == null) wander = GetComponent<NPC_Wander>();
        if (talk == null) talk = GetComponent<NPC_Talk>();
        defaultState = currentState;
    }

    private void Start() => SwitchState(currentState);

    public void SwitchState(NPCState state)
    {
        currentState = state;
        if (patrol != null) patrol.enabled = state == NPCState.Patrol;
        if (wander != null) wander.enabled = state == NPCState.Wander;
        if (talk != null) talk.enabled = state == NPCState.Talk;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other) || !playerColliders.Add(other)) return;

        if (playerColliders.Count == 1)
        {
            SwitchState(NPCState.Talk);
            talk?.SetPlayerInRange(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!playerColliders.Remove(other) || playerColliders.Count > 0) return;

        talk?.SetPlayerInRange(false);
        SwitchState(defaultState);
    }

    private static bool IsPlayer(Collider2D collider)
    {
        return collider.CompareTag("Player") || collider.transform.root.CompareTag("Player");
    }
}
