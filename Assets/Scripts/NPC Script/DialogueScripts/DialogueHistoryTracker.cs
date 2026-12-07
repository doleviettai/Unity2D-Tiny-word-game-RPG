using System.Collections.Generic;
using UnityEngine;

public class DialogueHistoryTracker : MonoBehaviour
{
    private readonly HashSet<ActorSO> spokenNPCs = new HashSet<ActorSO>();
    private readonly HashSet<ItemSO> collectedItems = new HashSet<ItemSO>();

    private void Awake()
    {
        DontDestroyOnLoad(transform.root.gameObject);
    }

    public void RecordNPC(ActorSO actor)
    {
        if (actor != null) spokenNPCs.Add(actor);
    }

    public bool HasSpokenWith(ActorSO actor)
    {
        return actor != null && spokenNPCs.Contains(actor);
    }

    public void RecordItem(ItemSO item)
    {
        if (item != null) collectedItems.Add(item);
    }

    public bool HasCollectedItem(ItemSO item)
    {
        return item != null && collectedItems.Contains(item);
    }
}
