using UnityEngine;

// The hub's persistent player replaces the scene player when arriving by teleport.
public class ForestSceneActors : MonoBehaviour
{
    private void Start()
    {
        var health = FindFirstObjectByType<PlayerHealth>();
        if (health == null) return;
        var player = health.gameObject;
        var sort = player.GetComponent<ForestDepthSort>();
        if (sort == null) sort = player.AddComponent<ForestDepthSort>();
        sort.target = player.GetComponent<SpriteRenderer>();
        sort.feetOffset = -.4f;
    }
}
