using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Arpeggio.Editor
{
    /// <summary>
    /// Builds clean, organic stylized low-poly 3D meshes saved as assets:
    /// Samurai straw hat (kasa), woven backpack sack, katana blade, slash crescent arc,
    /// soft organic sakura blossom cluster, distant mountain ridge, temple chime bell, and crystal.
    /// </summary>
    public static class ArpeggioMeshFactory
    {
        private const string MeshDir = "Assets/Meshes";

        public static Mesh GetOrCreateStrawHat() => SaveOrLoad("Mesh_StrawHat", BuildStrawHatMesh(), true);
        public static Mesh GetOrCreateSlashArc() => SaveOrLoad("Mesh_SlashArc", BuildSlashArcMesh());
        public static Mesh GetOrCreateBlossomCluster() => SaveOrLoad("Mesh_BlossomCluster", BuildOrganicCluster(1.0f, 0.22f, 42));
        public static Mesh GetOrCreateMountainRidge() => SaveOrLoad("Mesh_MountainRidge", BuildMountainRidge());
        public static Mesh GetOrCreateChimeBell() => SaveOrLoad("Mesh_ChimeBell", BuildChimeBell(), true);
        public static Mesh GetOrCreateCrystal() => SaveOrLoad("Mesh_Crystal", BuildCrystal());

        private static Mesh SaveOrLoad(string name, Mesh created, bool forceOverwrite = false)
        {
            if (!AssetDatabase.IsValidFolder(MeshDir))
                AssetDatabase.CreateFolder("Assets", "Meshes");

            string path = $"{MeshDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                if (!forceOverwrite)
                {
                    Object.DestroyImmediate(created);
                    return existing;
                }
                AssetDatabase.DeleteAsset(path);
            }
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static Mesh BuildStrawHatMesh()
        {
            var mesh = new Mesh { name = "Mesh_StrawHat" };
            int segs = 24;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Apex
            verts.Add(new Vector3(0f, 0.36f, 0f));
            // Mid ridge
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.48f, 0.16f, Mathf.Sin(a) * 0.48f));
            }
            // Wide samurai kasa rim
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.96f, -0.04f, Mathf.Sin(a) * 0.96f));
            }
            // Underside center
            int underCenter = verts.Count;
            verts.Add(new Vector3(0f, 0.08f, 0f));

            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                int m0 = 1 + i, m1 = 1 + next;
                int r0 = 1 + segs + i, r1 = 1 + segs + next;

                // Top cone (outward-facing clockwise from above)
                tris.Add(0); tris.Add(m0); tris.Add(m1);
                // Sloped brim (outward-facing)
                tris.Add(m0); tris.Add(r0); tris.Add(r1);
                tris.Add(m0); tris.Add(r1); tris.Add(m1);
                // Underside (downward-facing)
                tris.Add(underCenter); tris.Add(r1); tris.Add(r0);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildSlashArcMesh()
        {
            var mesh = new Mesh { name = "Mesh_SlashArc" };
            int segs = 14;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float ang = Mathf.Lerp(-75f, 75f, t) * Mathf.Deg2Rad;
                float thickness = Mathf.Sin(t * Mathf.PI) * 0.55f;
                float outerR = 1.55f;
                float innerR = outerR - Mathf.Max(0.06f, thickness);
                verts.Add(new Vector3(Mathf.Cos(ang) * outerR, Mathf.Sin(ang) * outerR, 0f));
                verts.Add(new Vector3(Mathf.Cos(ang) * innerR, Mathf.Sin(ang) * innerR, 0f));
            }

            for (int i = 0; i < segs; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                tris.Add(b + 1); tris.Add(b + 2); tris.Add(b + 3);
                // Double-sided
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildOrganicCluster(float radius, float noiseAmt, int seed)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var src = tmp.GetComponent<MeshFilter>().sharedMesh;
            var mesh = Object.Instantiate(src);
            mesh.name = "Mesh_BlossomCluster";
            Object.DestroyImmediate(tmp);

            var verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                float n = Mathf.Sin(v.x * 5.2f + seed) * Mathf.Cos(v.y * 4.8f) * Mathf.Sin(v.z * 5.1f);
                v *= (radius + n * noiseAmt);
                v.y *= 0.68f; // Soft wide sakura canopy silhouette
                verts[i] = v;
            }
            mesh.vertices = verts;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildMountainRidge()
        {
            var mesh = new Mesh { name = "Mesh_MountainRidge" };
            int cols = 18;
            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int i = 0; i <= cols; i++)
            {
                float t = i / (float)cols;
                float x = Mathf.Lerp(-28f, 28f, t);
                float h = (Mathf.Sin(t * Mathf.PI) * 14f)
                        + (Mathf.Sin(t * Mathf.PI * 3.2f) * 3.8f)
                        + (Mathf.Cos(t * Mathf.PI * 5.5f) * 1.4f);
                h = Mathf.Max(1.5f, h);
                verts.Add(new Vector3(x, 0f, 0f));
                verts.Add(new Vector3(x, h, 0f));
            }

            for (int i = 0; i < cols; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildChimeBell()
        {
            var mesh = new Mesh { name = "Mesh_ChimeBell" };
            int segs = 16;
            float[] heights = { 0.42f, 0.25f, 0.0f, -0.32f, -0.42f };
            float[] radii   = { 0.06f, 0.24f, 0.30f, 0.44f, 0.48f };

            var verts = new List<Vector3>();
            var tris = new List<int>();

            for (int r = 0; r < heights.Length; r++)
            for (int s = 0; s < segs; s++)
            {
                float a = (s / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * radii[r], heights[r], Mathf.Sin(a) * radii[r]));
            }

            for (int r = 0; r < heights.Length - 1; r++)
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                int a0 = r * segs + s;
                int a1 = r * segs + next;
                int b0 = (r + 1) * segs + s;
                int b1 = (r + 1) * segs + next;
                tris.Add(a0); tris.Add(a1); tris.Add(b1);
                tris.Add(a0); tris.Add(b1); tris.Add(b0);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildCrystal()
        {
            var mesh = new Mesh { name = "Mesh_Crystal" };
            int segs = 6;
            var verts = new List<Vector3> { new Vector3(0f, 0.85f, 0f) };
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.34f, 0.0f, Mathf.Sin(a) * 0.34f));
            }
            verts.Add(new Vector3(0f, -0.65f, 0f));

            var tris = new List<int>();
            int bot = verts.Count - 1;
            for (int i = 0; i < segs; i++)
            {
                int next = (i + 1) % segs;
                tris.Add(0); tris.Add(1 + next); tris.Add(1 + i);
                tris.Add(bot); tris.Add(1 + i); tris.Add(1 + next);
            }

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
