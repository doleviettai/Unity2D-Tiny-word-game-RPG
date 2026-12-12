using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent, DefaultExecutionOrder(400)]
public class SwampPresentation : MonoBehaviour
{
    public SpriteRenderer target;
    public Material swampMaterial;
    public float feetOffset;
    Material originalMaterial;
    int originalLayer, originalOrder;
    bool wasInSwamp;

    void Awake()
    {
        if(target==null)target=GetComponent<SpriteRenderer>();
        if(target==null)return;
        originalMaterial=target.sharedMaterial;
        originalLayer=target.sortingLayerID;
        originalOrder=target.sortingOrder;
    }

    void LateUpdate()
    {
        if(target==null)return;
        if(SceneManager.GetActiveScene().name!="SampleScene5")
        {
            if(wasInSwamp)
            {
                target.sharedMaterial=originalMaterial;
                target.sortingLayerID=originalLayer;
                target.sortingOrder=originalOrder;
                wasInSwamp=false;
            }
            return;
        }
        wasInSwamp=true;
        if(swampMaterial!=null)target.sharedMaterial=swampMaterial;
        target.sortingLayerName="Default";
        target.sortingOrder=1000-Mathf.RoundToInt((transform.position.y+feetOffset)*16);
    }
}
