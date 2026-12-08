using System.Collections;
using UnityEngine;

public class NPC_Wander : MonoBehaviour
{
    [Header("Wander Area")]
    public float wanderWidth = 5f;
    public float wanderHeight = 5f;
    public Vector2 startingPosition;
    public float pauseDuration = 1f;
    public float speed = 2f;

    [SerializeField] private Vector2 target;

    private Rigidbody2D body;
    private Animator npcAnimator;
    private Coroutine pauseRoutine;
    private bool isPaused;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        npcAnimator = GetComponentInChildren<Animator>();
        if (startingPosition == Vector2.zero)
            startingPosition = transform.position;
    }

    private void OnEnable() => BeginPause();

    private void OnDisable()
    {
        if (pauseRoutine != null) StopCoroutine(pauseRoutine);
        pauseRoutine = null;
        isPaused = false;
        if (body != null) body.linearVelocity = Vector2.zero;
        npcAnimator?.Play("Idle");
    }

    private void Update()
    {
        if (!isActiveAndEnabled || body == null) return;
        if (isPaused)
        {
            body.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 offset = target - (Vector2)transform.position;
        if (offset.sqrMagnitude < 0.01f)
        {
            BeginPause();
            return;
        }

        Face(offset.x);
        body.linearVelocity = offset.normalized * speed;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // A disabled wander state must never restart movement or animation.
        if (!isActiveAndEnabled || pauseRoutine != null) return;
        BeginPause();
    }

    private void BeginPause()
    {
        if (!isActiveAndEnabled || pauseRoutine != null) return;
        pauseRoutine = StartCoroutine(PauseAndChooseTarget());
    }

    private IEnumerator PauseAndChooseTarget()
    {
        isPaused = true;
        if (body != null) body.linearVelocity = Vector2.zero;
        npcAnimator?.Play("Idle");
        yield return new WaitForSeconds(pauseDuration);

        if (!isActiveAndEnabled) yield break;
        target = GetRandomTarget();
        isPaused = false;
        npcAnimator?.Play("Walk");
        pauseRoutine = null;
    }

    private Vector2 GetRandomTarget()
    {
        float halfWidth = wanderWidth * 0.5f;
        float halfHeight = wanderHeight * 0.5f;
        return new Vector2(
            Random.Range(startingPosition.x - halfWidth, startingPosition.x + halfWidth),
            Random.Range(startingPosition.y - halfHeight, startingPosition.y + halfHeight));
    }

    private void Face(float directionX)
    {
        if (Mathf.Approximately(directionX, 0f)) return;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(directionX);
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(startingPosition, new Vector3(wanderWidth, wanderHeight));
    }
}
