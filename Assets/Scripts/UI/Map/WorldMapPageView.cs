using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WyrmTavern.Map;

namespace WyrmTavern.UI.Map
{
    /// <summary>North-up atlas on the game's own canvas. World coordinates increase east and south.</summary>
    [DisallowMultipleComponent]
    public sealed class WorldMapPageView : MonoBehaviour, IScrollHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler
    {
        // The four marker types match the order of the cells in the cartographic symbol sheet.
        private enum Marker { Town, Capital, Imperial, Sanctuary }
        private enum LabelEdge { None, Shadow, Outline }

        private sealed class Place
        {
            internal HumanRealmsMapLabel data;
            internal RawImage stamp;
            internal Rect screenBounds;
            internal float closeUp;
            internal Marker marker;
            internal Text label;
            internal CityPlate city;
            internal Place nearbyCity;
            internal Image leader;
        }

        private sealed class CityPlate
        {
            internal HumanRealmsMapCity data;
            internal Vector2 middle, meters;
            internal RectTransform plate;
            internal WorldMapCityGraphic[] graphics;
            internal readonly List<(HumanRealmsMapShape shape, Text label, bool sanctuary)> names = new();
        }

        private sealed class GeographyPlate
        {
            internal int index, count;
            internal Vector2 mid, half;
            internal RectTransform frame;
            internal WorldMapCityGraphic graphic;
        }

        private static readonly Color32 Ink = new(62, 43, 33, 255);
        private static readonly Color32 WaterInk = new(44, 76, 78, 255);
        private readonly Dictionary<string, CityPlate> cities = new();
        private readonly List<Place> places = new();
        private readonly List<Rect> labelBoxes = new();
        private readonly List<WorldMapCityGraphic> frontiers = new();
        private readonly List<GeographyPlate> geography = new();
        private readonly List<WorldMapTerrainGraphic> terrainBatches = new();
        private const int PavingSize = 128, PavingColumns = 4;
        private readonly Texture2D[] pavingTiles = new Texture2D[PavingColumns * 2];
        private readonly HashSet<Marker> hiddenMarkers = new();
        private readonly Dictionary<string, string> sanctuaryNames = new();
        private RectTransform view, cityLayer, labelLayer, legend;
        private RawImage terrain, overviewTerrain, territories, flagImprints, overviewBorders;
        private Font font;
        private Material inkMaterial;
        private HumanRealmsMapDataSO source;
        private HumanRealmsMapData data;
        private Vector2 center, overviewCenter, zoomAnchor, anchorLocal, lastDrag;
        private float zoom = 1f, targetZoom = 1f, fit;
        private bool dragging, animating, navigated;
        private bool ready;
        private float Pixels => zoom * fit;
        public float Zoom => zoom;
        public Vector2 Center => center;

        public static WorldMapPageView Create(RectTransform parent, Font font)
        {
            var rect = Child("World map", parent);
            Stretch(rect);
            var page = rect.gameObject.AddComponent<WorldMapPageView>();
            page.view = rect;
            page.font = font;
            page.Build();
            return page;
        }

