using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent, DefaultExecutionOrder(300)]
public class FarmDepthSort : MonoBehaviour
{
    public SpriteRenderer target;
    public float feetOffset;
    int originalLayer, originalOrder;
    bool wasOnFarm;
    void Awake()
    {
        if(target==null)target=GetComponent<SpriteRenderer>();
        if(target==null)return;
        originalLayer=target.sortingLayerID;originalOrder=target.sortingOrder;
    }
    void LateUpdate()
    {
        if(target==null)return;
        if(SceneManager.GetActiveScene().name!="SampleScene4")
        {
            if(wasOnFarm){target.sortingLayerID=originalLayer;target.sortingOrder=originalOrder;wasOnFarm=false;}
            return;
        }
        wasOnFarm=true;target.sortingLayerName="Default";
        target.sortingOrder=1000-Mathf.RoundToInt((transform.position.y+feetOffset)*16);
    }
}
