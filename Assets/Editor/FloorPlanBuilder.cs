using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds a castle map from a floor-plan layout file (Assets/Project/Level/Layout_v1.3a.json).
//
// How to use: open the scene you want the map in, make it the active scene,
// then Tools > Map > Build Map v1.3a. Running it again deletes the old Map_v1.3a and builds it fresh,
// so change the JSON (rooms, doors, stairs) instead of moving the generated pieces by hand.
// Ctrl+Z undoes a build.
//
// The layout is a 1 metre grid in plan coordinates: x = east (Unity +X), y = south (Unity -Z).
// Every room is a rectangle on a floor. From the rooms the tool works out:
//   - walls      between two different rooms, and between a room and the outside
//   - no wall    between two corridors (a corridor made of several rectangles stays open)
//   - barriers   (1 m stone parapet) between a corridor and an open area ("void" = double height, or a stairwell)
//   - doors      Door_Stone at every door in the JSON, plus a RoomTrigger in the doorway with the room names
//   - floors     tiled per room, under that room's object
//   - roof       over every room that has nothing built on top of it, so nothing is open to the sky
//   - torches    TorchWall evenly spread along the walls of each room
//   - stairs     flights of Stairs_stone_2x2x1 and their landings
public static class FloorPlanBuilder
{
    const string LayoutPath = "Assets/Project/Level/Layout_v1.3a.json";

    const string WallPath = "Assets/Project/Prefabs/Environment/Walls/Wall_Stone_1.prefab";            // 4 x 4 x 0.4
    const string WallL1Path = "Assets/Project/Prefabs/Environment/Modular_Cut/Wall_Stone_1_L1.prefab";  // 1 m long
    const string WallL2Path = "Assets/Project/Prefabs/Environment/Modular_Cut/Wall_Stone_1_L2.prefab";  // 2 m long
    const string WallL3Path = "Assets/Project/Prefabs/Environment/Modular_Cut/Wall_Stone_1_L3.prefab";  // 3 m long
    const string HalfWallPath = "Assets/Project/Prefabs/Environment/Walls/Wall_Stone_1_Half.prefab";   // 4 x 2, used as 1 m barrier
    const string DoorPath = "Assets/Project/Prefabs/Environment/Walls/Door_Stone.prefab";              // 4 m wide frame + door
    const string StoneFloorPath = "Assets/Project/Prefabs/Environment/Floors/Floor_Stone_1.prefab";    // 4 x 4 x 0.2
    const string WoodFloorPath = "Assets/Project/Prefabs/Environment/Floors/Floor_Wood_1.prefab";      // 4 x 4 x 0.2
    const string StairsPath = "Assets/Project/Prefabs/Environment/Stairs/Stairs_stone_2x2x1.prefab";   // 2 run, 1 rise, climbs towards -Z
    const string TorchPath = "Assets/Project/Prefabs/Props/Lights/TorchWall.prefab";                   // flame sticks out along -X
    const string RoomTriggerPath = "Assets/Project/Prefabs/Rooms/RoomTrigger.prefab";

    const float WallThickness = 0.4f;
    const float WallHeight = 4f;
    const float BarrierHeight = 1f;
    // upper floors sit 3 cm higher so the tops of the walls below don't flicker through them
    const float UpperFloorLift = 0.03f;

    // ---------- layout file ----------
    [Serializable] public class Layout
    {
        public string name;
        public float[] origin;
        public float storeyHeight = 4;
        public FloorDef[] floors;
        public DoorDef[] doors;
        public EdgeDef[] edges;
        public StairDef[] stairs;
        public float torchSpacingRoom = 8;
        public float torchSpacingCorridor = 11;
        public float torchHeight = 2.4f;
    }
    [Serializable] public class FloorDef { public string id; public string label; public int level; public string floorPrefab; public RoomDef[] rooms; }
    [Serializable] public class RoomDef { public string name; public string kind; public int[] rect; public string roomNameKey; public string displayName; public string floorPrefab; }
    [Serializable] public class DoorDef { public string floor; public string axis; public int line; public float center; public float width; public string marker; }
    [Serializable] public class EdgeDef { public string floor; public string axis; public int line; public int start; public int end; public string mode; public string note; }
    [Serializable] public class StairDef { public string name; public FlightDef[] flights; public LandingDef[] landings; }
    [Serializable] public class FlightDef { public int[] rect; public string up; public float baseHeight; }
    [Serializable] public class LandingDef { public int[] rect; public float height; }