        private void Build()
        {
            var skin = MenuSkinDataSO.Load();
            inkMaterial = skin ? skin.InkMaterial : null;
            var backing = view.gameObject.AddComponent<Image>();
            backing.sprite = skin ? skin.GetSprite("parchment-background") : null;
            backing.color = Color.white;
            backing.raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            source = Resources.Load<HumanRealmsMapDataSO>("UI/HumanRealmsMap");
            data = source ? source.Data : null;
            if (data == null || !source.BaseMap || data.width <= 0 || data.height <= 0 || data.CityMetersPerUnit <= 0)
            {
                var message = Label(view, "地图图册未载入", 24, Ink);
                message.rectTransform.sizeDelta = new Vector2(380, 60);
                Debug.LogError("九国地图缺少图面或地理数据。", this);
                return;
            }

            var bands = source.TerrainPaper && source.TerrainSymbols ? source.TerrainDetail?.bands : null;
            bool detailed = bands != null && bands.Length > 0;
            terrain = MapImage("Terrain", detailed ? source.TerrainPaper : source.BaseMap);
            if (detailed) overviewTerrain = MapImage("Overview terrain", source.BaseMap);
            if (detailed) BuildTerrain(bands, false, true);
            territories = MapImage("Political wash", source.Territories);
            flagImprints = MapImage("Flag imprints", source.FlagImprints);
            overviewBorders = MapImage("Overview borders", source.OverviewBorders);
            var waterLayer = Child("Relief and channels", view);
            Stretch(waterLayer);
            var lakeLayer = Child("Lake basins", view);
            Stretch(lakeLayer);
            var shorelineLayer = Child("Surveyed shorelines", view);
            Stretch(shorelineLayer);
            var coastLayer = Child("Coastlines", view);
            Stretch(coastLayer);
            if (data.geography != null)
                for (int i = 0; i < data.geography.Length; i++)
                {
                    var feature = data.geography[i];
                    Vector2 min = new Vector2(feature.minX, feature.minY), max = new Vector2(feature.maxX, feature.maxY);
                    // Reserve drawing order before culling. Panning in from either side must reveal the same banks.
                    var layer = feature.kind switch
                    {
                        "lake" => lakeLayer,
                        "mainland" or "island" => coastLayer,
                        "sea" or "bank" or "channel" => shorelineLayer,
                        _ => waterLayer
                    };
                    var frame = Child(feature.id, layer);
                    frame.sizeDelta = max - min + Vector2.one * Mathf.Max(.1f, feature.width);
                    SetVisible(frame, false);
                    int start = i;
                    if (feature.kind == "relief")
                        while (i + 1 < data.geography.Length && data.geography[i + 1].id == feature.id) i++;
                    geography.Add(new GeographyPlate { index = start, count = i - start + 1, half = (max - min) * .5f, mid = (max + min) * .5f,
                        frame = frame });
                }
            if (detailed) BuildTerrain(bands, false);
            var borderLayer = Child("Frontiers", view);
            borderLayer.sizeDelta = new Vector2(data.width, data.height);
            if (data.borders != null)
                for (int i = 0; i < data.borders.Length; i++)
                {
                    var rect = Child(data.borders[i].id, borderLayer);
                    Stretch(rect);
                    var graphic = rect.gameObject.AddComponent<WorldMapCityGraphic>();
                    graphic.Bind(data.borders, i, 1, new Vector2(data.width, data.height) * .5f);
                    frontiers.Add(graphic);
                }
            cityLayer = Child("City plans", view);
            Stretch(cityLayer);
            if (detailed) BuildTerrain(bands, true);
            var leaderLayer = Child("Sanctuary anchors", view);
            Stretch(leaderLayer);
            var stampLayer = Child("Place icons", view);
            Stretch(stampLayer);
            labelLayer = Child("Map lettering", view);
            Stretch(labelLayer);
            foreach (var c in data.cities)
            {
                var min = new Vector2(c.minX, c.minY); var max = new Vector2(c.maxX, c.maxY);
                cities.Add(c.id, new CityPlate { data = c, middle = (min + max) * .5f, meters = max - min });
            }
            Bounds kingdomBounds = new Bounds();
            bool hasKingdom = false;
            foreach (var l in data.labels)
            {
                var p = new Place { data = l };
                if (l.kind == "city" || l.kind == "capital")
                {
                    cities.TryGetValue(l.id, out p.city);
                    p.marker = l.id == "nvp-central-c1" ? Marker.Imperial : l.kind == "capital" ? Marker.Capital : Marker.Town;
                    p.stamp = Stamp(stampLayer, l.id, p.marker);
                }
                else if (l.kind == "sanctuary")
                {
                    p.marker = Marker.Sanctuary;
                    p.stamp = Stamp(stampLayer, l.id, p.marker);
                    p.leader = Solid(Child(l.id, leaderLayer), Ink);
                    p.leader.rectTransform.pivot = new Vector2(0, .5f);
                    sanctuaryNames[l.id] = l.name;
                }
                else if (l.kind == "kingdom")
                {
                    var point = new Vector2(l.x, l.y);
                    if (hasKingdom) kingdomBounds.Encapsulate(point);
                    else kingdomBounds = new Bounds(point, Vector3.zero);
                    hasKingdom = true;
                }
                if (!string.IsNullOrWhiteSpace(l.name))
                {
                    bool kingdom = l.kind == "kingdom";
                    bool water = l.kind == "river" || l.kind == "lake";
                    p.label = Label(labelLayer, l.name, kingdom ? 31 : water ? 18 : 19, water ? WaterInk : Ink,
                        kingdom ? LabelEdge.Outline : LabelEdge.Shadow);
                }
                places.Add(p);
            }
            foreach (var shrine in places)
            {
                if (!shrine.leader) continue;
                float closest = float.PositiveInfinity;
                foreach (var city in places)
                {
                    if (city.city == null) continue;
                    var delta = new Vector2(city.data.x - shrine.data.x, city.data.y - shrine.data.y);
                    if (delta.sqrMagnitude >= closest) continue;
                    closest = delta.sqrMagnitude;
                    shrine.nearbyCity = city;
                }
            }
            // Name eligibility is tested in priority order, independently from the order in the atlas source.
            places.Sort((a, b) => Priority(a.data.kind).CompareTo(Priority(b.data.kind)));
            BuildLegend(skin);
            overviewCenter = hasKingdom ? (Vector2)kingdomBounds.center : new Vector2(data.width, data.height) * .5f;
            ready = true;
            Refresh();
        }

