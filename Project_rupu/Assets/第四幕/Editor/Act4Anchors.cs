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
    /// 读 Data/act4_anchors.json（rupu_a4_env.py --anchors 生成，不手改）。
    /// placements：藏点件/陈设/破祠放进祠堂的局部位置；assets.&lt;资产&gt;.objects.&lt;名&gt;.hall_unity：祠堂局部坐标。
    /// JsonUtility 读不了字典，这里带一个最小 JSON 解析器（只给编辑器用）。
    /// </summary>
    public static class Act4Anchors
    {
        public static string JsonPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Data", "act4_anchors.json"));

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

        /// <summary>placements.&lt;asset&gt;：祠堂局部位置 + 团结 yaw。</summary>
        public static bool Placement(string asset, out Vector3 pos, out float yaw)
        {
            pos = Vector3.zero; yaw = 0f;
            var pl = Root["placements"] as Dictionary<string, object>;
            if (pl == null || !pl.TryGetValue(asset, out var o)) return false;
            var d = (Dictionary<string, object>)o;
            pos = V(d["unity"]);
            yaw = F(d["yaw_unity"]);
            return true;
        }

        /// <summary>assets.&lt;asset&gt;.objects.&lt;name&gt;.hall_unity（祠堂局部）。PROP_ScatteredPages 用 unity（页组局部）。</summary>
        public static bool Hall(string asset, string name, out Vector3 pos)
        {
            pos = Vector3.zero;
            var o = Obj(asset, name);
            if (o == null) return false;
            if (o.TryGetValue("hall_unity", out var h)) { pos = V(h); return true; }
            if (o.TryGetValue("unity", out var u)) { pos = V(u); return true; }
            return false;
        }

        public static Dictionary<string, object> Obj(string asset, string name)
        {
            var assets = Root["assets"] as Dictionary<string, object>;
            if (assets == null || !assets.TryGetValue(asset, out var a)) return null;
            var objs = ((Dictionary<string, object>)a)["objects"] as Dictionary<string, object>;
            if (objs == null || !objs.TryGetValue(name, out var o)) return null;
            return (Dictionary<string, object>)o;
        }

        public static IEnumerable<KeyValuePair<string, Dictionary<string, object>>> Objects(string asset)
        {
            var assets = Root["assets"] as Dictionary<string, object>;
            if (assets == null || !assets.TryGetValue(asset, out var a)) yield break;
            var objs = ((Dictionary<string, object>)a)["objects"] as Dictionary<string, object>;
            foreach (var kv in objs) yield return new KeyValuePair<string, Dictionary<string, object>>(kv.Key, (Dictionary<string, object>)kv.Value);
        }

        public static IEnumerable<string> AssetNames()
        {
            var assets = Root["assets"] as Dictionary<string, object>;
            if (assets == null) yield break;
            foreach (var k in assets.Keys) yield return k;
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
