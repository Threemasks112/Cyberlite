using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
// The project also has an old copy of NavMeshComponents (Assets/NavMeshComponents) that defines
// these names in UnityEngine.AI, so point them explicitly at the official package versions.
using NavMeshSurface = Unity.AI.Navigation.NavMeshSurface;
using CollectObjects = Unity.AI.Navigation.CollectObjects;

/// <summary>
/// Turns the hand-made Maelstrom room prefabs into rooms the MapGenerator can use.
///   Cyberlite > Map Generation > Maelstrom > 1. Set Up Room Prefabs
///   Cyberlite > Map Generation > Maelstrom > 2. Use Maelstrom Rooms In Open Scene
///
/// Step 1 adds to each prefab: Room component, colliders (only if the room has none),
/// a baked NavMesh, and a "_Gameplay" child holding PlayerSpawn, exit doors,
/// SpawnTrigger and EnemySpawner. These are placed automatically from the room's size,
/// so open each prefab afterwards and move them where you want them.
/// Rooms that are already set up are skipped, so your adjustments are kept.
/// </summary>
public static class MaelstromRoomSetup
{
    private const string Folder = "Assets/Objects/Map/Maelstrom rooms";
    private const string PrefabFolder = Folder + "/Prefab";
    private const string NavFolder = Folder + "/NavMesh";
    private const string MatFolder = Folder + "/Materials";
    private const string PoolPath = Folder + "/MaelstromRoomPool.asset";
    private const string EnemyPrefabPath = "Assets/Objects/Prefabs/Enemy Prefab/Enemy.prefab";
    private const string GameplayName = "_Gameplay";

    // Which prefab plays which role. Change these to reorganise the run.
    private const string StartRoom = "Room 1";
    private const string BossRoom = "Boss room";
    private static readonly string[] CombatRooms = { "Room 2", "Room 3", "Room 4", "Room 5", "Room 6", "Room 7" };

    private const int ExitsPerRoom = 2;
    private const int CombatSpawnPoints = 4, CombatEnemiesPerPoint = 2;
    private const int BossSpawnPoints = 6, BossEnemiesPerPoint = 3;

    private const float DoorW = 4f, DoorH = 3.5f;
    private const float PlayerSpawnHeight = 1.1f; // Player pivot is at the capsule centre

    // The NavMesh is temporarily loaded far away while placing objects, so it can't
    // get mixed up with a NavMesh that already exists in the open scene.
    private static readonly Vector3 SampleOffset = new Vector3(20000f, 0f, 20000f);

    private static Material barrierMat, openMat;

    private static IEnumerable<string> AllRooms()
    {
        yield return StartRoom;
        foreach (var r in CombatRooms) yield return r;
        yield return BossRoom;
    }

    private static string PrefabPath(string room) => $"{PrefabFolder}/{room}.prefab";

    // ------------------------------------------------------------------ Menu

    [MenuItem("Cyberlite/Map Generation/Maelstrom/1. Set Up Room Prefabs", priority = 20)]
    public static void SetUpRooms() => ProcessRooms(Mode.SetUp);

    [MenuItem("Cyberlite/Map Generation/Maelstrom/2. Use Maelstrom Rooms In Open Scene", priority = 21)]
    public static void UseInOpenScene() => SetupScene();

    [MenuItem("Cyberlite/Map Generation/Maelstrom/Rebake NavMesh (keeps your doors and spawns)", priority = 40)]
    public static void RebakeNavMesh() => ProcessRooms(Mode.Rebake);

    [MenuItem("Cyberlite/Map Generation/Maelstrom/Rebuild From Scratch (resets doors and spawns)", priority = 41)]
    public static void RebuildRooms()
    {
        if (EditorUtility.DisplayDialog("Rebuild Maelstrom rooms",
                "This deletes the _Gameplay object in every Maelstrom room (player spawn, doors, spawners) " +
                "and places new ones automatically. Anything you moved by hand will be reset.",
                "Rebuild", "Cancel"))
            ProcessRooms(Mode.Rebuild);
    }

    private enum Mode { SetUp, Rebuild, Rebake }

    // ------------------------------------------------------------------ Prefab processing

