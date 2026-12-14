using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace WyrmTavern.FerryLanding.Editor
{
    public static class FerryIsometricBuilder
    {
        private const string Art = "Assets/Art/FerryTavern/Isometric";
        private const string StudyArt = "Assets/Art/FerryTavern/IsometricStudy";
        private const string TileDir = "Assets/Tilemaps/Tiles/FerryTavern/Isometric";
        private const string Plan = "Assets/GameData/Map/FerryTavern/isometric-hall.json";
        public const string ScenePath = "Assets/Scenes/FerryTavernIsometric.unity";

        [MenuItem("Tools/Wyrm Tavern/Rebuild Isometric Hall Study")]
        public static void Rebuild()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        private static Sprite Import(string name, int ppu)
        {
            string file = Art + "/" + name + ".png";
            var importer = AssetImporter.GetAtPath(file) as TextureImporter;
            if (!importer) throw new FileNotFoundException(file);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                importer.spritePixelsPerUnit != ppu || importer.filterMode != FilterMode.Point ||
                importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                settings.spriteMeshType != SpriteMeshType.FullRect || settings.spriteAlignment != (int)SpriteAlignment.BottomCenter)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spriteGenerateFallbackPhysicsShape = false;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(file);
        }

        private static Tile TileFor(string name, Sprite art)
        {
            string path = TileDir + "/" + name + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (!tile)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }
            tile.sprite = art;
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static Texture2D[] VisitorLooks(string suffix)
        {
            var names = Enum.GetNames(typeof(FerryIsometricSheet));
            return Array.ConvertAll(names, name =>
            {
                string path = $"{StudyArt}/{name}{suffix}.png";
                var sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!sheet) throw new FileNotFoundException(path);
                return sheet;
            });
        }

        public static void Build()
        {
            var source = AssetDatabase.LoadAssetAtPath<TextAsset>(Plan);
            var plan = JsonUtility.FromJson<FerryIsometricPlan>(source.text);
            var walkLooks = VisitorLooks("");
            var runLooks = VisitorLooks("Run");
            int ppu = plan.ppu;
            if (!AssetDatabase.IsValidFolder(TileDir))
                AssetDatabase.CreateFolder("Assets/Tilemaps/Tiles/FerryTavern", "Isometric");
            var sprites = new Dictionary<string, Sprite>();
            foreach (var file in Directory.GetFiles(Art, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                sprites.Add(name, Import(name, ppu));
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/FerryTavern/Materials/HallUnlit.mat");
            if (!material) throw new InvalidOperationException("The hall material is missing.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Isometric camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.backgroundColor = new Color32(33, 26, 27, 255);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = camera.allowMSAA = false;
            camera.transform.position = new Vector3(50f / ppu, -256f / ppu, -10);
            camera.orthographicSize = Mathf.Max(400f, 640f / camera.aspect) / ppu;

            var grid = new GameObject("Ferry hall", typeof(Grid)).GetComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(2f, 1f, 1f);
            Vector3 Ground(float u, float v) => FerryIsometricHall.FloorPoint(grid, plan.tileStep, u, v);
            GameObject Group(string name)
            {
                var obj = new GameObject(name);
                obj.transform.SetParent(grid.transform, false);
                return obj;
            }
            Tilemap Map(string label, string layer, int order)
            {
                var obj = Group(label);
                obj.layer = LayerMask.NameToLayer("Tilemaps");
                var map = obj.AddComponent<Tilemap>();
                map.tileAnchor = Vector3.zero;
                var renderer = obj.AddComponent<TilemapRenderer>();
                renderer.sortingLayerName = layer;
                renderer.sortingOrder = order;
                renderer.sharedMaterial = material;
                return map;
            }
            SpriteRenderer Image(string name, string key, string layer, int order, Vector3 pos, Transform parent = null)
            {
                var obj = new GameObject(name);
                obj.transform.SetParent(parent ? parent : grid.transform, false);
                obj.transform.position = pos;
                var image = obj.AddComponent<SpriteRenderer>();
                image.sharedMaterial = material;
                if (key != null) image.sprite = sprites[key];
                image.sortingLayerName = layer;
                image.sortingOrder = order;
                return image;
            }
            // All full-room layers have a common pixel origin at (590,144).
            Vector3 bottom = new Vector3(50f, -656f, 0f) / ppu;
            Image("Floor section", "foundation", "Ground Bottom", 0, bottom);
            var floor = Map("Flagstones", "Ground Middle", 0);
            var stones = new Tile[11];
            for (int i = 0; i < stones.Length; i++) stones[i] = TileFor("stone" + i, sprites["stone" + i]);
            for (int v = 0; v < plan.stoneRows; ++v)
            for (int u = 0; u < plan.stoneCols; ++u)
                floor.SetTile(new Vector3Int(-v - 1, -u - 1, 0), stones[plan.stones[v * plan.stoneCols + u]]);
            floor.CompressBounds();
            Image("Woven rugs", "carpets", "Ground Top", 0, bottom);
            Image("Window and hearth light", "light", "Ground Top", 1, bottom);
            var walls = Image("Doors and walls", "walls0", "Stuff1", 0, bottom);
            var wallStates = new List<Sprite> { sprites["walls0"], sprites["walls1"], sprites["walls2"] };
            if (sprites.TryGetValue("walls3", out var bothOpen)) wallStates.Add(bothOpen);
            Image("Front cutaway", "trim", "Front1", 0, bottom);

            var tables = new List<GameObject>();
            foreach (var p in plan.props)
            {
                var obj = Group(p.name);
                obj.transform.position = Ground(p.u, p.v);
                Vector3 anchor = obj.transform.position - Vector3.up * (155f / ppu);
                Image("Contact", "shadow-" + p.name, "Stuff1", 3, anchor, obj.transform);
                Image("Body", p.name, "Instance", FerryIsometricHall.Depth(p.u, p.v), anchor, obj.transform);
                if (p.optional) tables.Add(obj);
            }

            var actors = new SpriteRenderer[plan.actors.Length];
            var shadows = new SpriteRenderer[actors.Length];
            for (int i = 0; i < actors.Length; i++)
            {
                var a = plan.actors[i];
                var foot = Ground(a.x + .5f, a.y + .5f);
                int order = FerryIsometricHall.Depth(a.x + .5f, a.y + .5f);
                float offset = i == 0 ? FerryIsometricHall.FootOffset * FerryIsometricHall.PoseScale : 10f;
                actors[i] = Image("Visitor " + i, "stand" + i, "Instance", order, foot - Vector3.up * (offset / ppu));
                shadows[i] = Image("Shadow " + i, "shadow", "Stuff1", 4, foot - Vector3.up * (10f / ppu));
                actors[i].gameObject.layer = LayerMask.NameToLayer("Character");
            }
            // All layers share the foot pivot, scale and depth relative to furniture.
            var player = actors[0];
            var group = player.gameObject.AddComponent<SortingGroup>();
            group.sortingLayerID = player.sortingLayerID;
            group.sortingOrder = player.sortingOrder;
            player.sortingOrder = 0;
            player.transform.localScale = Vector3.one * FerryIsometricHall.PoseScale;
            SpriteRenderer CharacterLayer(string name, int order)
            {
                var layer = Image(name, null, "Instance", order, player.transform.position, player.transform);
                layer.gameObject.layer = player.gameObject.layer;
                layer.enabled = false;
                return layer;
            }
            var outfit = CharacterLayer("Outfit", 1);
            var hair = CharacterLayer("Hair", 2);

            var overlay = Group("Battle grid");
            var available = Map("Open cells", "Stuff1", 1);
            var beneath = Map("Under tables", "Stuff1", 1);
            available.transform.SetParent(overlay.transform, false);
            beneath.transform.SetParent(overlay.transform, false);
            var gridTile = TileFor("grid", sprites["grid"]);
            // One source Tile is 40 × 20. Battle cells span 2.5 Tiles, including half-cell offsets.
            for (int y = 0; y < plan.rows; ++y)
            for (int x = 0; x < plan.cols; ++x)
            {
                var p = new Vector2Int(x, y);
                if (!plan.CanStand(p, false)) continue;
                var map = plan.CanStand(p, true) ? available : beneath;
                var world = Ground(x + .5f, y + .5f) - Vector3.up * 25f / ppu;
                var cell = grid.WorldToCell(world);
                map.SetTile(cell, gridTile);
                map.SetTransformMatrix(cell, Matrix4x4.Translate(world - grid.CellToWorld(cell)));
            }
            available.CompressBounds();
            beneath.CompressBounds();
            beneath.gameObject.SetActive(false);
            overlay.SetActive(false);
            var marker = Image("Player cell", "selected", "Stuff1", 2, Vector3.zero);
            var target = Image("Destination", "target", "Stuff1", 2, Vector3.zero);
            marker.transform.position = shadows[0].transform.position - Vector3.up * (15f / ppu);
            target.gameObject.SetActive(false);
            grid.gameObject.AddComponent<FerryIsometricHall>().Configure(grid, camera, source,
                sprites["arthur-body"].texture, sprites["arthur-outfit"].texture, outfit,
                sprites["arthur-hair"].texture, hair, walkLooks, runLooks,
                actors, shadows, tables.ToArray(), walls, wallStates.ToArray(),
                marker.transform, target.transform, overlay.transform, beneath.gameObject);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
            AssetDatabase.SaveAssets();
        }
    }
}
