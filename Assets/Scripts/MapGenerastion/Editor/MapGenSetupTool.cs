using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Editor helper that builds a working map-generation demo.
///   Cyberlite > Map Generation > 1. Create Demo Rooms
///   Cyberlite > Map Generation > 2. Add Map Generator To Open Scene
/// Everything it creates goes into Assets/MapGenDemo. Safe to run again (overwrites the demo assets).
/// </summary>
public static class MapGenSetupTool
{
    private const string Root = "Assets/MapGenDemo";
    private const string EnemyPrefabPath = "Assets/Objects/Prefabs/Enemy Prefab/Enemy.prefab";

    // Multiplies the floor size of every demo room (and spreads props/spawn points out with it).
    // 1 = original size, 2 = twice as wide and long. Wall height and door width are not affected.
    private const float RoomScale = 2f;

    private const float WallH = 3f;
    private const float WallT = 0.5f;
    private const float DoorW = 3.5f;
    private const float PlayerSpawnHeight = 1.1f; // Player pivot is at the capsule centre

    // Rooms are spawned far away from (0,0,0) so they never overlap a map already in the scene.
    private static readonly Vector3 DemoRoomOrigin = new Vector3(500f, 0f, 500f);

    private static Material floorMat, wallMat, propMat, barrierMat, openMat;

    private struct Prop
    {
        public Vector3 pos, scale;
        public Prop(float x, float z, float sx, float sz, float h = 2f)
        {
            pos = new Vector3(x, h / 2f, z);
            scale = new Vector3(sx, h, sz);
        }
    }

    // ------------------------------------------------------------------ Step 1

