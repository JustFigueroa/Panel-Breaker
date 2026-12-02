// Place this file inside Assets/Editor. Open Tools > Panel Breaker > Build Level 01.
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class PanelBreakerLevelBuilder : EditorWindow
{
    private GameObject alienPrefab;
    private GameObject breakEffect;
    private Sprite square;
    private Transform walls, panels, platforms, enemies;
    private const string Folder = "Assets/PanelBreakerGenerated";
    private const float Thickness = 0.30f;
    private readonly Color solid = new Color(0.12f, 0.12f, 0.12f);
    private readonly Color green = new Color(0.23f, 0.68f, 0.28f);

    [MenuItem("Tools/Panel Breaker/Build Level 01")]
    private static void Open() => GetWindow<PanelBreakerLevelBuilder>("Build Level 01");

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Panel Breaker — Level 01", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Creates a graybox prefab and places one instance in the current scene. Existing objects are not removed. Assign an alien prefab to populate all 17 positions, or leave empty to create markers.", MessageType.Info);
        alienPrefab = (GameObject)EditorGUILayout.ObjectField("Alien Prefab", alienPrefab, typeof(GameObject), false);
        breakEffect = (GameObject)EditorGUILayout.ObjectField("Panel Break FX", breakEffect, typeof(GameObject), false);
        if (GUILayout.Button("Generate Level Prefab")) Build();
    }

    private void Build()
    {
        // Do not change project tags silently. These match the existing controller.
        foreach (string tag in new[] { "Ground", "Wall", "BreakableFloor", "BreakableWall" })
        {
            if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, tag) < 0)
            {
                EditorUtility.DisplayDialog("Missing tag", "Create the tag '" + tag + "' in Project Settings > Tags and Layers, then try again.", "OK");
                return;
            }
        }
        if (alienPrefab != null && alienPrefab.GetComponentInChildren<EnemyControl>(true) == null)
        {
            EditorUtility.DisplayDialog("Alien prefab", "Assign a prefab that contains EnemyControl.", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "PanelBreakerGenerated");
        square = GetSquare();
        alienNumber = 0;
        GameObject root = new GameObject("Level01_Graybox");
        walls = Group(root.transform, "Solid Boundaries");
        panels = Group(root.transform, "Breakable Panels");
        platforms = Group(root.transform, "Platforms");
        enemies = Group(root.transform, alienPrefab == null ? "Alien Spawn Markers" : "Aliens");

        // Page coordinates: x = 0..32, y = 0..32. Start is top left.
        // Each shared boundary is built once, with real openings for breakable panels.
        H(0,32,32); H(0,32,0); V(0,0,32); V(32,0,32);
        // Top row: ready room [0,8], blitz [8,32], floor y=25.
        V(8,25,28,true,true); V(8,28,32);
        H(0,26,25); H(26,30,25,true); H(30,32,25);
        // Middle row: decoy [0,8], zigzag [8,20], drop [20,32].
        V(8,15,19); V(8,19,22,true); V(8,22,25);
        V(20,15,18,true); V(20,18,25);
        H(0,12,15); H(12,16,15,true); H(16,32,15);
        // Third row: ambush [0,22], break [22,32].
        V(22,7,10,true); V(22,10,15);
        H(0,27,7); H(27,31,7,true); H(31,32,7);
        // Bottom row: dead end [0,8], finale [8,32].
        V(8,0,3,true); V(8,3,7);

        // Traversal platforms. The drop shaft alternates platforms with wide openings.
        P(20.5f,25,22); P(26,31.8f,19);
        // Zigzag room: alternates horizontal ledges and a reachable exit floor.
        P(8.2f,14,22); P(15.5f,19.8f,19); P(8.2f,11,17);
        // Ambush: upper ledges and an open floor lane for chained attacks.
        P(2,7,12); P(16,20,11);
        // Break room: alternating internal destructible walls.
        V(25,7,12,true); V(28,10,15,true);
        // Decoys: short obstacles, but no permanent traps or required enemies.
        P(0.2f,4,20); V(3.8f,15,18,true); V(4,0,4,true);
        // Finale: multiple attack heights, with a continuous ground lane.
        P(10,16,3); P(20,26,4.5f);

        Marker(root.transform, "PlayerStart", 3, 26);
        // 3 blitz, 3 drop, 3 zigzag, 3 ambush, 1 break, 4 finale.
        Spawn(12,25); Spawn(15,25); Spawn(18,25);
        Spawn(23,22); Spawn(29,19); Spawn(24,15);
        Spawn(11,22); Spawn(17,19); Spawn(18,15);
        Spawn(4,12); Spawn(18,11); Spawn(11,7);
        Spawn(30,7);
        Spawn(12,3); Spawn(23,4.5f); Spawn(16,0); Spawn(29,0);

        // Unique path avoids overwriting an earlier version.
        string path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/Level01_Graybox.prefab");
        GameObject asset = PrefabUtility.SaveAsPrefabAssetAndConnect(root, path, InteractionMode.UserAction);
        Undo.RegisterCreatedObjectUndo(root, "Generate Panel Breaker Level");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        if (asset != null) EditorGUIUtility.PingObject(asset);
        Debug.Log("Level generated: " + path + ". Move your existing Player to PlayerStart; keep one LevelManager and HUD in the scene.");
    }

    private Sprite GetSquare()
    {
        const string path = Folder + "/GrayboxSquare.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
        {
            var texture = new Texture2D(16,16,TextureFormat.RGBA32,false);
            var pixels = new Color[256];
            for (int i=0;i<pixels.Length;i++) pixels[i]=Color.white;
            texture.SetPixels(pixels); texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private Transform Group(Transform parent, string name)
    {
        var go = new GameObject(name); go.transform.SetParent(parent,false); return go.transform;
    }
    private void H(float a,float b,float y,bool breakable=false) => Block(new Vector2((a+b)/2,y), new Vector2(b-a,Thickness), true,breakable,false,false);
    private void V(float x,float a,float b,bool breakable=false,bool start=false) => Block(new Vector2(x,(a+b)/2),new Vector2(Thickness,b-a),false,breakable,start,false);
    private void P(float a,float b,float y) => Block(new Vector2((a+b)/2,y),new Vector2(b-a,Thickness),true,false,false,true);

    private void Block(Vector2 position, Vector2 size, bool horizontal, bool breakable, bool start, bool platform)
    {
        string tag = horizontal ? (breakable ? "BreakableFloor" : "Ground") : (breakable ? "BreakableWall" : "Wall");
        GameObject go = new GameObject(start ? "StartingPanel" : tag);
        go.transform.SetParent(breakable ? panels : platform ? platforms : walls,false);
        go.transform.localPosition = position;
        go.tag = tag;
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = square;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
        renderer.color = breakable ? green : solid;
        BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
        collider.size = size;
        collider.isTrigger = false;
        if (breakable)
        {
            BreakableWall script = go.AddComponent<BreakableWall>();
            script.breakOnDash = true;
            script.breakOnAttack = false;
            script.startsLevel = start;
            script.breakEffect = breakEffect;
        }
    }
    private void Marker(Transform parent,string name,float x,float y)
    {
        var go = new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition = new Vector3(x,y,0);
    }
    private int alienNumber;
    private void Spawn(float x,float floorY)
    {
        alienNumber++;
        if (alienPrefab == null) { Marker(enemies,"AlienSpawn_"+alienNumber,x,floorY+1); return; }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(alienPrefab,enemies);
        go.name = "Alien_"+alienNumber;
        go.transform.localPosition = new Vector3(x,floorY+1,0);
        // Align the bottom of the prefab's solid body to the platform surface.
        float bottom = float.PositiveInfinity;
        foreach (var c in go.GetComponentsInChildren<Collider2D>())
            if (!c.isTrigger && c.enabled) bottom = Mathf.Min(bottom,c.bounds.min.y);
        if (!float.IsInfinity(bottom)) go.transform.position += Vector3.up*(floorY + Thickness/2 + 0.03f - bottom);
    }
}
