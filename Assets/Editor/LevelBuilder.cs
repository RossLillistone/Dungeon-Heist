using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Turns the text files in Assets/Levels into finished level scenes.
// Edit a map, then run Dungeon Heist > Rebuild All Levels from the top menu.
//
//   #  wall       t  wall with a torch    o  pillar    c  crate
//   .  floor      ~  rubble               K  key       D  locked door
//   P  player     E  exit                 T  treasure
//
// Each "guard:" line is his route as column,row pairs (0,0 is the top left),
// then his settings. This only runs in the editor and isn't part of the game.
public static class LevelBuilder
{
    private const float CellSize = 2f;
    private const int NotWalkable = 1; // Unity's built-in NavMesh area

    private class LevelFile
    {
        public readonly Dictionary<string, string> Settings = new Dictionary<string, string>();
        public readonly List<string> Guards = new List<string>();
        public readonly List<string> Rows = new List<string>();

        public char At(int column, int row)
        {
            if (row < 0 || row >= Rows.Count || column < 0 || column >= Rows[row].Length) return ' ';
            return Rows[row][column];
        }

        public bool IsWall(int column, int row) => At(column, row) == '#' || At(column, row) == 't';
        public bool IsOpen(int column, int row) => At(column, row) != ' ' && !IsWall(column, row);
    }

    [MenuItem("Dungeon Heist/Rebuild All Levels")]
    private static void RebuildFromMenu()
    {
        const string warning = "This replaces the five level scenes, including any changes made to them by hand.";
        if (EditorUtility.DisplayDialog("Rebuild all levels?", warning, "Rebuild", "Cancel")) BuildAll();
    }

    public static void BuildAll()
    {
        for (int level = 1; level <= LevelProgress.LevelCount; level++) Build(level);
    }

    public static void Build(int level)
    {
        string sceneName = LevelProgress.SceneName(level);
        LevelFile file = Read(sceneName);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Random.InitState(level); // the same "random" tiles every time it's rebuilt

        Transform pickups = new GameObject("Pickups").transform;
        GameObject player = null;
        NavMeshSurface surface = BuildRoom(file, sceneName);

        for (int row = 0; row < file.Rows.Count; row++)
        {
            for (int column = 0; column < file.Rows[row].Length; column++)
            {
                Vector3 position = CellPosition(column, row);
                switch (file.At(column, row))
                {
                    case 'P': player = Place("Player", position + Vector3.up, null); break;
                    case 'E': Place("Exit", position, pickups); break;
                    case 'T': Place("Treasure" + level, position, pickups); break;
                    case 'K': Place("Key", position, pickups); break;
                    case 'D':
                        // Turn the door if the walls are above and below it.
                        GameObject door = Place("LockedDoor", position, pickups);
                        if (file.IsWall(column, row - 1)) door.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                        break;
                }
            }
        }

        BuildGuards(file);

        SetUpLighting();
        GameObject camera = Place("LevelCamera", Vector3.zero, null);
        Set(camera.GetComponent<CameraFollow>(), "target", player.transform);
        camera.transform.position = player.transform.position + new Vector3(0f, 13f, -6f);

        GameObject hud = Place("HUD", Vector3.zero, null);
        SetText(hud.GetComponent<GameManager>(), file.Settings["name"], file.Settings["hint"]);

        SaveWithNavMesh(scene, sceneName, surface);
    }