    enum EdgeType { None, Wall, Barrier, Open }

    class Run
    {
        public char axis; public int line; public int start, end; public EdgeType type; public int a, b; public bool forcedOpen;
        public List<PlacedDoor> doors = new List<PlacedDoor>();
    }
    class PlacedDoor { public float start, width; public DoorDef def; }

    class FloorData
    {
        public FloorDef def; public int index; public float baseY;
        public int[,] owner; public Transform root, rooms, walls, doors, barriers, triggers;
        public Transform[] roomObjects; public List<Run> runs = new List<Run>();
        public HashSet<long> doorPairs = new HashSet<long>();
    }

    static Layout layout;
    static int minX, minY, sizeX, sizeY;
    static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
    static int pieceCount, torchCount, doorCount;

    [MenuItem("Tools/Map/Build Map v1.3a (into active scene)")]
    public static void BuildMenu()
    {
        Build(LayoutPath, SceneManager.GetActiveScene());
    }

    public static GameObject Build(string jsonPath, Scene scene)
    {
        layout = JsonUtility.FromJson<Layout>(File.ReadAllText(jsonPath));
        prefabs.Clear();
        pieceCount = torchCount = doorCount = 0;
        foreach (string p in new[] { WallPath, WallL1Path, WallL2Path, WallL3Path, HalfWallPath, DoorPath, StoneFloorPath, WoodFloorPath, StairsPath, TorchPath, RoomTriggerPath })
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go == null) { Debug.LogError("[FloorPlanBuilder] Missing prefab " + p); return null; }
            prefabs[p] = go;
        }

        // remove the previous build of this map
        foreach (GameObject old in scene.GetRootGameObjects())
            if (old.name == layout.name)
                Undo.DestroyObjectImmediate(old);

        GameObject root = new GameObject(layout.name);
        SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.position = new Vector3(layout.origin[0], layout.origin[1], layout.origin[2]);
        Undo.RegisterCreatedObjectUndo(root, "Build " + layout.name);

        // grid bounds over every room on every floor (+1 cell of outside around it)
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        foreach (FloorDef f in layout.floors)
            foreach (RoomDef r in f.rooms)
            {
                x0 = Mathf.Min(x0, r.rect[0]); y0 = Mathf.Min(y0, r.rect[1]);
                x1 = Mathf.Max(x1, r.rect[2]); y1 = Mathf.Max(y1, r.rect[3]);
            }
        minX = x0 - 1; minY = y0 - 1; sizeX = x1 - x0 + 2; sizeY = y1 - y0 + 2;

        // fill the grid: later rooms in the list win where rectangles overlap (pantry inside kitchen storage, ...)
        var floors = new List<FloorData>();
        for (int i = 0; i < layout.floors.Length; i++)
        {
            FloorDef def = layout.floors[i];
            var fd = new FloorData { def = def, index = i, baseY = def.level * layout.storeyHeight, owner = new int[sizeX, sizeY] };
            for (int x = 0; x < sizeX; x++) for (int y = 0; y < sizeY; y++) fd.owner[x, y] = -1;
            for (int r = 0; r < def.rooms.Length; r++)
            {
                int[] rc = def.rooms[r].rect;
                for (int x = rc[0]; x < rc[2]; x++) for (int y = rc[1]; y < rc[3]; y++) fd.owner[x - minX, y - minY] = r;
            }
            fd.root = Group(root.transform, def.label);
            fd.rooms = Group(fd.root, "Rooms");
            fd.walls = Group(fd.root, "Walls");
            fd.doors = Group(fd.root, "Doors");
            fd.barriers = Group(fd.root, "Barriers");
            fd.triggers = Group(fd.root, "Room triggers");
            fd.roomObjects = new Transform[def.rooms.Length];
            for (int r = 0; r < def.rooms.Length; r++) fd.roomObjects[r] = Group(fd.rooms, def.rooms[r].name);
            floors.Add(fd);
        }

        // a door between two corridors means the whole border between them becomes a wall with that door
        foreach (DoorDef d in layout.doors)
        {
            FloorData fd = floors.Find(f => f.def.id == d.floor);
            if (fd == null) continue;
            SidesOf(fd, d.axis[0], d.line, Mathf.FloorToInt(d.center), out int a, out int b);
            fd.doorPairs.Add(PairKey(a, b));
        }

        foreach (FloorData fd in floors) FindRuns(fd);
        foreach (FloorData fd in floors) PlaceDoorsOnRuns(fd);
        foreach (FloorData fd in floors)
        {
            BuildWallsAndBarriers(fd);
            BuildFloorsAndRoofs(fd, fd.index + 1 < floors.Count ? floors[fd.index + 1] : null);
            BuildTorches(fd);
            BuildOpenTriggers(fd);
        }
        BuildStairs(Group(root.transform, "Stairs"));

        Debug.Log($"[FloorPlanBuilder] Built {layout.name}: {pieceCount} pieces, {doorCount} doors, {torchCount} torches. Save the scene to keep it.", root);
        return root;
    }

    // ---------- grid helpers ----------
    static int Owner(FloorData fd, int x, int y)
    {
        int i = x - minX, j = y - minY;
        if (i < 0 || j < 0 || i >= sizeX || j >= sizeY) return -1;
        return fd.owner[i, j];
    }

    // rooms on both sides of the 1 m edge at position p on a grid line. a = west/north side, b = east/south side
    static void SidesOf(FloorData fd, char axis, int line, int p, out int a, out int b)
    {
        if (axis == 'v') { a = Owner(fd, line - 1, p); b = Owner(fd, line, p); }
        else { a = Owner(fd, p, line - 1); b = Owner(fd, p, line); }
    }

    static long PairKey(int a, int b) => ((long)Mathf.Min(a, b) << 32) ^ (uint)Mathf.Max(a, b);

    static RoomDef Room(FloorData fd, int r) => r < 0 ? null : fd.def.rooms[r];

    // void = open to the floor below. Stairs on an upper floor are a hole too.
    static bool IsHole(FloorData fd, int r)
    {
        RoomDef room = Room(fd, r);
        return room != null && (room.kind == "void" || (room.kind == "stairs" && fd.def.level > 0));
    }

    static string Override(FloorData fd, char axis, int line, int p)
    {
        foreach (EdgeDef e in layout.edges)
            if (e.floor == fd.def.id && e.axis[0] == axis && e.line == line && e.start <= p && p + 1 <= e.end)
                return e.mode;
        return null;
    }

    static EdgeType Classify(FloorData fd, char axis, int line, int p, int a, int b, out bool forcedOpen)
    {
        forcedOpen = false;
        if (a == b) return EdgeType.None;
        string o = Override(fd, axis, line, p);
        if (o == "open") { forcedOpen = true; return EdgeType.Open; }
        if (o == "wall") return EdgeType.Wall;
        if (o == "barrier") return EdgeType.Barrier;
        if (fd.doorPairs.Contains(PairKey(a, b))) return EdgeType.Wall;
        if (a < 0 || b < 0) return EdgeType.Wall;
        bool ha = IsHole(fd, a), hb = IsHole(fd, b);
        if (ha && hb) return EdgeType.None;
        if (ha || hb)
        {
            RoomDef walk = ha ? Room(fd, b) : Room(fd, a);
            return walk.kind == "corridor" ? EdgeType.Barrier : EdgeType.Wall;
        }
        if (Room(fd, a).kind == "corridor" && Room(fd, b).kind == "corridor") return EdgeType.None;
        return EdgeType.Wall;
    }

    static void FindRuns(FloorData fd)
    {
        foreach (char axis in new[] { 'v', 'h' })
        {
            int lineMin = axis == 'v' ? minX : minY, lineMax = lineMin + (axis == 'v' ? sizeX : sizeY);
            int pMin = axis == 'v' ? minY : minX, pMax = pMin + (axis == 'v' ? sizeY : sizeX);
            for (int line = lineMin; line <= lineMax; line++)
            {
                Run cur = null;
                for (int p = pMin; p < pMax; p++)
                {
                    SidesOf(fd, axis, line, p, out int a, out int b);
                    EdgeType t = Classify(fd, axis, line, p, a, b, out bool forced);
                    if (cur != null && cur.type == t && cur.a == a && cur.b == b && cur.end == p) { cur.end = p + 1; continue; }
                    cur = null;
                    if (t == EdgeType.None) continue;
                    cur = new Run { axis = axis, line = line, start = p, end = p + 1, type = t, a = a, b = b, forcedOpen = forced };
                    fd.runs.Add(cur);
                }
            }
        }
    }

    static void PlaceDoorsOnRuns(FloorData fd)
    {
        foreach (DoorDef d in layout.doors)
        {
            if (d.floor != fd.def.id) continue;
            Run run = fd.runs.Find(r => r.type == EdgeType.Wall && r.axis == d.axis[0] && r.line == d.line && r.start <= d.center && d.center <= r.end);
            if (run == null) { Debug.LogWarning($"[FloorPlanBuilder] No wall found for door on {d.floor} {d.axis}{d.line} at {d.center}"); continue; }
            float len = run.end - run.start;
            float w = Mathf.Min(4f, len);
            float s = Mathf.Clamp(Mathf.Round(d.center - w / 2f), run.start, run.end - w);
            run.doors.Add(new PlacedDoor { start = s, width = w, def = d });
        }
        foreach (Run r in fd.runs) r.doors.Sort((x, y) => x.start.CompareTo(y.start));
    }

    // ---------- placing things ----------
    static Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    // plan (x, y) + height -> local position under the map root
    static Vector3 P(float x, float h, float y) => new Vector3(x, h, -y);

    static GameObject Spawn(string path, Transform parent, string name, Vector3 localPos, float yaw, Vector3 scaleFactor)
    {
        GameObject prefab = prefabs[path];
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.localRotation;
        go.transform.localScale = Vector3.Scale(prefab.transform.localScale, scaleFactor);
        pieceCount++;
        return go;
    }

    static string NameOf(FloorData fd, int r) => r < 0 ? "Outside" : fd.def.rooms[r].name;

    static void BuildWallsAndBarriers(FloorData fd)
    {
        var hEdges = new HashSet<long>(); var vEdges = new HashSet<long>();
        foreach (Run run in fd.runs)
        {
            if (run.type == EdgeType.Wall)
            {
                Transform g = Group(fd.walls, $"Wall | {NameOf(fd, run.a)} / {NameOf(fd, run.b)}");
                float cursor = run.start;
                foreach (PlacedDoor d in run.doors)
                {
                    FillWall(fd, run, g, cursor, d.start);
                    BuildDoor(fd, run, d);
                    cursor = d.start + d.width;
                }
                FillWall(fd, run, g, cursor, run.end);
                for (int p = run.start; p <= run.end; p++) (run.axis == 'v' ? vEdges : hEdges).Add(VKey(run.axis, run.line, p));
            }
            else if (run.type == EdgeType.Barrier)
            {
                Transform g = Group(fd.barriers, $"Barrier | {NameOf(fd, run.a)} / {NameOf(fd, run.b)}");
                float L = run.end - run.start;
                int n = Mathf.CeilToInt(L / 4f - 0.01f);
                float seg = L / n;
                for (int i = 0; i < n; i++)
                {
                    float c = run.start + seg * (i + 0.5f);
                    Spawn(HalfWallPath, g, "Barrier", RunPoint(run, c, fd.baseY + BarrierHeight / 2f), RunYaw(run), new Vector3(seg / 4f, BarrierHeight / 2f, 1f));
                }
            }
        }

        // corner posts fill the little gap where a north-south wall meets an east-west wall
        Transform posts = Group(fd.walls, "Corner posts");
        foreach (long k in vEdges)
        {
            if (!hEdges.Contains(k)) continue;
            int x = (int)(k >> 32), y = (int)(k & 0xffffffff);
            Spawn(WallL1Path, posts, "Corner post", P(x, fd.baseY + WallHeight / 2f, y), 0f, new Vector3(WallThickness, 1f, 1f));
        }
    }

    // grid vertex key (x, y)
    static long VKey(char axis, int line, int p)
    {
        int x = axis == 'v' ? line : p, y = axis == 'v' ? p : line;
        return ((long)x << 32) | (uint)y;
    }

    static Vector3 RunPoint(Run run, float along, float h) => run.axis == 'v' ? P(run.line, h, along) : P(along, h, run.line);

    // wall prefabs are long along their X axis; a north-south (v) wall turns 90 degrees
    static float RunYaw(Run run) => run.axis == 'v' ? 90f : 0f;

    // 4 m pieces, then one cut piece for what is left
    static void FillWall(FloorData fd, Run run, Transform parent, float from, float to)
    {
        float L = to - from;
        if (L < 0.01f) return;
        int full = Mathf.FloorToInt((L + 0.001f) / 4f);
        float pos = from;
        float h = fd.baseY + WallHeight / 2f;
        for (int i = 0; i < full; i++, pos += 4f)
            Spawn(WallPath, parent, "Wall 4m", RunPoint(run, pos + 2f, h), RunYaw(run), Vector3.one);
        float r = to - pos;
        if (r < 0.01f) return;
        string path; float len;
        if (r <= 1.001f) { path = WallL1Path; len = 1f; }
        else if (r <= 2.001f) { path = WallL2Path; len = 2f; }
        else if (r <= 3.001f) { path = WallL3Path; len = 3f; }
        else { path = WallPath; len = 4f; }
        Spawn(path, parent, $"Wall {r:0.##}m", RunPoint(run, pos + r / 2f, h), RunYaw(run), new Vector3(r / len, 1f, 1f));
    }

    static void BuildDoor(FloorData fd, Run run, PlacedDoor d)
    {
        string label = $"{NameOf(fd, run.a)} <-> {NameOf(fd, run.b)}";
        string suffix = d.def.marker == "red" ? " (red in Figma)" : d.def.marker == "assumed" ? " (ASSUMED - no door in Figma)" : "";
        float c = d.start + d.width / 2f;
        // Door_Stone is 4 m wide along Z by default, so a north-south (v) wall keeps it, an east-west wall turns it
        float yaw = run.axis == 'v' ? 0f : 90f;
        Spawn(DoorPath, fd.doors, "Door | " + label + suffix, RunPoint(run, c, fd.baseY + WallHeight / 2f), yaw, new Vector3(d.width / 4f, 1f, 1f));
        doorCount++;
        AddTrigger(fd, run, c, Mathf.Min(2f, d.width), "RoomTrigger | " + label);
    }

    // RoomTrigger in a doorway: front = the room on the east/south side, back = west/north side
    static void AddTrigger(FloorData fd, Run run, float along, float width, string name)
    {
        RoomDef a = Room(fd, run.a), b = Room(fd, run.b);
        if (a == null || b == null) return;
        if (Id(a) == Id(b)) return;
        float yaw = run.axis == 'v' ? 90f : 180f; // local +Z points to side b
        GameObject go = Spawn(RoomTriggerPath, fd.triggers, name, RunPoint(run, along, fd.baseY), yaw, Vector3.one);
        var box = go.GetComponent<BoxCollider>();
        box.size = new Vector3(width, 3f, 1.5f);
        box.center = new Vector3(0f, 1.5f, 0f);
        var t = go.GetComponent<RoomTrigger>();
        t.front = Side(b);
        t.back = Side(a);
    }

    static string Id(RoomDef r) => string.IsNullOrEmpty(r.roomNameKey) ? r.displayName : r.roomNameKey;
    static RoomSide Side(RoomDef r) => new RoomSide { roomNameKey = r.roomNameKey, roomName = r.displayName };

    static void BuildOpenTriggers(FloorData fd)
    {
        foreach (Run run in fd.runs)
            if (run.type == EdgeType.Open && run.forcedOpen)
                AddTrigger(fd, run, (run.start + run.end) / 2f, run.end - run.start, $"RoomTrigger | {NameOf(fd, run.a)} <-> {NameOf(fd, run.b)}");
    }

    // ---------- floors and roofs ----------
    static void BuildFloorsAndRoofs(FloorData fd, FloorData above)
    {
        for (int r = 0; r < fd.def.rooms.Length; r++)
        {
            RoomDef room = fd.def.rooms[r];
            Transform roomT = fd.roomObjects[r];
            if (!IsHole(fd, r))
            {
                string kind = string.IsNullOrEmpty(room.floorPrefab) ? fd.def.floorPrefab : room.floorPrefab;
                string path = kind == "wood" ? WoodFloorPath : StoneFloorPath;
                Transform g = Group(roomT, "Floor");
                foreach (RectInt rc in Rects(fd, (x, y) => Owner(fd, x, y) == r))
                    Tile(g, path, "Floor tile", rc, fd.baseY + (fd.def.level > 0 ? UpperFloorLift : 0f));
            }
            // roof where nothing of the next floor is on top
            var roofRects = Rects(fd, (x, y) => Owner(fd, x, y) == r && (above == null || Owner(above, x, y) < 0));
            if (roofRects.Count > 0)
            {
                Transform g = Group(roomT, "Roof");
                foreach (RectInt rc in roofRects)
                    Tile(g, StoneFloorPath, "Roof tile", rc, fd.baseY + layout.storeyHeight + 0.2f);
            }
        }
    }

    // splits the cells into rectangles (greedy, row by row)
    static List<RectInt> Rects(FloorData fd, Func<int, int, bool> inside)
    {
        var used = new bool[sizeX, sizeY];
        var list = new List<RectInt>();
        for (int j = 0; j < sizeY; j++)
            for (int i = 0; i < sizeX; i++)
            {
                if (used[i, j] || !inside(i + minX, j + minY)) continue;
                int w = 1;
                while (i + w < sizeX && !used[i + w, j] && inside(i + w + minX, j + minY)) w++;
                int h = 1;
                while (j + h < sizeY)
                {
                    bool ok = true;
                    for (int k = 0; k < w && ok; k++) ok = !used[i + k, j + h] && inside(i + k + minX, j + h + minY);
                    if (!ok) break;
                    h++;
                }
                for (int a = 0; a < w; a++) for (int b = 0; b < h; b++) used[i + a, j + b] = true;
                list.Add(new RectInt(i + minX, j + minY, w, h));
            }
        return list;
    }

    // tiles about 4 x 4 m, stretched a little so they fill the rectangle exactly; top of the tile at topY
    static void Tile(Transform parent, string path, string name, RectInt rc, float topY)
    {
        int nx = Mathf.CeilToInt(rc.width / 4f - 0.001f), ny = Mathf.CeilToInt(rc.height / 4f - 0.001f);
        float tw = rc.width / (float)nx, th = rc.height / (float)ny;
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < ny; j++)
                Spawn(path, parent, name, P(rc.x + tw * (i + 0.5f), topY - 0.1f, rc.y + th * (j + 0.5f)), 0f, new Vector3(tw / 4f, 1f, th / 4f));
    }

    // ---------- torches ----------
    static void BuildTorches(FloorData fd)
    {
        for (int r = 0; r < fd.def.rooms.Length; r++)
        {
            RoomDef room = fd.def.rooms[r];
            if (room.kind == "stairs" && fd.def.level > 0) continue;
            float spacing = room.kind == "corridor" ? layout.torchSpacingCorridor : layout.torchSpacingRoom;
            var spots = new List<(Run run, float from, float to)>();
            foreach (Run run in fd.runs)
            {
                if (run.type != EdgeType.Wall || (run.a != r && run.b != r)) continue;
                float cursor = run.start;
                foreach (PlacedDoor d in run.doors) { spots.Add((run, cursor, d.start)); cursor = d.start + d.width; }
                spots.Add((run, cursor, run.end));
            }
            var places = new List<(Run run, float at)>();
            (Run run, float from, float to) longest = (null, 0, 0);
            foreach (var s in spots)
            {
                float from = s.from + 0.6f, to = s.to - 0.6f, L = to - from;
                if (L < 1f) continue;
                if (longest.run == null || L > longest.to - longest.from) longest = (s.run, from, to);
                int n = Mathf.FloorToInt(L / spacing + 0.5f);
                for (int i = 0; i < n; i++) places.Add((s.run, from + L * (i + 0.5f) / n));
            }
            if (places.Count == 0 && longest.run != null) places.Add((longest.run, (longest.from + longest.to) / 2f));
            if (places.Count == 0) continue;

            Transform g = Group(fd.roomObjects[r], "Torches");
            foreach (var pl in places)
            {
                // normal pointing from the wall into this room (plan +y is Unity -Z)
                bool roomOnPositiveSide = pl.run.b == r;
                Vector3 n = pl.run.axis == 'v' ? new Vector3(roomOnPositiveSide ? 1 : -1, 0, 0) : new Vector3(0, 0, roomOnPositiveSide ? -1 : 1);
                Vector3 pos = RunPoint(pl.run, pl.at, fd.baseY + layout.torchHeight) + n * (WallThickness / 2f);
                float yaw = Mathf.Atan2(n.z, -n.x) * Mathf.Rad2Deg; // turns the torch's -X (flame side) towards the room
                Spawn(TorchPath, g, "Torch", pos, yaw, Vector3.one);
                torchCount++;
            }
        }
    }

    // ---------- stairs ----------
    static void BuildStairs(Transform parent)
    {
        foreach (StairDef s in layout.stairs)
        {
            Transform g = Group(parent, s.name);
            int f = 0;
            foreach (FlightDef fl in s.flights)
            {
                Transform fg = Group(g, "Flight " + (++f));
                int[] rc = fl.rect;
                bool alongX = fl.up == "E" || fl.up == "W";
                float run = alongX ? rc[2] - rc[0] : rc[3] - rc[1];
                float width = alongX ? rc[3] - rc[1] : rc[2] - rc[0];
                int steps = Mathf.RoundToInt(run / 2f), lanes = Mathf.Max(1, Mathf.RoundToInt(width / 2f));
                Vector3 up = fl.up == "E" ? Vector3.right : fl.up == "W" ? Vector3.left : fl.up == "N" ? Vector3.forward : Vector3.back;
                float yaw = Mathf.Atan2(-up.x, -up.z) * Mathf.Rad2Deg; // the piece climbs towards its -Z
                for (int k = 0; k < steps; k++)
                    for (int l = 0; l < lanes; l++)
                    {
                        float along = 2 * k + 1, across = 2 * l + 1;
                        float x, y;
                        if (alongX) { x = fl.up == "E" ? rc[0] + along : rc[2] - along; y = rc[1] + across; }
                        else { y = fl.up == "N" ? rc[3] - along : rc[1] + along; x = rc[0] + across; }
                        Spawn(StairsPath, fg, "Stair piece", P(x, fl.baseHeight + k + 0.5f, y), yaw, Vector3.one);
                    }
            }
            foreach (LandingDef la in s.landings)
                Tile(Group(g, "Landing"), StoneFloorPath, "Landing tile", new RectInt(la.rect[0], la.rect[1], la.rect[2] - la.rect[0], la.rect[3] - la.rect[1]), la.height);
        }
    }
}
