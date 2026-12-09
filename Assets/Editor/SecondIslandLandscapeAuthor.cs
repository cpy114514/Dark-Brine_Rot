using System;
using System.Collections.Generic;
using System.Linq;
using Mavis;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public sealed class SecondIslandLandscapeAuthor
{
    const string RootName = "Second Island - orchards and shoreline";
    const string Models = "Assets/Game/Art/ThirdParty/Quaternius Nature/";
    const string Village = "Assets/Game/Art/ThirdParty/Quaternius Medieval Village/";
    readonly Dictionary<string, GameObject> assets = new Dictionary<string, GameObject>();
    readonly System.Random random = new System.Random(8701);
    readonly Collider surface;
    GameObject root;
    Material wood, slate, marker;

    SecondIslandLandscapeAuthor(Collider surface) => this.surface = surface;

    [MenuItem("Tools/Second Island Review/Build Orchards and Windward Supply Run")]
    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != SecondIslandBlackboards.ScenePath)
            throw new InvalidOperationException("Open Second Island in edit mode first.");
        var experience = Object.FindFirstObjectByType<MarshmallowIslandExperience>();
        var surface = experience && experience.surface ? experience.surface.GetComponent<Collider>() : null;
        if (!surface) throw new InvalidOperationException("Second Island terrain is missing.");
        var author = new SecondIslandLandscapeAuthor(surface);
        var previous = scene.GetRootGameObjects().FirstOrDefault(x => x.name == RootName);
        try
        {
            author.Create();
        }
        catch
        {
            if (author.root) Object.DestroyImmediate(author.root);
            throw;
        }
        if (previous) Undo.DestroyObjectImmediate(previous);
        Undo.RegisterCreatedObjectUndo(author.root, "Build orchards and supply run");
        author.ReplaceOldOutcrops();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Second Island.");
        return $"{author.root.GetComponentsInChildren<MeshRenderer>(true).Length} mesh renderers, " +
               $"{author.root.GetComponentsInChildren<Collider>(true).Length} colliders";
    }

    void Create()
    {
        root = new GameObject(RootName);
        wood = MaterialAsset("Windward oiled wood", new Color(.245f, .135f, .08f));
        slate = MaterialAsset("Windward painted slate", new Color(.046f, .12f, .095f));
        marker = MaterialAsset("Windward painted marker", new Color(.93f, .73f, .25f));
        var arrival = Area("Arrival grove");
        Grove(arrival, -174, 1590, 23, "Round Crown", 12);
        Grove(arrival, -133, 1586, 17, "Broadleaf", 9);
        Grove(arrival, -189, 1638, 24, "Broadleaf", 14);
        Grove(arrival, -136, 1630, 18, "Round Crown", 7);
        BoulderGroup(arrival, -128, 1612, 6.2f);
        BoulderGroup(arrival, -136, 1646, 4.0f);

        var orchard = Area("Windward orchard");
        Grove(orchard, -124, 1666, 16, "Round Crown", 8);
        Grove(orchard, -120, 1649, 18, "Broadleaf", 8);
        Grove(orchard, -97, 1652, 19, "Round Crown", 7);
        Grove(orchard, -97, 1621, 16, "Broadleaf", 8);
        Grove(orchard, -63, 1611, 20, "Round Crown", 10);
        Grove(orchard, -68, 1656, 24, "Twisted Tree", 8);
        BoulderGroup(orchard, -91, 1682, 5.5f);
        BoulderGroup(orchard, -111, 1689, 7.3f);
        BoulderGroup(orchard, -86, 1659, 5.2f);
        AuthorDelivery(orchard);

        var village = Area("Sugarford gardens and Hollow trail");
        Grove(village, 47, 1925, 19, "Broadleaf", 10);
        Grove(village, 62, 1957, 16, "Round Crown", 8);
        Grove(village, 141, 1944, 18, "Round Crown", 8);
        Grove(village, 135, 1989, 22, "Twisted Tree", 10);
        Grove(village, 86, 1999, 16, "Broadleaf", 7);
        Plant(village, "Cottage garden", "Flowering Shrub", 87, 1935, 3.7f, Solid.None);
        Plant(village, "Cottage garden", "Flowering Shrub", 109.7f, 1937, 3.1f, Solid.None);
        Plant(village, "Cottage garden", "Flower Cluster", 87.7f, 1932.9f, 2.0f, Solid.None);
        BoulderGroup(village, 143, 1970, 4.2f);
        BoulderGroup(village, 156, 1955, 6.0f);
        BoulderGroup(village, 56, 1948, 4.0f);
        FinishCottage(village);

        var routes = Area("Ridge path and jumping course");
        Grove(routes, -29, 1743, 26, "Broadleaf", 9);
        Grove(routes, -152, 1911, 23, "Twisted Tree", 10);
        Grove(routes, -225, 1819, 24, "Twisted Tree", 7);
        Grove(routes, -194, 2153, 18, "Round Crown", 10);
        Grove(routes, -110, 2158, 18, "Broadleaf", 8);
        BoulderGroup(routes, -186, 2167, 5.0f);
        BoulderGroup(routes, -115, 2172, 5.8f);

        var rim = Area("Coastal windbreaks");
        Grove(rim, -984, 1399, 18, "Twisted Tree", 8);
        Grove(rim, -966, 1422, 20, "Broadleaf", 7);
        Grove(rim, 679, 1450, 22, "Twisted Tree", 9);
        Grove(rim, 665, 1474, 19, "Broadleaf", 8);
        Grove(rim, -417, 980, 20, "Twisted Tree", 9);
        Grove(rim, -378, 985, 17, "Round Crown", 7);
        BoulderGroup(rim, -986, 1388, 6.0f);
        BoulderGroup(rim, 685, 1464, 5.4f);
        BoulderGroup(rim, -416, 973, 5.8f);
    }

    void FinishCottage(Transform village)
    {
        var house = Object.FindFirstObjectByType<CandyHouseMarker>();
        if (!house) throw new InvalidOperationException("Could not find the candy cottage.");
        var architecture = house.transform.Find("Architecture");
        var finish = Node(village, "Candy cottage wafer roof and timber", house.transform.position, house.transform.eulerAngles.y);
        finish.localScale = house.transform.lossyScale;
        var materials = new[]
        {
            MaterialAsset("Wafer shingles - rose", new Color(.70f,.335f,.355f)),
            MaterialAsset("Wafer shingles - jam", new Color(.55f,.23f,.255f)),
            MaterialAsset("Wafer shingles - baked cream", new Color(.80f,.49f,.39f))
        };
        var vertices = new List<Vector3>();
        var indices = new[] { new List<int>(), new List<int>(), new List<int>() };
        var edge = new[]
        {
            new Vector2(-.47f,-.34f), new Vector2(-.34f,-.47f), new Vector2(.34f,-.47f), new Vector2(.47f,-.34f),
            new Vector2(.47f,.34f), new Vector2(.34f,.47f), new Vector2(-.34f,.47f), new Vector2(-.47f,.34f)
        };
        foreach (var name in new[] { "Left frosting roof", "Right frosting roof" })
        {
            var roof = architecture.Find(name);
            var rotation = roof.localRotation;
            var size = roof.localScale;
            float side = Mathf.Sign(roof.localPosition.x);
            const int rows = 5, columns = 11;
            float rowWidth = size.x / rows, columnWidth = size.z / columns;
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    float x = -size.x * .5f + (row + .5f) * rowWidth;
                    float z = -size.z * .5f + (column + .5f + (row % 2 == 0 ? -.13f : .13f)) * columnWidth;
                    var origin = roof.localPosition + rotation * new Vector3(x, size.y * .49f, z);
                    var target = indices[(row * 7 + column * 5 + (int)side + 1) % 6 < 4 ? 0 : (row + column) % 2 + 1];
                    int first = vertices.Count;
                    for (int ring = 0; ring < 2; ring++)
                        foreach (var corner in edge)
                        {
                            float inset = ring == 0 ? 1 : .85f;
                            vertices.Add(origin + rotation * new Vector3(
                                corner.x * rowWidth * inset, ring * .19f,
                                corner.y * columnWidth * inset));
                        }
                    for (int k = 0; k < edge.Length; k++)
                    {
                        int a = first + k, b = first + (k + 1) % edge.Length;
                        target.AddRange(new[] { a, b + edge.Length, b, a, a + edge.Length, b + edge.Length });
                    }
                    for (int k = 1; k < edge.Length - 1; k++)
                        target.AddRange(new[] { first + edge.Length, first + edge.Length + k + 1, first + edge.Length + k });
                }
            var eave = Node(finish, name + " oak eave", finish.TransformPoint(roof.localPosition +
                rotation * new Vector3(side * (size.x * .5f - .25f), -.25f, 0)));
            eave.localRotation = rotation;
            Block(eave, "Eave beam", wood, Vector3.zero, new Vector3(.54f, .40f, size.z), true);
        }

        string path = SecondIslandTerrainAuthor.Folder + "/Candy cottage wafer shingles.asset";
        var mesh = new Mesh { name = "Candy cottage wafer shingles", subMeshCount = indices.Length };
        mesh.SetVertices(vertices);
        for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (stored)
        {
            EditorUtility.CopySerialized(mesh, stored);
            EditorUtility.SetDirty(stored);
            Object.DestroyImmediate(mesh);
        }
        else
        {
            stored = mesh;
            AssetDatabase.CreateAsset(stored, path);
        }
        var tiles = new GameObject("Hand laid wafer shingles");
        tiles.transform.SetParent(finish, false);
        tiles.AddComponent<MeshFilter>().sharedMesh = stored;
        var renderer = tiles.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = ShadowCastingMode.Off;

        foreach (int side in new[] { -1, 1 })
        {
            Block(finish, "Front corner oak", wood, new Vector3(side * 8.05f, 5.15f, -9.33f),
                new Vector3(.39f, 10.3f, .24f), false);
            Block(finish, "Sill beam", wood, new Vector3(side * 5.45f, 1.16f, -9.34f),
                new Vector3(5.65f, .32f, .20f), false);
            Block(finish, "Side baseboard", wood, new Vector3(side * 8.37f, 1.18f, 0),
                new Vector3(.24f, .32f, 17.72f), false);
        }
    }

    void AuthorDelivery(Transform parent)
    {
        var route = Node(parent, "Windward Supply Run", Vector3.zero);
        var run = route.gameObject.AddComponent<WindwardSupplyRun>();
        var mill = Site(route, "Mill pickup", -115.7f, 1667.3f);
        var windbreak = Site(route, "Orchard windbreak", -105.1f, 1640f);
        var depot = Site(route, "Bakery shelter", -79.2f, 1623.3f);
        const string crate = "Assets/Game/Resources/SecondIslandProps/Quaternius/Crate.glb";
        var millCrate = Fit(Node(mill, "Flour crate", mill.position + new Vector3(-2.0f, .1f, .3f), 28), crate, 1.28f, 1.65f, Solid.Rock);
        var restCrate = Fit(Node(windbreak, "Returned flour crate", windbreak.position + new Vector3(2.25f, .1f, 0), 10), crate, 1.28f, 1.65f, Solid.Rock);
        var deliveredCrate = Fit(Node(depot, "Delivered flour", depot.position + new Vector3(1.9f, .15f, -.8f), -21), crate, 1.28f, 1.65f, Solid.Rock);
        var carryAnchor = Node(route, "Flour strapped to Sahur", Vector3.zero);
        Fit(Node(carryAnchor, "Carried flour crate", Vector3.down * .44f), crate, .87f, 1.04f, Solid.None);
        var carried = carryAnchor.gameObject;
        var shelter = Site(route, "Bakery and oven", -75.5f, 1617.9f, -27);
        Fit(shelter, Models + "Shelter.glb", 8.0f, 11.2f, Solid.Mesh);
        Fit(Site(route, "Mill handcart", -119.7f, 1670.2f, 72), Village + "Cart.glb", 2.3f, 3.5f, Solid.Mesh);
        Fit(Site(route, "Windbreak left fence", -109.0f, 1639.5f, -13), Village + "Fence.glb", 2.1f, 4.1f, Solid.Mesh);
        Fit(Site(route, "Windbreak right fence", -100.7f, 1641f, -13), Village + "Fence.glb", 2.1f, 4.1f, Solid.Mesh);

        Board(Site(route, "Mill chalkboard", -117.2f, 1664.0f, 30), "WINDWARD SUPPLY RUN", "Pick up flour here\nFollow the orchard path");
        Board(Site(route, "Windbreak chalkboard", -107.3f, 1641.3f, 19), "ORCHARD WINDBREAK", "Bakery shelter uphill");
        Board(Site(route, "Bakery chalkboard", -81.7f, 1623.5f, 16), "WINDWARD BAKERY", "Flour deliveries here");

        var points = new[] { new Vector2(-115.7f, 1667.3f), new Vector2(-105.1f, 1640), new Vector2(-79.2f, 1623.3f) };
        for (int leg = 0; leg < points.Length - 1; leg++)
        {
            Vector2 delta = points[leg + 1] - points[leg];
            Vector2 side = new Vector2(-delta.y, delta.x).normalized;
            for (int step = 1; step <= 4; step++)
            {
                Vector2 mark = points[leg] + delta * (step * .2f) + side * ((step % 2 == 0 ? 1f : -1f) * 3.0f);
                Plant(route, "Orchard path verge", "Flower Cluster", mark.x, mark.y, Range(.7f, 1.6f), Solid.None);
                Plant(route, "Orchard path stone", "Basalt", mark.x + side.x, mark.y + side.y, Range(.6f, .95f), Solid.Rock);
            }
        }
        var midFlag = Signal(windbreak, new Vector3(2.3f, 0, -.4f));
        var finishFlag = Signal(depot, new Vector3(.7f, 0, -1.5f));
        restCrate.SetActive(false);
        deliveredCrate.SetActive(false);
        carried.SetActive(false);
        midFlag.SetActive(false);
        finishFlag.SetActive(false);

        var fields = new SerializedObject(run);
        void Set(string name, Object value) => fields.FindProperty(name).objectReferenceValue = value;
        Set("mill", mill); Set("windbreak", windbreak); Set("depot", depot);
        Set("millCrate", millCrate); Set("windbreakCrate", restCrate); Set("deliveredCrate", deliveredCrate);
        Set("carriedCrate", carried); Set("windbreakFlag", midFlag); Set("depotFlag", finishFlag);
        fields.ApplyModifiedPropertiesWithoutUndo();
    }

    void Grove(Transform parent, float x, float z, float height, string tree, int understory)
    {
        if (!TryGround(x, z, out var hit)) return;
        var plot = Node(parent, tree + " grove", hit.point);
        Plant(plot, "Canopy", tree, x, z, height, Solid.Trunk);
        if (tree != "Twisted Tree" && height > 19)
            Plant(plot, "Younger tree", "Broadleaf", x + Range(6f, 11f), z + Range(-10f, -6f), height * .58f, Solid.Trunk);
        for (int i = 0; i < understory; i++)
        {
            float azimuth = i * 2.39996f + Range(-.26f, .26f);
            float radius = Range(3.5f, 9f);
            float px = x + Mathf.Cos(azimuth) * radius, pz = z + Mathf.Sin(azimuth) * radius;
            string plant = i % 4 == 0 ? "Flowering Shrub" : i % 3 == 0 ? "Flower Cluster" : "Fern";
            float size = plant == "Flowering Shrub" ? Range(1.9f, 3.1f) : Range(.85f, 1.72f);
            Plant(plot, plant, plant, px, pz, size, Solid.None);
        }
    }

    void BoulderGroup(Transform parent, float x, float z, float height)
    {
        Plant(parent, "Exposed bedrock", "Basalt", x, z, height, Solid.Rock);
        for (int i = 0; i < 3; i++)
        {
            float angle = i * 2.1f + Range(0f, .5f);
            float distance = height * Range(.8f, 1.45f);
            float px = x + Mathf.Cos(angle) * distance, pz = z + Mathf.Sin(angle) * distance;
            Plant(parent, "Broken bedrock", "Basalt", px, pz, height * Range(.2f, .42f), Solid.Rock);
            Plant(parent, "Rock fern", "Fern", px + 1f, pz + .7f, Range(1.1f, 1.6f), Solid.None);
        }
    }

    void Plant(Transform parent, string name, string asset, float x, float z, float height, Solid solid)
    {
        if (!TryGround(x, z, out var ground)) return;
        float sink = solid == Solid.Rock ? Mathf.Min(height * .18f, .95f) : .10f;
        var holder = Node(parent, name, ground.point - Vector3.up * sink, Range(0, 360));
        Fit(holder, Models + asset + ".glb", height, height * 2.4f, solid);
    }

    enum Solid { None, Trunk, Rock, Mesh }

    GameObject Fit(Transform holder, string path, float height, float maxWidth, Solid solid)
    {
        if (!assets.TryGetValue(path, out var asset))
        {
            asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset) throw new InvalidOperationException("Could not import " + path);
            assets.Add(path, asset);
        }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("No mesh in " + path);
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        float scale = Mathf.Min(height / bounds.size.y, maxWidth / Mathf.Max(bounds.size.x, bounds.size.z));
        model.transform.SetParent(holder, false);
        model.transform.localScale *= scale;
        model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
        if (solid == Solid.Trunk)
        {
            // The foliage stays permeable. Size the trunk from the lowest band of its bark mesh.
            var tree = renderers[0].GetComponent<MeshFilter>();
            if (tree.sharedMesh.isReadable)
            {
                Vector3 low = Vector3.one * float.PositiveInfinity;
                Vector3 high = Vector3.one * float.NegativeInfinity;
                foreach (var vertex in tree.sharedMesh.vertices)
                {
                    Vector3 local = holder.InverseTransformPoint(tree.transform.TransformPoint(vertex));
                    if (local.y > bounds.size.y * scale * .22f || local.y < -.05f) continue;
                    low = Vector3.Min(low, local);
                    high = Vector3.Max(high, local);
                }
                if (float.IsFinite(low.x))
                {
                    var capsule = holder.gameObject.AddComponent<CapsuleCollider>();
                    capsule.radius = Mathf.Clamp(Mathf.Min(high.x - low.x, high.z - low.z) * .42f, .25f, 1.65f);
                    capsule.height = height * .55f;
                    capsule.center = new Vector3((low.x + high.x) * .5f, capsule.height * .5f, (low.z + high.z) * .5f);
                    return model;
                }
            }
            var fallback = holder.gameObject.AddComponent<CapsuleCollider>();
            fallback.radius = Mathf.Clamp(height * .048f, .3f, 1.3f);
            fallback.height = height * .5f;
            fallback.center = Vector3.up * (fallback.height * .5f);
        }
        else if (solid == Solid.Rock || solid == Solid.Mesh)
        {
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
        }
        return model;
    }

    void ReplaceOldOutcrops()
    {
        var landmarks = GameObject.Find("Second Island - authored landmarks");
        if (!landmarks) return;
        foreach (string area in new[] { "Swirl Basin and Wafer Ridge", "Sugarford Village" })
        {
            var group = landmarks.transform.Find(area);
            if (!group) continue;
            foreach (Transform child in group)
            {
                if (child.name != "Layered sugarstone") continue;
                Undo.RecordObject(child.gameObject, "Replace old rocks with bedrock and orchard");
                child.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            }
        }
    }

    void Board(Transform at, string title, string details)
    {
        Block(at, "Chalkboard post", wood, new Vector3(0, 1.25f, 0), new Vector3(.32f, 2.7f, .38f), true);
        Block(at, "Wooden chalkboard frame", wood, new Vector3(0, 2.52f, 0), new Vector3(4.95f, 1.80f, .32f), true);
        Block(at, "Painted chalkboard face", slate, new Vector3(0, 2.52f, -.17f), new Vector3(4.67f, 1.54f, .065f), false);
        var lettering = SecondIslandBlackboards.Chalk(at);
        lettering.transform.localPosition = new Vector3(0, 2.55f, -.212f);
        lettering.rectTransform.sizeDelta = new Vector2(4.43f, 1.38f);
        lettering.fontSizeMax = 4.4f;
        lettering.text = "<b>" + title + "</b>\n<size=80%>" + details + "</size>";
    }

    GameObject Signal(Transform station, Vector3 offset)
    {
        var flag = Node(station, "Delivery marker", station.position + offset, 12);
        Block(flag, "Flagpole", wood, Vector3.up * 3.7f, new Vector3(.20f, 7.5f, .2f), false);
        Block(flag, "Ochre trail flag", marker, new Vector3(.78f, 6.73f, 0), new Vector3(1.55f, 1.3f, .09f), false);
        return flag.gameObject;
    }

    static void Block(Transform parent, string name, Material material, Vector3 offset, Vector3 size, bool solid)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = offset;
        block.transform.localScale = size;
        block.GetComponent<MeshRenderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(block.GetComponent<Collider>());
    }

    Transform Site(Transform parent, string name, float x, float z, float yaw = 0)
    {
        if (!TryGround(x, z, out var hit)) throw new InvalidOperationException($"No walkable ground for {name} at ({x}, {z}).");
        return Node(parent, name, hit.point, yaw);
    }

    bool TryGround(float x, float z, out RaycastHit hit)
    {
        var bounds = surface.bounds;
        return surface.Raycast(new Ray(new Vector3(x, bounds.max.y + 2, z), Vector3.down), out hit, bounds.size.y + 4) &&
               hit.normal.y > .72f;
    }

    static Transform Node(Transform parent, string name, Vector3 position, float yaw = 0)
    {
        var node = new GameObject(name).transform;
        node.SetParent(parent, false);
        node.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        return node;
    }

    Transform Area(string name) => Node(root.transform, name, Vector3.zero);
    float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    static Material MaterialAsset(string name, Color color)
    {
        string path = $"{SecondIslandTerrainAuthor.Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
        material.SetFloat("_Smoothness", .16f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
