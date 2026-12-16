using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AtlasShahed
{
    public static class R
    {
        static readonly Dictionary<string, FieldInfo> cache = new Dictionary<string, FieldInfo>();

        public static FieldInfo F(Type t, string name)
        {
            string k = t.FullName + "::" + name;
            if (cache.TryGetValue(k, out var f)) return f;
            f = AccessTools.Field(t, name);
            cache[k] = f;
            return f;
        }

        public static T Get<T>(object o, string name)
        {
            if (o == null) return default(T);
            var f = F(o.GetType(), name);
            if (f == null) { Plugin.WarnOnce("no field " + o.GetType().Name + "." + name); return default(T); }
            return (T)f.GetValue(o);
        }

        public static bool Set(object o, string name, object v)
        {
            if (o == null) return false;
            var f = F(o.GetType(), name);
            if (f == null) { Plugin.WarnOnce("no field " + o.GetType().Name + "." + name); return false; }
            try { f.SetValue(o, v); return true; }
            catch (Exception e) { Plugin.WarnOnce("set " + name + ": " + e.Message); return false; }
        }
    }

    public static class Fnv
    {
        public static int Hash(string s, HashSet<int> used)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                h &= 0x7fffffff;
                if (h == 0) h = 1;
                while (used != null && used.Contains(h)) h++;
                used?.Add(h);
                return h;
            }
        }
    }
}
