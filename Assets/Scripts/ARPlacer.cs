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

    [Header("Size and rotation")]
    [SerializeField] private float startScale = 1.4f;   // how big the content is when placed
    [SerializeField] private float minScale = 0.6f;
    [SerializeField] private float maxScale = 3f;
    [SerializeField] private float rotateSpeed = 0.3f;  // degrees per pixel of drag
    [SerializeField] private float dragThreshold = 18f; // pixels before a touch counts as a drag

    private static readonly List<ARRaycastHit> hits = new();
    private bool placed;
    private bool pressing;
    private bool dragging;
    private bool startedOverUI;
    private Vector2 pressStart;
    private float lastPinch;
    private Camera cam;

    private void Awake()
    {
        // Find the managers automatically, so an empty slot can never break a scene
        if (raycastManager == null) raycastManager = GetComponent<ARRaycastManager>();
        if (planeManager == null) planeManager = GetComponent<ARPlaneManager>();

        // Do the same for the scene objects, by name (including switched-off ones)
        if (contentRoot == null) contentRoot = FindByName("ContentRoot");
        if (controlsPanel == null) controlsPanel = FindByName("ControlsPanel");
        if (hintPanel == null) hintPanel = FindByName("HintPanel");

        // Planes are still detected (so taps can hit them), but nothing is drawn
        if (planeManager != null) planeManager.planePrefab = null;

        cam = Camera.main;
    }

    private static GameObject FindByName(string objectName)
    {
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == objectName) return t.gameObject;
        return null;
    }

    private void Update()
    {
        // Two fingers: pinch to resize
        if (placed && HandlePinch())
        {
            pressing = false;
            dragging = false;
            return;
        }

        var pointer = UnityEngine.InputSystem.Pointer.current;
        if (pointer == null) return;

        if (pointer.press.wasPressedThisFrame)
        {
            pressing = true;
            dragging = false;
            pressStart = pointer.position.ReadValue();
            startedOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        // One finger: drag to rotate
        if (pressing && !startedOverUI)
        {
            Vector2 pos = pointer.position.ReadValue();
            if (placed && !dragging && Vector2.Distance(pos, pressStart) > dragThreshold)
                dragging = true;
            if (dragging) Rotate(pointer.delta.ReadValue());
        }

        // A short tap without dragging places or moves the content
        if (pointer.press.wasReleasedThisFrame)
        {
            if (pressing && !startedOverUI && !dragging)
                TryPlace(pointer.position.ReadValue());
            pressing = false;
            dragging = false;
        }

        // Mouse wheel resizes in the editor
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (placed && mouse != null)
        {
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f) ApplyScale(1f + scroll * 0.001f);
        }
    }

    private void TryPlace(Vector2 screenPos)
    {
        if (!raycastManager.Raycast(screenPos, hits, TrackableType.PlaneWithinPolygon)) return;

        Pose pose = hits[0].pose;
        Transform t = contentRoot.transform;
        t.position = pose.position;

        if (!placed)
        {
            placed = true;
            t.localScale = Vector3.one * startScale;
            t.rotation = FacingCamera(pose.position);
            contentRoot.SetActive(true);
            if (hintPanel != null) hintPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(true);
        }
    }

    private void Rotate(Vector2 delta)
    {
        if (cam == null) cam = Camera.main;
        Transform t = contentRoot.transform;
        t.Rotate(Vector3.up, -delta.x * rotateSpeed, Space.World);
        if (cam != null)
            t.Rotate(cam.transform.right, delta.y * rotateSpeed, Space.World);
    }

    private bool HandlePinch()
    {
        var screen = UnityEngine.InputSystem.Touchscreen.current;
        if (screen == null) return false;

        int count = 0;
        Vector2 a = default, b = default;
        foreach (var touch in screen.touches)
        {
            if (!touch.isInProgress) continue;
            if (count == 0) a = touch.position.ReadValue();
            else if (count == 1) b = touch.position.ReadValue();
            count++;
        }

        if (count < 2)
        {
            lastPinch = 0f;
            return false;
        }

        float distance = Vector2.Distance(a, b);
        if (lastPinch > 0f && distance > 1f) ApplyScale(distance / lastPinch);
        lastPinch = distance;
        return true;
    }

    private void ApplyScale(float factor)
    {
        Transform t = contentRoot.transform;
        float s = Mathf.Clamp(t.localScale.x * factor, minScale, maxScale);
        t.localScale = Vector3.one * s;
    }

    // Turns the content so its labels face the learner
    private Quaternion FacingCamera(Vector3 position)
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return Quaternion.identity;
        Vector3 toCamera = cam.transform.position - position;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude < 0.0001f) return Quaternion.identity;
        return Quaternion.LookRotation(-toCamera.normalized, Vector3.up);
    }

    // Called by the Reset view button
    public void ResetView()
    {
        if (!placed) return;
        Transform t = contentRoot.transform;
        t.rotation = FacingCamera(t.position);
        t.localScale = Vector3.one * startScale;
    }
}