        private RawImage MapImage(string name, Texture2D texture)
        {
            var image = Child(name, view).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private void BuildTerrain(HumanRealmsTerrainBand[] bands, bool aboveCities, bool underWater = false)
        {
            var layer = Child(underWater ? "Regional relief" : aboveCities ? "City outskirts" : "Terrain details", view);
            Stretch(layer);
            foreach (var band in bands)
            {
                if (band == null || band.underWater != underWater || band.above != aboveCities) continue;
                // Keep the survey's paint order even when one band needs several uGUI meshes.
                if (band.groves != null && band.groves.Length > 0)
                {
                    var pages = source.ForestPages;
                    if (band.page < 0 || band.page >= pages.Count || !pages[band.page])
                    {
                        Debug.LogWarning($"九国地图缺少森林图集第 {band.page + 1} 页。", source);
                        continue;
                    }
                    for (int i = 0; i + 7 < band.groves.Length;)
                        i = NewBatch("Groves").BindGroves(band, i, pages[band.page]);
                    continue;
                }
                for (int i = 0; i < (band.paths?.Length ?? 0);)
                    i = NewBatch("Paths").BindPaths(band, i);
                for (int i = 0; i + 3 < (band.icons?.Length ?? 0);)
                    i = NewBatch("Symbols").BindSymbols(band, i, source.TerrainSymbols);
            }

            WorldMapTerrainGraphic NewBatch(string name)
            {
                var frame = Child(name, layer);
                Stretch(frame);
                var graphic = frame.gameObject.AddComponent<WorldMapTerrainGraphic>();
                graphic.raycastTarget = false;
                terrainBatches.Add(graphic);
                return graphic;
            }
        }

        private void BuildLegend(MenuSkinDataSO skin)
        {
            legend = Child("地点图例", view);
            legend.anchorMin = legend.anchorMax = legend.pivot = Vector2.one;
            legend.anchoredPosition = new Vector2(-20, -18);
            legend.sizeDelta = new Vector2(132, 158);
            var paper = Solid(legend, new Color32(255, 255, 255, 228));
            paper.sprite = skin ? skin.GetSprite("parchment-background") : null;
            var trim = Child("细边", legend);
            Stretch(trim);
            var frame = Solid(trim, Color.white);
            frame.sprite = skin ? skin.GetSprite("panel-frame") : null;
            frame.type = Image.Type.Sliced;
            frame.enabled = frame.sprite;

            AddFilter(Marker.Imperial, "帝都", 54, skin);
            AddFilter(Marker.Capital, "王都", 18, skin);
            AddFilter(Marker.Town, "城市", -18, skin);
            AddFilter(Marker.Sanctuary, "圣所", -54, skin);
        }

        private void AddFilter(Marker marker, string caption, int y, MenuSkinDataSO skin)
        {
            var row = Child(caption, legend);
            row.sizeDelta = new Vector2(118, 36);
            row.anchoredPosition = new Vector2(0, y);
            var hit = Solid(row, Color.white);
            hit.raycastTarget = true;

            var icon = Stamp(row, "图记", marker);
            icon.rectTransform.pivot = new Vector2(.5f, .5f);
            icon.rectTransform.anchoredPosition = new Vector2(-39, 0);
            icon.rectTransform.sizeDelta = Vector2.one * (marker == Marker.Sanctuary ? 21 : 39);
            var name = Label(row, caption, 21, Ink);
            name.rectTransform.anchoredPosition = new Vector2(3, 0);

            var box = Child("选框", row);
            box.anchoredPosition = new Vector2(45, 0);
            box.sizeDelta = Vector2.one * 15;
            var outline = Solid(box, Color.white);
            outline.sprite = skin ? skin.GetSprite("slot-frame") : null;
            outline.type = Image.Type.Sliced;
            var mark = Child("已显示", box);
            mark.sizeDelta = Vector2.one * 6;
            var filled = Solid(mark, Ink);

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.navigation = new Navigation { mode = Navigation.Mode.None };
            toggle.targetGraphic = hit;
            var colors = toggle.colors;
            colors.normalColor = Color.clear;
            colors.highlightedColor = new Color32(120, 83, 45, 24);
            colors.pressedColor = new Color32(120, 83, 45, 52);
            colors.selectedColor = Color.clear;
            toggle.colors = colors;
            toggle.graphic = filled;
            toggle.toggleTransition = Toggle.ToggleTransition.None;
            toggle.SetIsOnWithoutNotify(true);
            toggle.onValueChanged.AddListener(shown =>
            {
                if (shown) hiddenMarkers.Remove(marker);
                else hiddenMarkers.Add(marker);
                name.color = shown ? Ink : new Color32(102, 88, 68, 190);
                icon.color = new Color(1, 1, 1, shown ? 1f : .4f);
                DrawLettering();
            });
        }

        private void StartZoom(Vector2 local, float factor)
        {
            if (!ready) return;
            navigated = true;
            zoomAnchor = WorldAt(local);
            anchorLocal = local;
            float ceiling = factor > 1 ? Mathf.Max(targetZoom, MaxZoomAt(zoomAnchor)) : targetZoom;
            targetZoom = Mathf.Clamp(targetZoom * factor, 1f, ceiling);
            animating = true;
        }

        private float MaxZoomAt(Vector2 point)
        {
            float nearest = float.PositiveInfinity;
            foreach (var city in cities.Values)
            {
                Vector2 meters = (point - new Vector2(city.data.x, city.data.y)) * data.CityMetersPerUnit - city.middle;
                Vector2 outside = Vector2.Max(Vector2.zero, new Vector2(Mathf.Abs(meters.x), Mathf.Abs(meters.y)) - city.meters * .5f);
                nearest = Mathf.Min(nearest, outside.magnitude / data.CityMetersPerUnit);
            }
            // Trails outside the surveyed city limits remain accessible at regional detail.
            return Mathf.Clamp(data.width / Mathf.Max(.09f, nearest * 2.4f), 80, 16000);
        }

        public void OnScroll(PointerEventData e)
        {
            if (ready && LocalPoint(e, out var local) && Mathf.Abs(e.scrollDelta.y) > .001f)
            {
                StartZoom(local, Mathf.Exp(Mathf.Clamp(e.scrollDelta.y * .13f, -1.8f, 1.8f)));
                e.Use();
            }
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!ready || e.button != PointerEventData.InputButton.Left || !LocalPoint(e, out lastDrag)) return;
            dragging = true;
            navigated = true;
            animating = false;
            targetZoom = zoom;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || !LocalPoint(e, out var here)) return;
            Vector2 delta = here - lastDrag;
            center -= new Vector2(delta.x, -delta.y) / Pixels;
            lastDrag = here;
            ClampCenter();
            Refresh();
            e.Use();
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (dragging) e.eligibleForClick = false;
            dragging = false;
        }

