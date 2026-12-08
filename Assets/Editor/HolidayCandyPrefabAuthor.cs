using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Newtonsoft.Json.Linq;
using Object = UnityEngine.Object;

public static class HolidayCandyPrefabAuthor
{
    public const string Source = "Assets/Game/Art/ThirdParty/HolidayCandyLibrary";
    public const string Destination = "Assets/Game/Prefabs/Environment/HolidayCandy";
    public const string CatalogScene = Destination + "/Holiday Candy Catalog.unity";
    const string Report = "Temp/HolidayCandyCollection/PrefabValidation.json";
    static readonly string[] Categories =
    {
        "Christmas Trees", "Gifts", "Lights and Wreaths", "Candy and Desserts",
        "Tableware and Drinks", "Gingerbread Houses", "Snow and Characters",
        "Toy Trains", "Winter Furniture", "Cabin Modules"
    };

    [Serializable] public sealed class Entry { public string pack, name, model; }
    [Serializable] public sealed class Manifest { public Entry[] models; }
    [Serializable] sealed class Result
    {
        public int models, prefabs, displaySets, missingMeshes, missingMaterials, missingTextures, errorShaders, missingColliders;
        public string[] warnings;
    }

    [MenuItem("Tools/Second Island/Decoration Library/Build Holiday and Candy Prefabs")]
    public static void Build()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before building decoration prefabs.");
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Source + "/Manifest.json"));
        if (manifest?.models == null || manifest.models.Length == 0) throw new InvalidOperationException("The model manifest is empty.");
        var catalog = new List<(Entry entry, string category, string path)>();
        Directory.CreateDirectory(Destination);
        foreach (string category in Categories) Directory.CreateDirectory(Destination + "/" + category);
        Directory.CreateDirectory(Destination + "/Display Sets");
        AssetDatabase.Refresh();

        try
        {
            for (int i = 0; i < manifest.models.Length; i++)
            {
                var entry = manifest.models[i];
                EditorUtility.DisplayProgressBar("Holiday and Candy Decoration Library", entry.name, (float)i / manifest.models.Length);
                string category = Category(entry);
                string path = PrefabPath(entry, category);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(entry.model);
                if (!asset) throw new InvalidOperationException("Model not imported: " + entry.model);
                var root = new GameObject(FriendlyName(entry.name));
                try
                {
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
                    model.name = "Model";
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    model.transform.localScale = Vector3.one;
                    var bounds = BoundsOf(root);
                    // Cabin segments and tracks retain their creator's modular snapping pivot.
                    bool modular = category == "Cabin Modules" || entry.name.StartsWith("tracks_", StringComparison.Ordinal) ||
                        entry.name.StartsWith("trainset-rail-", StringComparison.Ordinal);
                    if (!modular) model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

                    foreach (var mesh in model.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!mesh.sharedMesh || mesh.GetComponent<Collider>()) continue;
                        mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
                    }
                    foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        if (!skin.sharedMesh || skin.GetComponent<Collider>()) continue;
                        var collider = skin.gameObject.AddComponent<BoxCollider>();
                        collider.center = skin.localBounds.center;
                        collider.size = skin.localBounds.size;
                    }
                    if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                        throw new InvalidOperationException("Could not save " + path);
                    catalog.Add((entry, category, path));
                }
                finally { Object.DestroyImmediate(root); }
            }
            var sets = BuildDisplaySets();
            AssetDatabase.SaveAssets();
            var result = Validate(catalog.Select(x => x.path).Concat(sets).ToArray(), AtlasMaterials(manifest));
            result.models = manifest.models.Length;
            result.prefabs = catalog.Count;
            result.displaySets = sets.Length;
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, JsonUtility.ToJson(result, true));
            if (result.missingMeshes + result.missingMaterials + result.missingTextures + result.errorShaders + result.missingColliders > 0)
                throw new InvalidOperationException("Decoration validation found an invalid asset. See " + Report);
            CreateCatalogScene(catalog, sets);
            WriteCatalog(catalog, sets);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Holiday and Candy Library saved: {catalog.Count} model prefabs and {sets.Length} display sets.");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    static string FriendlyName(string name)
    {
        return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Replace('-', ' ').Replace('_', ' '));
    }

    static string Category(Entry e)
    {
        string name = e.name;
        if (e.pack == "KenneySweets")
            return name.StartsWith("plate", StringComparison.Ordinal) || name.StartsWith("cup-", StringComparison.Ordinal) || name == "cup"
                ? "Tableware and Drinks" : "Candy and Desserts";
        if (name.StartsWith("cabin-", StringComparison.Ordinal) || name.StartsWith("floor-", StringComparison.Ordinal)) return "Cabin Modules";
        if (name.StartsWith("present", StringComparison.Ordinal)) return "Gifts";
        if (name.StartsWith("tree", StringComparison.Ordinal) || name.StartsWith("christmas_tree", StringComparison.Ordinal)) return "Christmas Trees";
        if (name.StartsWith("gingerbread_house", StringComparison.Ordinal)) return "Gingerbread Houses";
        if (name.StartsWith("train", StringComparison.Ordinal) || name.StartsWith("tracks_", StringComparison.Ordinal)) return "Toy Trains";
        if (name.StartsWith("candy", StringComparison.Ordinal) || name == "cookie" || name.StartsWith("ginger", StringComparison.Ordinal)) return "Candy and Desserts";
        if (name.StartsWith("plate", StringComparison.Ordinal) || name.StartsWith("hot_chocolate", StringComparison.Ordinal) || name == "milk") return "Tableware and Drinks";
        if (name.StartsWith("snow", StringComparison.Ordinal) || name.StartsWith("sled", StringComparison.Ordinal) ||
            name.StartsWith("rocks", StringComparison.Ordinal) || name == "reindeer" || name == "nutcracker") return "Snow and Characters";
        if (name.StartsWith("carpet", StringComparison.Ordinal) || name.StartsWith("chair", StringComparison.Ordinal) ||
            name.StartsWith("footstool", StringComparison.Ordinal) || name.StartsWith("bench", StringComparison.Ordinal) || name == "stool")
            return "Winter Furniture";
        return "Lights and Wreaths";
    }

    static string Prefix(Entry e) => e.pack == "KayKitHoliday" ? "KayKit" : "Kenney";
    static string PrefabPath(Entry entry, string category) => Destination + "/" + category + "/" + Prefix(entry) + " - " + FriendlyName(entry.name) + ".prefab";

    public static Bounds BoundsOf(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("No visible geometry in " + root.name);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        if (bounds.size.sqrMagnitude < .000001f || !float.IsFinite(bounds.size.sqrMagnitude))
            throw new InvalidOperationException("Invalid mesh bounds in " + root.name);
        return bounds;
    }

    static string[] BuildDisplaySets()
    {
        var results = new List<string>();
        void Set(string name, Action<Transform> build)
        {
            var root = new GameObject(name);
            try
            {
                build(root.transform);
                string path = Destination + "/Display Sets/" + name + ".prefab";
                if (!PrefabUtility.SaveAsPrefabAsset(root, path)) throw new InvalidOperationException("Could not save " + path);
                results.Add(path);
            }
            finally { Object.DestroyImmediate(root); }
        }
        Transform Prop(Transform parent, string category, string name, Vector3 position, float scale = 1f, float yaw = 0)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Destination + "/" + category + "/" + name + ".prefab");
            if (!prefab) throw new InvalidOperationException("Display set source missing: " + name);
            var prop = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
            prop.localPosition = position;
            prop.localRotation = Quaternion.Euler(0, yaw, 0);
            prop.localScale = Vector3.one * scale;
            return prop;
        }
        Set("Christmas Gift Corner", root =>
        {
            Prop(root, "Christmas Trees", "KayKit - Christmas Tree Decorated", Vector3.zero);
            Prop(root, "Gifts", "KayKit - Present A Red", new Vector3(-1.12f, 0, -.98f), 1f, -18);
            Prop(root, "Gifts", "KayKit - Present B Green", new Vector3(-.38f, 0, -1.45f), .9f, 19);
            Prop(root, "Gifts", "KayKit - Present C White", new Vector3(.52f, 0, -1.22f), .85f, -5);
            Prop(root, "Gifts", "KayKit - Present Sphere A Yellow", new Vector3(1.25f, 0, -.67f), .8f);
        });
        Set("Snowman Welcome", root =>
        {
            Prop(root, "Snow and Characters", "Kenney - Snowman Hat", Vector3.zero, 1.8f, 198);
            Prop(root, "Snow and Characters", "Kenney - Sled", new Vector3(1.2f, 0, .2f), 1.15f, 30);
            Prop(root, "Candy and Desserts", "Kenney - Candy Cane Red", new Vector3(-.95f, 0, .2f), 1.5f, 15);
            Prop(root, "Snow and Characters", "KayKit - Snowball Pile", new Vector3(.9f, 0, -.7f), .75f);
        });
        Set("Gingerbread Welcome", root =>
        {
            Prop(root, "Gingerbread Houses", "KayKit - Gingerbread House Decorated", Vector3.zero, 4f, 180);
            Prop(root, "Candy and Desserts", "Kenney - Candy Cane Red", new Vector3(-3.8f, 0, -1.8f), 3.6f);
            Prop(root, "Candy and Desserts", "Kenney - Candy Cane Green", new Vector3(3.8f, 0, -1.8f), 3.6f, 180);
            Prop(root, "Gifts", "Kenney - Present A Cube", new Vector3(-2.9f, 0, -3.6f), 1.8f, -12);
        });
        Set("Candy Garden Cluster", root =>
        {
            Prop(root, "Candy and Desserts", "Kenney - Lollypop", new Vector3(-1.4f, 0, 0), 9f, -26);
            Prop(root, "Candy and Desserts", "Kenney - Lollypop", new Vector3(.3f, 0, .6f), 7.5f, 22);
            Prop(root, "Candy and Desserts", "Kenney - Candy Cane Red", new Vector3(1.75f, 0, .2f), 2.7f, -18);
            Prop(root, "Candy and Desserts", "Kenney - Donut Sprinkles", new Vector3(-.3f, 0, -1.4f), 5f);
            Prop(root, "Candy and Desserts", "Kenney - Cupcake", new Vector3(1.6f, 0, -1.25f), 5f, 30);
        });
        Set("Bakery Treats", root =>
        {
            Prop(root, "Candy and Desserts", "Kenney - Cake Birthday", new Vector3(0, 0, .12f), 1.9f);
            Prop(root, "Candy and Desserts", "Kenney - Cupcake", new Vector3(-.95f, 0, -.2f), 2.2f);
            Prop(root, "Candy and Desserts", "Kenney - Cookie Chocolate", new Vector3(-.3f, 0, -.9f), 2.4f);
            Prop(root, "Candy and Desserts", "Kenney - Waffle", new Vector3(.52f, 0, -.75f), 1.9f, 27);
            Prop(root, "Tableware and Drinks", "KayKit - Hot Chocolate Decorated", new Vector3(1.08f, 0, -.12f));
        });
        Set("Village Christmas Entrance", root =>
        {
            Prop(root, "Lights and Wreaths", "KayKit - Lantern Decorated", new Vector3(-2.1f, 0, 0));
            Prop(root, "Lights and Wreaths", "KayKit - Lantern Decorated", new Vector3(2.1f, 0, 0));
            Prop(root, "Christmas Trees", "Kenney - Tree Decorated Snow", new Vector3(-3.7f, 0, .7f), 1.7f);
            Prop(root, "Snow and Characters", "Kenney - Nutcracker", new Vector3(3.55f, 0, .2f), 3.2f, 164);
            Prop(root, "Gifts", "KayKit - Present E Blue", new Vector3(-2.6f, 0, -.85f), 1.15f, 10);
        });
        return results.ToArray();
    }

    static HashSet<Material> AtlasMaterials(Manifest manifest)
    {
        var textured = new HashSet<Material>();
        foreach (var entry in manifest.models)
        {
            string json;
            if (entry.model.EndsWith(".glb", StringComparison.Ordinal))
            {
                var bytes = File.ReadAllBytes(entry.model);
                json = Encoding.UTF8.GetString(bytes, 20, BitConverter.ToInt32(bytes, 12));
            }
            else json = File.ReadAllText(entry.model);
            var materials = (JArray)JObject.Parse(json)["materials"];
            if (materials == null) continue;
            var names = new HashSet<string>(materials.Where(m => m["pbrMetallicRoughness"]?["baseColorTexture"] != null)
                .Select(m => (string)m["name"]));
            foreach (var material in AssetDatabase.LoadAllAssetsAtPath(entry.model).OfType<Material>())
                if (names.Contains(material.name)) textured.Add(material);
        }
        return textured;
    }

    static Result Validate(string[] paths, HashSet<Material> atlasMaterials)
    {
        var result = new Result();
        var warnings = new List<string>();
        foreach (string path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException("Prefab missing after saving: " + path);
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh || filter.sharedMesh.vertexCount == 0) { result.missingMeshes++; warnings.Add(path + ": empty mesh"); }
                var collider = filter.GetComponent<MeshCollider>();
                if (!collider || collider.sharedMesh != filter.sharedMesh) { result.missingColliders++; warnings.Add(path + ": mesh collision missing"); }
            }
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            foreach (var material in renderer.sharedMaterials)
            {
                if (!material) { result.missingMaterials++; warnings.Add(path + ": material missing"); continue; }
                if (!material.shader || !material.shader.isSupported || ShaderUtil.ShaderHasError(material.shader))
                { result.errorShaders++; warnings.Add(path + ": unsupported material " + material.name); }
                bool hasAtlas = material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") ||
                    material.HasProperty("baseColorTexture") && material.GetTexture("baseColorTexture");
                if (atlasMaterials.Contains(material) && !hasAtlas)
                { result.missingTextures++; warnings.Add(path + ": missing color atlas " + material.name); }
            }
        }
        result.warnings = warnings.ToArray();
        return result;
    }

    static void CreateCatalogScene(List<(Entry entry, string category, string path)> catalog, string[] sets)
    {
        var original = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.67f, .73f, .83f);
            RenderSettings.fog = false;
            var root = new GameObject("Holiday and Candy Prefab Catalog");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            string floorPath = Destination + "/Catalog Floor.mat";
            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(floorPath);
            if (!floorMaterial) { floorMaterial = new Material(shader); AssetDatabase.CreateAsset(floorMaterial, floorPath); }
            floorMaterial.color = new Color(.19f, .24f, .27f);
            EditorUtility.SetDirty(floorMaterial);
            float z = 0f;
            foreach (string category in Categories)
            {
                var items = catalog.Where(x => x.category == category).ToArray();
                if (items.Length == 0) continue;
                Label(root.transform, category + "  (" + items.Length + ")", new Vector3(-6f, 2.4f, z - 6.5f), 1.7f);
                for (int i = 0; i < items.Length; i++)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(items[i].path);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3((i % 10) * 8f, 0, z + (i / 10) * 8f);
                    Label(root.transform, Path.GetFileNameWithoutExtension(items[i].path), go.transform.position + new Vector3(0, .10f, -2.7f), .31f);
                }
                z += Mathf.Ceil(items.Length / 10f) * 8f + 12f;
            }
            Label(root.transform, "Ready to place display sets", new Vector3(-6f, 2.4f, z - 6f), 1.7f);
            for (int i = 0; i < sets.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(sets[i]), scene);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(i * 16f, 0, z);
                Label(root.transform, Path.GetFileNameWithoutExtension(sets[i]), go.transform.position + new Vector3(0, .1f, -6f), .5f);
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Preview ground";
            floor.transform.position = new Vector3(40f, -.05f, z * .5f);
            floor.transform.localScale = new Vector3(11f, 1, (z + 30) * .1f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            var sunlight = new GameObject("Catalog soft sunlight", typeof(Light)).GetComponent<Light>();
            sunlight.type = LightType.Directional;
            sunlight.intensity = 1.2f;
            sunlight.shadows = LightShadows.Soft;
            sunlight.transform.rotation = Quaternion.Euler(48, -32, 0);
            var camera = new GameObject("Catalog Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.105f, .14f, .18f);
            camera.farClipPlane = 700f;
            camera.transform.position = new Vector3(22, 26, -28);
            camera.transform.rotation = Quaternion.LookRotation(new Vector3(22, 0, 18) - camera.transform.position);
            if (!EditorSceneManager.SaveScene(scene, CatalogScene)) throw new InvalidOperationException("Could not save catalog scene.");
        }
        finally
        {
            if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    static void Label(Transform parent, string title, Vector3 at, float size)
    {
        var go = new GameObject(title, typeof(TextMesh));
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        var text = go.GetComponent<TextMesh>();
        text.text = title;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 64;
        text.characterSize = size;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(.96f, .92f, .77f);
        go.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
    }

    static void WriteCatalog(List<(Entry entry, string category, string path)> catalog, string[] sets)
    {
        var index = new StringBuilder("Category,Artist,Model,Prefab,Source\n");
        foreach (var row in catalog)
            index.AppendLine($"\"{row.category}\",\"{Prefix(row.entry)}\",\"{FriendlyName(row.entry.name)}\",\"{row.path}\",\"{row.entry.model}\"");
        foreach (string path in sets) index.AppendLine($"\"Display Sets\",\"Composite\",\"{Path.GetFileNameWithoutExtension(path)}\",\"{path}\",\"\"");
        File.WriteAllText(Destination + "/Catalog.csv", index.ToString());
        File.WriteAllText(Destination + "/Read Me.txt",
            "HOLIDAY AND CANDY DECORATIONS\n\n" +
            "235 individual model prefabs and 6 ready-to-place display sets.\n" +
            "Drag any .prefab from a category folder into a scene. Models include their original colors, texture atlases and static collision.\n" +
            "Model units are the original artist units. Use the root Transform to enlarge them for the island.\n" +
            "Standalone props rest at the origin. Cabin modules and toy-train tracks retain their original snapping pivots.\n" +
            "Open Holiday Candy Catalog.unity to browse the whole collection in 3D.\n" +
            "Catalog.csv lists every model and source. Original licenses are in " + Source + ".\n" +
            "Original models by Kenney and Kay Lousberg (KayKit), released under CC0 1.0.\n");
    }
}
