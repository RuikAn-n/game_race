#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    public static class LatestSceneProbe
    {
        [MenuItem("入谱/最新场景内容探针")]
        public static void Probe()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Act1_ROC.unity");
            Act1ClanActor[] actors = Object.FindObjectsOfType<Act1ClanActor>(true);
            Act1Director[] directors = Object.FindObjectsOfType<Act1Director>(true);
            Act1Interactable[] points = Object.FindObjectsOfType<Act1Interactable>(true);
            Debug.Log($"[LatestProbe] actors={actors.Length} directors={directors.Length} points={points.Length}");
            int matched = 0;
            foreach (Transform t in Object.FindObjectsOfType<Transform>(true))
            {
                if (t.name.Contains("NPC_") || t.name.Contains("PROP_") || t.name.Contains("ENV_") || t.name.Contains("Jp") || t.name.Contains("Clan") || t.name.Contains("Vendor") || t.name.Contains("Officer") || t.name.Contains("Soldier"))
                {
                    if (matched++ < 50) Debug.Log($"[LatestProbe] {t.name} @ {t.position}");
                }
            }
            GameObject story = GameObject.Find("ACT1_ROC_STORY");
            if (story != null) Debug.Log($"[LatestProbe] story children={story.transform.childCount}");
        }
    }
}
#endif
