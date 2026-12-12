using System.Collections;
using UnityEngine;

public class NPC_Patrol : MonoBehaviour
{
    public Vector2[] patrolPoints;
    public float speed = 2f;
    public float pauseDuration = 1.5f;

    private Rigidbody2D body;
    private Animator npcAnimator;
    private Coroutine pauseRoutine;
    private int targetIndex;
    private bool initialized;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        npcAnimator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            enabled = false;
            return;
        }

        initialized = true;
        targetIndex = 0;
        BeginPause();
    }

    private void OnEnable()
    {
        if (initialized) BeginPause();
    }

    private void OnDisable()
    {
        if (pauseRoutine != null) StopCoroutine(pauseRoutine);
        pauseRoutine = null;
        if (body != null) body.linearVelocity = Vector2.zero;
        if (npcAnimator != null && npcAnimator.isActiveAndEnabled) npcAnimator.Play("Idle");
    }

    private void Update()
    {
        if (body == null || patrolPoints == null || patrolPoints.Length == 0) return;

        Vector2 offset = patrolPoints[targetIndex] - (Vector2)transform.position;
        if (offset.sqrMagnitude < 0.01f)
        {
            body.linearVelocity = Vector2.zero;
            BeginPause();
            return;
        }

        Face(offset.x);
        body.linearVelocity = offset.normalized * speed;
    }

    private void BeginPause()
    {
        if (!isActiveAndEnabled || pauseRoutine != null) return;
        pauseRoutine = StartCoroutine(PauseAtPoint());
    }

    private IEnumerator PauseAtPoint()
    {
        if (body != null) body.linearVelocity = Vector2.zero;
        if (npcAnimator != null && npcAnimator.isActiveAndEnabled) npcAnimator.Play("Idle");
        yield return new WaitForSeconds(pauseDuration);

        if (!isActiveAndEnabled) yield break;
        targetIndex = (targetIndex + 1) % patrolPoints.Length;
        npcAnimator?.Play("Walk");
        pauseRoutine = null;
    }

    private void Face(float directionX)
    {
        if (Mathf.Approximately(directionX, 0f)) return;
        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(directionX);
        transform.localScale = scale;
    }
}
