using UnityEngine;

public class ViewResetter : MonoBehaviour
{
    public void ResetView()
    {
        ARPlacer placer = FindAnyObjectByType<ARPlacer>();
        if (placer != null) placer.ResetView();
    }
}