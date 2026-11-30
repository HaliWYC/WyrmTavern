using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using WyrmTavern.Items;
using WyrmTavern.Player;

namespace WyrmTavern.FerryLanding.Editor
{
    public static class ManagementMapBuilder
    {
        private const string Artwork = "Assets/Art/FerryTavern/Tiles";
        private const string TileFolder = "Assets/Tilemaps/Tiles/FerryTavern";
        private const string MapDataFolder = "Assets/GameData/Map/FerryTavern";
        private const string ManagementLayout = MapDataFolder + "/management-layout.json";
        private const string EntranceLayout = MapDataFolder + "/entrance-view-layout.json";
        private const string TradeArtwork = "Assets/Art/FerryTavern/Trade/Keeper/";
        private const string TradeLayout = "Assets/GameData/Trade/FerryTavern/scene.json";
        private const string TradeSkin = "Assets/Art/UI/Trade/";
        public const string ScenePath = "Assets/Scenes/FerryTavernManagement.unity";
        public const string EntranceScenePath = "Assets/Scenes/FerryTavernEntranceView.unity";

        [Serializable] private class Placement { public string tile; public float x, y; }
        [Serializable] private class Layer
        {
            public string name, role, parentRole, sortingLayer;
            public int order;
            public float doorwayWidth;
            public bool onDoorLeaf;
            public Placement[] tiles;
        }
        [Serializable] private class PixelRect { public float x, y, width, height; }
        [Serializable] private class PlayerPlan
        {
            public Vector2 spawn;
            public PixelRect floor;
            public PixelRect[] obstacles;
            public float counterOcclusionY;
        }

        [Serializable] private class Plan
        {
            public int width, height, ppu, cellWidth, cellHeight;
            public string background;
            public Layer[] layers;
            public PixelRect counterHitRect;
            public PlayerPlan player;
        }

        [MenuItem("Tools/Wyrm Tavern/Rebuild Management Tilemap From Layout")]
        public static void RebuildFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        [MenuItem("Tools/Wyrm Tavern/Open Entrance View")]
        public static void OpenEntranceView()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(EntranceScenePath);
        }

