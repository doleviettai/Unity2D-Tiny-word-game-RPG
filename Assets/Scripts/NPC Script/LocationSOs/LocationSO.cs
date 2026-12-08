using UnityEngine;

[CreateAssetMenu(menuName = "LocationSO")]
public class LocationSO : ScriptableObject
{
    [Tooltip("Unique ID, or the exact scene name for a scene gate.")]
    public string locationID;
    public string displayName;

    public bool HasBeenVisited =>
        GameManager.Instance != null &&
        GameManager.Instance.LocationHistory != null &&
        GameManager.Instance.LocationHistory.HasVisitedLocation(this);
}