        private bool LocalPoint(PointerEventData e, out Vector2 p) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle(view, e.position, e.pressEventCamera, out p);
        private Vector2 WorldAt(Vector2 local) => center + new Vector2(local.x, -local.y) / Pixels;
        private Vector2 CanvasAt(Vector2 world)
        {
            Vector2 p = (world - center) * Pixels;
            return new Vector2(p.x, -p.y);
        }

        private void OnDisable() { dragging = false; }

        private void OnDestroy()
        {
            foreach (var tile in pavingTiles)
            {
                if (!tile) continue;
                if (Application.isPlaying) Destroy(tile);
                else DestroyImmediate(tile);
            }
        }

        private void LateUpdate()
        {
            if (!ready || !animating) return;
            float t = 1f - Mathf.Exp(-12 * Time.unscaledDeltaTime);
            zoom = Mathf.Exp(Mathf.Lerp(Mathf.Log(zoom), Mathf.Log(targetZoom), t));
            if (Mathf.Abs(zoom - targetZoom) < targetZoom * .0004f) zoom = targetZoom;
            center = zoomAnchor - new Vector2(anchorLocal.x, -anchorLocal.y) / Pixels;
            animating = zoom != targetZoom;
            Refresh();
        }

        private void ClampCenter()
        {
            Vector2 half = view.rect.size * (.5f / Pixels);
            float x = half.x * 2 < data.width ? Mathf.Clamp(center.x, half.x, data.width - half.x) : data.width * .5f;
            float y = half.y * 2 < data.height ? Mathf.Clamp(center.y, half.y, data.height - half.y) : data.height * .5f;
            center = new Vector2(x, y);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (ready && view) Refresh();
        }

