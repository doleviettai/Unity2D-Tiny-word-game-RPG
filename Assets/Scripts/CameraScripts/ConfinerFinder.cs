using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ConfinerFinder : MonoBehaviour
{
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        BindScene(SceneManager.GetActiveScene());
    }

    private void Start() => BindScene(SceneManager.GetActiveScene());

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        BindScene(scene);
    }

    private void BindScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        var confiner = GetComponent<CinemachineConfiner2D>();
        if (confiner == null) return;

        PolygonCollider2D boundary = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var shape in root.GetComponentsInChildren<PolygonCollider2D>())
            {
                if (!shape.enabled || !shape.CompareTag("Confiner")) continue;
                boundary = shape;
                break;
            }
            if (boundary != null) break;
        }
        // Use the current scene's active boundary, including when Play starts
        // directly in this scene. Discard the previous scene's cached polygon.
        confiner.BoundingShape2D = boundary;
        confiner.InvalidateBoundingShapeCache();

        var camera = GetComponent<CinemachineCamera>();
        if (camera == null) return;
        if (camera.Follow == null || camera.Follow.GetComponentInParent<PlayerHealth>() == null)
        {
            PlayerHealth player = null;
            foreach (var candidate in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
            {
                if (player == null) player = candidate;
                // On a scene transition prefer the surviving player over the
                // new scene's duplicate, which GameManager destroys.
                if (candidate.gameObject.scene.name != "DontDestroyOnLoad") continue;
                player = candidate;
                break;
            }
            if (player != null) camera.Follow = player.transform;
        }
        camera.PreviousStateIsValid = false;
    }
}
