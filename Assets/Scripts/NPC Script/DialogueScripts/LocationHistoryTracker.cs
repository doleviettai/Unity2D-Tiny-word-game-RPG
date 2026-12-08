using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LocationHistoryTracker : MonoBehaviour
{
    private readonly HashSet<LocationSO> visitedLocations = new HashSet<LocationSO>();
    private readonly HashSet<string> visitedScenes =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        RecordScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RecordScene(scene.name);
    }

    public void RecordLocation(LocationSO location)
    {
        if (location != null) visitedLocations.Add(location);
    }

    public bool HasVisitedLocation(LocationSO location)
    {
        if (location == null) return false;
        if (visitedLocations.Contains(location)) return true;

        string id = string.IsNullOrWhiteSpace(location.locationID)
            ? location.name
            : location.locationID;
        return HasVisitedScene(id);
    }

    public void RecordScene(string sceneName)
    {
        if (!string.IsNullOrWhiteSpace(sceneName))
            visitedScenes.Add(sceneName.Trim());
    }

    public bool HasVisitedScene(string sceneName)
    {
        return !string.IsNullOrWhiteSpace(sceneName) &&
               visitedScenes.Contains(sceneName.Trim());
    }
}