        [MenuItem("Tools/Wyrm Tavern/Rebuild Entrance View From Layout")]
        public static void RebuildEntranceFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildEntrance();
        }

        public static void Build() => BuildFromLayout(ManagementLayout, ScenePath, "Management Camera");

        public static void BuildEntrance() => BuildFromLayout(EntranceLayout, EntranceScenePath, "Entrance Camera");

        private static void BuildFromLayout(string layoutPath, string scenePath, string cameraName)
        {
            var plan = JsonUtility.FromJson<Plan>(File.ReadAllText(layoutPath));
            if (plan.ppu <= 0 || plan.width <= 0 || plan.height <= 0 || plan.cellWidth <= 0 || plan.cellHeight <= 0 || plan.layers == null)
                throw new InvalidDataException("Invalid dimensions or missing layers in " + layoutPath);
            if (!ColorUtility.TryParseHtmlString(plan.background, out var background))
                throw new InvalidDataException("Invalid camera background in " + layoutPath);
            var mapLayer = LayerMask.NameToLayer("Tilemaps");
            if (mapLayer < 0) throw new InvalidDataException("The Tilemaps GameObject layer is missing in Tags and Layers");
            var sortingLayers = SortingLayer.layers.ToDictionary(layer => layer.name);
            foreach (var layer in plan.layers)
            {
                if (string.IsNullOrEmpty(layer.sortingLayer) || !sortingLayers.ContainsKey(layer.sortingLayer))
                    throw new InvalidDataException($"Unknown sorting layer '{layer.sortingLayer}' for {layer.name} in {layoutPath}");
            }
            var tiles = LoadTiles(plan.ppu);
            foreach (var layer in plan.layers)
                foreach (var placement in layer.tiles)
                    if (!tiles.ContainsKey(placement.tile))
                        throw new InvalidDataException("Missing tile artwork " + placement.tile + " in " + layer.name);
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/FerryTavern/Materials/HallUnlit.mat");
            if (!material) throw new InvalidDataException("Missing unlit hall sprite material");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var grid = new GameObject("Hall Grid", typeof(Grid)).GetComponent<Grid>();
            grid.cellSize = new Vector3((float)plan.cellWidth / plan.ppu, (float)plan.cellHeight / plan.ppu, 1f);
            var size = new Vector2((float)plan.width / plan.ppu, (float)plan.height / plan.ppu);
            var cam = new GameObject(cameraName, typeof(Camera), typeof(AudioListener), typeof(ManagementMapCamera));
            cam.tag = "MainCamera";
            cam.transform.position = new Vector3(size.x / 2f, size.y / 2f, -10f);
            var camera = cam.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = size.y / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.allowHDR = false; camera.allowMSAA = false;
            camera.transparencySortMode = TransparencySortMode.Orthographic;
            cam.GetComponent<ManagementMapCamera>().SetMapSize(size);

            var layerRoots = new Dictionary<Layer, Transform>();
            int sort = 0;
            foreach (var layer in plan.layers.OrderBy(l => l.order))
            {
                var group = new GameObject(layer.name);
                group.transform.SetParent(grid.transform, false);
                layerRoots.Add(layer, group.transform);
                int sortingLayerId = sortingLayers[layer.sortingLayer].id;
                var map = CreateMap(group, material, mapLayer, sortingLayerId, sort++);
                var occupied = new List<Rect>();
                int part = 1;
                if (layoutPath == EntranceLayout && layer.role == "counter")
                {
                    var pixels = plan.counterHitRect;
                    if (pixels == null || pixels.width <= 0 || pixels.height <= 0)
                        throw new InvalidDataException("Missing counter hit rectangle");
                    var hit = new Rect(pixels.x / plan.ppu, (plan.height - pixels.y - pixels.height) / plan.ppu,
                        pixels.width / plan.ppu, pixels.height / plan.ppu);
                    AddCounterInteraction(cam, group.transform, hit);
                }
                foreach (var placement in layer.tiles)
                {
                    var tile = tiles[placement.tile];
                    var art = tile.sprite.rect;
                    // Layout positions are bottom-centre pixels on a top-down image.
                    float left = Mathf.Floor(placement.x - art.width / 2f + .5f);
                    var bounds = new Rect(left, placement.y - art.height, art.width, art.height);
                    var pos = new Vector3((left + art.width / 2f) / plan.ppu, (plan.height - placement.y) / plan.ppu, 0f);
                    if (layoutPath == EntranceLayout && string.IsNullOrEmpty(layer.role) && placement.tile == "entry-bar-lengthwise")
                        AddCounterInteraction(cam, group.transform, new Rect(left / plan.ppu, pos.y,
                            art.width / plan.ppu, art.height / plan.ppu));
                    var cell = grid.WorldToCell(pos);
                    // Overlapping artwork keeps the painter's order even across TilemapRenderer chunks.
                    if (map.HasTile(cell) || occupied.Any(r => r.Overlaps(bounds)))
                    {
                        part++;
                        occupied.Clear();
                        var obj = new GameObject(layer.name + " (" + part + ")");
                        obj.transform.SetParent(group.transform, false);
                        map = CreateMap(obj, material, mapLayer, sortingLayerId, sort++);
                    }
                    map.SetTile(cell, tile);
                    map.SetTransformMatrix(cell, Matrix4x4.Translate(pos - grid.CellToWorld(cell)));
                    if (layer.role == "backdoor" && placement.tile == "hall-backdoor-locked")
                        group.AddComponent<HallBackDoor>().Configure(map, cell, tile, tiles["hall-backdoor-unlocked"]);
                    if (layer.role == "kitchen" && placement.tile == "hall-kitchen-closed")
                        group.AddComponent<HallServiceDoor>().Configure(map, cell, tile, tiles["hall-kitchen-passage"], false);
                    if (layer.role == "warehouse" && placement.tile == "entry-storeroom-wide")
                        group.AddComponent<HallServiceDoor>().Configure(map, cell, tile, tiles["hall-warehouse-open"], false);
                    occupied.Add(bounds);
                }
            }
            foreach (var layer in plan.layers.Where(l => !string.IsNullOrEmpty(l.parentRole)))
            {
                var parent = plan.layers.Single(l => l.role == layer.parentRole);
                layerRoots[layer].SetParent(layerRoots[parent], true);
                if (layer.onDoorLeaf)
                    layerRoots[parent].GetComponent<HallServiceDoor>().AttachLeafSign(layerRoots[layer].GetComponent<TilemapRenderer>());
            }
            if (plan.player != null)
                AddPlayer(plan, camera, material, layerRoots, tiles);
            foreach (var map in grid.GetComponentsInChildren<Tilemap>()) map.CompressBounds();
            if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new IOException("Could not save " + scenePath);
            AssetDatabase.SaveAssets();
        }

        private static void AddPlayer(Plan plan, Camera camera, Material material,
            Dictionary<Layer, Transform> layerRoots, Dictionary<string, Tile> tiles)
        {
            const string actorArtwork = "Assets/Art/FerryTavern/Characters/innkeeper-walk.png";
            var frames = AssetDatabase.LoadAllAssetsAtPath(actorArtwork).OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal).ToArray();
            int characterLayer = LayerMask.NameToLayer("Character");
            var trade = camera.GetComponent<EntranceTradeView>();
            if (frames.Length != 12 || characterLayer < 0 || !trade ||
                plan.player.floor == null || plan.player.obstacles == null)
                throw new InvalidDataException("Invalid player data, Character layer or innkeeper artwork");

            var actor = new GameObject("Innkeeper", typeof(SpriteRenderer), typeof(PlayerMovement));
            actor.layer = characterLayer;
            actor.transform.position = WorldPoint(plan, plan.player.spawn.x, plan.player.spawn.y);
            var sprite = actor.GetComponent<SpriteRenderer>();
            sprite.sharedMaterial = material;
            sprite.sortingLayerName = "Instance";
            sprite.sortingOrder = 100;
            sprite.sprite = frames[6];
            var player = actor.GetComponent<PlayerMovement>();
            trade.SetPlayer(player);

            var serviceDoors = new List<HallServiceDoor>();
            foreach (var pair in layerRoots.Where(pair => pair.Key.doorwayWidth > 0))
            {
                var doorway = pair.Key.tiles.Single();
                var door = pair.Value.GetComponent<HallServiceDoor>();
                if (!door) throw new InvalidDataException("Doorway needs a HallServiceDoor: " + pair.Key.name);
                var art = tiles[doorway.tile].sprite.rect;
                float x = doorway.x;
                float y = doorway.y;
                float halfWidth = pair.Key.doorwayWidth * .5f;
                var click = WorldRect(plan, x - art.width * .5f, y - art.height, art.width, art.height);
                var approach = WorldRect(plan, x - halfWidth - 14, y - 20, 2 * halfWidth + 28, 72);
                var entry = WorldRect(plan, x - halfWidth + 6, y - 20, 2 * halfWidth - 12, 20);
                var passage = WorldRect(plan, x - halfWidth, y - 20, 2 * halfWidth, 42);
                door.ConfigureInteraction(player, camera, click, approach, entry, passage, WorldPoint(plan, x, y + 61));
                serviceDoors.Add(door);
            }
            player.Configure(sprite, frames, trade, WorldRect(plan, plan.player.floor),
                plan.player.obstacles.Select(area => WorldRect(plan, area)).ToArray(), serviceDoors.ToArray(),
                WorldPoint(plan, 0, plan.player.counterOcclusionY).y);
        }

        private static Vector2 WorldPoint(Plan plan, float x, float y) =>
            new Vector2(x / plan.ppu, (plan.height - y) / plan.ppu);

        private static Rect WorldRect(Plan plan, PixelRect rect) =>
            WorldRect(plan, rect.x, rect.y, rect.width, rect.height);

        private static Rect WorldRect(Plan plan, float x, float y, float width, float height) =>
            new Rect(WorldPoint(plan, x, y + height), new Vector2(width / plan.ppu, height / plan.ppu));

        private static void AddCounterInteraction(GameObject cam, Transform layer, Rect hit)
        {
            var layout = AssetDatabase.LoadAssetAtPath<TextAsset>(TradeLayout);
            if (!layout) throw new InvalidDataException("Missing keeper's trade layout: " + TradeLayout);
            var plan = JsonUtility.FromJson<TradeScreenPlan>(layout.text);
            var sources = plan.layers.Select(l => l.src).Concat(plan.items.Select(i => i.src));
            if (plan.door != null && !string.IsNullOrEmpty(plan.door.src))
                sources = sources.Append(plan.door.src);
            var images = sources.Distinct().Select(src => LoadTradeArtwork(TradeArtwork + src)).ToArray();
            var view = cam.AddComponent<EntranceTradeView>();
            view.Configure(layout, images, hit, layer, ResolveTradeDefinitions(plan));
            view.ConfigureTradeSkin(
                LoadTradeArtwork(TradeSkin + "parchment.png"),
                LoadTradeArtwork(TradeSkin + "wood-button.png"),
                LoadTradeArtwork(TradeSkin + "wood-button-hover.png"),
                LoadTradeArtwork(TradeSkin + "wood-button-pressed.png"));
        }

        internal static ItemDefinitionDataSO[] ResolveTradeDefinitions(TradeScreenPlan plan)
        {
            var ids = plan.items.Select(item => item.definitionId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToArray();
            if (ids.Length == 0) return Array.Empty<ItemDefinitionDataSO>();
            var definitions = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/GameData/Item" })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<ItemDefinitionDataSO>)
                .Where(definition => definition).ToLookup(definition => definition.DefinitionId);
            var result = new List<ItemDefinitionDataSO>(ids.Length);
            foreach (string id in ids)
            {
                if (definitions[id].Count() != 1) throw new InvalidDataException("Expected one trade item definition for: " + id);
                result.Add(definitions[id].First());
            }
            return result.ToArray();
        }

        private static Texture2D LoadTradeArtwork(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidDataException("Missing trade artwork: " + path);
            if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.npotScale != TextureImporterNPOTScale.None || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Tilemap CreateMap(GameObject obj, Material material, int mapLayer, int sortingLayerId, int sortingOrder)
        {
            obj.layer = mapLayer;
            var map = obj.AddComponent<Tilemap>();
            map.tileAnchor = Vector3.zero;
            var renderer = obj.AddComponent<TilemapRenderer>();
            renderer.sortingLayerID = sortingLayerId;
            renderer.sortingOrder = sortingOrder;
            renderer.sharedMaterial = material;
            return map;
        }

        private static Dictionary<string, Tile> LoadTiles(int ppu)
        {
            if (!AssetDatabase.IsValidFolder(TileFolder)) AssetDatabase.CreateFolder("Assets/Tilemaps/Tiles", "FerryTavern");
            var tiles = new Dictionary<string, Tile>();
            foreach (var png in Directory.GetFiles(Artwork, "*.png").OrderBy(p => p))
            {
                string file = png.Replace('\\', '/');
                string name = Path.GetFileNameWithoutExtension(file);
                var importer = AssetImporter.GetAtPath(file) as TextureImporter;
                if (importer == null) throw new FileNotFoundException("Missing sprite importer", file);
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                    importer.spritePixelsPerUnit != ppu || importer.filterMode != FilterMode.Point ||
                    importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    settings.spriteAlignment != (int)SpriteAlignment.BottomCenter || settings.spriteMeshType != SpriteMeshType.FullRect)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = ppu;
                    importer.filterMode = FilterMode.Point;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(.5f, 0f);
                    settings.spriteGenerateFallbackPhysicsShape = false;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(file);
                if (!sprite) throw new InvalidDataException("Could not import sprite " + file);
                string tilePath = TileFolder + "/" + name + ".asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (!tile)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = name;
                    AssetDatabase.CreateAsset(tile, tilePath);
                }
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                tile.flags = TileFlags.None;
                EditorUtility.SetDirty(tile);
                tiles.Add(name, tile);
            }
            return tiles;
        }
    }
}
