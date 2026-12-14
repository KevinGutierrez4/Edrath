using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Edrath.ArtTests;
using Edrath.CameraSystem;
using Edrath.Core;
using Edrath.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Edrath.Editor
{
    public static partial class PhaseOneEditorTasks
    {
        public const string PixelProbeScene = "Assets/Scenes/ArtTests/Phase2PixelArtProbe.unity";
        private const string PixelEvidence = "Docs/Verification/Phase2PixelArt";
        private const string PixelAssets = "Assets/Game/Art/Phase2PixelProbe";
        private const string PixelSource = "ArtDirection/candidates/Phase2_v001/character_directions_source.png";
        private static readonly string[] PixelNames = { "Front", "FrontLeft", "Left", "BackLeft", "Back", "BackRight", "Right", "FrontRight" };
        private static readonly string[] PaletteHex = {
            "11151D","1E242B","303940","4B555B","66716F","8A958A","B1BBA4","D9DFC4",
            "172A25","284235","3F5B42","64805A","2A2324","45352D","674B38","916C49",
            "704B43","A8755F","CEA184","EDC8A0","273743","3C5362","607A85","93AAAC",
            "283F4C","417886","71B5AE","BCE0C5","2C203C","523252","8A5279","C78DAB" };

        [InitializeOnLoadMethod]
        private static void RegisterPixelInbox()
        {
            if (!AssetDatabase.IsAssetImportWorkerProcess()) EditorApplication.update += PixelPoll;
        }

        private static void PixelPoll()
        {
            const string path = "Temp/EdrathPixelRequest.json";
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                EditorApplication.isUpdating || !File.Exists(path) || !string.IsNullOrEmpty(SessionState.GetString("Edrath.Camera.Tests", ""))) return;
            var request = JsonUtility.FromJson<Request>(File.ReadAllText(path));
            if (request == null || string.IsNullOrEmpty(request.runId) || request.runId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return;
            File.Move(path, "Temp/EdrathPixelRequest_" + request.runId + ".json");
            bool success = true;
            string message = "Completed";
            try
            {
                switch (request.command)
                {
                    case "setup": SetupPixelProbe(); break;
                    case "edit-tests": StartCameraTests(false, request.runId, PixelEvidence); break;
                    case "play-tests": StartCameraTests(true, request.runId, PixelEvidence); break;
                    case "status": break;
                    default: throw new InvalidOperationException("Unknown pixel-art diagnostic command.");
                }
            }
            catch (Exception ex) { success = false; message = ex.ToString(); Debug.LogException(ex); }
            Directory.CreateDirectory(PixelEvidence);
            File.WriteAllText(PixelEvidence + "/" + request.runId + ".json", JsonUtility.ToJson(new Result {
                command = request.command, runId = request.runId, success = success, message = message,
                utc = DateTime.UtcNow.ToString("O"), unityVersion = Application.unityVersion,
                isPlaying = EditorApplication.isPlaying, isCompiling = EditorApplication.isCompiling,
                playModeStartScene = EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
                logPath = Application.consoleLogPath, buildTarget = EditorUserBuildSettings.activeBuildTarget.ToString() }, true));
        }

        private static void PixelFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            PixelFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        [MenuItem("Tools/El Ultimo Mandato/Pixel Art/Crear ensayo aislado (una vez)")]
        private static void SetupPixelProbe()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
            if (File.Exists(PixelProbeScene)) throw new IOException("Refusing to replace the existing diagnostic scene.");
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(PixelSource))) throw new IOException("Source PNG cannot be decoded.");
            var palette = PaletteHex.Select(hex => { ColorUtility.TryParseHtmlString("#" + hex, out var c); return (Color32)c; }).ToArray();
            var input = source.GetPixels32();
            var sprites = new Sprite[8];
            int sourceWidth = source.width, sourceHeight = source.height;
            int emptyOpaquePixels = 0;
            var measurements = new List<ViewMeasurement>();
            try
            {
                PixelFolder(PixelAssets + "/Sprites");
                // Gate the intended empty cell before using any cell as a directional sprite.
                var empty = Cell(sourceWidth, sourceHeight, 8);
                int occupied = 0;
                for (int y = empty.yMin; y < empty.yMax; y++)
                    for (int x = empty.xMin; x < empty.xMax; x++) if (input[y * sourceWidth + x].a >= 128) occupied++;
                if (occupied > empty.width * empty.height * .01f) throw new InvalidDataException("Last source cell is not transparent; grid needs review.");
                emptyOpaquePixels = occupied;
                for (int index = 0; index < 8; index++)
                {
                    var cell = Cell(sourceWidth, sourceHeight, index);
                    int minX = cell.xMax, minY = cell.yMax, maxX = -1, maxY = -1;
                    for (int y = cell.yMin; y < cell.yMax; y++)
                        for (int x = cell.xMin; x < cell.xMax; x++) if (input[y * sourceWidth + x].a >= 128)
                        { minX = Mathf.Min(minX, x); minY = Mathf.Min(minY, y); maxX = Mathf.Max(maxX, x); maxY = Mathf.Max(maxY, y); }
                    if (maxX < minX || maxY < minY) throw new InvalidDataException("Empty directional cell " + index);
                    int bodyWidth = maxX - minX + 1, bodyHeight = maxY - minY + 1;
                    float scale = 116f / bodyHeight;
                    if (bodyWidth * scale > 88) throw new InvalidDataException("Directional silhouette would be clipped: " + index);
                    var pixels = new Color32[96 * 128];
                    for (int y = 4; y < 120; y++)
                        for (int x = 0; x < 96; x++)
                        {
                            float fx = (x + .5f - 48) / scale + (minX + maxX + 1) * .5f;
                            int sx = Mathf.FloorToInt(fx), sy = minY + Mathf.FloorToInt((y + .5f - 4) / scale);
                            if (sx < minX || sx > maxX || sy > maxY) continue;
                            var color = input[sy * sourceWidth + sx];
                            if (color.a < 128) continue;
                            pixels[y * 96 + x] = Nearest(color, palette);
                        }
                    var texture = new Texture2D(96, 128, TextureFormat.RGBA32, false);
                    texture.SetPixels32(pixels); texture.Apply();
                    string destination = PixelAssets + "/Sprites/Probe_" + PixelNames[index] + ".png";
                    if (File.Exists(destination)) throw new IOException("Refusing to overwrite " + destination);
                    File.WriteAllBytes(destination, texture.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(texture);
                    AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 64;
                    var textureSettings = new TextureImporterSettings();
                    importer.ReadTextureSettings(textureSettings);
                    textureSettings.spriteAlignment = (int)SpriteAlignment.Custom;
                    textureSettings.spritePivot = new Vector2(.5f, 4f / 128);
                    importer.SetTextureSettings(textureSettings);
                    importer.filterMode = FilterMode.Point;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.isReadable = true;
                    importer.alphaIsTransparency = true;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.SaveAndReimport();
                    sprites[index] = AssetDatabase.LoadAssetAtPath<Sprite>(destination);
                    if (sprites[index] == null) throw new InvalidOperationException("Native Single sprite import failed; no package will be installed.");
                    measurements.Add(new ViewMeasurement { name = PixelNames[index], sourceWidth = bodyWidth, sourceHeight = bodyHeight,
                        normalizedWidth = 96, normalizedHeight = 128, normalizedBodyHeight = 116, footBaseline = 4 });
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(source); }

            var shader = Shader.Find("Edrath/Diagnostic/PixelSpriteUnlit");
            if (shader == null) throw new InvalidOperationException("Diagnostic shader is not compiled yet.");
            string materialPath = PixelAssets + "/PixelProbe.mat";
            if (File.Exists(materialPath)) throw new IOException("Refusing to overwrite diagnostic material.");
            var material = new Material(shader) { name = "PixelProbe_UnlitDiagnostic" };
            AssetDatabase.CreateAsset(material, materialPath);
            PixelFolder("Assets/Scenes/ArtTests");
            if (!AssetDatabase.CopyAsset(PhaseOneScenes.PrototypeRoom, PixelProbeScene)) throw new IOException("Could not create isolated diagnostic scene.");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.OpenScene(PixelProbeScene, OpenSceneMode.Additive);
            try
            {
                var player = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ProtagonistController>(true)).Single();
                var rig = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ThirdPersonCameraRig>(true)).Single();
                var model = player.GetComponent<ProtagonistPresentation>().ModelRoot;
                foreach (var oldRenderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    oldRenderer.gameObject.SetActive(false);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(oldRenderer.gameObject);
                }
                var visual = new GameObject("PixelAvatar_Diagnostic_NotFinal");
                visual.layer = player.gameObject.layer;
                visual.transform.SetParent(model, false);
                var renderer = visual.AddComponent<SpriteRenderer>(); renderer.sharedMaterial = material;
                var presenter = visual.AddComponent<PixelArtProbeAvatar>();
                presenter.Configure(player, rig.Output, renderer, sprites);
                rig.Output.allowMSAA = false;
                var title = FindNamed(scene, "ProtagonistTitle").GetComponent<Text>();
                title.text = "ENSAYO PIXEL ART · CANDIDATO\n8 vistas estáticas · sin animación\nWASD / flechas / stick izquierdo";
                Physics.SyncTransforms(); rig.SnapToTarget(); presenter.ApplyPresentation();
                EditorSceneManager.SaveScene(scene);
            }
            finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous); }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(PixelEvidence);
            File.WriteAllText(PixelEvidence + "/Normalization.json", JsonUtility.ToJson(new PixelMeasurement {
                sourceWidth = sourceWidth, sourceHeight = sourceHeight, palette = PaletteHex,
                emptyCellOpaquePixels = emptyOpaquePixels, views = measurements.ToArray(), scene = PixelProbeScene }, true));
        }

        private static RectInt Cell(int width, int height, int index)
        {
            int column = index % 3, row = 2 - index / 3;
            int x0 = Mathf.RoundToInt(width * column / 3f), x1 = Mathf.RoundToInt(width * (column + 1) / 3f);
            int y0 = Mathf.RoundToInt(height * row / 3f), y1 = Mathf.RoundToInt(height * (row + 1) / 3f);
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        private static Color32 Nearest(Color32 source, Color32[] palette)
        {
            float distance = float.PositiveInfinity;
            Color32 best = palette[0];
            foreach (var color in palette)
            {
                int r = source.r - color.r, g = source.g - color.g, b = source.b - color.b;
                float error = r * r * .2126f + g * g * .7152f + b * b * .0722f;
                if (error < distance) { distance = error; best = color; }
            }
            best.a = 255;
            return best;
        }

        [Serializable] private sealed class ViewMeasurement
        { public string name; public int sourceWidth, sourceHeight, normalizedWidth, normalizedHeight, normalizedBodyHeight, footBaseline; }
        [Serializable] private sealed class PixelMeasurement
        { public int sourceWidth, sourceHeight, emptyCellOpaquePixels; public string[] palette; public ViewMeasurement[] views; public string scene; }
    }
}
