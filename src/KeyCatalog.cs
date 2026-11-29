using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Ps2KeymapTool
{
    public static class KeyCatalog
    {
        private static readonly Dictionary<int, string> _labels = new Dictionary<int, string>();

        public static void Load(string dataDir)
        {
            _labels.Clear();
            string[] files = new[] { "keyindex.json", "keyindexmacro.json" };
            JavaScriptSerializer ser = new JavaScriptSerializer();
            foreach (string name in files)
            {
                string path = Path.Combine(dataDir, name);
                if (!File.Exists(path)) continue;
                try
                {
                    string json = File.ReadAllText(path, System.Text.Encoding.UTF8);
                    object root = ser.DeserializeObject(json);
                    Collect(root);
                }
                catch { }
            }
        }

        private static void Collect(object node)
        {
            Dictionary<string, object> dict = node as Dictionary<string, object>;
            if (dict != null)
            {
                if (dict.ContainsKey("keyIndex") && dict.ContainsKey("label"))
                {
                    int idx = Convert.ToInt32(dict["keyIndex"]);
                    string label = Convert.ToString(dict["label"]);
                    if (!string.IsNullOrEmpty(label)) _labels[idx] = label.Replace("\n", " ");
                }
                return;
            }
            System.Collections.IList list = node as System.Collections.IList;
            if (list != null)
            {
                foreach (object o in list) Collect(o);
            }
        }

        public static string Label(int index)
        {
            if (index == 0) return "空";
            string s;
            if (_labels.TryGetValue(index, out s)) return s;
            return "键 " + index;
        }

        public static List<KeyValuePair<int, string>> All()
        {
            List<KeyValuePair<int, string>> list = new List<KeyValuePair<int, string>>();
            SortedDictionary<int, string> sorted = new SortedDictionary<int, string>();
            foreach (KeyValuePair<int, string> kv in _labels) sorted[kv.Key] = kv.Value;
            foreach (KeyValuePair<int, string> kv in sorted) list.Add(kv);
            return list;
        }
    }
}
