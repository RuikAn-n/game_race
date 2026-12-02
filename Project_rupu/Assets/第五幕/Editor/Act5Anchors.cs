#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Rupu.EditorTools
{
    /// <summary>
    /// 读 Data/act5_anchors.json（rupu_a5_env.py --anchors 生成，不手改），全部是团结世界坐标：
    ///   placements.&lt;名&gt; = {asset, pos, yaw, root}；objects.&lt;资产&gt;.&lt;子物体&gt;.world；points.&lt;ID&gt; = {anchor, pos, stand, yaw}；
    ///   cast.&lt;名&gt; = {pos, yaw}；crowd = [{pos, yaw}]；regions。带一个最小 JSON 解析器（同第四幕，只给编辑器用）。
    /// </summary>
    public static class Act5Anchors
    {
        public static string JsonPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Data", "act5_anchors.json"));

        static Dictionary<string, object> root;

        public static Dictionary<string, object> Root
        {
            get
            {
                if (root == null) root = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(JsonPath));
                return root;
            }
        }

        public static void Reload() { root = null; }

        public class Placement { public string name, asset, root; public Vector3 pos; public float yaw; }

        public static IEnumerable<Placement> Placements()
        {
            foreach (var kv in (Dictionary<string, object>)Root["placements"])
            {
                var d = (Dictionary<string, object>)kv.Value;
                yield return new Placement { name = kv.Key, asset = (string)d["asset"], root = (string)d["root"], pos = V(d["pos"]), yaw = F(d["yaw"]) };
            }
        }

        public static bool Point(string id, out Vector3 pos, out Vector3? stand, out float yaw, out string anchor)
        {
            pos = Vector3.zero; stand = null; yaw = 0f; anchor = "";
            var pts = (Dictionary<string, object>)Root["points"];
            if (!pts.TryGetValue(id, out var o)) return false;
            var d = (Dictionary<string, object>)o;
            pos = V(d["pos"]);
            if (d["stand"] != null) stand = V(d["stand"]);
            yaw = F(d["yaw"]);
            anchor = (string)d["anchor"];
            return true;
        }

        public static bool Cast(string name, out Vector3 pos, out float yaw)
        {
            pos = Vector3.zero; yaw = 0f;
            var c = (Dictionary<string, object>)Root["cast"];
            if (!c.TryGetValue(name, out var o)) return false;
            var d = (Dictionary<string, object>)o;
            pos = V(d["pos"]); yaw = F(d["yaw"]);
            return true;
        }

        public static List<KeyValuePair<Vector3, float>> Crowd()
        {
            var l = new List<KeyValuePair<Vector3, float>>();
            foreach (var o in (List<object>)Root["crowd"])
            {
                var d = (Dictionary<string, object>)o;
                l.Add(new KeyValuePair<Vector3, float>(V(d["pos"]), F(d["yaw"])));
            }
            return l;
        }

        /// <summary>objects.&lt;asset&gt;.&lt;name&gt;.world</summary>
        public static bool World(string asset, string name, out Vector3 pos)
        {
            pos = Vector3.zero;
            var objs = (Dictionary<string, object>)Root["objects"];
            if (!objs.TryGetValue(asset, out var a)) return false;
            var rows = (Dictionary<string, object>)a;
            if (!rows.TryGetValue(name, out var o)) return false;
            pos = V(((Dictionary<string, object>)o)["world"]);
            return true;
        }

        public static IEnumerable<string> PointIds()
        {
            foreach (var k in ((Dictionary<string, object>)Root["points"]).Keys) yield return k;
        }

        static Vector3 V(object o)
        {
            var l = (List<object>)o;
            return new Vector3(F(l[0]), F(l[1]), F(l[2]));
        }

        static float F(object o) => o == null ? 0f : Convert.ToSingle(o, CultureInfo.InvariantCulture);

        // ------------------------------------------------------------ 最小 JSON
        static class MiniJson
        {
            public static object Parse(string s) { int i = 0; return Val(s, ref i); }

            static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

            static object Val(string s, ref int i)
            {
                Ws(s, ref i);
                char c = s[i];
                if (c == '{')
                {
                    var d = new Dictionary<string, object>(); i++;
                    Ws(s, ref i);
                    if (s[i] == '}') { i++; return d; }
                    while (true)
                    {
                        Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++; // ':'
                        d[k] = Val(s, ref i); Ws(s, ref i);
                        if (s[i] == ',') { i++; continue; }
                        i++; return d;
                    }
                }
                if (c == '[')
                {
                    var l = new List<object>(); i++;
                    Ws(s, ref i);
                    if (s[i] == ']') { i++; return l; }
                    while (true)
                    {
                        l.Add(Val(s, ref i)); Ws(s, ref i);
                        if (s[i] == ',') { i++; continue; }
                        i++; return l;
                    }
                }
                if (c == '"') return Str(s, ref i);
                if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
                if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
                if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
                int st = i;
                while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
                return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
            }

            static string Str(string s, ref int i)
            {
                var sb = new StringBuilder(); i++;
                while (s[i] != '"')
                {
                    if (s[i] == '\\')
                    {
                        i++;
                        char e = s[i];
                        if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                        else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e);
                    }
                    else sb.Append(s[i]);
                    i++;
                }
                i++;
                return sb.ToString();
            }
        }
    }
}
#endif
