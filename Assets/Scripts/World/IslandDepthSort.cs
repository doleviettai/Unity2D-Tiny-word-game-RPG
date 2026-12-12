using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent, DefaultExecutionOrder(200)]
public class IslandDepthSort : MonoBehaviour
{
    public SpriteRenderer target;
    public float feetOffset;
    private int originalLayer, originalOrder;
    private bool wasOnIslands;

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
        if (SceneManager.GetActiveScene().name != "SampleScene2")
        {
            if (wasOnIslands)
            {
                target.sortingLayerID = originalLayer;
                target.sortingOrder = originalOrder;
                wasOnIslands = false;
            }
            return;
        }
        wasOnIslands = true;
        target.sortingLayerName = "Default";
        target.sortingOrder = 1000 - Mathf.RoundToInt((transform.position.y + feetOffset) * 16);
    }
}