        private void Refresh()
        {
            if (view.rect.width < 1 || view.rect.height < 1) return;
            fit = Mathf.Max(view.rect.width / data.width, view.rect.height / data.height);
            // Layout can briefly fit the entire height before the carousel sets its final viewport.
            if (!navigated) center = overviewCenter;
            ClampCenter();
            Vector2 half = view.rect.size * (.5f / Pixels);
            Vector2 lo = Vector2.Max(Vector2.zero, center - half);
            Vector2 hi = Vector2.Min(new Vector2(data.width, data.height), center + half);
            terrain.rectTransform.anchoredPosition = CanvasAt((lo + hi) * .5f);
            terrain.rectTransform.sizeDelta = (hi - lo) * Pixels;
            terrain.uvRect = new Rect(lo.x / data.width, 1 - hi.y / data.height,
                (hi.x - lo.x) / data.width, (hi.y - lo.y) / data.height);
            if (overviewTerrain) DrawMapImage(overviewTerrain, 1 - WorldMapCityGraphic.Fade(zoom, 1.8f, 5.5f));
            float overviewInk = 1 - WorldMapCityGraphic.Fade(zoom, 1.14f, 1.85f);
            DrawMapImage(territories, .34f * (1 - WorldMapCityGraphic.Fade(zoom, 1.1f, 3.7f)));
            DrawMapImage(flagImprints, 1 - WorldMapCityGraphic.Fade(zoom, 1.15f, 3.2f));
            DrawMapImage(overviewBorders, overviewInk);
            // Keep the terrain at full opacity beneath rivers, shorelines and city streets at every scale.
            DrawGeography(lo, hi);
            foreach (var batch in terrainBatches) batch.SetView(center, lo, hi, Pixels, zoom);
            if (frontiers.Count > 0)
            {
                var root = (RectTransform)frontiers[0].transform.parent;
                float borderAlpha = (1 - overviewInk) * (1 - WorldMapCityGraphic.Fade(zoom, 3f, 9f));
                bool on = borderAlpha > .001f;
                SetVisible(root, on);
                if (on)
                {
                    root.anchoredPosition = CanvasAt(new Vector2(data.width, data.height) * .5f);
                    root.localScale = Vector3.one * Pixels;
                    foreach (var ink in frontiers) ink.SetGeographicInk(Pixels, borderAlpha);
                }
            }
            foreach (var city in cities.Values) DrawCity(city, lo, hi);
            DrawLettering();
        }

        // Every survey layer samples the same visible geographic window, including near atlas edges.
        private void DrawMapImage(RawImage image, float opacity)
        {
            bool visible = image.texture && opacity > .001f;
            SetVisible(image.rectTransform, visible);
            if (!visible) return;
            image.rectTransform.anchoredPosition = terrain.rectTransform.anchoredPosition;
            image.rectTransform.sizeDelta = terrain.rectTransform.sizeDelta;
            image.uvRect = terrain.uvRect;
            image.color = new Color(1, 1, 1, opacity);
        }

        private void DrawGeography(Vector2 lo, Vector2 hi)
        {
            foreach (var plate in geography)
            {
                bool visible = plate.mid.x + plate.half.x >= lo.x && plate.mid.x - plate.half.x <= hi.x &&
                    plate.mid.y + plate.half.y >= lo.y && plate.mid.y - plate.half.y <= hi.y;
                var frame = plate.frame;
                SetVisible(frame, visible);
                if (!visible) continue;
                if (!plate.graphic)
                {
                    plate.graphic = frame.gameObject.AddComponent<WorldMapCityGraphic>();
                    plate.graphic.Bind(data.geography, plate.index, plate.count, plate.mid);
                }
                frame.anchoredPosition = CanvasAt(plate.mid);
                frame.localScale = Vector3.one * Pixels;
                plate.graphic.SetGeographicInk(Pixels, 1f);
            }
        }

        private void DrawCity(CityPlate city, Vector2 lo, Vector2 hi)
        {
            Vector2 world = new Vector2(city.data.x, city.data.y) + city.middle / data.CityMetersPerUnit;
            float pxm = Pixels / data.CityMetersPerUnit;
            Vector2 half = city.meters * (.5f / data.CityMetersPerUnit);
            float span = city.meters.x * pxm;
            bool visible = span > 10 && world.x + half.x >= lo.x && world.x - half.x <= hi.x &&
                world.y + half.y >= lo.y && world.y - half.y <= hi.y;
            if (!visible)
            {
                if (city.plate) SetVisible(city.plate, false);
                return;
            }
            if (!city.plate) BuildCity(city);
            SetVisible(city.plate, true);
            city.plate.anchoredPosition = CanvasAt(world);
            city.plate.localScale = Vector3.one * pxm;
            foreach (var ink in city.graphics) ink.SetInk(pxm, span);
        }

        // Extract each repeating tile once. Opaque RGB24 imports may not support direct GPU copies
        // on Metal, so read the small swatch from the sheet and upload it as RGBA32.
        private Texture2D PavingTile(int number)
        {
            int index = number - 1;
            if (index < 0 || index >= pavingTiles.Length) return null;
            if (pavingTiles[index]) return pavingTiles[index];
            var sheet = source.StreetPaper;
            if (!sheet || sheet.width != PavingSize * PavingColumns || sheet.height != PavingSize * 2 || !sheet.isReadable) return null;
            var tile = new Texture2D(PavingSize, PavingSize, TextureFormat.RGBA32, false)
            {
                name = $"City paving {number}",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
                anisoLevel = 0
            };
            int left = index % PavingColumns * PavingSize;
            int bottom = sheet.height - (1 + index / PavingColumns) * PavingSize;
            tile.SetPixels(sheet.GetPixels(left, bottom, PavingSize, PavingSize));
            tile.Apply(false, true);
            pavingTiles[index] = tile;
            return tile;
        }

        private static bool Street(HumanRealmsMapShape s) => !s.closed && s.paving is 6 or 7;

