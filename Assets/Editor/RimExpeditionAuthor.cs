using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RimExpeditionAuthor
{
    const string Folder = SecondIslandTerrainAuthor.Folder;
    const string Mint = "Assets/Game/Prefabs/Environment/MintGate/";
    const string PadArt = "Assets/Game/Prefabs/Environment/PlainMarshmallows/Floating Marshmallow Art/";
    static readonly Vector2[] Hub = { new Vector2(30, 2004), new Vector2(45, 2004), new Vector2(60, 2004) };
    static readonly Vector2[] Rim = { new Vector2(-982, 1391), new Vector2(688, 1456), new Vector2(-408, 969) };
    static readonly Vector2[] Finishes = { new Vector2(-977, 1478), new Vector2(680, 1499), new Vector2(-282, 941) };
    static readonly Vector2[] Starts = { new Vector2(-1007, 1401), new Vector2(706, 1459), new Vector2(-393, 966) };
    static readonly Vector2[] Crest = { new Vector2(729, 1474), new Vector2(756, 1504), new Vector2(802, 1533), new Vector2(764, 1560), new Vector2(720, 1568), new Vector2(691, 1533), new Vector2(689, 1495) };
    static readonly Vector2[] Shore = { new Vector2(-454, 927), new Vector2(-372, 892), new Vector2(-291, 928) };

    Collider terrain;
    Transform parent;
    Material timber, slate, bronze, signal, vanilla, rock;
    Mesh crystal, sugarstone, pillow;
    GameObject market, lantern;

    [MenuItem("Tools/Second Island/Build Rim Expedition")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != SecondIslandTerrainAuthor.ScenePath)
            throw new System.InvalidOperationException("Open Second Island in Edit Mode.");
        new RimExpeditionAuthor().BuildScene(scene);
    }

    void BuildScene(Scene scene)
    {
        var actor = Object.FindFirstObjectByType<MarshmallowIslandExperience>();
        terrain = actor.surface.GetComponent<Collider>();
        timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SecondIslandBlackboard/Blackboard Wood.mat");
        slate = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/SecondIslandBlackboard/Blackboard Slate.mat");
        bronze = AssetDatabase.LoadAssetAtPath<Material>(Mint + "Burnished kiln bronze.mat");
        vanilla = AssetDatabase.LoadAssetAtPath<Material>(Mint + "Powdered vanilla stone.mat");
        rock = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Kiln fired sugarstone.mat");
        crystal = AssetDatabase.LoadAssetAtPath<Mesh>(Mint + "Carved mint crystal.asset");
        sugarstone = AssetDatabase.LoadAssetAtPath<Mesh>(Mint + "Mint Gate sculpted sugarstone.asset");
        pillow = AssetDatabase.LoadAssetAtPath<Mesh>(PadArt + "Pillowy Marshmallow.asset");
        market = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/ThirdParty/Quaternius Medieval Village/Market Stand.glb");
        lantern = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/ThirdParty/Grab3D/christmas-lamp-post.glb");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        signal = SecondIslandTerrainAuthor.MaterialAt("Rim trail honey glass", shader);
        signal.SetColor("_BaseColor", new Color(1f, .65f, .22f));
        signal.SetColor("_EmissionColor", new Color(1.3f, .58f, .11f));
        signal.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(signal);

        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponent<RimExpedition>()) Undo.DestroyObjectImmediate(root);
        parent = new GameObject("Marshmallow Island - outer rim expedition").transform;
        Undo.RegisterCreatedObjectUndo(parent.gameObject, "Build island rim expedition");
        var routes = parent.gameObject.AddComponent<RimExpedition>();
        routes.villageStops = new Transform[3]; routes.rimStops = new Transform[3];
        routes.finishLifts = new Transform[3]; routes.trailheads = new Transform[3]; routes.arrivals = new Transform[3];
        string[] instructions = { "Land on six lit ledges\nLow gravity required", "Run through the lit gates\n46 seconds", "Read the three shoreline markers\nFollow the amber lanterns" };
        for (int i = 0; i < 3; i++)
        {
            string name = RimExpedition.Names[i];
            routes.villageStops[i] = Site("Village lift to " + name, Hub[i], 0);
            Sign(routes.villageStops[i], "RIM LIFTS\n" + name, new Vector3(0, 2.4f, 3.5f));
            routes.rimStops[i] = Site(name + " return lift", Rim[i], 0);
            Sign(routes.rimStops[i], "RETURN LIFT\nSugarford", new Vector3(0, 2.4f, 3.5f));
            routes.finishLifts[i] = Site(name + " finish lift", Finishes[i], 0);
            Sign(routes.finishLifts[i], "RETURN LIFT\nSugarford", new Vector3(0, 2.4f, 3.5f));
            routes.arrivals[i] = Site(name + " arrival", Rim[i] + new Vector2(0, -3), 0);
            Vector3 toward = Ground(Starts[i]) - routes.arrivals[i].position; toward.y = 0;
            routes.arrivals[i].rotation = Quaternion.LookRotation(toward);
            routes.trailheads[i] = Site(name + " trailhead", Starts[i], i == 0 ? -64f : i == 1 ? 55f : 180f);
            Sign(routes.trailheads[i], name.ToUpperInvariant() + "\n" + instructions[i], i == 0 ? new Vector3(0, 2.7f, -4f) : new Vector3(4.5f, 2.65f, 1f));
            PlaceModel(lantern, Ground(Hub[i] + new Vector2(4.6f, 2.5f)), 4.9f, .34f);
            PlaceModel(lantern, Ground(Rim[i] + new Vector2(4.9f, 2f)), 4.9f, .34f);
        }
        PlaceModel(market, Ground(new Vector2(45, 2013)), 5.2f, 2.1f);
        West(routes); East(routes); South(routes);

        var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(parent.gameObject, Folder + "/Rim expedition.prefab", InteractionMode.AutomatedAction);
        if (!prefab) throw new System.InvalidOperationException("The rim prefab could not be saved.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Second Island could not be saved.");
    }

    void West(RimExpedition routes)
    {
        var sites = new[] { new Vector3(-1018, 2420.0f, 1407), new Vector3(-1029, 2421.4f, 1418), new Vector3(-1035, 2422.5f, 1431),
            new Vector3(-1030, 2423.1f, 1444), new Vector3(-1018, 2423.2f, 1455), new Vector3(-1006, 2423.4f, 1467) };
        var flavors = new[] { "Vanilla", "Mint", "Sky", "Lavender", "Strawberry", "Lemon" };
        routes.westPads = new Collider[sites.Length]; routes.westLights = new GameObject[sites.Length];
        for (int i = 0; i < sites.Length; i++)
        {
            var ledge = Node(parent, "Cloudstep ledge " + (i + 1), sites[i]);
            var color = AssetDatabase.LoadAssetAtPath<Material>(PadArt + flavors[i] + " Plain Marshmallow Floating.mat");
            Shape(ledge, "Pillowy marshmallow", pillow, color, new Vector3(0, -1.8f, 0), new Vector3(9.2f, 3.6f, 9.3f), false);
            var box = ledge.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(8.1f, 2.7f, 8.2f); box.center = Vector3.down * 1.35f;
            routes.westPads[i] = box;
            routes.westLights[i] = Shape(ledge, "Next ledge", crystal, signal, Vector3.up * 2.8f, new Vector3(.8f, 1.8f, .8f), false);
            routes.westLights[i].SetActive(false);
        }
        Sign(Site("Cloudstep finish", new Vector2(-976, 1469), -74), "CLOUDSTEP BLUFF\nReturn lift just ahead", new Vector3(0, 2.6f, 3.7f));
    }

    void East(RimExpedition routes)
    {
        routes.eastGates = new Transform[Crest.Length]; routes.eastLights = new GameObject[Crest.Length];
        Vector2 previous = Starts[1];
        for (int i = 0; i < Crest.Length; i++)
        {
            Vector2 delta = Crest[i] - previous;
            float yaw = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
            var gate = Site("Wafer gate " + (i + 1), Crest[i], yaw);
            routes.eastGates[i] = gate;
            var glow = Node(gate, "Lit gate", gate.position);
            routes.eastLights[i] = glow.gameObject;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 point = gate.TransformPoint(Vector3.right * (side * 6.4f));
                Vector3 at = Ground(new Vector2(point.x, point.z));
                var post = Node(gate, "Wafer gate post", at);
                Block(post, "Base", Vector3.up * .32f, new Vector3(2.5f, .9f, 2.5f), rock);
                Block(post, "Pole", Vector3.up * 2.6f, new Vector3(.58f, 5.2f, .58f), bronze);
                Shape(post, "Sugar crown", crystal, vanilla, Vector3.up * 5.25f, new Vector3(.85f, 1.35f, .85f), false);
                Shape(glow, "Amber gate signal", crystal, signal, at - glow.position + Vector3.up * 5.85f, new Vector3(1.2f, 2.4f, 1.2f), false);
            }
            glow.gameObject.SetActive(false);
            previous = Crest[i];
        }
    }

    void South(RimExpedition routes)
    {
        string[] names = { "Founders' Stone", "The Ferry Chain", "Erased Survey" };
        routes.southLookouts = new Transform[Shore.Length]; routes.southLights = new GameObject[Shore.Length];
        for (int i = 0; i < Shore.Length; i++)
        {
            var site = Site(names[i], Shore[i], 180f);
            routes.southLookouts[i] = site;
            Shape(site, "Weathered sugarstone", sugarstone, rock, new Vector3(0, 1.05f, 2.4f), new Vector3(7.5f, 4.3f, 3.1f), true);
            Sign(site, names[i].ToUpperInvariant() + "\nAmber Shore survey", new Vector3(0, 2.85f, .65f));
            routes.southLights[i] = Shape(site, "Unread shore light", crystal, signal, new Vector3(0, 4.9f, 2.4f), new Vector3(1.1f, 2.6f, 1.1f), false);
        }
    }

    void Sign(Transform holder, string words, Vector3 local)
    {
        Block(holder, "Blackboard post", new Vector3(local.x, local.y * .47f, local.z + .3f), new Vector3(.31f, local.y, .36f), timber);
        Block(holder, "Blackboard frame", local, new Vector3(5.7f, 2.1f, .32f), timber);
        Block(holder, "Slate face", local + Vector3.back * .18f, new Vector3(5.4f, 1.9f, .075f), slate, false);
        var chalk = SecondIslandBlackboards.Chalk(holder);
        chalk.transform.localPosition = local + Vector3.back * .235f;
        chalk.transform.localScale = Vector3.one * .1f;
        chalk.rectTransform.sizeDelta = new Vector2(52, 18);
        chalk.fontSizeMax = 11;
        chalk.text = words;
    }

    void PlaceModel(GameObject prefab, Vector3 position, float height, float radius)
    {
        var holder = Node(parent, prefab.name, position);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
        var renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var item in renderers) bounds.Encapsulate(item.bounds);
        float scale = height / bounds.size.y;
        Vector3 pivot = holder.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
        model.transform.localScale *= scale;
        model.transform.localPosition = -pivot * scale;
        var body = holder.gameObject.AddComponent<CapsuleCollider>(); body.center = Vector3.up * (height * .5f); body.height = height; body.radius = radius;
    }

    Vector3 Ground(Vector2 site)
    {
        var bounds = terrain.bounds;
        if (!terrain.Raycast(new Ray(new Vector3(site.x, bounds.max.y + 2f, site.y), Vector3.down), out var hit, bounds.size.y + 4f))
            throw new System.InvalidOperationException($"Missing island ground at {site}.");
        return hit.point;
    }

    Transform Site(string name, Vector2 at, float yaw) => Node(parent, name, Ground(at), yaw);
    static Transform Node(Transform holder, string name, Vector3 at, float yaw = 0)
    {
        var item = new GameObject(name).transform; item.SetParent(holder, false); item.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); return item;
    }
    static void Block(Transform holder, string name, Vector3 local, Vector3 size, Material material, bool solid = true)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cube); item.name = name; item.transform.SetParent(holder, false);
        item.transform.localPosition = local; item.transform.localScale = size; item.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(item.GetComponent<Collider>());
    }
    static GameObject Shape(Transform holder, string name, Mesh mesh, Material material, Vector3 local, Vector3 size, bool solid)
    {
        var item = new GameObject(name); item.transform.SetParent(holder, false);
        var scale = new Vector3(size.x / mesh.bounds.size.x, size.y / mesh.bounds.size.y, size.z / mesh.bounds.size.z);
        item.transform.localScale = scale; item.transform.localPosition = local - Vector3.Scale(mesh.bounds.center, scale);
        item.AddComponent<MeshFilter>().sharedMesh = mesh; item.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (solid) item.AddComponent<MeshCollider>().sharedMesh = mesh;
        return item;
    }
}
