using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SecondIslandEnvironmentAuthor
{
    const string Prefab = SecondIslandTerrainAuthor.Folder + "/Island landmarks.prefab";
    const string MintAssets = "Assets/Game/Prefabs/Environment/MintGate/";
    const string GrabModels = "Assets/Game/Art/ThirdParty/Grab3D/";
    const string VillageModels = "Assets/Game/Art/ThirdParty/Quaternius Medieval Village/";
    GameObject root;
    Collider terrain;
    Mesh rock, shard;
    Material cream, mint, kiln, glass, brass, amber, wood;
    GameObject gingerbreadHouse, porcelainHouse, timberHouse, lantern, lights, bellTower, marketStand, cart;
    static readonly Vector2[] SurveyShelves =
    {
        new Vector2(-905,1976),new Vector2(-646,2117),new Vector2(-879,1394),new Vector2(-724,1031),
        new Vector2(-245,1113),new Vector2(496,1208),new Vector2(677,1587)
    };

    [MenuItem("Tools/Second Island/Build Rebuilt Island Landmarks")]
    public static void Build()
    {
        var scene=SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path!=SecondIslandTerrainAuthor.ScenePath)
            throw new System.InvalidOperationException("Open the rebuilt Second Island in Edit Mode.");
        new SecondIslandEnvironmentAuthor().BuildScene(scene);
    }

    void BuildScene(Scene scene)
    {
        gingerbreadHouse = Import(GrabModels, "gingerbread-house");
        porcelainHouse = Import(GrabModels, "christmas-village-house");
        lantern = Import(GrabModels, "christmas-lamp-post");
        lights = Import(GrabModels, "christmas-lights");
        timberHouse = Import(VillageModels, "Fantasy House");
        bellTower = Import(VillageModels, "Bell Tower");
        marketStand = Import(VillageModels, "Market Stand");
        cart = Import(VillageModels, "Cart");
        var actor=Object.FindFirstObjectByType<ThirdPersonPlayerController>();
        terrain=actor.GetComponent<MarshmallowIslandExperience>().surface.GetComponent<Collider>();
        rock=AssetDatabase.LoadAssetAtPath<Mesh>(MintAssets+"Mint Gate sculpted sugarstone.asset");
        shard=AssetDatabase.LoadAssetAtPath<Mesh>(MintAssets+"Carved mint crystal.asset");
        cream=AssetDatabase.LoadAssetAtPath<Material>(MintAssets+"Powdered vanilla stone.mat");
        mint=AssetDatabase.LoadAssetAtPath<Material>(MintAssets+"Mint sugarstone.mat");
        glass=AssetDatabase.LoadAssetAtPath<Material>(MintAssets+"Mint crystal enamel.mat");
        brass=AssetDatabase.LoadAssetAtPath<Material>(MintAssets+"Burnished kiln bronze.mat");
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        kiln=Colour("Kiln fired sugarstone",new Color(.45f,.33f,.40f),.19f,Color.black);
        amber=Colour("Warm kiln glass",new Color(1f,.58f,.31f),.48f,new Color(.56f,.19f,.047f));
        wood=Colour("Sugarford painted wood",new Color(.26f,.43f,.38f),.24f,Color.black);
        Material Colour(string name,Color color,float gloss,Color glow)
        {
            var mat=SecondIslandTerrainAuthor.MaterialAt(name,lit);
            mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",gloss);
            if(glow!=Color.black){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",glow);}
            EditorUtility.SetDirty(mat);
            return mat;
        }
        var existing=scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="Second Island - authored landmarks");
        if(existing) Undo.DestroyObjectImmediate(existing);
        root=new GameObject("Second Island - authored landmarks");
        Undo.RegisterCreatedObjectUndo(root,"Author rebuilt island landmarks");
        Village();
        Approach();
        SwirlAndWafer();
        KilnRidges();
        OuterShelves();
        Cloudline();
        SetAtmosphere(scene);
        var garden=scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="Candy Garden - Second Island");
        if(garden)
            foreach(var name in new[]{"Candy grove 1","Candy grove 2","Candy grove 5"})
            {
                var repeated=garden.transform.Find(name);
                if(!repeated)continue;
                Undo.RecordObject(repeated.gameObject,"Replace repeated camp decorations");
                repeated.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(repeated.gameObject);
            }
        var saved=PrefabUtility.SaveAsPrefabAssetAndConnect(root,Prefab,InteractionMode.AutomatedAction);
        if(!saved)throw new System.InvalidOperationException("Landmark prefab could not be saved.");
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new System.InvalidOperationException("Landmark scene could not be saved.");
    }

    Vector3 Ground(float x,float z)
    {
        var bounds=terrain.bounds;
        if(!terrain.Raycast(new Ray(new Vector3(x,bounds.max.y+2,z),Vector3.down),out var hit,bounds.size.y+4))
            throw new System.InvalidOperationException($"No rebuilt ground at {x}, {z}.");
        return hit.point;
    }

    static Transform Node(Transform parent,string name,Vector3 at,float yaw=0)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
        return t;
    }
    Transform Area(string name)=>Node(root.transform,name,Vector3.zero);
    static GameObject Import(string folder, string name)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".glb");
        if (!asset) throw new System.InvalidOperationException("Missing Sugarford model: " + name);
        return asset;
    }

    internal static Bounds MountModel(Transform holder, GameObject asset, float height, float maxWidth, float maxDepth, bool solid)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var renderers = model.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (var mesh in renderers) bounds.Encapsulate(mesh.bounds);
        float scale = Mathf.Min(height / bounds.size.y, maxWidth / bounds.size.x, maxDepth / bounds.size.z);
        model.transform.SetParent(holder, false);
        model.transform.localScale *= scale;
        model.transform.localPosition = -new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;

        if (solid)
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (!filter.sharedMesh || filter.name.Contains("_glow")) continue;
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            }
        return new Bounds(Vector3.up * (bounds.size.y * scale * .5f), bounds.size * scale);
    }

    void ImportedLamp(Transform area, float x, float z, float yaw, float height)
    {
        var holder = Node(area, "Sugarford lantern", Ground(x, z), yaw);
        var fitted = MountModel(holder, lantern, height, 2.2f, 2.2f, false);
        var body = holder.gameObject.AddComponent<CapsuleCollider>();
        body.center = fitted.center;
        body.height = fitted.size.y;
        body.radius = .26f;
    }

    Bounds SetBuilding(Transform holder, GameObject asset, float height, float width, float depth)
    {
        var fitted = MountModel(holder, asset, height, width, depth, true);
        // The terrain slopes beneath some plots. Sink the edge of the plinth into the lowest corner.
        float lowest = holder.position.y;
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            var corner = holder.TransformPoint(new Vector3(x * fitted.extents.x, 0, z * fitted.extents.z));
            lowest = Mathf.Min(lowest, Ground(corner.x, corner.z).y);
        }
        float baseDepth = Mathf.Max(.65f, holder.position.y - lowest + .4f);
        Block(holder, "Buried sugarstone foundation", Vector3.down * (baseDepth * .5f + .07f),
            new Vector3(fitted.size.x * .96f, baseDepth, fitted.size.z * .96f), kiln);
        return fitted;
    }
    static Transform Block(Transform parent,string name,Vector3 local,Vector3 size,Material material,bool solid=true,
        PrimitiveType type=PrimitiveType.Cube)
    {
        var o=GameObject.CreatePrimitive(type);
        o.name=name;o.transform.SetParent(parent,false);o.transform.localPosition=local;o.transform.localScale=size;
        o.GetComponent<MeshRenderer>().sharedMaterial=material;
        if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
        return o.transform;
    }

    static void Shape(Transform holder,Mesh mesh,Material material,Vector3 size,bool solid)
    {
        var model=new GameObject("Mesh").transform;model.SetParent(holder,false);
        var b=mesh.bounds;
        model.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,size.z/b.size.z);
        model.localPosition=-Vector3.Scale(b.center,model.localScale);
        model.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        model.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        if(solid)model.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    void Outcrop(Transform area,float x,float z,Vector3 size,Material color,float yaw,int lean=0)
    {
        var at=Ground(x,z);
        var holder=Node(area,"Layered sugarstone",at+Vector3.up*size.y*.28f,yaw);
        holder.rotation*=Quaternion.Euler(0,0,lean);
        Shape(holder,rock,color,size,true);
    }
    void Crystal(Transform area,Vector3 point,Vector3 size,Material material,int lean)
    {
        var holder=Node(area,"Embedded crystal",point,38+lean);
        holder.rotation*=Quaternion.Euler(12,0,lean);
        Shape(holder,shard,material,size,true);
    }

    void Inscription(Transform parent,string text,Vector3 local,float width,float height)
    {
        var panel=Block(parent,text+" bronze plaque",local,new Vector3(width,height,.28f),brass,false);
        var screen=new GameObject("Engraving",typeof(RectTransform),typeof(Canvas));
        var rect=(RectTransform)screen.transform;
        rect.SetParent(parent,false);rect.localPosition=panel.localPosition+Vector3.back*.16f;
        rect.localScale=Vector3.one*.017f;rect.sizeDelta=new Vector2(width/.017f,height/.017f);
        screen.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
        var label=new GameObject("Letters",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(rect,false);label.rectTransform.anchorMax=Vector2.one;
        label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=40;
        label.fontStyle=FontStyle.Bold;label.text=text;label.alignment=TextAnchor.MiddleCenter;
        label.color=new Color(1,.91f,.72f);label.raycastTarget=false;
    }
    void Beacon(Transform area,float x,float z,float size,Material light)
    {
        var frame=Node(area,"Kiln waypost",Ground(x,z));
        Block(frame,"Footing",new Vector3(0,.35f,0)*size,new Vector3(1.8f,.36f,1.8f)*size,kiln,true,PrimitiveType.Cylinder);
        Block(frame,"Copper stem",new Vector3(0,1.7f,0)*size,new Vector3(.36f,1.65f,.36f)*size,brass,true,PrimitiveType.Cylinder);
        Block(frame,"Kiln light",new Vector3(0,3.35f,0)*size,new Vector3(.75f,.94f,.75f)*size,light,false,PrimitiveType.Sphere);
        Block(frame,"Lantern cap",new Vector3(0,3.86f,0)*size,new Vector3(1.16f,.12f,1.16f)*size,kiln,false,PrimitiveType.Cylinder);
    }

    void Village()
    {
        var area=Area("Sugarford Village");
        var arch=Node(area,"Sugarford welcome frame",Ground(72,1926),-36);
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 at=arch.TransformPoint(new Vector3(side*5.8f,0,0));
            var baseAt=Ground(at.x,at.z);
            var support=Node(area,"Village pier",baseAt,arch.eulerAngles.y);
            Block(support,"Sugarstone footing",new Vector3(0,1.3f,0),new Vector3(2.7f,1.3f,2.7f),cream,true,PrimitiveType.Cylinder);
            Block(support,"Painted post",new Vector3(0,4.8f,0),new Vector3(.86f,3.2f,.86f),wood,true,PrimitiveType.Cylinder);
        }
        Block(arch,"Welcome lintel",new Vector3(0,7.7f,0),new Vector3(13.2f,.64f,.88f),wood,true);
        Inscription(arch,"SUGARFORD",new Vector3(0,7.25f,-.57f),6.7f,1.15f);
        ImportedLamp(area,84,1933,12,4.9f);
        ImportedLamp(area,112,1954,145,4.9f);
        ImportedLamp(area,103,1976,-23,4.7f);
        ImportedLamp(area,114,2002,110,4.7f);
        SetBuilding(Node(area,"Gingerbread dwelling",Ground(67,1960),205),gingerbreadHouse,9.7f,11.5f,11f);
        SetBuilding(Node(area,"Porcelain dwelling",Ground(85,1982),159),porcelainHouse,7.9f,10f,10f);
        SetBuilding(Node(area,"Timber dwelling",Ground(130,1938),142),timberHouse,8.6f,10.6f,10f);
        var cottage=Object.FindFirstObjectByType<CandyHouseMarker>();
        if(cottage)
        {
            var front=Node(area,"Cottage nameplate",cottage.transform.position+new Vector3(-5.1f,0,-7.8f));
            var land=Ground(front.position.x,front.position.z);front.position=land;
            Block(front,"Sign post",new Vector3(0,1.7f,0),new Vector3(.25f,3.4f,.25f),wood,true);
            Inscription(front,"SUGARFORD COTTAGE",new Vector3(0,3.15f,-.19f),4.6f,.95f);
            ImportedLamp(area,cottage.transform.position.x+6.3f,cottage.transform.position.z-6.2f,25,4.8f);
            foreach (int side in new[]{-1,1})
            {
                var at = cottage.transform.TransformPoint(new Vector3(side*8.47f,8.7f,0));
                var eave = Node(area,"Cottage eave lights",at,cottage.transform.eulerAngles.y+side*90f);
                MountModel(eave,lights,1.8f,14.8f,1.05f,false);
            }
        }
        var stalls = Node(area,"Sugarford market stall",Ground(61,1936),-24);
        MountModel(stalls,marketStand,4.8f,6.5f,5.8f,true);
        MountModel(Node(area,"Delivery cart",Ground(68,1934),39),cart,2.9f,4.1f,4.5f,true);
        Tower(area,151,1973);
        Outcrop(area,137,1968,new Vector3(7,3.4f,9),cream,26);
        Outcrop(area,157,1955,new Vector3(10,6.2f,8),kiln,32,-8);
        Outcrop(area,56,1948,new Vector3(8,3.8f,10),mint,43);
    }

    void Tower(Transform area,float x,float z)
    {
        var tower=Node(area,"Abandoned Gravity Kiln",Ground(x,z),-24);
        var fitted=SetBuilding(tower,bellTower,39f,19f,20f);
        var core=Node(tower,"Old gravity crystal",tower.position+Vector3.up*(fitted.max.y+3.0f));
        Shape(core,shard,glass,new Vector3(4.6f,9f,4.6f),true);
        var plaqueAt = tower.TransformPoint(new Vector3(0, 0, -fitted.extents.z - 1.1f));
        var plaque = Node(area,"Gravity Kiln sign",Ground(plaqueAt.x,plaqueAt.z),tower.eulerAngles.y);
        Block(plaque,"Sign post",Vector3.up*1.7f,new Vector3(.25f,3.4f,.25f),wood);
        Inscription(plaque,"THE GRAVITY KILN",new Vector3(0,3.3f,-.23f),6.3f,1.05f);
    }

    void SwirlAndWafer()
    {
        var area=Area("Swirl Basin and Wafer Ridge");
        Outcrop(area,-128,1612,new Vector3(12,7,13),cream,20,10);
        Outcrop(area,-110,1653,new Vector3(15,6,9),mint,22,-11);
        Outcrop(area,-136,1646,new Vector3(8,3.7f,7),mint,30);
        Beacon(area,-111,1624,1.55f,glass);
        var swirl=Node(area,"Swirl Bend nameplate",Ground(-120,1619),-30);
        Block(swirl,"Painted stake",new Vector3(0,2,0),new Vector3(.38f,4,.38f),wood);
        Inscription(swirl,"SWIRL BEND",new Vector3(0,3.9f,-.32f),5.2f,1.12f);
        Outcrop(area,-61,1652,new Vector3(10,9,15),cream,18);
        Outcrop(area,-91,1678,new Vector3(14,5.2f,11),kiln,55);
        Beacon(area,-65,1670,1.54f,amber);
        var wafer=Node(area,"Wafer Ridge nameplate",Ground(-82,1650),-20);
        Block(wafer,"Painted stake",new Vector3(0,2,0),new Vector3(.4f,4,.4f),wood);
        Inscription(wafer,"WAFER RIDGE",new Vector3(0,4.04f,-.32f),5.6f,1.12f);
    }

    void Approach()
    {
        var area = Area("Windward mill and Hollow trail");
        var mill = Import(VillageModels,"Mill");
        var tower = Node(area,"Windward Mill",Ground(-95,1669),-151f);
        SetBuilding(tower,mill,48f,32f,25f);
        var blades = tower.GetComponentsInChildren<MeshFilter>().First(f=>f.name=="Mill_Blades");
        var sweep = blades.GetComponent<MeshCollider>();
        if (sweep) Object.DestroyImmediate(sweep);
        blades.gameObject.AddComponent<IslandWindmill>();
        var geometry = blades.sharedMesh.bounds;
        for (int axis=0;axis<2;axis++)
        {
            var collider = blades.gameObject.AddComponent<BoxCollider>(); collider.center = geometry.center;
            collider.size = new Vector3(geometry.size.x*(axis==0?1f:.18f),geometry.size.y,geometry.size.z*(axis==0?.18f:1f));
        }
        Outcrop(area,-83,1660,new Vector3(11,6.4f,10),mint,32);
        Outcrop(area,-107,1684,new Vector3(14,8.4f,15),cream,72);
        ImportedLamp(area,-104,1671,90,5.3f);

        var fork = Node(area,"Hollow trail sign",Ground(80,1964),-50f);
        Block(fork,"Waypost",Vector3.up*1.6f,new Vector3(.3f,3.2f,.3f),wood);
        Inscription(fork,"MARSHMALLOW HOLLOW",new Vector3(0,3.15f,-.24f),6.5f,1.02f);
        var fence = Import(VillageModels,"Fence");
        MountModel(Node(area,"Hollow trail rail",Ground(91,1968),-23f),fence,2.55f,6.5f,2.4f,true);
        MountModel(Node(area,"Hollow trail rail",Ground(123,1966),72f),fence,2.55f,6.5f,2.4f,true);
        ImportedLamp(area,100,1963,30,5.2f);
        ImportedLamp(area,120,1968,175,5.2f);
        var bend = new[]{new Vector2(87,1962),new Vector2(92,1963),new Vector2(97,1965),new Vector2(103,1967),new Vector2(109,1969)};
        for(int i=0;i<bend.Length;i++)
        {
            var p=bend[i];
            var stone=Node(area,"Half-buried trail stone",Ground(p.x,p.y)+Vector3.up*.025f,-22f+i*11);
            Shape(stone,rock,i%2==0?cream:mint,new Vector3(4.3f,.21f,2.7f),false);
        }
    }

    void KilnRidges()
    {
        var area=Area("Old Kiln Ridge and Bell Crater");
        Outcrop(area,-133,1750,new Vector3(11,14,19),kiln,42,-12);
        Outcrop(area,-74,1768,new Vector3(16,8,18),kiln,72);
        Outcrop(area,-115,1794,new Vector3(12,9,16),cream,85,7);
        Beacon(area,-121,1732,1.36f,amber);
        Beacon(area,-88,1739,1.39f,amber);
        Beacon(area,-128,1796,1.5f,amber);
        var bell=Node(area,"Broken bell marker",Ground(-214,1849));
        Block(bell,"Bell step",new Vector3(0,.8f,0),new Vector3(7.5f,.9f,7.5f),kiln,true,PrimitiveType.Cylinder);
        Block(bell,"Cracked bell shoulder",new Vector3(0,4,0),new Vector3(5.9f,5.7f,5.9f),brass,true,PrimitiveType.Sphere);
        Crystal(area,Ground(-217,1844)+Vector3.up*1.9f,new Vector3(2,4.1f,1.8f),amber,23);
        Outcrop(area,-211,1831,new Vector3(14,7.5f,11),kiln,29,-10);
        Outcrop(area,-154,1866,new Vector3(15,8.5f,13),kiln,25,9);
        Beacon(area,-179,1817,1.47f,amber);
        Beacon(area,-156,1833,1.35f,amber);
    }

    void OuterShelves()
    {
        var area=Area("Outer sugarstone shelves");
        for(int i=0;i<SurveyShelves.Length;i++)
        {
            var p=SurveyShelves[i];
            var at=Ground(p.x,p.y);
            Outcrop(area,p.x+13,p.y+9,new Vector3(15+i%3*3,7+i%4*2,19),i%2==0?mint:cream,23+i*40,i%2==0?8:-12);
            Outcrop(area,p.x-7,p.y+18,new Vector3(10,4.5f,11),kiln,11+i*22);
            Crystal(area,at+Vector3.up*1.9f,new Vector3(2.7f,5.5f,2.2f),i%3==1?amber:glass,24-i*4);
            Crystal(area,Ground(p.x+4.0f,p.y-2.5f)+Vector3.up*.8f,new Vector3(1.55f,2.9f,1.3f),glass,-24);
        }
        // Keep the launch line between these markers open to the floating platforms.
        Beacon(area,-165,2190,1.23f,glass);
        Beacon(area,-133,2190,1.30f,glass);
        Outcrop(area,-179,2173,new Vector3(10,6.3f,14),cream,29);
        Outcrop(area,-118,2175,new Vector3(12,9.1f,13),mint,47);
        Beacon(area,12,1950,1.16f,glass);
        Beacon(area,49,1946,1.22f,glass);
    }

    void Cloudline()
    {
        var area=Area("Underside sugar anchors");
        Vector3[] points=
        {
            new Vector3(-478,2245,1637),new Vector3(-731,2245,1460),new Vector3(416,2260,1440),
            new Vector3(471,2240,1680),new Vector3(-142,2235,2017),new Vector3(-86,2258,1101)
        };
        for(int i=0;i<points.Length;i++)
        {
            var point=points[i];
            if(!terrain.Raycast(new Ray(new Vector3(point.x,terrain.bounds.min.y-5f,point.z),Vector3.up),out var anchor,500f))continue;
            var size=new Vector3(28+i%2*10,82+i%3*16,28);
            Crystal(area,anchor.point-Vector3.up*(size.y*.29f),size,i%2==0?glass:amber,i%2==0?28:-22);
        }
    }

    static void SetAtmosphere(Scene scene)
    {
        var lighting=scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="First Island Sky & Lighting"||o.name=="Marshmallow Island - atmosphere");
        if(lighting)
        {
            Undo.RecordObject(lighting,"Name island atmosphere");
            lighting.name="Marshmallow Island - atmosphere";
            PrefabUtility.RecordPrefabInstancePropertyModifications(lighting);
            var daylight=lighting.GetComponentInChildren<DayNightCycle>(true);
            if(daylight)
            {
                Undo.RecordObject(daylight,"Set the opening daylight");
                daylight.startHour=9.65f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(daylight);
            }
        }
        var clouds=scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="Small Cotton Candy Clouds");
        if(!clouds)return;
        int count=clouds.transform.childCount;
        for(int i=0;i<count;i++)
        {
            var cloud=clouds.transform.GetChild(i);
            float a=i*2*Mathf.PI/count;
            float wave=Mathf.Sin(i*1.94f);
            Undo.RecordObject(cloud,"Arrange the cloudline around the island shell");
            float spread=i%3==0?1.12f:.89f;
            cloud.position=new Vector3(-104+Mathf.Cos(a)*(1350+wave*190)*spread,
                i%7==0?2655+wave*48:2215+wave*103,1534+Mathf.Sin(a)*(1020+wave*175)*spread);
            cloud.localScale=new Vector3(13f+4.7f*(i%5),9.5f+2.1f*(i%3),16f+4.3f*(i%4));
            PrefabUtility.RecordPrefabInstancePropertyModifications(cloud);
        }
    }
}

