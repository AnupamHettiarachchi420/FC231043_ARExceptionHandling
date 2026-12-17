using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

public class SceneLoader : MonoBehaviour
{
    [SerializeField] private bool restartXr = true;
    private bool loading;

    public void Load(string sceneName)
    {
        if (loading) return;
        StartCoroutine(LoadRoutine(sceneName));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        loading = true;

        // Only needed when leaving an AR scene (the menu and quiz have no AR session)
        ARSession session = FindAnyObjectByType<ARSession>();
        if (session != null)
        {
            session.enabled = false;
            yield return null;

            if (restartXr)
            {
                LoaderUtility.Deinitialize();
                yield return null;
                LoaderUtility.Initialize();
                yield return null;
            }
        }

        SceneManager.LoadScene(sceneName);
    }

    public void Quit()
    {
        UnityEngine.Application.Quit();
    }
}