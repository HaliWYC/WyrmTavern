using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace WyrmTavern.FerryLanding
{
    // Standalone battle-movement study. The normal entrance, inventory and saves stay independent.
    public sealed class FerryIsometricHall : MonoBehaviour
    {
        [SerializeField] private Grid grid;
        [SerializeField] private Camera view;
        [SerializeField] private TextAsset layout;
        [SerializeField] private Texture2D bodySheet;
        [SerializeField] private Texture2D outfitSheet;
        [SerializeField] private SpriteRenderer outfit;
        [SerializeField] private Texture2D hairSheet;
        [SerializeField] private SpriteRenderer hair;
        [Tooltip("三渲二试装。停步按 P 换人，H 换发型，J 换胡须，V 换衣，K 恢复当前角色原装。取消勾选可对照原版 2D。")]
        [SerializeField] private bool useBakedArthur;
        [SerializeField] private Texture2D[] bakedWalk;
        [SerializeField] private Texture2D[] bakedRun;
        [SerializeField] private SpriteRenderer[] people;
        [SerializeField] private SpriteRenderer[] shadows;
        [SerializeField] private GameObject[] tables;
        [SerializeField] private SpriteRenderer walls;
        [SerializeField] private Sprite[] wallStates;
        [SerializeField] private Transform highlight;
        [SerializeField] private Transform destination;
        [SerializeField] private Transform gridLines;
        [SerializeField] private GameObject tableCells;
        public const float PoseScale = .75f;
        public const int FootOffset = 12;
        private const int FrameWidth = 112, FrameHeight = 144, WalkFrames = 8, SheetColumns = 16;
        private const int BodyLayer = 0, OutfitLayer = 1, HairLayer = 2;
        // Source pixels for one left/right cycle, before scaling to the room.
        private const int BakedFrames = 16, BakedColumns = 24;
        private static readonly string[] SheetNames = System.Enum.GetNames(typeof(FerryIsometricSheet));
        private const float WalkStride = 48f, RunStride = 72f;
        private const float WalkSeconds = .704f, RunSeconds = .512f;
        // The same eight atlas rows supply walking and standing poses. Room +y points towards the entrance.
        private static readonly Vector2Int[] Steps =
        {
            Vector2Int.up, Vector2Int.left, Vector2Int.down, Vector2Int.right,
            new(1, 1), new(-1, 1), new(-1, -1), new(1, -1)
        };

        private sealed class Visitor
        {
            public readonly FerryIsometricPlan.Actor placement = new();
            public int idleIndex;
            public float idleElapsedMs;
            public FerryIsometricLook look;
            public SortingGroup group;
            public SpriteRenderer face, beard, hair, overlay;

            public void BindParts(int actor, SpriteRenderer body)
            {
                look = new FerryIsometricLook(actor);
                if (!body.TryGetComponent(out group)) group = body.gameObject.AddComponent<SortingGroup>();
                group.sortingLayerID = body.sortingLayerID;
                body.sortingOrder = 0;
                body.transform.localScale = Vector3.one * PoseScale;
                face = Part("Face", 1);
                beard = Part("Beard", 2);
                hair = Part("Hairstyle", 3);
                overlay = Part("Foreground", 4);

                SpriteRenderer Part(string name, int order)
                {
                    var part = new GameObject(name) { layer = body.gameObject.layer };
                    part.transform.SetParent(body.transform, false);
                    var sprite = part.AddComponent<SpriteRenderer>();
                    sprite.sharedMaterial = body.sharedMaterial;
                    sprite.sortingLayerID = body.sortingLayerID;
                    sprite.sortingOrder = order;
                    return sprite;
                }
            }
        }

        private readonly List<Vector2Int> route = new();
        private FerryIsometricPlan plan;
        private FerryIsometricPlan.Actor[] spawns;
        private Visitor[] visitors;
        private Tilemap openGrid, tableGrid;
        private TileBase gridTile;
        private Texture2D[] sheets;
        private Sprite[,,] frames;
        private int cursor;
        private float edgeDistance, phase, pixelsPerEdge, zoom = 1f;
        private int idleCycleMs;
        private bool furnished = true;

        public int ControlledActor { get; private set; }
        public Vector2Int Cell => visitors[ControlledActor].placement.Cell;
        public Vector2Int Facing => Steps[PoseRow];
        public bool IsMoving => cursor < route.Count;
        public bool UsesBakedArthur { get; private set; }
        public bool IsRunning { get; private set; }
        public bool Furnished => furnished;
        public float RouteCost { get; private set; }
        public bool DiagonalMoves { get; private set; } = true;
        private FerryIsometricLook CurrentLook => visitors[ControlledActor].look;
        public bool OutfitVisible => UsesBakedArthur ? CurrentLook.Body != FerryIsometricSheet.BodyBase : outfit.enabled;
        public bool HairVisible => UsesBakedArthur ? CurrentLook.Hair.HasValue : hair && hair.enabled;
        public bool BeardVisible => UsesBakedArthur && CurrentLook.Beard.HasValue;
        public int PoseRow => visitors[ControlledActor].placement.dir;
        public int PoseFrame { get; private set; }

        public void Configure(Grid hallGrid, Camera hallCamera, TextAsset source,
            Texture2D baseArt, Texture2D garmentArt, SpriteRenderer clothing,
            Texture2D hairArt, SpriteRenderer hairstyle,
            Texture2D[] walkLooks, Texture2D[] runLooks,
            SpriteRenderer[] actors, SpriteRenderer[] footShadows, GameObject[] movableTables,
            SpriteRenderer back, Sprite[] doors, Transform ring, Transform target, Transform overlay, GameObject underTables)
        {
            grid = hallGrid;
            view = hallCamera;
            layout = source;
            bodySheet = baseArt;
            outfitSheet = garmentArt;
            outfit = clothing;
            hairSheet = hairArt;
            hair = hairstyle;
            bakedWalk = walkLooks;
            bakedRun = runLooks;
            useBakedArthur = true;
            people = actors;
            shadows = footShadows;
            tables = movableTables;
            walls = back;
            wallStates = doors;
            highlight = ring;
            destination = target;
            gridLines = overlay;
            tableCells = underTables;
        }

        public static Vector3 FloorPoint(Grid floor, float tileStep, float u, float v) =>
            floor.transform.TransformPoint(floor.CellToLocalInterpolated(new Vector3(-v * tileStep, -u * tileStep, 0)));

        public Vector3 CellCentre(Vector2 cell) => FloorPoint(grid, plan.tileStep, cell.x + .5f, cell.y + .5f);

        public Vector2Int WorldToCell(Vector3 world)
        {
            Vector3 p = grid.LocalToCellInterpolated(grid.transform.InverseTransformPoint(world));
            return Vector2Int.FloorToInt(new Vector2(-p.y, -p.x) / plan.tileStep);
        }

        public static int Depth(float u, float v) => 100 + Mathf.RoundToInt((u + v) * 100f);

        private void Awake()
        {
            plan = JsonUtility.FromJson<FerryIsometricPlan>(layout.text);
            if (!(plan.stepSeconds > 0 && plan.straightCycles > 0 && plan.diagonalCycles > 0) ||
                !PrepareIdleCycle())
            {
                Debug.LogError("等距试走的步行或待机配置无效。请运行 isometric/build.mjs 重新生成布局。", this);
                enabled = false;
                return;
            }
            UsesBakedArthur = useBakedArthur && ValidLooks(bakedWalk, BakedColumns) && ValidLooks(bakedRun, BakedFrames);
            if (UsesBakedArthur)
            {
                // The old hand-painted layers belong only to the 2D comparison.
                outfit.enabled = hair.enabled = false;
                sheets = new Texture2D[SheetNames.Length * 2];
                bakedWalk.CopyTo(sheets, 0);
                bakedRun.CopyTo(sheets, SheetNames.Length);
                // Undo the 2:1 isometric projection before matching a stride to the floor.
                var edge = CellCentre(Vector2.right) - CellCentre(Vector2.zero);
                pixelsPerEdge = new Vector2(edge.x, edge.y * 2f).magnitude * plan.ppu / PoseScale;
            }
            else
            {
                if (useBakedArthur) Debug.LogWarning("队伍走跑图集缺失或尺寸不符，本次使用原版分层角色。", this);
                sheets = new[] { bodySheet, outfitSheet, hairSheet };
            }
            spawns = plan.actors;
            plan.actors = new FerryIsometricPlan.Actor[spawns.Length];
            visitors = new Visitor[spawns.Length];
            for (int i = 0; i < visitors.Length; i++) visitors[i] = new Visitor();
            if (UsesBakedArthur)
            {
                openGrid = gridLines.Find("Open cells").GetComponent<Tilemap>();
                tableGrid = tableCells.GetComponent<Tilemap>();
                gridTile = openGrid.GetTile(grid.WorldToCell(GridPoint(spawns[0].Cell)));
                for (int i = 0; i < visitors.Length; i++) visitors[i].BindParts(i, people[i]);
            }
            else visitors[0].group = people[0].GetComponent<SortingGroup>();
            frames = new Sprite[sheets.Length, Steps.Length, UsesBakedArthur ? BakedColumns : SheetColumns];
            ResetWalk();
        }

        private static bool ValidLooks(Texture2D[] textures, int columns)
        {
            if (textures == null || textures.Length != SheetNames.Length) return false;
            string suffix = columns == BakedFrames ? "Run" : "";
            for (int i = 0; i < textures.Length; i++)
            {
                var texture = textures[i];
                if (!texture || texture.name != SheetNames[i] + suffix ||
                    texture.width != FrameWidth * columns || texture.height != FrameHeight * Steps.Length)
                    return false;
            }
            return true;
        }

        private bool PrepareIdleCycle()
        {
            if (plan.idleCycle == null || plan.idleCycle.Length == 0 || plan.idleCycle[0].column != 0)
                return false;
            idleCycleMs = 0;
            foreach (var frame in plan.idleCycle)
            {
                if (frame.durationMs <= 0 || frame.column >= SheetColumns ||
                    (frame.column != 0 && frame.column <= WalkFrames)) return false;
                idleCycleMs += frame.durationMs;
            }
            return true;
        }

        private void OnDestroy()
        {
            if (frames == null) return;
            foreach (var sprite in frames) if (sprite) Destroy(sprite);
        }

        private int PoseColumn(int actor, bool animatedFace)
        {
            var visitor = visitors[actor];
            int row = visitor.placement.dir;
            int column = actor == ControlledActor ? PoseFrame : 0;
            if (column == 0)
            {
                column = plan.idleCycle[visitor.idleIndex].column;
                if (column is 9 or 10 && (!animatedFace || row is 1 or 2 or 6)) column = 0;
                if (UsesBakedArthur && column != 0) column += BakedFrames - WalkFrames;
            }
            return column;
        }

        private Sprite OriginalPose(int layer) => Slice(layer, PoseRow, PoseColumn(0, layer == BodyLayer));

        private Sprite Slice(int layer, int row, int column)
        {
            var sprite = frames[layer, row, column];
            if (sprite) return sprite;
            var sheet = sheets[layer];
            var rect = new Rect(column * FrameWidth, sheet.height - (row + 1) * FrameHeight,
                FrameWidth, FrameHeight);
            var pivot = new Vector2(.5f, (float)FootOffset / FrameHeight);
            sprite = Sprite.Create(sheet, rect, pivot, plan.ppu, 0, SpriteMeshType.FullRect);
            frames[layer, row, column] = sprite;
            return sprite;
        }

        public void SetOutfit(bool visible)
        {
            if (UsesBakedArthur)
            {
                CurrentLook.SetOutfit(visible);
                ApplyPose(ControlledActor);
                return;
            }
            if (visible) outfit.sprite = OriginalPose(OutfitLayer);
            outfit.enabled = visible;
        }

        public void SetHair(bool visible)
        {
            if (UsesBakedArthur)
            {
                CurrentLook.SetHair(visible);
                ApplyPose(ControlledActor);
                return;
            }
            if (!hair || !hairSheet) return;
            if (visible) hair.sprite = OriginalPose(HairLayer);
            hair.enabled = visible;
        }

        private void FitControls(Keyboard keyboard)
        {
            if (!UsesBakedArthur)
            {
                if (keyboard.vKey.wasPressedThisFrame) SetOutfit(!OutfitVisible);
                if (keyboard.hKey.wasPressedThisFrame) SetHair(!HairVisible);
                return;
            }
            bool changeOutfit = keyboard.vKey.wasPressedThisFrame;
            bool changeHair = keyboard.hKey.wasPressedThisFrame;
            bool changeBeard = keyboard.jKey.wasPressedThisFrame;
            if (keyboard.kKey.wasPressedThisFrame) CurrentLook.Restore();
            else if (changeOutfit || changeHair || changeBeard)
            {
                if (changeOutfit) CurrentLook.NextOutfit();
                if (changeHair) CurrentLook.NextHair();
                if (changeBeard) CurrentLook.NextBeard();
            }
            else return;
            ApplyPose(ControlledActor);
        }

        public bool SetDiagonalMoves(bool allowed)
        {
            if (IsMoving) return false;
            DiagonalMoves = allowed;
            return true;
        }

        private void ResetWalk()
        {
            SetOccupiedTiles(true);
            route.Clear();
            cursor = 0;
            IsRunning = false;
            edgeDistance = phase = RouteCost = 0f;
            PoseFrame = 0;
            ControlledActor = 0;
            for (int i = 0; i < visitors.Length; ++i)
            {
                var visitor = visitors[i];
                var spawn = spawns[i];
                visitor.placement.x = spawn.x;
                visitor.placement.y = spawn.y;
                // Turn the guard on the left toward the other two and the camera.
                visitor.placement.dir = UsesBakedArthur && i == 2 ? 3 : spawn.dir;
                visitor.idleIndex = 0;
                visitor.idleElapsedMs = 0;
                if (!UsesBakedArthur && i != 0) continue;
                TickIdle(visitor, i * 1.2f);
                Place(i, spawn.Cell);
            }
            destination.gameObject.SetActive(false);
            zoom = 1;
            BindSelection();
            FitCamera();
        }

        public bool SelectNextActor()
        {
            if (!UsesBakedArthur || IsMoving) return false;
            SetOccupiedTiles(true);
            ControlledActor = (ControlledActor + 1) % visitors.Length;
            BindSelection();
            RouteCost = 0;
            FitCamera();
            return true;
        }

        private void BindSelection()
        {
            // CanStand excludes all actors except slot zero. Rotate only the logic
            // references, leaving each actor's sprite, pose and idle clock in place.
            for (int i = 0; i < visitors.Length; ++i)
                plan.actors[i] = visitors[(i + ControlledActor) % visitors.Length].placement;
            SetOccupiedTiles(false);
            highlight.position = GridPoint(Cell);
            UpdateDoors(Cell);
        }

        private Vector3 GridPoint(Vector2 at) => CellCentre(at) - Vector3.up * (25f / plan.ppu);

        private bool UnderTable(Vector2Int cell)
        {
            foreach (var prop in plan.props)
                if (prop.optional && prop.Covers(cell)) return true;
            return false;
        }

        private void SetOccupiedTiles(bool visible)
        {
            if (!UsesBakedArthur) return;
            for (int i = 1; i < plan.actors.Length; ++i)
            {
                var occupant = plan.actors[i];
                if (occupant == null) continue;
                var map = UnderTable(occupant.Cell) ? tableGrid : openGrid;
                var world = GridPoint(occupant.Cell);
                var tile = grid.WorldToCell(world);
                map.SetTile(tile, visible ? gridTile : null);
                if (visible) map.SetTransformMatrix(tile, Matrix4x4.Translate(world - grid.CellToWorld(tile)));
            }
        }

        public bool SetTables(bool visible)
        {
            if (IsMoving) return false;
            if (visible)
                foreach (var visitor in visitors)
                    if (UnderTable(visitor.placement.Cell)) return false;
            furnished = visible;
            tableCells.SetActive(!visible);
            foreach (var obj in tables) obj.SetActive(visible);
            return true;
        }

        private void ShowPlayer(Vector2 at, int frame)
        {
            var visitor = visitors[ControlledActor];
            visitor.idleIndex = 0;
            visitor.idleElapsedMs = 0;
            PoseFrame = frame;
            Place(ControlledActor, at);
            highlight.position = GridPoint(at);
            UpdateDoors(at);
        }

        private void UpdateDoors(Vector2 at)
        {
            // Index bits: 1 = kitchen, 2 = store. Use the moving actor's actual
            // position, since the logical cell changes only at the end of an edge.
            int activeDoor = DoorAt(at);
            int open = activeDoor;
            for (int i = 1; i < plan.actors.Length; i++) open |= DoorAt(plan.actors[i].Cell);
            // Old scenes have no combined frame. Prefer the controlled character's door.
            if (open == 3 && (wallStates.Length < 4 || !wallStates[3]))
                open = activeDoor == 0 ? 1 : activeDoor;
            walls.sprite = wallStates[open];
        }

        private static int DoorAt(Vector2 at) =>
            at.y < .45f && Mathf.Abs(at.x - 6f) < .50f ? 1 :
            at.y < .45f && Mathf.Abs(at.x - 8f) < .50f ? 2 : 0;

        private void Place(int actor, Vector2 at)
        {
            Vector3 foot = CellCentre(at);
            people[actor].transform.position = foot;
            shadows[actor].transform.position = foot - Vector3.up * (10f / plan.ppu);
            int order = Depth(at.x + .5f, at.y + .5f);
            visitors[actor].group.sortingOrder = order;
            ApplyPose(actor);
        }

        private void ApplyPose(int actor)
        {
            if (!UsesBakedArthur)
            {
                people[actor].sprite = OriginalPose(BodyLayer);
                if (OutfitVisible) outfit.sprite = OriginalPose(OutfitLayer);
                if (HairVisible) hair.sprite = OriginalPose(HairLayer);
                return;
            }

            // Sample once per visitor so changing a single part never resets the
            // stride, blink or breathing phase. Run columns start at zero.
            var visitor = visitors[actor];
            var look = visitor.look;
            bool running = actor == ControlledActor && IsRunning;
            int offset = running ? SheetNames.Length : 0;
            int column = PoseColumn(actor, true) - (running ? 1 : 0);
            int row = visitor.placement.dir;
            Draw(people[actor], look.Body);
            Draw(visitor.face, look.Face);
            Draw(visitor.beard, look.Beard);
            Draw(visitor.hair, look.Hair);
            Draw(visitor.overlay, look.Overlay);

            void Draw(SpriteRenderer renderer, FerryIsometricSheet? sheet)
            {
                renderer.enabled = sheet.HasValue;
                renderer.sprite = sheet.HasValue ? Slice(offset + (int)sheet.Value, row, column) : null;
            }
        }

        private void AdvanceIdle(float seconds)
        {
            int count = UsesBakedArthur ? visitors.Length : 1;
            for (int i = 0; i < count; ++i)
            {
                if (i == ControlledActor && IsMoving) continue;
                if (TickIdle(visitors[i], seconds)) ApplyPose(i);
            }
        }

        private bool TickIdle(Visitor visitor, float seconds)
        {
            var cycle = plan.idleCycle;
            visitor.idleElapsedMs += seconds * 1000f;
            if (visitor.idleElapsedMs < cycle[visitor.idleIndex].durationMs) return false;
            visitor.idleElapsedMs %= idleCycleMs;
            int previous = visitor.idleIndex;
            while (visitor.idleElapsedMs >= cycle[visitor.idleIndex].durationMs)
            {
                visitor.idleElapsedMs -= cycle[visitor.idleIndex].durationMs;
                visitor.idleIndex = (visitor.idleIndex + 1) % cycle.Length;
            }
            return visitor.idleIndex != previous;
        }

        // Dijkstra on the 13 × 11 hall only. Diagonal moves require both side cells free.
        public bool WalkTo(Vector2Int target)
        {
            var position = Cell;
            if (IsMoving || target == position || !plan.CanStand(target, furnished)) return false;
            var best = new Dictionary<Vector2Int, float> { [position] = 0 };
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var open = new List<Vector2Int> { position };
            while (open.Count > 0)
            {
                int index = 0;
                for (int i = 1; i < open.Count; ++i)
                    if (best[open[i]] < best[open[index]]) index = i;
                var cell = open[index];
                open.RemoveAt(index);
                if (cell == target) break;
                for (int i = 0; i < (DiagonalMoves ? Steps.Length : 4); i++)
                {
                    var step = Steps[i];
                    var next = cell + step;
                    if (!plan.CanStep(cell, next, furnished)) continue;
                    float cost = best[cell] + (step.x * step.y == 0 ? plan.straight : plan.diagonal);
                    if (best.TryGetValue(next, out float known) && cost >= known) continue;
                    prev[next] = cell;
                    best[next] = cost;
                    if (!open.Contains(next)) open.Add(next);
                }
            }
            if (!prev.ContainsKey(target)) return false;
            route.Clear();
            for (var cell = target; cell != position; cell = prev[cell]) route.Add(cell);
            route.Reverse();
            edgeDistance = phase = 0;
            StartRoute(target, best[target]);
            return true;
        }

        private void StartRoute(Vector2Int target, float cost)
        {
            cursor = 0;
            RouteCost = cost;
            destination.position = CellCentre(target) - Vector3.up * (25f / plan.ppu);
            destination.gameObject.SetActive(true);
        }

        private void TryHeldStep()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            int x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
            int y = (keyboard.sKey.isPressed ? 1 : 0) - (keyboard.wKey.isPressed ? 1 : 0);
            if (!DiagonalMoves && x != 0 && y != 0)
            {
                if (Facing.y == 0) y = 0;
                else x = 0;
            }
            var next = Cell + new Vector2Int(x, y);
            if (!plan.CanStep(Cell, next, furnished)) return;
            route.Clear();
            route.Add(next);
            StartRoute(next, x == 0 || y == 0 ? plan.straight : plan.diagonal);
        }

        private void ChangeGait(bool running)
        {
            if (running == IsRunning) return;
            // Keep the planted foot at the same point on the ground. Walk contact
            // spans 8 intervals and run contact spans 5, followed by flight.
            const float runContact = 5f / BakedFrames;
            const float offset = (WalkStride * .5f - RunStride * runContact) * .5f;
            // Select the foot shown by the nearest pose, including the half
            // frame before each heel strike where the sprite has wrapped.
            float side = Mathf.Floor(phase * 2f + 1f / BakedFrames) * .5f;
            float local = phase - side;
            local = running
                ? Mathf.Clamp((local * WalkStride - offset) / RunStride, 0f, runContact)
                : Mathf.Clamp((local * RunStride + offset) / WalkStride, 0f, .5f);
            phase = (side + local) % 1f;
            IsRunning = running;
        }

        private void Advance(float seconds)
        {
            var keyboard = Keyboard.current;
            if (UsesBakedArthur)
                ChangeGait(keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed));
            float stride = IsRunning ? RunStride : WalkStride;
            float cycle = IsRunning ? RunSeconds : WalkSeconds;
            float distance = UsesBakedArthur ? seconds * stride / (pixelsPerEdge * cycle) : seconds / plan.stepSeconds;
            while (IsMoving)
            {
                var actor = visitors[ControlledActor].placement;
                Vector2Int d = route[cursor] - actor.Cell;
                // Record even a step crossed entirely within this update, including the final one.
                actor.dir = System.Array.IndexOf(Steps, d);
                float length = d.magnitude;
                float remaining = length - edgeDistance;
                float cyclesPerEdge = UsesBakedArthur ? pixelsPerEdge / stride :
                    (d.x == 0 || d.y == 0 ? plan.straightCycles : plan.diagonalCycles) / length;
                phase = (phase + Mathf.Min(distance, remaining) * cyclesPerEdge) % 1f;
                if (distance < remaining)
                {
                    edgeDistance += distance;
                    int frame = UsesBakedArthur ? Mathf.FloorToInt(phase * BakedFrames + .5f) % BakedFrames :
                        Mathf.FloorToInt(phase * WalkFrames) % WalkFrames;
                    ShowPlayer((Vector2)actor.Cell + (Vector2)d * (edgeDistance / length), frame + 1);
                    return;
                }
                distance -= remaining;
                edgeDistance = 0f;
                var next = route[cursor++];
                actor.x = next.x;
                actor.y = next.y;
                // Carry distance and gait through held keys without an idle pose at the seam.
                if (!IsMoving) TryHeldStep();
            }
            IsRunning = false;
            phase = 0f;
            destination.gameObject.SetActive(false);
            ShowPlayer(Cell, 0);
        }

        private void FitCamera()
        {
            float size = Mathf.Max(400f, 640f / view.aspect) / plan.ppu;
            view.orthographicSize = size / zoom;
            Vector3 centre = grid.transform.position + new Vector3(50, -256, 0) / plan.ppu;
            Vector3 aim = Vector3.Lerp(centre, people[ControlledActor].transform.position + Vector3.up * 1.4f,
                Mathf.Clamp01((zoom - 1) * 1.45f));
            view.transform.position = new Vector3(aim.x, aim.y, -10f);
        }

        private void Update()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse != null)
            {
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) zoom = Mathf.Clamp(zoom * (wheel > 0 ? 1.2f : 1 / 1.2f), 1f, 3f);
            }
            if (keyboard != null)
            {
                if (keyboard.rKey.wasPressedThisFrame) ResetWalk();
                else if (keyboard.pKey.wasPressedThisFrame) SelectNextActor();
                if (keyboard.gKey.wasPressedThisFrame) gridLines.gameObject.SetActive(!gridLines.gameObject.activeSelf);
                if (keyboard.tKey.wasPressedThisFrame) SetTables(!furnished);
                FitControls(keyboard);
                if (keyboard.bKey.wasPressedThisFrame) SetDiagonalMoves(!DiagonalMoves);
                if (!IsMoving) TryHeldStep();
            }
            if (!IsMoving && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Vector3 p = mouse.position.ReadValue();
                p.z = -view.transform.position.z;
                WalkTo(WorldToCell(view.ScreenToWorldPoint(p)));
            }
            AdvanceIdle(Time.deltaTime);
            if (IsMoving) Advance(Time.deltaTime);
            FitCamera();
        }
    }
}
