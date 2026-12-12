using System.Collections;
using UnityEngine;

public class Enemy_Knockback : MonoBehaviour
{

    private Rigidbody2D rb;
    private Enemy_Movement enemy_Movement;
    private Enemy_Health health;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemy_Movement = GetComponent<Enemy_Movement>();
        health = GetComponent<Enemy_Health>();
    }


    public void KnockBack(Transform forceTransform , float knockbackForce , float knockbackTime , float stunTime)
    {
        // Damage may synchronously hide a defeated quest target before the
        // arrow/melee hit finishes. Dead or inactive enemies cannot be stunned.
        if (!isActiveAndEnabled || (health != null && health.IsDefeated)) return;

        enemy_Movement.ChangeState(EnemyState.Knockback);
        StartCoroutine(StunTimer(knockbackTime,stunTime));
        Vector2 direction = (transform.position - forceTransform.position).normalized;
        rb.linearVelocity = direction * knockbackForce;
        Debug.Log("Knock applied to enemy");
    }

    IEnumerator StunTimer(float knockbackTime, float stunTime)
    {
        yield return new WaitForSeconds(knockbackTime);
        rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(stunTime);
        enemy_Movement.ChangeState(EnemyState.Idle);
    }
}
