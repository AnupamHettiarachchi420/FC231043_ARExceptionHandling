using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ARPlacer : MonoBehaviour
{
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private GameObject contentRoot;
    [SerializeField] private GameObject hintPanel;      // optional
    [SerializeField] private GameObject controlsPanel;  // optional

    private static readonly List<ARRaycastHit> hits = new();

    private void Awake()
    {
        // Find the managers automatically, so an empty slot can never break a scene
        if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
        if (planeManager == null) planeManager = GetComponent<ARPlaneManager>();

        // Planes are still detected (so taps can hit them), but nothing is drawn
        if (planeManager != null) planeManager.planePrefab = null;
    }

    private void Update()
    {
        var pointer = UnityEngine.InputSystem.Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame) return;

        // Ignore taps that land on UI buttons
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Vector2 pos = pointer.position.ReadValue();
        if (!raycastManager.Raycast(pos, hits, TrackableType.PlaneWithinPolygon)) return;

        Pose pose = hits[0].pose;
        contentRoot.transform.SetPositionAndRotation(pose.position, Quaternion.identity);

        if (!contentRoot.activeSelf)
        {
            contentRoot.SetActive(true);
            if (hintPanel != null) hintPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(true);
        }
    }
}