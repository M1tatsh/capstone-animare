using UnityEngine;
using UnityEngine.SceneManagement;

public class UnloadSceneObject : MonoBehaviour
{
    [SerializeField] string sceneToUnload = "";

    public void UnloadScene()
    {
        Scene sceneToClose = string.IsNullOrEmpty(sceneToUnload) ? gameObject.scene : SceneManager.GetSceneByName(sceneToUnload);

        if (!sceneToClose.isLoaded)
        {
            Debug.LogWarning("UnloadSceneObject: The scene '" + sceneToUnload + "' isn't loaded, so it can't be unloaded.", this);
            return;
        }

        SceneManager.UnloadSceneAsync(sceneToClose);
    }
}
