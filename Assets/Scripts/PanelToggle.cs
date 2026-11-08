using UnityEngine;

public class PanelToggle : MonoBehaviour
{
    [SerializeField] private GameObject[] panels;

    public void Toggle()
    {
        if (panels == null || panels.Length == 0) return;
        bool show = !panels[0].activeSelf;
        foreach (GameObject p in panels) p.SetActive(show);
    }
}