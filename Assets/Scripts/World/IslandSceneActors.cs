using UnityEngine;

public class IslandSceneActors : MonoBehaviour
{
    private void Start()
    {
        var health = FindFirstObjectByType<PlayerHealth>();
        if (health == null) return;
        var sort = health.GetComponent<IslandDepthSort>();
        if (sort == null) sort = health.gameObject.AddComponent<IslandDepthSort>();
        sort.target = health.GetComponent<SpriteRenderer>();
        sort.feetOffset = -.4f;
    }
}
