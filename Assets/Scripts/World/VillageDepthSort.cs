using UnityEngine;
using UnityEngine.SceneManagement;

// All village actors and tall props share one sorting layer and sort at their feet.
[DisallowMultipleComponent]
public class VillageDepthSort : MonoBehaviour
{
    public SpriteRenderer target;
    public float feetOffset;
    private int originalLayer;
    private int originalOrder;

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
        if (SceneManager.GetActiveScene().name != "SampleScene")
        {
            target.sortingLayerID = originalLayer;
            target.sortingOrder = originalOrder;
            return;
        }
        target.sortingLayerName = "Default";
        target.sortingOrder = 1000 - Mathf.RoundToInt((transform.position.y + feetOffset) * 16f);
    }
}
