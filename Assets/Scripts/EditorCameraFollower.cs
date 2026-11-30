#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class EditorPreviewCamera : MonoBehaviour
{
    [Header("Tracking")]
    [SerializeField] private bool followSceneView = true;

    [SerializeField] private float cameraDistanceZ = -10f;

    private void OnEnable()
    {
        EditorApplication.update += SyncWithSceneView;
    }

    private void OnDisable()
    {
        EditorApplication.update -= SyncWithSceneView;
    }

    private void SyncWithSceneView()
    {
        if (Application.isPlaying || !followSceneView) return;

        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            Vector3 pivot = sceneView.pivot;
            transform.position = new Vector3(pivot.x, pivot.y, cameraDistanceZ);
        }
    }

    private void Awake()
    {
        if (Application.isPlaying)
        {
            DestroyImmediate(gameObject);
        }
    }
}
#endif