    // Floors, walls and scenery. The main menu uses this for its backdrop too.
    private static NavMeshSurface BuildRoom(LevelFile file, string materialName)
    {
        Transform room = new GameObject("Room").transform;
        Transform floors = Group("Floors", room);
        Transform walls = Group("Walls", room);
        Transform scenery = Group("Scenery", null);

        int height = file.Rows.Count;
        int width = 0;
        foreach (string line in file.Rows) width = Mathf.Max(width, line.Length);

        // One big invisible floor is smoother to walk on than hundreds of small ones.
        BoxCollider ground = floors.gameObject.AddComponent<BoxCollider>();
        ground.size = new Vector3(width * CellSize, 1f, height * CellSize);
        ground.center = new Vector3((width - 1) * CellSize / 2f, -0.5f, -(height - 1) * CellSize / 2f);

        // Guards shouldn't try to walk along the tops of walls and crates.
        NavMeshModifier modifier = walls.gameObject.AddComponent<NavMeshModifier>();
        modifier.overrideArea = true;
        modifier.area = NotWalkable;

        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                char cell = file.At(column, row);
                if (cell == ' ') continue;

                Vector3 position = CellPosition(column, row);
                float quarterTurn = Random.Range(0, 4) * 90f;

                if (file.IsWall(column, row))
                {
                    Place("Wall" + Random.Range(1, 4), position, walls, quarterTurn);
                    if (cell == 't') PlaceTorch(file, column, row, scenery);
                    continue;
                }

                Place("Floor" + Random.Range(1, 5), position, floors, quarterTurn);
                if (cell == 'o') Place("Pillar", position, walls);
                if (cell == 'c') Place("Crate", position, walls, Random.Range(0, 4) * 90f);
                if (cell == '~') Place("Rubble", position, scenery, quarterTurn);
            }
        }

        ApplyColours(file, room, materialName);

        NavMeshSurface surface = room.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        return surface;
    }

    private static void PlaceTorch(LevelFile file, int column, int row, Transform parent)
    {
        // Face into whichever neighbouring cell is open. Rows count downwards,
        // so the next row is towards negative Z.
        Vector2Int[] sides = { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, -1) };
        foreach (Vector2Int side in sides)
        {
            if (!file.IsOpen(column + side.x, row + side.y)) continue;
            Vector3 outwards = new Vector3(side.x, 0f, -side.y);
            GameObject torch = Place("Torch", CellPosition(column, row) + outwards * (CellSize / 2f), parent);
            torch.transform.rotation = Quaternion.LookRotation(outwards);
            return;
        }
    }

    private static void BuildGuards(LevelFile file)
    {
        Transform routes = new GameObject("Routes").transform;

        for (int i = 0; i < file.Guards.Count; i++)
        {
            string[] parts = file.Guards[i].Split('|');
            string[] cells = parts[0].Trim().Split(' ');
            Transform route = Group("Route_" + (i + 1), routes);
            Transform[] points = new Transform[cells.Length];

            for (int p = 0; p < cells.Length; p++)
            {
                string[] pair = cells[p].Split(',');
                points[p] = Group("Point_" + (char)('A' + p), route);
                points[p].position = CellPosition(int.Parse(pair[0]), int.Parse(pair[1]));
            }

            GameObject guard = Place("Guard", points[0].position + Vector3.up, null);
            guard.name = "Guard_" + (i + 1);
            guard.transform.rotation = Quaternion.LookRotation(points[1].position - points[0].position);

            SerializedObject brain = new SerializedObject(guard.GetComponent<GuardBrain>());
            SerializedObject vision = new SerializedObject(guard.GetComponent<GuardVision>());

            SerializedProperty list = brain.FindProperty("waypoints");
            list.arraySize = points.Length;
            for (int p = 0; p < points.Length; p++) list.GetArrayElementAtIndex(p).objectReferenceValue = points[p];

            string[] words = parts[1].Trim().Split(' ');
            for (int w = 0; w + 1 < words.Length; w += 2)
            {
                float value = float.Parse(words[w + 1], CultureInfo.InvariantCulture);
                switch (words[w])
                {
                    case "patrol": brain.FindProperty("patrolSpeed").floatValue = value; break;
                    case "chase": brain.FindProperty("chaseSpeed").floatValue = value; break;
                    case "spot": brain.FindProperty("spotTime").floatValue = value; break;
                    case "view": vision.FindProperty("viewDistance").floatValue = value; break;
                    case "angle": vision.FindProperty("viewAngle").floatValue = value; break;
                }
            }

            brain.ApplyModifiedPropertiesWithoutUndo();
            vision.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // Gives each level its own stone colours, by swapping in tinted copies of
    // the shared materials.
    private static void ApplyColours(LevelFile file, Transform room, string name)
    {
        ColorUtility.TryParseHtmlString("#" + file.Settings["stone"], out Color stone);
        ColorUtility.TryParseHtmlString("#" + file.Settings["floor"], out Color floor);

        Dictionary<string, Material> swaps = new Dictionary<string, Material>
        {
            ["Stone"] = Tinted("Stone", name, stone),
            ["StoneDark"] = Tinted("StoneDark", name, stone * 0.7f),
            ["Floor"] = Tinted("Floor", name, floor),
            ["FloorDark"] = Tinted("FloorDark", name, floor * 0.84f),
        };

        foreach (Renderer renderer in room.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
                if (swaps.TryGetValue(materials[i].name, out Material swap)) materials[i] = swap;
            renderer.sharedMaterials = materials;
        }
    }

    private static Material Tinted(string source, string level, Color colour)
    {
        string path = $"Assets/Materials/Levels/{level}_{source}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Directory.CreateDirectory("Assets/Materials/Levels");
            material = new Material(AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/Models/{source}.mat"));
            AssetDatabase.CreateAsset(material, path);
        }
        colour.a = 1f;
        material.color = colour;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void SetUpLighting()
    {
        Place("LevelLighting", Vector3.zero, null);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.40f, 0.42f, 0.52f);
        RenderSettings.ambientEquatorColor = new Color(0.30f, 0.28f, 0.32f);
        RenderSettings.ambientGroundColor = new Color(0.18f, 0.14f, 0.13f);
    }

    // The menu's backdrop: a small hall with guards on patrol.
    public static Scene BuildMenuBackdrop()
    {
        LevelFile file = Read("Menu");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Random.InitState(0);
        NavMeshSurface surface = BuildRoom(file, "Menu");
        BuildGuards(file);
        SetUpLighting();
        SaveWithNavMesh(scene, "MainMenu", surface);
        return scene;
    }

    private static void SaveWithNavMesh(Scene scene, string name, NavMeshSurface surface)
    {
        surface.BuildNavMesh();
        Directory.CreateDirectory("Assets/Scenes/" + name);
        AssetDatabase.Refresh();
        string path = $"Assets/Scenes/{name}/NavMesh.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(surface.navMeshData, path);
        EditorSceneManager.SaveScene(scene, $"Assets/Scenes/{name}.unity");
        AssetDatabase.SaveAssets();
    }

    private static LevelFile Read(string name)
    {
        LevelFile file = new LevelFile();
        bool inMap = false;
        foreach (string raw in File.ReadAllLines($"Assets/Levels/{name}.txt"))
        {
            string line = raw.TrimEnd();
            if (inMap)
            {
                if (line.Length > 0) file.Rows.Add(line);
                continue;
            }

            int colon = line.IndexOf(':');
            if (colon < 0) continue;
            string key = line.Substring(0, colon);
            string value = line.Substring(colon + 1).Trim();

            if (key == "map") inMap = true;
            else if (key == "guard") file.Guards.Add(value);
            else file.Settings[key] = value;
        }
        return file;
    }

    private static Vector3 CellPosition(int column, int row) => new Vector3(column * CellSize, 0f, -row * CellSize);

    private static Transform Group(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent);
        return group;
    }

    private static GameObject Place(string prefab, Vector3 position, Transform parent, float turn = 0f)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefab}.prefab");
        GameObject placed = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        placed.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f) * asset.transform.rotation);
        return placed;
    }

    // Fills in a private [SerializeField] from the editor.
    private static void Set(Object target, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetText(GameManager manager, string title, string hint)
    {
        SerializedObject serialized = new SerializedObject(manager);
        serialized.FindProperty("levelName").stringValue = title;
        serialized.FindProperty("levelHint").stringValue = hint;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
