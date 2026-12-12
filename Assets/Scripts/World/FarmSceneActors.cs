using UnityEngine;

public class FarmSceneActors : MonoBehaviour
{
    void Start()
    {
        var player=FindFirstObjectByType<PlayerHealth>();if(player==null)return;
        var sort=player.GetComponent<FarmDepthSort>()??player.gameObject.AddComponent<FarmDepthSort>();
        sort.target=player.GetComponent<SpriteRenderer>();sort.feetOffset=-.4f;
    }
}
