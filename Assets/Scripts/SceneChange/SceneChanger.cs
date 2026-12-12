using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    public string sceneToLoad;
    public Animator fadeAnim;
    public float fadeTime = 0.5f;
    public Vector2 newPlayerPosition;
    public Transform player;

    private bool isChangingScene;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (GameplayModal.IsOpen || isChangingScene || !IsPlayer(collision)) return;

        player = collision.transform.root;
        isChangingScene = true;
        if (fadeAnim != null) fadeAnim.Play("FadeToWhite");
        StartCoroutine(LoadAfterFade());
    }

    private IEnumerator LoadAfterFade()
    {
        yield return new WaitForSeconds(fadeTime);

        GameManager game = GameManager.Instance;
        if (game != null && game.LocationHistory != null)
        {
            game.LocationHistory.RecordScene(SceneManager.GetActiveScene().name);
        }

        if (player != null)
        {
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.position = newPlayerPosition;
            }

            player.position = newPlayerPosition;
            Physics2D.SyncTransforms();
        }
        SceneManager.LoadScene(sceneToLoad);
    }

    private static bool IsPlayer(Collider2D collider)
    {
        return collider.CompareTag("Player") || collider.transform.root.CompareTag("Player");
    }
}
