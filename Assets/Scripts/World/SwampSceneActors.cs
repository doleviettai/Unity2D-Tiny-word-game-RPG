using UnityEngine;

public class SwampSceneActors : MonoBehaviour
{
    public Material swampMaterial;
    void Start()
    {
        var player=FindFirstObjectByType<PlayerHealth>();
        if(player==null)return;
        var presentation=player.GetComponent<SwampPresentation>()??player.gameObject.AddComponent<SwampPresentation>();
        presentation.target=player.GetComponent<SpriteRenderer>();
        presentation.swampMaterial=swampMaterial;
        presentation.feetOffset=-.4f;
    }
}