        private void BuildCity(CityPlate city)
        {
            city.plate = Child(city.data.id, cityLayer);
            city.plate.sizeDelta = city.meters;
            var graphics = new List<WorldMapCityGraphic>();
            var shapes = city.data.shapes;
            // The shared terrain pass now owns the original painted land polygons. With an
            // older atlas keep the original city ground as a fallback. Buildings and roads stay above.
            int start = 0;
            if (overviewTerrain)
                while (start < shapes.Length && shapes[start].id.StartsWith("land-", System.StringComparison.Ordinal)) start++;
            // The exporter groups equal surfaces. Keep each run in order, and draw all the
            // shared road casings first so a crossing never has a dark seam through its centre.
            void AddBatches(int from, int to, Texture2D tile, bool casing)
            {
                while (from < to)
                {
                    int end = from, budget = 0;
                    // A polygon may have a fill and two strokes. Stay under uGUI's 65,535-vertex mesh limit.
                    while (end < to && (end == from || budget + shapes[end].points.Length < 6500))
                        budget += shapes[end++].points.Length;
                    var chunk = Child("Ink", city.plate);
                    Stretch(chunk);
                    var graphic = chunk.gameObject.AddComponent<WorldMapCityGraphic>();
                    graphic.Bind(shapes, from, end - from, city.middle, source.BuildingRoofs, tile, casing);
                    graphics.Add(graphic);
                    from = end;
                }
            }
            while (start < shapes.Length)
            {
                int paving = shapes[start].paving;
                var tile = PavingTile(paving);
                if (tile && Street(shapes[start]) && (start == 0 || !Street(shapes[start - 1])))
                {
                    int last = start + 1;
                    while (last < shapes.Length && Street(shapes[last])) last++;
                    AddBatches(start, last, null, true);
                }
                int end = start + 1;
                while (end < shapes.Length && shapes[end].paving == paving && Street(shapes[end]) == Street(shapes[start])) end++;
                AddBatches(start, end, tile, false);
                start = end;
            }
            city.graphics = graphics.ToArray();
            var unique = new HashSet<string>();
            sanctuaryNames.TryGetValue(city.data.kingdomId + "-sanctuary", out string sanctuaryName);
            foreach (var s in shapes)
            {
                if (s.concealed || string.IsNullOrEmpty(s.name) || !unique.Add(s.name)) continue;
                if (s.kind != "landmark" && s.kind != "district" && s.kind != "road" && s.kind != "quay" &&
                    s.kind != "water" && s.kind != "stair" && s.kind != "bridge") continue;
                var text = Label(labelLayer, s.name, s.kind == "landmark" ? 18 : 16, s.kind == "water" ? WaterInk : Ink, LabelEdge.Shadow);
                text.gameObject.SetActive(false);
                city.names.Add((s, text, s.kind == "landmark" && s.name == sanctuaryName));
            }
            city.names.Sort((a,b) => (a.shape.kind == "landmark" ? 0 : 1).CompareTo(b.shape.kind == "landmark" ? 0 : 1));
        }

        private void DrawLettering()
        {
            labelBoxes.Clear();
            Vector2 corner = view.rect.max + legend.anchoredPosition;
            labelBoxes.Add(new Rect(corner - legend.rect.size, legend.rect.size));
            // All city footprints must be known before offsetting nearby sanctuaries.
            foreach (var place in places)
                if (place.stamp && !place.leader) DrawStamp(place);
            foreach (var place in places)
                if (place.leader) DrawStamp(place);

            foreach (var place in places)
            {
                if (!place.label) continue;
                var l = place.data;
                if (place.stamp)
                {
                    var frame = place.stamp.rectTransform;
                    if (!frame.gameObject.activeSelf)
                    {
                        SetVisible(place.label.rectTransform, false);
                        continue;
                    }
                    bool shrine = place.marker == Marker.Sanctuary;
                    float alpha = shrine ? WorldMapCityGraphic.Fade(zoom, 2.5f, 5) : WorldMapCityGraphic.Fade(zoom, 1.25f, 2.6f);
                    var position = MarkerLabelPosition(place, shrine);
                    PlaceText(place.label, position, alpha * place.stamp.color.a * (1f - place.closeUp));
                    continue;
                }
                Vector2 p = CanvasAt(new Vector2(l.x, l.y));
                float opacity;
                switch (l.kind)
                {
                    case "kingdom":
                        opacity = 1 - WorldMapCityGraphic.Fade(zoom, 1.9f, 5.5f);
                        break;
                    case "region": opacity = WorldMapCityGraphic.Fade(zoom, 1.35f, 3) * (1 - WorldMapCityGraphic.Fade(zoom, 16, 40)); break;
                    default: opacity = (1 - WorldMapCityGraphic.Fade(zoom, 8, 32)) * .88f; break;
                }
                PlaceText(place.label, p, Contains(p, 85) ? opacity : 0, l.kind == "kingdom");
            }

            foreach (var city in cities.Values)
            {
                if (city.names.Count == 0) continue;
                float span = city.meters.x * Pixels / data.CityMetersPerUnit;
                bool visible = city.plate.gameObject.activeSelf;
                Vector2 origin = CanvasAt(new Vector2(city.data.x, city.data.y));
                foreach (var (shape, label, sanctuary) in city.names)
                {
                    Vector2 xy = origin + new Vector2(shape.labelX, -shape.labelY) * (Pixels / data.CityMetersPerUnit);
                    float threshold = shape.kind == "district" ? 315 : shape.kind == "landmark" ? 440 : 820;
                    float alpha = visible && !(sanctuary && hiddenMarkers.Contains(Marker.Sanctuary)) && Contains(xy, 20) ? WorldMapCityGraphic.Fade(span, threshold, threshold * 1.6f) : 0;
                    PlaceText(label, xy, alpha);
                }
            }
        }

