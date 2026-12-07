using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LocationVisitedTrigger : MonoBehaviour
{
    [SerializeField] private LocationSO locationVisited;
    [SerializeField] private bool destroyOnTouch = true;
    private bool hasRecorded;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasRecorded || !IsPlayer(collision)) return;

        GameManager game = GameManager.Instance;
        if (locationVisited == null || game == null || game.LocationHistory == null)
        {
            Debug.LogWarning($"Location visit could not be recorded on {name}.", this);
            return;
        }

        game.LocationHistory.RecordLocation(locationVisited);
        hasRecorded = true;
        if (destroyOnTouch) Destroy(gameObject);
    }

    private static bool IsPlayer(Collider2D collider)
    {
        return collider.CompareTag("Player") || collider.transform.root.CompareTag("Player");
    }
}
