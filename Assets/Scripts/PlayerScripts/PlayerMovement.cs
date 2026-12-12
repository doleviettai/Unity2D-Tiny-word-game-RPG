using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    
    public int facingDirection = 1; // 1 for right, -1 for left
    public Rigidbody2D rb;

    public Animator anim;

    private bool isKnockback;
    public bool isShooting;

    public Player_Combat player_Combat;
    private PlayerHealth health;

    private void Update()
    {
        if (GameplayModal.IsOpen) return;
        if(Input.GetButtonDown("Slash") && player_Combat.enabled == true)
        {
            player_Combat.Attack();
        }
    }


    void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    // fixed update is called 50x frame
    void FixedUpdate()
    {
        if (GameplayModal.IsOpen) { rb.linearVelocity = Vector2.zero; return; }
        if(isShooting == true)
        {
            rb.linearVelocity = Vector2.zero;
        }
        if(isKnockback == false)
        {
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");

            if (horizontal > 0 && transform.localScale.x < 0 || horizontal < 0 && transform.localScale.x > 0)
            {
                Flip();
            }


            anim.SetFloat("horizontal", Mathf.Abs(horizontal));
            anim.SetFloat("vertical", Mathf.Abs(vertical));

            rb.linearVelocity = new Vector2(horizontal, vertical) * StatsManager.Instance.speed;
        }
        
    }

    void Flip()
    {
        facingDirection*= -1;
        transform.localScale = new Vector3(transform.localScale.x * -1, transform.localScale.y, transform.localScale.z);
    }

    public void Knockback(Transform enemy, float force , float stunTime)
    {
        if (!isActiveAndEnabled || (health != null && health.IsDead)) return;
        // Implementation for knockback effect
        isKnockback = true;
        Vector2 direction = (transform.position - enemy.position).normalized;
        rb.linearVelocity = direction*force;
        StartCoroutine(KnockbackCounter(stunTime));
    }

    IEnumerator KnockbackCounter(float stunTime)
    {
        yield return new WaitForSeconds(stunTime);
        rb.linearVelocity = Vector2.zero;
        isKnockback = false;
    }
}