    [MenuItem("Cyberlite/Map Generation/1. Create Demo Rooms", priority = 1)]
    public static void CreateDemoRooms()
    {
        EnsureFolder("Assets", "MapGenDemo");
        EnsureFolder(Root, "Materials");
        EnsureFolder(Root, "NavMesh");

        floorMat   = GetMaterial("Floor",   new Color(0.35f, 0.35f, 0.38f));
        wallMat    = GetMaterial("Wall",    new Color(0.15f, 0.15f, 0.2f));
        propMat    = GetMaterial("Prop",    new Color(0.25f, 0.3f, 0.45f));
        barrierMat = GetMaterial("Barrier", new Color(0.85f, 0.15f, 0.2f));
        openMat    = GetMaterial("Open",    new Color(0.1f, 1f, 0.6f), emissive: true);

        var enemy = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
        if (enemy == null)
            Debug.LogWarning($"MapGenSetupTool: enemy prefab not found at '{EnemyPrefabPath}'. " +
                             "Assign 'Enemy Entity' on each room's EnemySpawner manually.");

        var start = BuildRoom("Room_Start", half: 10, exits: 3, spawnPoints: 0, perSpawn: 0,
                              enemy, startsCleared: true, new Prop[0]);

        var combatA = BuildRoom("Room_Combat_Pillars", 10, 2, 3, 2, enemy, false, new[]
        {
            new Prop(-4, 2, 1.5f, 1.5f), new Prop(4, 2, 1.5f, 1.5f),
        });
        var combatB = BuildRoom("Room_Combat_Wall", 10, 2, 3, 2, enemy, false, new[]
        {
            new Prop(0, 1, 8f, 0.8f, 1.2f),
        });
        var combatC = BuildRoom("Room_Combat_Grid", 11, 2, 4, 2, enemy, false, new[]
        {
            new Prop(-4, -1, 1.2f, 1.2f), new Prop(4, -1, 1.2f, 1.2f),
            new Prop(-4, 5, 1.2f, 1.2f),  new Prop(4, 5, 1.2f, 1.2f),
        });
        var combatD = BuildRoom("Room_Combat_Arena", 13, 2, 5, 3, enemy, false, new[]
        {
            new Prop(-7, 3, 2f, 4f), new Prop(7, 3, 2f, 4f),
        });

        var boss = BuildRoom("Room_Boss", 15, 0, 6, 3, enemy, false, new[]
        {
            new Prop(-6, 6, 2f, 2f), new Prop(6, 6, 2f, 2f), new Prop(0, 0, 3f, 1f, 1f),
        });

        // Room pool (combat rooms only)
        string poolPath = $"{Root}/CombatRoomPool.asset";
        var pool = AssetDatabase.LoadAssetAtPath<RoomPool>(poolPath);
        if (pool == null)
        {
            pool = ScriptableObject.CreateInstance<RoomPool>();
            AssetDatabase.CreateAsset(pool, poolPath);
        }
        pool.rooms.Clear();
        pool.rooms.Add(new RoomPool.Entry { prefab = combatA, weight = 1f, minDepth = 1, maxDepth = 99 });
        pool.rooms.Add(new RoomPool.Entry { prefab = combatB, weight = 1f, minDepth = 1, maxDepth = 99 });
        pool.rooms.Add(new RoomPool.Entry { prefab = combatC, weight = 1f, minDepth = 1, maxDepth = 99 });
        // Example: the arena is harder, so it only shows up from room 3 onward.
        pool.rooms.Add(new RoomPool.Entry { prefab = combatD, weight = 1f, minDepth = 3, maxDepth = 99 });
        EditorUtility.SetDirty(pool);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"MapGenSetupTool: demo rooms created in {Root} (start: {start.name}, boss: {boss.name}).");
        EditorGUIUtility.PingObject(pool);
    }

    // ------------------------------------------------------------------ Step 2

    [MenuItem("Cyberlite/Map Generation/2. Add Map Generator To Open Scene", priority = 2)]
    public static void SetupOpenScene()
    {
        var start = AssetDatabase.LoadAssetAtPath<Room>($"{Root}/Room_Start.prefab");
        var boss  = AssetDatabase.LoadAssetAtPath<Room>($"{Root}/Room_Boss.prefab");
        var pool  = AssetDatabase.LoadAssetAtPath<RoomPool>($"{Root}/CombatRoomPool.asset");
        if (start == null || boss == null || pool == null)
        {
            CreateDemoRooms();
            start = AssetDatabase.LoadAssetAtPath<Room>($"{Root}/Room_Start.prefab");
            boss  = AssetDatabase.LoadAssetAtPath<Room>($"{Root}/Room_Boss.prefab");
            pool  = AssetDatabase.LoadAssetAtPath<RoomPool>($"{Root}/CombatRoomPool.asset");
        }

        var report = new StringBuilder();
        var warnings = new StringBuilder();

        // MapGenerator
        var gen = Object.FindAnyObjectByType<MapGenerator>(FindObjectsInactive.Include);
        if (gen == null)
        {
            var go = new GameObject("MapGenerator");
            Undo.RegisterCreatedObjectUndo(go, "Create MapGenerator");
            gen = go.AddComponent<MapGenerator>();
            report.AppendLine("• Created 'MapGenerator' object.");
        }
        else report.AppendLine("• Updated existing MapGenerator.");

        var so = new SerializedObject(gen);
        so.FindProperty("startRoomPrefab").objectReferenceValue = start;
        so.FindProperty("combatPool").objectReferenceValue = pool;
        so.FindProperty("bossRoomPrefab").objectReferenceValue = boss;
        so.FindProperty("roomOrigin").vector3Value = DemoRoomOrigin;
        so.ApplyModifiedProperties();

        // GameMaster: rooms now provide their own spawners / doors
        var gm = Object.FindAnyObjectByType<GameMaster>(FindObjectsInactive.Include);
        if (gm == null)
        {
            var go = new GameObject("GameMaster");
            Undo.RegisterCreatedObjectUndo(go, "Create GameMaster");
            gm = go.AddComponent<GameMaster>();
            report.AppendLine("• Created 'GameMaster' object.");
            warnings.AppendLine("• The new GameMaster has no Level Up Screen. Levelling up sets Time.timeScale = 0, " +
                                "so the game will look frozen. Use a scene that already has the UI (e.g. a copy of MAPDEMO 1).");
        }
        else
        {
            Undo.RecordObject(gm, "Clear GameMaster lists");
            gm.enemySpawners.Clear();
            gm.spawnTriggers.Clear();
            gm.Doors.Clear();
            EditorUtility.SetDirty(gm);
            report.AppendLine("• Cleared GameMaster's Enemy Spawners / Spawn Triggers / Doors lists.");
        }

        // Player checks
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
            warnings.AppendLine("• No active object tagged 'Player' in the scene. Drag in Assets/Objects/Prefabs/Player Prefab/Player.prefab.");
        else if (player.name != "Player")
            warnings.AppendLine($"• The player object is called '{player.name}'. EnemyAI looks it up with GameObject.Find(\"Player\"), so rename it to 'Player'.");

        // Old rooms placed by hand
        int roomsInScene = Object.FindObjectsByType<Room>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
        if (roomsInScene > 0)
            warnings.AppendLine($"• {roomsInScene} Room object(s) are already placed in the scene. Delete them; the generator spawns rooms itself.");

        report.AppendLine($"• Rooms spawn at {DemoRoomOrigin} so they don't overlap anything already in the scene.");

        EditorSceneManager.MarkSceneDirty(gen.gameObject.scene);
        Selection.activeGameObject = gen.gameObject;

        string msg = report.ToString();
        if (warnings.Length > 0) msg += "\nCheck these:\n" + warnings;
        msg += "\nSave the scene (Ctrl+S) and press Play.";
        Debug.Log("MapGenSetupTool:\n" + msg);
        EditorUtility.DisplayDialog("Map Generator set up", msg, "OK");
    }

    // ------------------------------------------------------------------ Room building

    private static Room BuildRoom(string name, float half, int exits, int spawnPoints, int perSpawn,
                                  GameObject enemy, bool startsCleared, Prop[] props)
    {
        half *= RoomScale;

        var rootGo = new GameObject(name);
        var root = rootGo.transform;
        var room = rootGo.AddComponent<Room>();
        room.startsCleared = startsCleared;

        // Floor + walls (floor top at y = 0)
        Cube(root, "Floor", new Vector3(0, -0.25f, 0), new Vector3(half * 2, 0.5f, half * 2), floorMat);
        Cube(root, "Wall_South", new Vector3(0, WallH / 2, -half), new Vector3(half * 2 + WallT, WallH, WallT), wallMat);
        Cube(root, "Wall_East",  new Vector3(half, WallH / 2, 0),  new Vector3(WallT, WallH, half * 2), wallMat);
        Cube(root, "Wall_West",  new Vector3(-half, WallH / 2, 0), new Vector3(WallT, WallH, half * 2), wallMat);

        // North wall with a gap per exit
        var doorXs = new List<float>();
        float spacing = half * 1.2f / Mathf.Max(1, exits);
        for (int i = 0; i < exits; i++) doorXs.Add(-half * 0.6f + spacing * (i + 0.5f));

        float cursor = -half - WallT / 2;
        int seg = 0;
        foreach (float x in doorXs)
        {
            AddWallSegment(root, ref seg, cursor, x - DoorW / 2, half);
            cursor = x + DoorW / 2;
        }
        AddWallSegment(root, ref seg, cursor, half + WallT / 2, half);

        // Props
        var propsParent = new GameObject("Props").transform;
        propsParent.SetParent(root, false);
        for (int i = 0; i < props.Length; i++)
        {
            // Spread props out with the room and make their footprint bigger (height unchanged)
            var pos = new Vector3(props[i].pos.x * RoomScale, props[i].pos.y, props[i].pos.z * RoomScale);
            var size = new Vector3(props[i].scale.x * RoomScale, props[i].scale.y, props[i].scale.z * RoomScale);
            Cube(propsParent, $"Prop_{i}", pos, size, propMat);
        }

        // Player spawn (south side, facing the exits)
        var spawn = new GameObject("PlayerSpawn").transform;
        spawn.SetParent(root, false);
        spawn.localPosition = new Vector3(0, PlayerSpawnHeight, -half + 2.5f);
        room.playerSpawn = spawn;

        // Exit doors
        for (int i = 0; i < doorXs.Count; i++)
        {
            var doorGo = new GameObject($"Exit_{i}");
            doorGo.transform.SetParent(root, false);
            doorGo.transform.localPosition = new Vector3(doorXs[i], WallH / 2, half);

            var trigger = doorGo.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(DoorW, WallH, 2f);

            var door = doorGo.AddComponent<RoomDoor>();

            var barrier = Cube(doorGo.transform, "Barrier", Vector3.zero, new Vector3(DoorW, WallH, WallT), barrierMat);

            var open = Cube(doorGo.transform, "OpenVisual", new Vector3(0, -WallH / 2 + 0.03f, -0.5f),
                            new Vector3(DoorW, 0.06f, 1.5f), openMat);
            Object.DestroyImmediate(open.GetComponent<Collider>());
            open.SetActive(false);

            var dso = new SerializedObject(door);
            dso.FindProperty("barrier").objectReferenceValue = barrier;
            dso.FindProperty("openVisual").objectReferenceValue = open;
            dso.ApplyModifiedPropertiesWithoutUndo();

            room.exits.Add(door);
        }

        // Enemies: SpawnTrigger (player walks in) -> EnemySpawner (inactive until triggered)
        if (spawnPoints > 0)
        {
            var spawnerGo = new GameObject("EnemySpawner");
            spawnerGo.transform.SetParent(root, false);
            var spawner = spawnerGo.AddComponent<EnemySpawner>();
            spawner.enemyEntity = enemy;
            spawner.enemyPerSpawn = perSpawn;
            spawner.spawnPoints = new Transform[spawnPoints];
            for (int i = 0; i < spawnPoints; i++)
            {
                float t = spawnPoints == 1 ? 0.5f : i / (float)(spawnPoints - 1);
                var p = new GameObject($"SpawnPoint_{i}").transform;
                p.SetParent(spawnerGo.transform, false);
                p.localPosition = new Vector3(Mathf.Lerp(-half + 2.5f, half - 2.5f, t), 0.1f,
                                              half * 0.55f + (i % 2 == 0 ? 0f : -2f));
                spawner.spawnPoints[i] = p;
            }
            spawnerGo.SetActive(false);

            var trigGo = new GameObject("SpawnTrigger");
            trigGo.transform.SetParent(root, false);
            trigGo.transform.localPosition = new Vector3(0, WallH / 2, -half + 6f);
            var tc = trigGo.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.size = new Vector3(half * 2 - 1f, WallH, 2f);
            var ts = trigGo.AddComponent<TriggerSpawner>();
            ts.spawner = spawner;
        }

        // NavMesh baked into the prefab so enemies can walk in spawned rooms
        var surface = rootGo.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
        surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.RenderMeshes;
        surface.BuildNavMesh();

        string navPath = $"{Root}/NavMesh/{name}_NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        if (surface.navMeshData != null)
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        else
            Debug.LogWarning($"MapGenSetupTool: NavMesh bake failed for {name}.");

        // Save prefab
        string prefabPath = $"{Root}/{name}.prefab";
        var prefab = PrefabUtility.SaveAsPrefabAsset(rootGo, prefabPath);
        Object.DestroyImmediate(rootGo);
        return prefab.GetComponent<Room>();
    }

    private static void AddWallSegment(Transform root, ref int index, float fromX, float toX, float half)
    {
        float w = toX - fromX;
        if (w <= 0.01f) return;
        Cube(root, $"Wall_North_{index++}", new Vector3((fromX + toX) / 2, WallH / 2, half),
             new Vector3(w, WallH, WallT), wallMat);
    }

    private static GameObject Cube(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // ------------------------------------------------------------------ Assets

    private static Material GetMaterial(string name, Color color, bool emissive = false)
    {
        string path = $"{Root}/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2f);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{child}"))
            AssetDatabase.CreateFolder(parent, child);
    }
}
