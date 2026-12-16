using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace AtlasShahed
{
    /// <summary>Binary model pack exported from Blender (ATL2 format). Unity space, metres.</summary>
    public class Pack
    {
        public class Mat { public string name; public Color col; public float metal, smooth; public Color emit; public int flags; public byte[] png; public Material mat; }
        public class MeshD { public string name; public Vector3[] pos, nrm; public Vector2[] uv; public List<int> subMat = new List<int>(); public List<int[]> subIdx = new List<int[]>(); public Mesh mesh; }
        public class Node { public string name; public int parent; public Vector3 pos; public Quaternion rot; public Vector3 scl; public int mesh; public Dictionary<string, string> props = new Dictionary<string, string>(); }
        public class Track { public int node; public Vector3[] p; public Quaternion[] r; public Vector3[] s; }
        public class Group { public string name; public List<Node> nodes = new List<Node>(); public int samples; public List<Track> tracks = new List<Track>(); }

        public List<Mat> mats = new List<Mat>();
        public List<MeshD> meshes = new List<MeshD>();
        public Dictionary<string, Group> groups = new Dictionary<string, Group>();

        static int I(BinaryReader r) => r.ReadInt32();
        static float F(BinaryReader r) => r.ReadSingle();
        static string S(BinaryReader r) { int n = r.ReadInt32(); return Encoding.UTF8.GetString(r.ReadBytes(n)); }
        static Vector3 V3(BinaryReader r) => new Vector3(F(r), F(r), F(r));
        static Quaternion Q(BinaryReader r) => new Quaternion(F(r), F(r), F(r), F(r));

        public static Pack Load(Stream gz)
        {
            var p = new Pack();
            using (var z = new GZipStream(gz, CompressionMode.Decompress))
            using (var ms = new MemoryStream())
            {
                z.CopyTo(ms); ms.Position = 0;
                var r = new BinaryReader(ms);
                var magic = Encoding.ASCII.GetString(r.ReadBytes(4));
                if (magic != "ATL2") throw new Exception("bad pack magic " + magic);
                I(r);
                int nm = I(r);
                for (int i = 0; i < nm; i++)
                {
                    var m = new Mat { name = S(r) };
                    m.col = new Color(F(r), F(r), F(r), F(r)); m.metal = F(r); m.smooth = F(r);
                    m.emit = new Color(F(r), F(r), F(r)); m.flags = I(r);
                    int L = I(r); m.png = L > 0 ? r.ReadBytes(L) : null;
                    p.mats.Add(m);
                }
                int nme = I(r);
                for (int i = 0; i < nme; i++)
                {
                    var m = new MeshD { name = S(r) };
                    int nv = I(r);
                    m.pos = new Vector3[nv]; m.nrm = new Vector3[nv]; m.uv = new Vector2[nv];
                    for (int k = 0; k < nv; k++) m.pos[k] = V3(r);
                    for (int k = 0; k < nv; k++) m.nrm[k] = V3(r);
                    for (int k = 0; k < nv; k++) m.uv[k] = new Vector2(F(r), F(r));
                    int ns = I(r);
                    for (int s = 0; s < ns; s++)
                    {
                        m.subMat.Add(I(r)); int ni = I(r); var idx = new int[ni];
                        for (int k = 0; k < ni; k++) idx[k] = r.ReadInt32();
                        m.subIdx.Add(idx);
                    }
                    p.meshes.Add(m);
                }
                int ng = I(r);
                for (int g = 0; g < ng; g++)
                {
                    var gr = new Group { name = S(r) };
                    int nn = I(r);
                    for (int k = 0; k < nn; k++)
                    {
                        var n = new Node { name = S(r), parent = I(r), pos = V3(r), rot = Q(r), scl = V3(r), mesh = I(r) };
                        var props = S(r);
                        foreach (var kv in props.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            int e = kv.IndexOf('=');
                            if (e > 0) n.props[kv.Substring(0, e)] = kv.Substring(e + 1);
                        }
                        gr.nodes.Add(n);
                    }
                    gr.samples = I(r);
                    int nt = I(r);
                    for (int t = 0; t < nt; t++)
                    {
                        var tr = new Track { node = I(r), p = new Vector3[gr.samples], r = new Quaternion[gr.samples], s = new Vector3[gr.samples] };
                        for (int k = 0; k < gr.samples; k++) { tr.p[k] = V3(r); tr.r[k] = Q(r); tr.s[k] = V3(r); }
                        gr.tracks.Add(tr);
                    }
                    p.groups[gr.name] = gr;
                }
            }
            return p;
        }

        static Shader lit;
        public Material GetMat(int i)
        {
            var m = mats[i];
            if (m.mat != null) return m.mat;
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(lit) { name = "SHD_" + m.name };
            Color c = m.col;
            mat.SetColor("_BaseColor", c); mat.SetColor("_Color", c);
            mat.SetFloat("_Metallic", m.metal);
            mat.SetFloat("_EnvironmentReflections", 0f); mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.SetFloat("_Cull", 2f);
            mat.SetFloat("_Smoothness", Mathf.Min(0.45f, m.smooth * 0.6f));
            if ((m.flags & 2) != 0 && m.png != null)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = m.name };
                tex.LoadImage(m.png);
                mat.SetTexture("_BaseMap", tex); mat.SetTexture("_MainTex", tex);
            }
            if (m.emit.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", m.emit * 1.5f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            m.mat = mat;
            return mat;
        }

        public Mesh GetMesh(int i)
        {
            var d = meshes[i];
            if (d.mesh != null) return d.mesh;
            var m = new Mesh { name = "SHD_" + d.name };
            int n = d.pos.Length;
            var pos = new Vector3[n * 2]; var nrm = new Vector3[n * 2]; var uv = new Vector2[n * 2];
            for (int k = 0; k < n; k++) { pos[k] = pos[k + n] = d.pos[k]; nrm[k] = d.nrm[k]; nrm[k + n] = -d.nrm[k]; uv[k] = uv[k + n] = d.uv[k]; }
            if (n * 2 > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.vertices = pos; m.normals = nrm; m.uv = uv;
            m.subMeshCount = d.subIdx.Count;
            for (int s = 0; s < d.subIdx.Count; s++)
            {
                var src = d.subIdx[s]; var tri = new int[src.Length * 2];
                for (int k = 0; k < src.Length; k += 3)
                {
                    tri[k] = src[k]; tri[k + 1] = src[k + 1]; tri[k + 2] = src[k + 2];
                    int o = src.Length + k; tri[o] = src[k] + n; tri[o + 1] = src[k + 2] + n; tri[o + 2] = src[k + 1] + n;
                }
                m.SetTriangles(tri, s);
            }
            m.RecalculateBounds();
            try { m.RecalculateTangents(); } catch { }
            m.UploadMeshData(false);
            d.mesh = m;
            return m;
        }

        public Transform[] Build(string group, Transform parent, int layer)
        {
            var g = groups[group];
            var t = new Transform[g.nodes.Count];
            for (int i = 0; i < g.nodes.Count; i++)
            {
                var n = g.nodes[i];
                var go = new GameObject(n.name) { layer = layer };
                t[i] = go.transform;
            }
            for (int i = 0; i < g.nodes.Count; i++)
            {
                var n = g.nodes[i];
                t[i].SetParent(n.parent >= 0 ? t[n.parent] : parent, false);
                t[i].localPosition = n.pos; t[i].localRotation = n.rot; t[i].localScale = n.scl;
                if (n.mesh >= 0)
                {
                    var d = meshes[n.mesh];
                    t[i].gameObject.AddComponent<MeshFilter>().sharedMesh = GetMesh(n.mesh);
                    var mr = t[i].gameObject.AddComponent<MeshRenderer>();
                    var ms = new Material[d.subMat.Count];
                    for (int s = 0; s < ms.Length; s++) ms[s] = GetMat(d.subMat[s]);
                    mr.sharedMaterials = ms;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            return t;
        }

        public static Transform Find(Transform[] t, string name)
        {
            foreach (var x in t) if (x != null && x.name == name) return x;
            return null;
        }
    }
}
