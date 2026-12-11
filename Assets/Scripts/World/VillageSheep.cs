using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class VillageSheep : MonoBehaviour
{
    public Vector2 pastureMin;
    public Vector2 pastureMax;
    public Sprite[] idleFrames;
    public Sprite[] walkFrames;
    public float speed = 0.45f;
    private SpriteRenderer spriteRenderer;
    private Vector2 destination;
    private float pauseUntil;
    private float frameOffset;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        frameOffset = Random.value * 8f;
        ChooseDestination();
    }

    private void Update()
    {
        bool walking = Time.time >= pauseUntil;
        if (walking)
        {
            Vector2 offset = destination - (Vector2)transform.position;
            if (offset.sqrMagnitude < 0.01f) ChooseDestination();
            else
            {
                spriteRenderer.flipX = offset.x < 0;
                transform.position = Vector2.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            }
        }
        Sprite[] frames = walking ? walkFrames : idleFrames;
        if (frames != null && frames.Length > 0)
            spriteRenderer.sprite = frames[Mathf.FloorToInt(Time.time * 8f + frameOffset) % frames.Length];
    }

    private void ChooseDestination()
    {
        destination = new Vector2(Random.Range(pastureMin.x, pastureMax.x), Random.Range(pastureMin.y, pastureMax.y));
        pauseUntil = Time.time + Random.Range(1.5f, 4.5f);
    }
}