    private static void ProcessRooms(Mode mode)
    {
        EnsureFolder(Folder, "NavMesh");
        EnsureFolder(Folder, "Materials");
        barrierMat = GetMaterial("Door Barrier", new Color(0.85f, 0.15f, 0.2f), false);
        openMat = GetMaterial("Door Open", new Color(0.1f, 1f, 0.6f), true);

        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        var report = new StringBuilder();
        var warnings = new StringBuilder();
        if (enemy == null)
            warnings.AppendLine($"• Enemy prefab not found at '{EnemyPrefabPath}'. Assign 'Enemy Entity' on each EnemySpawner by hand.");

        try
        {
            int i = 0;
            var rooms = new List<string>(AllRooms());
            foreach (var name in rooms)
            {
                EditorUtility.DisplayProgressBar("Maelstrom rooms", name, i++ / (float)rooms.Count);

                string path = PrefabPath(name);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    warnings.AppendLine($"• {name}: prefab not found at {path}.");
                    continue;
                }

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool changed = ProcessRoom(root, name, mode, enemy, report, warnings);
                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                        if (!ok) warnings.AppendLine($"• {name}: saving the prefab failed.");
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
        }

        string msg = report.ToString();
        if (warnings.Length > 0) msg += "\nCheck these:\n" + warnings;
        if (mode != Mode.Rebake)
            msg += "\nNext: open each room prefab and move the objects under '_Gameplay' " +
                   "(PlayerSpawn, Exit doors, SpawnTrigger, spawn points) to where you want them.\n" +
                   "Then run '2. Use Maelstrom Rooms In Open Scene' in your map generator scene.";
        Debug.Log("MaelstromRoomSetup:\n" + msg);
        EditorUtility.DisplayDialog("Maelstrom rooms", msg, "OK");
    }