        private Vector2 MarkerLabelPosition(Place place, bool shrine)
        {
            // A sanctuary can occupy the line below its city. Try the opposite edge before hiding either title.
            var frame = place.label.rectTransform;
            Vector2 size = frame.sizeDelta * frame.localScale.x;
            Rect stamp = place.screenBounds;
            Vector2 offset = Vector2.up * ((stamp.height + size.y) * .5f + 2) * (shrine ? 1 : -1);
            Vector2 side = Vector2.right * ((stamp.width + size.x) * .5f + 3);
            bool Fits(Vector2 center)
            {
                var box = new Rect(center - size * .5f, size);
                return view.rect.Contains(box.min) && view.rect.Contains(box.max) && FitsLabel(box);
            }

            if (Fits(stamp.center + offset)) return stamp.center + offset;
            if (Fits(stamp.center - offset)) return stamp.center - offset;
            if (Fits(stamp.center + side)) return stamp.center + side;
            if (Fits(stamp.center - side)) return stamp.center - side;
            return stamp.center + offset;
        }

        private void DrawStamp(Place place)
        {
            var frame = place.stamp.rectTransform;
            bool shrine = place.marker == Marker.Sanctuary;
            float span = place.city == null ? 0 : place.city.meters.x * Pixels / data.CityMetersPerUnit;
            float t = shrine ? WorldMapCityGraphic.Fade(zoom * data.CityScale, 24, 96) : WorldMapCityGraphic.Fade(span, 80, 178);
            float alpha = shrine || place.marker == Marker.Town ? WorldMapCityGraphic.Fade(zoom, 1.12f, 2.45f) : 1;
            alpha *= 1f - WorldMapCityGraphic.Fade(t, .25f, 1);
            place.closeUp = t;

            // A marker identifies a place. Scale it around its atlas anchor without moving it onto a street.
            var anchor = CanvasAt(new Vector2(place.data.x, place.data.y));
            float scale = Mathf.Lerp(1f, Mathf.Min(1f, 28f / frame.rect.width), t);
            var box = new Rect(anchor + frame.rect.min * scale, frame.rect.size * scale);
            bool shown = !hiddenMarkers.Contains(place.marker) && alpha > .018f;
            if (place.leader) OffsetSanctuary(place, ref box, anchor, shown ? alpha : 0);
            shown &= view.rect.Overlaps(box);
            SetVisible(frame, shown);
            place.screenBounds = shown ? box : default;
            if (!shown) return;

            frame.localScale = Vector3.one * scale;
            frame.anchoredPosition = box.min - frame.rect.min * scale;
            place.stamp.color = new Color(1, 1, 1, alpha);
            if (alpha > .18f) labelBoxes.Add(box);
        }

        private void OffsetSanctuary(Place place, ref Rect box, Vector2 anchor, float alpha)
        {
            var line = place.leader.rectTransform;
            var city = place.nearbyCity;
            if (alpha == 0 || city == null || city.screenBounds.width <= 0 || !city.screenBounds.Overlaps(box))
            {
                SetVisible(line, false);
                return;
            }
            // Measure from the visible edges, accounting for different sizes and the bottom-heavy pivots.
            Vector2 delta = anchor - CanvasAt(new Vector2(city.data.x, city.data.y));
            Vector2 direction = delta.sqrMagnitude > .001f ? delta.normalized : Vector2.right;
            var other = city.screenBounds;
            float x = direction.x > 0 ? other.xMax - box.xMin : box.xMax - other.xMin;
            float y = direction.y > 0 ? other.yMax - box.yMin : box.yMax - other.yMin;
            float dx = direction.x == 0 ? float.PositiveInfinity : (x + 3) / Mathf.Abs(direction.x);
            float dy = direction.y == 0 ? float.PositiveInfinity : (y + 3) / Mathf.Abs(direction.y);
            Vector2 offset = direction * Mathf.Min(dx, dy);
            if (view.rect.Contains(anchor) && !FitsSanctuary(box, offset))
            {
                // At a viewport edge, use the nearest clear side instead of pushing the shrine under the controls.
                var side = Vector2.right * (other.center.x >= 0 ? other.xMin - box.xMax - 3 : other.xMax - box.xMin + 3);
                var vertical = Vector2.up * (other.center.y >= 0 ? other.yMin - box.yMax - 3 : other.yMax - box.yMin + 3);
                if (FitsSanctuary(box, side)) offset = side;
                else if (FitsSanctuary(box, vertical)) offset = vertical;
            }
            float distance = offset.magnitude;
            box.position += offset;
            SetVisible(line, view.rect.Overlaps(box));
            line.anchoredPosition = anchor;
            line.sizeDelta = new Vector2(distance, 1.25f);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
            var color = (Color)Ink;
            color.a = alpha * .65f * Mathf.Clamp01(distance / 12);
            place.leader.color = color;
        }

