using UnityEngine;

/// <summary>Provides a scene-independent quit action for shared UI prefabs.</summary>
public sealed class ApplicationQuitButton : MonoBehaviour
{
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
