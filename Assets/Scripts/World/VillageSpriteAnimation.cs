using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class VillageSpriteAnimation : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 8f;
    public float phase;
    private SpriteRenderer target;

    private void Awake() => target = GetComponent<SpriteRenderer>();
    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        int index = Mathf.FloorToInt(Time.time * framesPerSecond + phase) % frames.Length;
        target.sprite = frames[index];
    }
}