        private bool FitsSanctuary(Rect box, Vector2 offset)
        {
            box.position += offset;
            return view.rect.Contains(box.min) && view.rect.Contains(box.max) && FitsLabel(box);
        }

        private void PlaceText(Text label, Vector2 position, float alpha, bool canShift = false)
        {
            var rect = label.rectTransform;
            bool visible = alpha > .04f;
            if (visible)
            {
                var size = rect.sizeDelta * rect.localScale.x;
                var box = new Rect(position - size * .5f, size);
                visible = FitsLabel(box);
                if (!visible && canShift)
                {
                    box.center = position + Vector2.up * (size.y + 4);
                    if (!FitsLabel(box)) box.center = position - Vector2.up * (size.y + 4);
                    visible = FitsLabel(box);
                    position = box.center;
                }
                if (visible) labelBoxes.Add(box);
            }
            SetVisible(rect, visible);
            if (!visible) return;
            rect.anchoredPosition = position;
            Color color = label.color;
            color.a = alpha;
            label.color = color;
        }

        private bool FitsLabel(Rect box)
        {
            foreach (var other in labelBoxes)
                if (other.Overlaps(box)) return false;
            return true;
        }

        private bool Contains(Vector2 p, float margin) =>
            Mathf.Abs(p.x) < view.rect.width * .5f + margin && Mathf.Abs(p.y) < view.rect.height * .5f + margin;

        private static int Priority(string kind) => kind switch
        {
            "kingdom" => 0, "capital" => 1, "sanctuary" => 2, "city" => 3, "river" => 4, _ => 5
        };

        private RawImage Stamp(RectTransform parent, string id, Marker marker)
        {
            var graphic = Child(id, parent).gameObject.AddComponent<RawImage>();
            graphic.raycastTarget = false;
            if (source.TryGetPlaceIcon(id, out Rect uv))
            {
                graphic.texture = source.PlaceIcons;
                graphic.uvRect = uv;
                graphic.rectTransform.pivot = new Vector2(.5f, .125f);
                graphic.rectTransform.sizeDelta = Vector2.one * (marker switch
                {
                    Marker.Imperial => 96, Marker.Capital => 74, Marker.Town => 58, _ => 54
                });
                return graphic;
            }
            graphic.texture = source.Symbols;
            graphic.uvRect = new Rect((int)marker / 4f, 0, .25f, 1);
            graphic.rectTransform.pivot = new Vector2(.5f, marker == Marker.Sanctuary ? .5f : .25f);
            graphic.rectTransform.sizeDelta = Vector2.one * (marker == Marker.Sanctuary ? 19 : 54);
            return graphic;
        }

        private Text Label(RectTransform parent, string value, int size, Color color, LabelEdge edge = LabelEdge.None)
        {
            var label = Child(value, parent).gameObject.AddComponent<Text>();
            label.font = font;
            if (inkMaterial) label.material = inkMaterial;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(size * 1.2f, value.Length * size + 8), size + 8);
            if (edge != LabelEdge.None)
            {
                // Double-density lettering keeps strokes and their paper edge crisp at menu scale.
                label.fontSize *= 2;
                label.rectTransform.sizeDelta *= 2;
                label.rectTransform.localScale = Vector3.one * .5f;
                if (edge == LabelEdge.Outline)
                {
                    var outline = label.gameObject.AddComponent<Outline>();
                    outline.effectColor = new Color32(249, 234, 200, 240);
                    outline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                else
                {
                    var shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color32(238, 221, 187, 155);
                    shadow.effectDistance = new Vector2(1, -1.15f);
                }
            }
            return label;
        }

        private static RectTransform Child(string name, RectTransform parent)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            return r;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private static Image Solid(RectTransform rect, Color32 color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
        private static void SetVisible(RectTransform rect, bool show)
        {
            if (rect.gameObject.activeSelf != show) rect.gameObject.SetActive(show);
        }
    }
}
