using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static class SugarfordTradeAuthor
{
    const string RootName = "Sugarford Market and Resident Requests";
    const string ResidentFolder = "Assets/Resources/SecondIslandResidents/";
    const string CratePath = "Assets/Game/Resources/SecondIslandProps/Quaternius/Crate.glb";
    const string LampPath = "Assets/Game/Art/ThirdParty/Grab3D/christmas-lamp-post.glb";
    const string FlowersPath = "Assets/Game/Art/ThirdParty/Quaternius Nature/Flower Cluster.glb";

    [MenuItem("Tools/Second Island/Build Sugarford Market and Requests")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != SecondIslandBlackboards.ScenePath)
            throw new InvalidOperationException("Open Second Island in Edit Mode.");
        var surface = Object.FindFirstObjectByType<MarshmallowIslandExperience>().surface.GetComponent<Collider>();
        var run = Object.FindFirstObjectByType<WindwardSupplyRun>();
        var mill = run ? run.transform.Find("Mill pickup") : null;
        if (!surface || !mill) throw new InvalidOperationException("Sugarford requests require the island terrain and Windward mill.");
        var prior = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
        var root = new GameObject(RootName);
        try { Populate(root.transform, surface, mill); }
        catch { Object.DestroyImmediate(root); throw; }
        if (prior) Undo.DestroyObjectImmediate(prior);
        Undo.RegisterCreatedObjectUndo(root, "Build Sugarford market and requests");
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Sugarford Market.");
        return $"Four residents and six requests, {root.GetComponentsInChildren<Collider>(true).Length} colliders.";
    }

    static void Populate(Transform root, Collider surface, Transform mill)
    {
        var bounds = surface.bounds;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var wood = SecondIslandTerrainAuthor.MaterialAt("Windward oiled wood", shader);
        var slate = SecondIslandTerrainAuthor.MaterialAt("Windward painted slate", shader);
        var brass = SecondIslandTerrainAuthor.MaterialAt("Sugarford lamp ember", shader);
        brass.SetColor("_BaseColor", new Color(1f, .78f, .40f));
        brass.EnableKeyword("_EMISSION");
        brass.SetColor("_EmissionColor", new Color(1f, .56f, .16f) * 2.6f);
        EditorUtility.SetDirty(brass);
        Material Finish(string name, Color color)
        {
            var material = SecondIslandTerrainAuthor.MaterialAt(name, shader);
            material.color = color;
            material.SetFloat("_Smoothness", .21f);
            EditorUtility.SetDirty(material);
            return material;
        }
        var loam = Finish("Sugarford garden loam", new Color(.21f, .128f, .072f));
        var bunCrust = Finish("Sugarford baked bun", new Color(.72f, .38f, .16f));
        var water = Finish("Sugarford barrel water", new Color(.27f, .57f, .63f));

        Vector3 Ground(float x, float z)
        {
            if (!surface.Raycast(new Ray(new Vector3(x, bounds.max.y + 2, z), Vector3.down), out var hit, bounds.size.y + 4)
                || hit.normal.y < .73f)
                throw new InvalidOperationException($"No walkable market ground at {x}, {z}.");
            return hit.point;
        }
        Transform Site(string name, float x, float z, float yaw = 0)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(root, false);
            transform.SetPositionAndRotation(Ground(x, z), Quaternion.Euler(0, yaw, 0));
            return transform;
        }
        Transform Resident(string name, string color, float x, float z, float yaw, float scale)
        {
            var site = Site(name, x, z, yaw);
            var prefab = Load(ResidentFolder + color + " Friendly Marshmallow.prefab");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, site);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale *= scale;
            var collider = site.gameObject.AddComponent<CapsuleCollider>();
            collider.center = Vector3.up * scale;
            collider.height = 2 * scale;
            collider.radius = .58f * scale;
            return site;
        }
        void Sign(string name, string title, string subtitle, float x, float z, float yaw, float width)
        {
            var sign = Site(name, x, z, yaw);
            Block(sign, "Oak post", Vector3.up * 1.22f, new Vector3(.30f, 2.54f, .29f), wood, true);
            Block(sign, "Board frame", Vector3.up * 2.46f, new Vector3(width, 1.38f, .26f), wood, true);
            Block(sign, "Painted slate", new Vector3(0, 2.46f, -.15f), new Vector3(width - .21f, 1.16f, .063f), slate, false);
            var text = SecondIslandBlackboards.Chalk(sign);
            text.transform.localPosition = new Vector3(0, 2.46f, -.191f);
            text.rectTransform.sizeDelta = new Vector2(width - .45f, 1.06f);
            text.fontSizeMax = 4.7f;
            text.text = "<b>" + title + "</b>\n<size=78%>" + subtitle + "</size>";
        }

        var merchant = Resident("Marlow - market keeper", "Strawberry", 62, 1942, 24, 1.33f);
        var residents = new[]
        {
            Resident("Flora - orchard keeper", "Mint", 75, 1950, 136, 1.2f),
            Resident("Taffy - baker", "Strawberry", 112, 1931, 211, 1.17f),
            Resident("Wick - lamplighter", "Sky", 100, 1978, 178, 1.22f)
        };
        Sign("Market sign", "SUGARFORD MARKET", "Marlow  ·  Supplies and requests", 59.9f, 1943.7f, 152, 5.85f);
        Sign("Flora's sign", "FLORA", "Orchard keeper", 73.0f, 1951.9f, -16, 2.65f);
        Sign("Taffy's sign", "TAFFY", "Baker", 113.9f, 1932.3f, 31, 2.5f);
        Sign("Wick's sign", "WICK", "Lamplighter", 98f, 1979.3f, 6, 2.7f);

        var crate = Load(CratePath);
        SecondIslandEnvironmentAuthor.MountModel(Site("Market stock - flour", 58.0f, 1938.7f, 23), crate, 1.7f, 2.1f, 2.1f, true);
        SecondIslandEnvironmentAuthor.MountModel(Site("Market stock - reserve", 58.6f, 1940.9f, 61), crate, 1.23f, 1.55f, 1.55f, true);
        var seedCrates = new[]
        {
            Site("Seeds - market fence", 58, 1951, 26),
            Site("Seeds - porcelain garden", 74, 1980, -18),
            Site("Seeds - eastern terrace", 125, 1995, 39)
        };
        foreach (var seed in seedCrates)
        {
            SecondIslandEnvironmentAuthor.MountModel(seed, crate, 1.07f, 1.38f, 1.38f, true);
            Block(seed, "Brass seed seal", new Vector3(0, .75f, -.52f), new Vector3(.35f, .34f, .065f), brass, false);
            seed.gameObject.SetActive(false);
        }

        var lamps = new[]
        {
            Site("Market Lane - arrival lantern", 83, 1930), Site("Market Lane - cottage lantern", 117, 1956),
            Site("Market Lane - garden wall lantern", 94, 1986),
            Site("Garden Lane - stall lantern", 68, 1945), Site("Garden Lane - orchard lantern", 69, 1985),
            Site("Garden Lane - terrace lantern", 129, 1990)
        };
        var lamp = Load(LampPath);
        var lights = new GameObject[lamps.Length];
        GameObject MakeLamp(Transform post, float height)
        {
            var fitted = SecondIslandEnvironmentAuthor.MountModel(post, lamp, height, 2.1f, 2.1f, false);
            var capsule = post.gameObject.AddComponent<CapsuleCollider>();
            capsule.height = fitted.size.y;
            capsule.center = fitted.center;
            capsule.radius = .27f;
            var light = new GameObject("Lantern lit").transform;
            light.SetParent(post, false);
            light.localPosition = Vector3.up * (fitted.size.y * .83f);
            var glow = light.gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, .72f, .38f);
            glow.range = 6f;
            glow.intensity = 1.65f;
            glow.shadows = LightShadows.None;
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Glowing wick";
            flame.transform.SetParent(light, false);
            flame.transform.localScale = new Vector3(.29f, .38f, .29f);
            Object.DestroyImmediate(flame.GetComponent<Collider>());
            var renderer = flame.GetComponent<Renderer>();
            renderer.sharedMaterial = brass;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            light.gameObject.SetActive(false);
            return light.gameObject;
        }
        for (int i = 0; i < lamps.Length; i++) lights[i] = MakeLamp(lamps[i], 4.7f);

        var orchardStops = new[]
        {
            Site("Flora's water barrel", 59, 1957, 41),
            Site("Orchard - lower garden bed", 78, 1968, 15),
            Site("Orchard - upper garden bed", 72, 1972, -11)
        };
        Block(orchardStops[0], "Oak barrel", Vector3.up * .67f, new Vector3(1.65f, .69f, 1.65f), wood, true, PrimitiveType.Cylinder);
        foreach (float ring in new[] { .21f, 1.16f })
            Block(orchardStops[0], "Barrel hoop", Vector3.up * ring, new Vector3(1.72f, .052f, 1.72f), slate, false, PrimitiveType.Cylinder);
        Block(orchardStops[0], "Water surface", Vector3.up * 1.37f, new Vector3(1.36f, .023f, 1.36f), water, false, PrimitiveType.Cylinder);
        var flowers = Load(FlowersPath);
        var shoots = new GameObject[2];
        for (int i = 0; i < shoots.Length; i++)
        {
            var bed = orchardStops[i + 1];
            Block(bed, "Raised oak planter", Vector3.up * .14f, new Vector3(4f, .45f, 2.55f), wood, true);
            Block(bed, "Garden soil", Vector3.up * .365f, new Vector3(3.69f, .16f, 2.25f), loam, false);
            var planting = new GameObject("Watered seedlings").transform;
            planting.SetParent(bed, false);
            for (int j = 0; j < 3; j++)
            {
                var plant = new GameObject("Spring shoots").transform;
                plant.SetParent(planting, false);
                plant.localPosition = new Vector3((j - 1) * 1.07f, .435f, j % 2 == 0 ? -.16f : .34f);
                plant.localRotation = Quaternion.Euler(0, j * 49, 0);
                SecondIslandEnvironmentAuthor.MountModel(plant, flowers, .58f + j * .12f, 1.05f, 1.05f, false);
            }
            shoots[i] = planting.gameObject;
            shoots[i].SetActive(false);
        }

        GameObject BakeTray(Transform parent, int count, float height)
        {
            var tray = new GameObject("Fresh breakfast buns").transform;
            tray.SetParent(parent, false);
            tray.localPosition = Vector3.up * height;
            Block(tray, "Serving board", Vector3.zero, new Vector3(count == 2 ? 1.48f : .83f, .09f, .83f), slate, false);
            for (int i = 0; i < count; i++)
            {
                float x = count == 2 ? (i == 0 ? -.37f : .37f) : 0;
                Block(tray, "Glazed bun", new Vector3(x, .22f, 0), new Vector3(.61f, .39f, .55f), bunCrust, false, PrimitiveType.Sphere);
            }
            tray.gameObject.SetActive(false);
            return tray.gameObject;
        }
        var bunBench = Site("Taffy's bread bench", 115, 1936, 22);
        var bench = SecondIslandEnvironmentAuthor.MountModel(bunBench, crate, 1.14f, 1.78f, 1.78f, true);
        var bunTray = BakeTray(bunBench, 2, bench.size.y + .06f);
        var deliveredBuns = new GameObject[2];
        var breakfast = new[] { Site("Flora's breakfast shelf", 76.8f, 1950.6f, 12), Site("Wick's breakfast shelf", 99.2f, 1976.15f, 31) };
        for (int i = 0; i < deliveredBuns.Length; i++)
        {
            var shelf = SecondIslandEnvironmentAuthor.MountModel(breakfast[i], crate, .81f, .93f, .93f, true);
            deliveredBuns[i] = BakeTray(breakfast[i], 1, shelf.size.y + .06f);
        }

        var beaconStops = new[]
        {
            Site("Wick's tool chest", 132, 1959, 19),
            Site("Sugarford gate lamp", 80, 1927, 18)
        };
        var chest = SecondIslandEnvironmentAuthor.MountModel(beaconStops[0], crate, 1.04f, 1.6f, 1.6f, true);
        var spareLens = new GameObject("Amber spare lens").transform;
        spareLens.SetParent(beaconStops[0], false);
        spareLens.localPosition = Vector3.up * (chest.size.y + .36f);
        Block(spareLens, "Lens rim", Vector3.zero, new Vector3(.66f, .65f, .27f), wood, false, PrimitiveType.Sphere);
        Block(spareLens, "Amber glass", Vector3.back * .10f, new Vector3(.51f, .50f, .18f), brass, false, PrimitiveType.Sphere);
        spareLens.gameObject.SetActive(false);
        var gateLight = MakeLamp(beaconStops[1], 5.8f);

        var fields = new SerializedObject(root.gameObject.AddComponent<SugarfordTrade>());
        void Set(string name, Object value) => fields.FindProperty(name).objectReferenceValue = value;
        void SetArray<T>(string name, T[] values) where T : Object
        {
            var array = fields.FindProperty(name);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        Set("merchant", merchant);
        Set("mill", mill);
        SetArray("residents", residents);
        SetArray("seedCrates", seedCrates);
        SetArray("lamps", lamps);
        SetArray("lampLights", lights);
        SetArray("orchardStops", orchardStops);
        SetArray("shoots", shoots);
        Set("bunBench", bunBench);
        Set("bunTray", bunTray);
        SetArray("deliveredBuns", deliveredBuns);
        SetArray("beaconStops", beaconStops);
        Set("spareLens", spareLens.gameObject);
        Set("gateLight", gateLight);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject Load(string path)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!asset) throw new InvalidOperationException("Missing Sugarford model " + path);
        return asset;
    }

    static void Block(Transform parent, string name, Vector3 localPosition, Vector3 scale, Material material, bool solid,
        PrimitiveType shape = PrimitiveType.Cube)
    {
        var block = GameObject.CreatePrimitive(shape);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = localPosition;
        block.transform.localScale = scale;
        block.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(block.GetComponent<Collider>());
    }
}
