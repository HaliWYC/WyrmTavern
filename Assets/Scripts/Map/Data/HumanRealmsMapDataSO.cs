using System;
using System.Collections.Generic;
using UnityEngine;

namespace WyrmTavern.Map
{
    [CreateAssetMenu(menuName = "Wyrm Tavern/Map/Human Realms Map")]
    public sealed class HumanRealmsMapDataSO : ScriptableObject
    {
        [SerializeField] private Texture2D baseMap;
        [SerializeField] private Texture2D terrainPaper;
        [SerializeField] private Texture2D terrainSymbols;
        [SerializeField] private Texture2D[] forestPages;
        [SerializeField] private Texture2D buildingRoofs;
        [SerializeField] private Texture2D streetPaper;
        [SerializeField] private TextAsset terrainDetail;
        [SerializeField] private Texture2D territories;
        [SerializeField] private Texture2D flagImprints;
        [SerializeField] private Texture2D overviewBorders;
        [SerializeField] private Texture2D symbols;
        [SerializeField] private Texture2D placeIcons;
        [SerializeField] private TextAsset placeIconIndex;
        [SerializeField] private TextAsset atlas;
        private HumanRealmsMapData cachedData;
        private HumanRealmsTerrainDetail cachedDetail;
        private Dictionary<string, Rect> placeIconRects;

        public Texture2D BaseMap => baseMap;
        public Texture2D TerrainPaper => terrainPaper;
        public Texture2D TerrainSymbols => terrainSymbols;
        public IReadOnlyList<Texture2D> ForestPages => forestPages ?? Array.Empty<Texture2D>();
        public Texture2D BuildingRoofs => buildingRoofs;
        public Texture2D StreetPaper => streetPaper;
        public HumanRealmsTerrainDetail TerrainDetail => cachedDetail ?? (cachedDetail =
            terrainDetail ? JsonUtility.FromJson<HumanRealmsTerrainDetail>(terrainDetail.text) : null);
        public Texture2D Territories => territories;
        public Texture2D FlagImprints => flagImprints;
        public Texture2D OverviewBorders => overviewBorders;
        public Texture2D Symbols => symbols;
        public Texture2D PlaceIcons => placeIcons;
        public HumanRealmsMapData Data => cachedData ?? (cachedData =
            atlas != null ? JsonUtility.FromJson<HumanRealmsMapData>(atlas.text) : null);

        public bool TryGetPlaceIcon(string id, out Rect uv)
        {
            uv = default;
            if (!placeIcons || !placeIconIndex || string.IsNullOrEmpty(id)) return false;
            if (placeIconRects == null)
            {
                placeIconRects = new Dictionary<string, Rect>(StringComparer.Ordinal);
                var sheet = JsonUtility.FromJson<PlaceIconSheet>(placeIconIndex.text);
                if (sheet?.entries != null && sheet.columns > 0 && sheet.rows > 0)
                {
                    float width = 1f / sheet.columns, height = 1f / sheet.rows;
                    foreach (var entry in sheet.entries)
                    {
                        if (entry == null || string.IsNullOrEmpty(entry.id) || entry.cell < 0) continue;
                        int row = entry.cell / sheet.columns;
                        if (row >= sheet.rows) continue;
                        // The painted sheet is numbered from its upper left. Unity's UV origin is lower left.
                        placeIconRects[entry.id] = new Rect((entry.cell % sheet.columns) * width,
                            (sheet.rows - 1 - row) * height, width, height);
                    }
                }
            }
            return placeIconRects.TryGetValue(id, out uv);
        }

        private void OnValidate()
        {
            cachedData = null;
            cachedDetail = null;
            placeIconRects = null;
        }

        [Serializable]
        private sealed class PlaceIconSheet
        {
            public int columns, rows;
            public PlaceIconEntry[] entries;
        }

        [Serializable]
        private sealed class PlaceIconEntry
        {
            public string id;
            public int cell;
        }
    }

    [Serializable]
    public sealed class HumanRealmsTerrainDetail
    {
        public HumanRealmsTerrainBand[] bands;
    }

    [Serializable]
    public sealed class HumanRealmsTerrainBand
    {
        public float start, end, fade, stop, opacity;
        public bool above, underWater;
        public HumanRealmsTerrainPath[] paths;
        // Repeating cell, east, south, signed size tuples. Negative size mirrors the art horizontally.
        public float[] icons;
        // Pairs of top-left rectangles (x, y, width, height) in world units and atlas pixels.
        public int page;
        public float[] groves;
    }

    [Serializable]
    public sealed class HumanRealmsTerrainPath
    {
        public int rgb;
        public bool closed;
        public float width, minPx, maxPx, alpha;
        public float[] points;
    }

    [Serializable]
    public sealed class HumanRealmsMapData
    {
        public float width, height, metersPerUnit;
        public float cityScale;
        // 仅改变图上的城幅。原始街道宽度和城际距离仍以实测米数保存。
        public float CityScale => cityScale > 0f ? cityScale : 1f;
        public float CityMetersPerUnit => metersPerUnit / CityScale;
        public HumanRealmsMapLabel[] labels;
        public HumanRealmsMapCity[] cities;
        public HumanRealmsMapShape[] borders;
        public HumanRealmsMapShape[] geography;
    }

    [Serializable]
    public sealed class HumanRealmsMapLabel
    {
        public string id, name, nameEn, kind;
        public float x, y;
    }

    [Serializable]
    public sealed class HumanRealmsMapCity
    {
        public string id, name, nameEn, kingdomId, description;
        public float x, y;
        // East and south in metres from the world-space city anchor, just like shape points.
        public float minX, minY, maxX, maxY;
        public HumanRealmsMapShape[] shapes;
    }

    [Serializable]
    public sealed class HumanRealmsMapShape
    {
        public string id, name, kind;
        public int level, rgb;
        // One-based roof cell, with one top-left-origin UV pair per survey vertex. Zero keeps the ink drawing.
        public int roof;
        public float[] roofUV;
        // Paving tiles repeat in local metres. Hidden secondary roofs keep their survey positions.
        public int paving;
        public float pitch;
        public bool concealed;
        public bool closed;
        public float width, labelX, labelY;
        // World-space feature bounds used to cull coast and water geometry at street scale.
        public float minX, minY, maxX, maxY;
        // East/south pairs. City geometry uses local metres, world geography and borders use atlas units.
        public float[] points;
    }
}
