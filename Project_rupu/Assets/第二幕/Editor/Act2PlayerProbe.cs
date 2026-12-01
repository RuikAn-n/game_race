#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rupu.EditorTools
{
    public static class Act2PlayerProbe
    {
        [MenuItem("入谱/第二幕/检查玩家与镜头")]
        public static void Probe()
        {
            EditorSceneManager.OpenScene("Assets/第二幕/Scenes/Act2_1560.unity");
            GameObject player = GameObject.Find("Act2_Player");
            if (player == null) { Debug.Log("[Act2Probe] player missing"); return; }
            Debug.Log("[Act2Probe] player pos=" + player.transform.position + " layer=" + player.layer);
            foreach (Transform t in player.GetComponentsInChildren<Transform>(true))
            {
                Renderer r = t.GetComponent<Renderer>();
                if (r != null) Debug.Log("[Act2Probe] visual=" + t.name + " enabled=" + r.enabled + " bounds=" + r.bounds + " layer=" + t.gameObject.layer);
            }
            Camera cam = Camera.main;
            if (cam != null) Debug.Log("[Act2Probe] main cam=" + cam.name + " pos=" + cam.transform.position + " parent=" + (cam.transform.parent != null ? cam.transform.parent.name : "-") + " local=" + cam.transform.localPosition);
            else Debug.Log("[Act2Probe] no main camera");
        }
    }
}
#endif
