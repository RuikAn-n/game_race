using System.Collections;
using UnityEngine;

namespace Rupu.Act2
{
    public class Act2SandTable : MonoBehaviour
    {
        public GameObject wallRiver;
        public GameObject wallHill;
        public GameObject towerEast;
        public GameObject towerNorth;
        public GameObject waterOpen;
        public GameObject waterClosed;
        public GameObject courtyardInside;
        public GameObject courtyardOutside;

        public void Apply()
        {
            Set(wallRiver, Act2State.wall == WallLine.River);
            Set(wallHill, Act2State.wall == WallLine.Hill);
            Set(towerEast, Act2State.tower == TowerChoice.East);
            Set(towerNorth, Act2State.tower == TowerChoice.North);
            Set(waterOpen, Act2State.watergate == WaterGateChoice.Open);
            Set(waterClosed, Act2State.watergate == WaterGateChoice.Closed);
            Set(courtyardInside, Act2State.courtyard == CourtyardChoice.Inside);
            Set(courtyardOutside, Act2State.courtyard == CourtyardChoice.Outside);
        }

        public void ResetVisual()
        {
            Apply();
        }

        public void PlayRise(WallLine line)
        {
            if (line == WallLine.None) { Apply(); return; }
            StartCoroutine(Rise(line));
        }

        private IEnumerator Rise(WallLine line)
        {
            string name = line == WallLine.Hill ? "Ridge_Hill" : "Ridge_River";
            Transform ridge = Find(transform, name);
            if (ridge == null) { Apply(); yield break; }

            Set(wallRiver, false);
            Set(wallHill, false);
            for (int i = 0; i < ridge.childCount; i++)
            {
                Transform seg = ridge.GetChild(i);
                seg.localScale = new Vector3(seg.localScale.x, seg.localScale.y, 0f);
            }
            for (int i = 0; i < ridge.childCount; i++)
            {
                Transform seg = ridge.GetChild(i);
                float t = 0f;
                while (t < 0.06f)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / 0.06f);
                    seg.localScale = new Vector3(seg.localScale.x, seg.localScale.y, k);
                    yield return null;
                }
                seg.localScale = new Vector3(seg.localScale.x, seg.localScale.y, 1f);
            }
            Apply();
        }

        private static Transform Find(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = Find(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private static void Set(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }
    }
}
