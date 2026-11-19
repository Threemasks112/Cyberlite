using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Menu backdrop: draws a new random floor layout every launch, then sends a signal from the entry room to the exit.
// This is decoration only. It does not affect the level the player gets.
[RequireComponent(typeof(CanvasRenderer))]
public class CyberSectorMap : MaskableGraphic
{
    private const int Columns = 8;
    private const int Rows = 6;
    private const float RoomRevealDelay = 0.09f;
    private const float RoomRevealLength = 0.3f;
    private const float PulseRoomsPerSecond = 2.2f;
    private const float PulseRestTime = 1.2f;
    private const float EditorPreviewSeed = 1337;

    [SerializeField] private TMP_Text seedLabel;
    [SerializeField] private Color gridColor = new Color(0.13f, 0.9f, 1f, 0.1f);
    [SerializeField] private Color roomFill = new Color(0.04f, 0.07f, 0.12f, 1f);
    [SerializeField] private Color branchColor = new Color(0.2f, 0.42f, 0.56f, 1f);
    [SerializeField] private Color pathColor = new Color(0.13f, 0.9f, 1f, 1f);
    [SerializeField] private Color exitColor = new Color(1f, 0.16f, 0.43f, 1f);

    private class Room
    {
        public Vector2Int cell;
        public Vector2 size;
        public int order;
        public int pathIndex = -1;
    }

    private struct Link
    {
        public Room from;
        public Room to;
        public bool onPath;
    }

    private readonly List<Room> rooms = new List<Room>();
    private readonly List<Room> path = new List<Room>();
    private readonly List<Link> links = new List<Link>();
    private readonly Dictionary<Vector2Int, Room> occupied = new Dictionary<Vector2Int, Room>();

    private float elapsed;
    private float pulseClock;

    public void Configure(TMP_Text label)
    {
        seedLabel = label;
        raycastTarget = false;
    }

    protected override void OnEnable()
    {
        Generate();
        base.OnEnable();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        elapsed += Time.unscaledDeltaTime;
        if (elapsed > RevealDuration) pulseClock += Time.unscaledDeltaTime;
        SetVerticesDirty();
    }

    private float RevealDuration
    {
        get { return rooms.Count * RoomRevealDelay + RoomRevealLength; }
    }

    private void Generate()
    {
        int seed = Application.isPlaying ? System.Environment.TickCount : (int)EditorPreviewSeed;
        System.Random rng = new System.Random(seed);

        rooms.Clear();
        path.Clear();
        links.Clear();
        occupied.Clear();
        elapsed = 0f;
        pulseClock = 0f;

        // Main route: walks from the left edge to the right edge
        Vector2Int cell = new Vector2Int(0, rng.Next(Rows));
        Room current = AddRoom(cell, rng);
        current.pathIndex = 0;
        path.Add(current);

        while (cell.x < Columns - 1)
        {
            Vector2Int next = new Vector2Int(cell.x + 1, cell.y);

            if (rng.NextDouble() > 0.55)
            {
                Vector2Int vertical = new Vector2Int(cell.x, cell.y + (rng.Next(2) == 0 ? 1 : -1));
                if (vertical.y >= 0 && vertical.y < Rows && !occupied.ContainsKey(vertical)) next = vertical;
            }

            Room room = AddRoom(next, rng);
            room.pathIndex = path.Count;
            path.Add(room);
            links.Add(new Link { from = current, to = room, onPath = true });

            current = room;
            cell = next;
        }

        // Side rooms branching off anything already placed
        Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        for (int i = 0; i < 14; i++)
        {
            Room origin = rooms[rng.Next(rooms.Count)];
            Vector2Int target = origin.cell + directions[rng.Next(directions.Length)];

            bool inBounds = target.x >= 0 && target.x < Columns && target.y >= 0 && target.y < Rows;
            if (!inBounds || occupied.ContainsKey(target)) continue;

            Room branch = AddRoom(target, rng);
            links.Add(new Link { from = origin, to = branch, onPath = false });
        }

        if (Application.isPlaying && seedLabel != null)
        {
            seedLabel.text = "SECTOR SCAN // " + seed.ToString("X8");
        }
    }

    private Room AddRoom(Vector2Int cell, System.Random rng)
    {
        Room room = new Room
        {
            cell = cell,
            order = rooms.Count,
            size = new Vector2(0.45f + (float)rng.NextDouble() * 0.3f, 0.45f + (float)rng.NextDouble() * 0.3f)
        };

        rooms.Add(room);
        occupied[cell] = room;
        return room;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect area = GetPixelAdjustedRect();
        if (area.width <= 0f || area.height <= 0f || rooms.Count == 0) return;

        Vector2 cellSize = new Vector2(area.width / Columns, area.height / Rows);
        float reveal = Application.isPlaying ? elapsed : float.MaxValue;
        float pulse = PulsePosition();

        DrawGrid(vh, area, cellSize);

        foreach (Link link in links)
        {
            float alpha = RoomAlpha(link.to, reveal);
            if (alpha <= 0f) continue;

            Color lineColor = link.onPath ? pathColor : branchColor;
            lineColor.a *= link.onPath ? 0.75f * alpha : 0.6f * alpha;
            DrawLine(vh, Center(link.from, area, cellSize), Center(link.to, area, cellSize), link.onPath ? 3f : 2f, lineColor);
        }

        foreach (Room room in rooms)
        {
            float alpha = RoomAlpha(room, reveal);
            if (alpha > 0f) DrawRoom(vh, room, area, cellSize, alpha, pulse);
        }

        if (Application.isPlaying && pulseClock > 0f) DrawPulse(vh, area, cellSize, pulse);
    }

