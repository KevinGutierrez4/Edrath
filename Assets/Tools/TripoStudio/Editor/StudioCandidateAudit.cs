using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Edrath.TripoStudio.Editor
{
    // Candidate-only importer: never opens/saves a campaign scene or alters an existing prefab.
    public static class StudioCandidateAudit
    {
        const string CandidateRoot = "Assets/Game/Art/Phase9TripoStudioCandidates_v001/";
        [Serializable] public sealed class Job { public string runId, outputDirectory; public Entry[] entries; }
        [Serializable] public sealed class Entry
        {
            public string id, fbxSource, baseColorSource, normalSource, ormSource, group;
            public Vector3 targetSize;
            public int textureSize, triangleTarget;
        }
        [Serializable] public sealed class ItemReport
        {
            public string id, source, prefab, collisionStatus;
            public bool readableRestoredOff, finiteVertices, uvComplete, normalsComplete, urpMaterial;
            public long triangles, vertices;
            public int meshCount, materialCount, degenerateTriangles;
            public Vector3 sourceSize, preparedSize, appliedScaleVector;
            public bool metricModule;
            public float appliedUniformScale, appliedYaw;
            public string[] captures;
        }
        [Serializable] public sealed class Receipt
        {
            public string runId, utc, unityVersion, graphics, error, captureKind;
            public bool executed, success, campaignSceneSaved, humanArtApproved;
            public ItemReport[] items;
        }

        public static void RunBatch()
        {
            var command = Environment.GetCommandLineArgs();
            var key = Array.IndexOf(command, "-tripoStudioAuditJob");
            if (key < 0 || key + 1 >= command.Length) throw new ArgumentException("Missing explicit job path.");
            var job = JsonUtility.FromJson<Job>(File.ReadAllText(command[key + 1]));
            if (job == null || string.IsNullOrEmpty(job.runId) || job.entries == null) throw new InvalidDataException("Invalid fresh job.");
            if (Directory.Exists(job.outputDirectory)) throw new IOException("Fresh evidence directory required; preserve previous runs.");
            Directory.CreateDirectory(job.outputDirectory);
            var receipt = new Receipt { runId = job.runId, utc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion, graphics = SystemInfo.graphicsDeviceType.ToString(),
                executed = true, captureKind = "Isolated asset PreviewRenderUtility renders; not gameplay/window screenshots." };
            var reports = new List<ItemReport>();
            try
            {
                if (Application.unityVersion != "6000.5.5f1") throw new InvalidOperationException("Preserve the project Editor version.");
                foreach (var entry in job.entries) reports.Add(ImportAndInspect(entry, job.outputDirectory));
                receipt.success = true;
            }
            catch (Exception e) { receipt.error = e.ToString(); Debug.LogException(e); }
            receipt.items = reports.ToArray();
            File.WriteAllText(Path.Combine(job.outputDirectory, "receipt.json"), JsonUtility.ToJson(receipt, true));
            Debug.Log("[TRIPO-STUDIO-AUDIT] " + JsonUtility.ToJson(receipt));
            if (Application.isBatchMode) EditorApplication.Exit(receipt.success ? 0 : 2);
        }

        static ItemReport ImportAndInspect(Entry entry, string output)
        {
            if (string.IsNullOrEmpty(entry.id) || !System.Text.RegularExpressions.Regex.IsMatch(entry.id, "^[A-Za-z0-9_]+$"))
                throw new InvalidDataException("Unsafe candidate ID.");
            var folder = CandidateRoot + entry.id;
            if (Directory.Exists(folder)) throw new IOException("Candidate import already exists; create an explicit revision, never overwrite it.");
            Directory.CreateDirectory(folder + "/Textures");
            Directory.CreateDirectory(folder + "/Materials");
            var fbx = folder + "/" + entry.id + ".fbx";
            File.Copy(entry.fbxSource, fbx, false);
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (importer == null) throw new InvalidDataException("Unity did not identify the FBX.");
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.addCollider = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) throw new InvalidDataException("FBX produced no model.");

            var report = new ItemReport { id = entry.id, source = fbx, finiteVertices = true,
                uvComplete = true, normalsComplete = true,
                collisionStatus = "Candidate visual only. Existing campaign colliders/support profiles retained; placement/collision fitting still requires integration checks." };
            var unique = model.GetComponentsInChildren<MeshFilter>(true).Select(x => x.sharedMesh).Where(x => x != null).Distinct().ToArray();
            report.meshCount = unique.Length;
            foreach (var mesh in unique)
            {
                var points = mesh.vertices; var normals = mesh.normals; var uv = mesh.uv;
                report.vertices += points.Length;
                report.normalsComplete &= normals.Length == points.Length;
                report.uvComplete &= uv.Length == points.Length;
                foreach (var p in points) report.finiteVertices &= Finite(p.x) && Finite(p.y) && Finite(p.z);
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                    var indices = mesh.GetTriangles(s); report.triangles += indices.Length / 3;
                    for (int i = 0; i < indices.Length; i += 3)
                        if (Vector3.Cross(points[indices[i + 1]] - points[indices[i]], points[indices[i + 2]] - points[indices[i]]).sqrMagnitude < 1e-18f)
                            report.degenerateTriangles++;
                }
            }
            if (!report.finiteVertices || !report.uvComplete || !report.normalsComplete || report.triangles == 0)
                throw new InvalidDataException("Candidate mesh has missing/invalid structural data.");
            if (report.triangles > entry.triangleTarget * 1.25f)
                throw new InvalidDataException("Candidate exceeds its provisional generation target by over 25%; do not silently simplify baked maps.");

            var material = MakeMaterial(folder, entry);
            report.urpMaterial = material.shader.name == "Universal Render Pipeline/Lit";
            var root = new GameObject("Candidate_" + entry.id);
            try
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
                var normalization = new GameObject("Model"); normalization.transform.SetParent(root.transform,false);
                visual.name = "Source"; visual.transform.SetParent(normalization.transform, false);
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                    renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
                var bounds = BoundsOf(visual); report.sourceSize = bounds.size;
                report.appliedYaw = (bounds.size.z > bounds.size.x) != (entry.targetSize.z > entry.targetSize.x) ? 90 : 0;
                visual.transform.localRotation = Quaternion.Euler(0, report.appliedYaw, 0) * visual.transform.localRotation;
                bounds = BoundsOf(visual);
                var target = Mathf.Max(entry.targetSize.x, entry.targetSize.y, entry.targetSize.z);
                var extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                if (extent < .00001f) throw new InvalidDataException("Empty model bounds.");
                report.metricModule = entry.group == "walls" || entry.id == "BridgeTimberDeckModule";
                report.appliedUniformScale = report.metricModule ? 0 : target / extent;
                report.appliedScaleVector = report.metricModule
                    ? new Vector3(entry.targetSize.x/bounds.size.x,entry.targetSize.y/bounds.size.y,entry.targetSize.z/bounds.size.z)
                    : Vector3.one*report.appliedUniformScale;
                normalization.transform.localScale = report.appliedScaleVector;
                bounds = BoundsOf(visual);
                var anchor = entry.group == "walls" ? new Vector3(bounds.min.x,bounds.min.y,bounds.center.z)
                    : entry.id == "BridgeTimberDeckModule" ? new Vector3(bounds.min.x,bounds.max.y,bounds.min.z)
                    : new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                normalization.transform.localPosition -= anchor;
                report.preparedSize = BoundsOf(visual).size;
                // Record actual size rather than pretending a prompt produces exact modular dimensions.
                report.prefab = folder + "/Candidate_" + entry.id + ".prefab";
                if (File.Exists(report.prefab)) throw new IOException("Preserve candidate prefab.");
                PrefabUtility.SaveAsPrefabAsset(root, report.prefab);
                report.materialCount = 1;
                report.captures = Capture(root, entry.id, output);
            }
            finally { Object.DestroyImmediate(root); }
            importer.isReadable = false; importer.SaveAndReimport();
            report.readableRestoredOff = !((ModelImporter)AssetImporter.GetAtPath(fbx)).isReadable;
            return report;
        }

        static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidDataException("No visible renderer.");
            var result = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) result.Encapsulate(renderer.bounds);
            return result;
        }
        static Texture2D Texture(string source, string target, bool normal, int size)
        {
            if (string.IsNullOrEmpty(source)) return null;
            File.Copy(source, target, false);
            AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            var ti = (TextureImporter)AssetImporter.GetAtPath(target);
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.mipmapEnabled = true; ti.filterMode = FilterMode.Bilinear; ti.anisoLevel = 4;
            ti.maxTextureSize = size; ti.isReadable = false; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }
        static Material MakeMaterial(string folder, Entry entry)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidDataException("Existing URP/Lit shader unavailable.");
            var material = new Material(shader) { name = entry.id + "_URP" };
            var albedo = Texture(entry.baseColorSource, folder + "/Textures/BaseColor" + Path.GetExtension(entry.baseColorSource), false, entry.textureSize);
            if (albedo != null) material.SetTexture("_BaseMap", albedo);
            var normal = Texture(entry.normalSource, folder + "/Textures/Normal" + Path.GetExtension(entry.normalSource), true, entry.textureSize);
            if (normal != null) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
            if (!string.IsNullOrEmpty(entry.ormSource))
            {
                var input = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                var output = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try
                {
                    if (!input.LoadImage(File.ReadAllBytes(entry.ormSource))) throw new InvalidDataException("Packed PBR texture unreadable.");
                    output.Reinitialize(input.width, input.height);
                    var pixels = input.GetPixels32();
                    for (int i = 0; i < pixels.Length; i++)
                        pixels[i] = new Color32(pixels[i].b, 0, 0, (byte)(255 - pixels[i].g));
                    output.SetPixels32(pixels); output.Apply();
                    var path = folder + "/Textures/MetallicSmoothness.png";
                    File.WriteAllBytes(path, output.EncodeToPNG());
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                    ti.sRGBTexture = false; ti.mipmapEnabled = true; ti.maxTextureSize = entry.textureSize;
                    ti.isReadable = false; ti.SaveAndReimport();
                    material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                    material.SetFloat("_Metallic", 1); material.SetFloat("_Smoothness", 1);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                finally { Object.DestroyImmediate(input); Object.DestroyImmediate(output); }
            }
            AssetDatabase.CreateAsset(material, folder + "/Materials/" + entry.id + "_URP.mat");
            return material;
        }

        internal static string[] Capture(GameObject root, string id, string output)
        {
            var views = new[] { new Vector3(1,.65f,-1), new Vector3(-1,.65f,-1),
                new Vector3(1,.65f,1), new Vector3(-1,.65f,1), new Vector3(.001f,1,.001f) };
            var files = new List<string>();
            for (int index = 0; index < views.Length; index++)
            {
                var preview = new PreviewRenderUtility();
                try
                {
                    var clone = Object.Instantiate(root); preview.AddSingleGO(clone);
                    var bounds = BoundsOf(clone);
                    preview.camera.orthographic = true;
                    preview.camera.clearFlags = CameraClearFlags.SolidColor;
                    preview.camera.backgroundColor = new Color(.11f,.14f,.16f,1);
                    preview.camera.nearClipPlane = .01f; preview.camera.farClipPlane = 5000;
                    preview.camera.transform.position = bounds.center + views[index].normalized * (bounds.size.magnitude + 10);
                    preview.camera.transform.LookAt(bounds.center);
                    preview.lights[0].intensity = 1.4f; preview.lights[0].transform.rotation = Quaternion.Euler(45,35,0);
                    preview.lights[1].intensity = .7f; preview.lights[1].transform.rotation = Quaternion.Euler(340,210,0);
                    preview.ambientColor = new Color(.35f,.38f,.4f,1);
                    float maxX = 0, maxY = 0;
                    for (int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2)
                    {
                        var local = preview.camera.transform.InverseTransformPoint(bounds.center + Vector3.Scale(bounds.extents,new Vector3(x,y,z)));
                        maxX=Mathf.Max(maxX,Mathf.Abs(local.x));maxY=Mathf.Max(maxY,Mathf.Abs(local.y));
                    }
                    preview.camera.orthographicSize = Mathf.Max(maxY, maxX/(1280f/960f))*1.12f;
                    preview.BeginStaticPreview(new Rect(0,0,1280,960));
                    preview.Render(true);
                    var image = preview.EndStaticPreview();
                    var file = Path.Combine(output,id+"-view"+index+".png");
                    File.WriteAllBytes(file,image.EncodeToPNG());Object.DestroyImmediate(image);files.Add(file);
                }
                finally { preview.Cleanup(); }
            }
            return files.ToArray();
        }
    }
}