    private static bool ProcessRoom(GameObject root, string name, Mode mode, GameObject enemy,
                                    StringBuilder report, StringBuilder warnings)
    {
        var room = root.GetComponent<Room>();
        var oldGameplay = root.transform.Find(GameplayName);
        bool isBoss = name == BossRoom;

        if (mode == Mode.Rebake)
        {
            if (room == null)
            {
                warnings.AppendLine($"• {name}: not set up yet, run step 1 first.");
                return false;
            }
            Bake(root, name, warnings);
            report.AppendLine($"• {name}: NavMesh rebaked.");
            return true;
        }

        if (mode == Mode.SetUp && room != null && oldGameplay != null)
        {
            report.AppendLine($"• {name}: already set up, skipped.");
            return false;
        }

        if (oldGameplay != null) Object.DestroyImmediate(oldGameplay.gameObject);

        // 1. Colliders: only for rooms that have none, so hand-made colliders are never touched.
        int solid = 0;
        foreach (var c in root.GetComponentsInChildren<Collider>(true))
            if (!c.isTrigger) solid++;

        if (solid == 0)
        {
            int added = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null || mf.GetComponent<Collider>() != null)
                    continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                added++;
            }
            report.AppendLine($"• {name}: no colliders found, added {added} mesh colliders.");
        }

        // 2. NavMesh (baked before the gameplay objects exist, so triggers/barriers aren't baked in)
        var surface = Bake(root, name, warnings);

        // 3. Gameplay objects
        if (!TryGetBounds(root, out var b))
        {
            warnings.AppendLine($"• {name}: has no meshes, can't place gameplay objects.");
            return true;
        }

        var gameplay = new GameObject(GameplayName).transform;
        gameplay.SetParent(root.transform, false);

        if (room == null) room = root.AddComponent<Room>();
        room.startsCleared = false;
        room.exits.Clear();
        room.lockDoors.RemoveAll(d => d == null);

        var sampling = BeginSampling(surface);
        int missed = 0;
        try
        {
            float radius = Mathf.Max(b.size.x, b.size.z) * 0.3f;
            Vector3 Floor(float u, float v)
            {
                var p = new Vector3(Mathf.Lerp(b.min.x, b.max.x, u), b.min.y + 0.5f, Mathf.Lerp(b.min.z, b.max.z, v));
                if (!Snap(sampling, p, radius, out var hit)) missed++;
                return hit;
            }

            // Player spawn: near the -Z side, facing +Z
            var spawn = new GameObject("PlayerSpawn").transform;
            spawn.SetParent(gameplay, false);
            spawn.position = Floor(0.5f, 0.15f) + Vector3.up * PlayerSpawnHeight;
            room.playerSpawn = spawn;

            // Exit doors: along the +Z side
            int exits = isBoss ? 0 : ExitsPerRoom;
            for (int i = 0; i < exits; i++)
            {
                var pos = Floor((i + 1f) / (exits + 1f), 0.9f);
                room.exits.Add(CreateDoor(gameplay, $"Exit_{i}", pos));
            }

            // Spawn trigger: a band across the room in front of the player spawn
            var trig = new GameObject("SpawnTrigger");
            trig.transform.SetParent(gameplay, false);
            trig.transform.position = Floor(0.5f, 0.3f) + Vector3.up * 3f;
            var tc = trig.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.size = new Vector3(b.size.x, 6f, 2f);
            var ts = trig.AddComponent<TriggerSpawner>();

            // Enemy spawner: inactive until the trigger fires
            int points = isBoss ? BossSpawnPoints : CombatSpawnPoints;
            var spawnerGo = new GameObject("EnemySpawner");
            spawnerGo.transform.SetParent(gameplay, false);
            var spawner = spawnerGo.AddComponent<EnemySpawner>();
            spawner.enemyEntity = enemy;
            spawner.enemyPerSpawn = isBoss ? BossEnemiesPerPoint : CombatEnemiesPerPoint;
            spawner.spawnPoints = new Transform[points];

            int cols = Mathf.CeilToInt(points / 2f);
            for (int i = 0; i < points; i++)
            {
                float u = cols == 1 ? 0.5f : Mathf.Lerp(0.2f, 0.8f, (i % cols) / (cols - 1f));
                float v = i < cols ? 0.55f : 0.75f;
                var p = new GameObject($"SpawnPoint_{i}").transform;
                p.SetParent(spawnerGo.transform, false);
                p.position = Floor(u, v) + Vector3.up * 0.1f;
                spawner.spawnPoints[i] = p;
            }
            spawnerGo.SetActive(false);
            ts.spawner = spawner;
        }
        finally
        {
            if (sampling.valid) sampling.Remove();
        }

        if (missed > 0)
            warnings.AppendLine($"• {name}: {missed} object(s) couldn't be placed on the NavMesh. Check their positions.");

        // Lights that only exist in baked lightmaps won't light the room when it's spawned at runtime.
        int bakedLights = 0;
        foreach (var l in root.GetComponentsInChildren<Light>(true))
            if (l.lightmapBakeType == LightmapBakeType.Baked) bakedLights++;
        if (bakedLights > 0)
            warnings.AppendLine($"• {name}: {bakedLights} light(s) are Baked-only (e.g. Area Lights) and will be dark when the generator spawns this room.");

        report.AppendLine($"• {name}: set up ({(isBoss ? "boss" : name == StartRoom ? "start" : "combat")} room).");
        return true;
    }

    private static RoomDoor CreateDoor(Transform parent, string name, Vector3 floorPos)
    {
        var doorGo = new GameObject(name);
        doorGo.transform.SetParent(parent, false);
        doorGo.transform.position = floorPos + Vector3.up * (DoorH / 2f);

        var trigger = doorGo.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(DoorW, DoorH, 2f);
        var door = doorGo.AddComponent<RoomDoor>();

        var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrier.name = "Barrier";
        barrier.transform.SetParent(doorGo.transform, false);
        barrier.transform.localScale = new Vector3(DoorW, DoorH, 0.3f);
        barrier.GetComponent<MeshRenderer>().sharedMaterial = barrierMat;

        var open = GameObject.CreatePrimitive(PrimitiveType.Cube);
        open.name = "OpenVisual";
        open.transform.SetParent(doorGo.transform, false);
        open.transform.localPosition = new Vector3(0f, -DoorH / 2f + 0.03f, 0f);
        open.transform.localScale = new Vector3(DoorW, 0.06f, 2f);
        open.GetComponent<MeshRenderer>().sharedMaterial = openMat;
        Object.DestroyImmediate(open.GetComponent<Collider>());
        open.SetActive(false);

        var so = new SerializedObject(door);
        so.FindProperty("barrier").objectReferenceValue = barrier;
        so.FindProperty("openVisual").objectReferenceValue = open;
        so.ApplyModifiedPropertiesWithoutUndo();
        return door;
    }

    // ------------------------------------------------------------------ NavMesh

    private static NavMeshSurface Bake(GameObject root, string name, StringBuilder warnings)
    {
        var surface = root.GetComponent<NavMeshSurface>();
        if (surface == null) surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.agentTypeID = 0; // Humanoid, same as the Enemy prefab

        // Keep doors, barriers and triggers out of the bake
        var gameplay = root.transform.Find(GameplayName);
        bool wasActive = gameplay != null && gameplay.gameObject.activeSelf;
        if (gameplay != null) gameplay.gameObject.SetActive(false);
        surface.BuildNavMesh();
        if (gameplay != null) gameplay.gameObject.SetActive(wasActive);

        string navPath = $"{NavFolder}/{name}_NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        if (surface.navMeshData != null)
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        else
            warnings.AppendLine($"• {name}: NavMesh bake failed (does the floor have a collider?).");
        return surface;
    }

    private static NavMeshDataInstance BeginSampling(NavMeshSurface surface)
    {
        if (surface == null || surface.navMeshData == null) return default;
        return NavMesh.AddNavMeshData(surface.navMeshData,
            surface.transform.position + SampleOffset, surface.transform.rotation);
    }

    private static bool Snap(NavMeshDataInstance sampling, Vector3 world, float radius, out Vector3 result)
    {
        result = world;
        if (!sampling.valid) return false;
        var filter = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (!NavMesh.SamplePosition(world + SampleOffset, out var hit, radius, filter)) return false;
        result = hit.position - SampleOffset;
        return true;
    }

    private static bool TryGetBounds(GameObject root, out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
            if (any) bounds.Encapsulate(r.bounds);
            else { bounds = r.bounds; any = true; }
        }
        return any;
    }

    // ------------------------------------------------------------------ Scene

    private static void SetupScene()
    {
        var start = AssetDatabase.LoadAssetAtPath<Room>(PrefabPath(StartRoom));
        var boss = AssetDatabase.LoadAssetAtPath<Room>(PrefabPath(BossRoom));
        var combat = new List<Room>();
        foreach (var name in CombatRooms)
        {
            var r = AssetDatabase.LoadAssetAtPath<Room>(PrefabPath(name));
            if (r != null) combat.Add(r);
        }

        if (start == null || boss == null || combat.Count == 0)
        {
            EditorUtility.DisplayDialog("Maelstrom rooms",
                "The room prefabs aren't set up yet. Run '1. Set Up Room Prefabs' first.", "OK");
            return;
        }

        var pool = AssetDatabase.LoadAssetAtPath<RoomPool>(PoolPath);
        if (pool == null)
        {
            pool = ScriptableObject.CreateInstance<RoomPool>();
            AssetDatabase.CreateAsset(pool, PoolPath);
        }
        // Keep weights/depths already tuned in the pool, only add missing rooms.
        foreach (var r in combat)
            if (!pool.rooms.Exists(e => e.prefab == r))
                pool.rooms.Add(new RoomPool.Entry { prefab = r, weight = 1f, minDepth = 1, maxDepth = 99 });
        pool.rooms.RemoveAll(e => e.prefab == null);
        EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets();

        var gen = Object.FindAnyObjectByType<MapGenerator>(FindObjectsInactive.Include);
        if (gen == null)
        {
            EditorUtility.DisplayDialog("Maelstrom rooms",
                "No MapGenerator in the open scene. Open your map generator scene (e.g. CyberLIteMAPGEN) " +
                "or run 'Cyberlite > Map Generation > 2. Add Map Generator To Open Scene' first.", "OK");
            return;
        }

        var so = new SerializedObject(gen);
        so.FindProperty("startRoomPrefab").objectReferenceValue = start;
        so.FindProperty("combatPool").objectReferenceValue = pool;
        so.FindProperty("bossRoomPrefab").objectReferenceValue = boss;
        so.FindProperty("startChoices").intValue = ExitsPerRoom;
        so.FindProperty("choicesPerRoom").intValue = ExitsPerRoom;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(gen.gameObject.scene);
        Selection.activeGameObject = gen.gameObject;

        string msg = $"MapGenerator now uses:\n• Start: {StartRoom}\n• Combat pool: {string.Join(", ", CombatRooms)}\n• Boss: {BossRoom}\n" +
                     $"\nPool asset: {PoolPath} (tune weights / min depth there).";

        int placed = Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        if (placed > 0)
            msg += $"\n\nNote: {placed} Room object(s) are placed in this scene. The generator spawns rooms itself, so remove them from this scene.";

        msg += "\n\nSave the scene (Ctrl+S) and press Play.";
        Debug.Log("MaelstromRoomSetup:\n" + msg);
        EditorUtility.DisplayDialog("Maelstrom rooms", msg, "OK");
    }

    // ------------------------------------------------------------------ Assets

    private static Material GetMaterial(string name, Color color, bool emissive)
    {
        string path = $"{MatFolder}/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader) { color = color };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2f);
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            AssetDatabase.CreateFolder(parent, child);
    }
}