    private float RoomAlpha(Room room, float reveal)
    {
        return Mathf.Clamp01((reveal - room.order * RoomRevealDelay) / RoomRevealLength);
    }

    // How far along the main route the signal is, measured in rooms
    private float PulsePosition()
    {
        if (!Application.isPlaying) return path.Count - 1;

        float travelTime = (path.Count - 1) / PulseRoomsPerSecond;
        float time = Mathf.Repeat(pulseClock, travelTime + PulseRestTime);
        return Mathf.Min(time * PulseRoomsPerSecond, path.Count - 1);
    }

    private static Vector2 Center(Room room, Rect area, Vector2 cellSize)
    {
        return new Vector2(area.xMin + (room.cell.x + 0.5f) * cellSize.x, area.yMin + (room.cell.y + 0.5f) * cellSize.y);
    }

    private void DrawGrid(VertexHelper vh, Rect area, Vector2 cellSize)
    {
        for (int x = 0; x <= Columns; x++)
        {
            for (int y = 0; y <= Rows; y++)
            {
                Vector2 point = new Vector2(area.xMin + x * cellSize.x, area.yMin + y * cellSize.y);
                AddQuad(vh, new Rect(point.x - 7f, point.y - 0.75f, 14f, 1.5f), gridColor);
                AddQuad(vh, new Rect(point.x - 0.75f, point.y - 7f, 1.5f, 14f), gridColor);
            }
        }
    }

    private void DrawRoom(VertexHelper vh, Room room, Rect area, Vector2 cellSize, float alpha, float pulse)
    {
        Vector2 center = Center(room, area, cellSize);
        Vector2 size = Vector2.Scale(room.size, cellSize);
        Rect rect = new Rect(center - size * 0.5f, size);

        bool isEntry = room.pathIndex == 0;
        bool isExit = room.pathIndex == path.Count - 1;
        bool isOnPath = room.pathIndex >= 0;
        bool isLit = isOnPath && pulse >= room.pathIndex;

        Color outline = isExit ? exitColor : isOnPath ? pathColor : branchColor;

        Color fill = roomFill;
        if (isLit) fill = Color.Lerp(roomFill, outline, 0.18f);

        AddQuad(vh, rect, WithAlpha(fill, alpha));

        Color edge = WithAlpha(outline, alpha);
        float thickness = isOnPath ? 2.5f : 1.5f;
        AddQuad(vh, new Rect(rect.xMin, rect.yMin, rect.width, thickness), edge);
        AddQuad(vh, new Rect(rect.xMin, rect.yMax - thickness, rect.width, thickness), edge);
        AddQuad(vh, new Rect(rect.xMin, rect.yMin, thickness, rect.height), edge);
        AddQuad(vh, new Rect(rect.xMax - thickness, rect.yMin, thickness, rect.height), edge);

        if (isEntry || isExit)
        {
            float marker = Mathf.Min(rect.width, rect.height) * 0.36f;
            AddQuad(vh, new Rect(center.x - marker * 0.5f, center.y - marker * 0.5f, marker, marker), edge);
        }
    }

    private void DrawPulse(VertexHelper vh, Rect area, Vector2 cellSize, float pulse)
    {
        const int trail = 6;

        for (int i = trail; i >= 0; i--)
        {
            float position = pulse - i * 0.07f;
            if (position < 0f) continue;

            int index = Mathf.Min(Mathf.FloorToInt(position), path.Count - 2);
            Vector2 from = Center(path[index], area, cellSize);
            Vector2 to = Center(path[index + 1], area, cellSize);
            Vector2 point = Vector2.Lerp(from, to, position - index);

            float size = i == 0 ? 12f : 9f - i;
            float alpha = 1f - i / (float)(trail + 1);
            AddQuad(vh, new Rect(point.x - size * 0.5f, point.y - size * 0.5f, size, size), new Color(1f, 1f, 1f, alpha));
        }
    }

    // Links only ever run along one axis, so a line is just a thin rectangle
    private void DrawLine(VertexHelper vh, Vector2 from, Vector2 to, float thickness, Color lineColor)
    {
        float half = thickness * 0.5f;
        Rect rect = Rect.MinMaxRect(
            Mathf.Min(from.x, to.x) - half,
            Mathf.Min(from.y, to.y) - half,
            Mathf.Max(from.x, to.x) + half,
            Mathf.Max(from.y, to.y) + half);
        AddQuad(vh, rect, lineColor);
    }

    private static Color WithAlpha(Color source, float alpha)
    {
        source.a *= alpha;
        return source;
    }

    private void AddQuad(VertexHelper vh, Rect rect, Color quadColor)
    {
        Color32 vertexColor = quadColor * color;
        int start = vh.currentVertCount;

        vh.AddVert(new Vector3(rect.xMin, rect.yMin), vertexColor, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), vertexColor, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), vertexColor, Vector4.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), vertexColor, Vector4.zero);

        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
