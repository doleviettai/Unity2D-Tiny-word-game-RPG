using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public class ForestDepthSort : MonoBehaviour
{
    public SpriteRenderer target;
    public float feetOffset;
    private int originalLayer, originalOrder;
    private bool wasInForest;

    private void Awake()
    {
        if (target == null) target = GetComponent<SpriteRenderer>();
        if (target == null) return;
        originalLayer = target.sortingLayerID;
        originalOrder = target.sortingOrder;
    }

    private void LateUpdate()
    {
        if (target == null) return;
        if (SceneManager.GetActiveScene().name != "SampleScene3")
        {
            if (wasInForest)
            {
                target.sortingLayerID = originalLayer;
                target.sortingOrder = originalOrder;
                wasInForest = false;
            }
            return;
        }
        wasInForest = true;
        target.sortingLayerName = "Default";
        target.sortingOrder = 1000 - Mathf.RoundToInt((transform.position.y + feetOffset) * 16f);
    }
}
