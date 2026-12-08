using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class SecondIslandTerrainAuthor
{
    public const string ScenePath = "Assets/Scenes/Second Island/Second Island.unity";
    public const string Folder = "Assets/Game/Prefabs/Environment/RebuiltSecondIsland";
    const string OldMesh = "Assets/Game/Prefabs/Environment/CottonCandyIsland/Models/CottonCandy_Island01_HighRes.obj";
    const string SurfaceMaterial = "Assets/Game/Prefabs/Environment/CottonCandyIsland/CandyReactiveSurface.mat";
    const string StrataTexture = "Assets/Game/Prefabs/Environment/MintGate/Sugarstone strata.asset";
    // Cross-sections describe a broad western shoulder, an eastern terrace and a narrow northern hook.
    static readonly Vector3[] Outline =
    {
        new Vector3(850,-415,-402), new Vector3(875,-570,-155), new Vector3(930,-715,280),
        new Vector3(985,-820,470), new Vector3(1050,-926,655), new Vector3(1120,-996,760),
        new Vector3(1190,-970,808), new Vector3(1280,-931,830), new Vector3(1370,-1023,792),
        new Vector3(1455,-1001,815), new Vector3(1530,-934,847), new Vector3(1645,-908,797),
        new Vector3(1755,-970,736), new Vector3(1850,-1016,654), new Vector3(1940,-981,571),
        new Vector3(2010,-943,476), new Vector3(2080,-823,335), new Vector3(2145,-678,311),
        new Vector3(2180,-462,279), new Vector3(2200,-250,239), new Vector3(2211,-163,210),
        new Vector3(2221,-99,174), new Vector3(2240,-32,128), new Vector3(2265,31,48)
    };

    [MenuItem("Tools/Second Island/Rebuild Floating Island Mesh")]
    public static void Build()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != ScenePath)
            throw new System.InvalidOperationException("Open the Second Island scene in Edit Mode.");
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Game/Prefabs/Environment", "RebuiltSecondIsland");
        var actor = Object.FindFirstObjectByType<ThirdPersonPlayerController>();
        var experience = actor.GetComponent<MarshmallowIslandExperience>();
        var filter = experience.surface.GetComponent<MeshFilter>();
        var terrain = filter.GetComponent<MeshCollider>();
        var source = new GameObject("Temporary original terrain sampler");
        source.hideFlags = HideFlags.DontSave;
        source.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
        source.transform.localScale = filter.transform.lossyScale;
        var original = source.AddComponent<MeshCollider>();
        original.sharedMesh = AssetDatabase.LoadAllAssetsAtPath(OldMesh).OfType<Mesh>().First();
        GameObject previousObject = null;
        Mesh previousMesh = null;
        Collider previous = original;
        if (terrain.sharedMesh != original.sharedMesh)
        {
            previousObject = Object.Instantiate(source);
            previousMesh = Object.Instantiate(terrain.sharedMesh);
            var previousCollider = previousObject.GetComponent<MeshCollider>();
            previousCollider.sharedMesh = previousMesh;
            previous = previousCollider;
        }
        Physics.SyncTransforms();
        try
        {
            var mesh = Generate(filter.transform, original);
            var asset = SaveMesh(mesh);
            Undo.RecordObjects(new Object[] { filter, terrain, experience.surface }, "Replace Second Island terrain");
            filter.sharedMesh = asset;
            terrain.sharedMesh = null;
            terrain.sharedMesh = asset;
            experience.surface.sharedMaterials = MakeMaterials();
            Record(filter); Record(terrain); Record(experience.surface);

            var mainRoot = filter.transform.root.gameObject;
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(mainRoot))
                PrefabUtility.UnpackPrefabInstance(mainRoot, PrefabUnpackMode.Completely, InteractionMode.UserAction);
            Undo.RecordObject(mainRoot, "Name rebuilt island");
            mainRoot.name = "Marshmallow Island - rebuilt shell";
            Record(mainRoot);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root == mainRoot || !root.name.StartsWith("Island_01_CottonCandy")) continue;
                Undo.DestroyObjectImmediate(root);
            }
            Physics.SyncTransforms();
            Reground(actor, previous, terrain);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Could not save rebuilt Second Island.");
            Debug.Log($"[Second Island] Rebuilt closed terrain, {asset.vertexCount:N0} vertices and {asset.subMeshCount} strata materials.");
        }
        finally
        {
            Object.DestroyImmediate(source);
            if (previousObject) Object.DestroyImmediate(previousObject);
            if (previousMesh) Object.DestroyImmediate(previousMesh);
        }
    }

    static void Record(Object target)
    {
        PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        EditorUtility.SetDirty(target);
    }

    static Vector2 Edge(float z)
    {
        int i=0;
        while (i<Outline.Length-2 && z>Outline[i+1].x) i++;
        var a=Outline[Mathf.Max(0,i-1)];
        var b=Outline[i];
        var c=Outline[i+1];
        var d=Outline[Mathf.Min(Outline.Length-1,i+2)];
        float t=Mathf.InverseLerp(b.x,c.x,z);
        Vector2 XY(Vector3 v)=>new Vector2(v.y,v.z);
        Vector2 p=XY(b),q=XY(c);
        // Limited cubic interpolation keeps the four shelf transitions rounded.
        float dt=c.x-b.x;
        Vector2 m=(XY(c)-XY(a))*dt/Mathf.Max(1f,c.x-a.x);
        Vector2 n=(XY(d)-XY(b))*dt/Mathf.Max(1f,d.x-b.x);
        float t2=t*t,t3=t2*t;
        Vector2 edge=(2*t3-3*t2+1)*p+(t3-2*t2+t)*m+(-2*t3+3*t2)*q+(t3-t2)*n;
        float fade=Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(z-850,2265-z)/70f));
        edge.x += Mathf.Sin(z*.037f)*7f*fade;
        edge.y += Mathf.Sin(z*.041f+.7f)*6f*fade;
        return edge;
    }

    static bool Ground(Collider collider,float x,float z,out RaycastHit hit)
    {
        return collider.Raycast(new Ray(new Vector3(x,2820,z),Vector3.down),out hit,790);
    }

    static float SurfaceHeight(Collider source,float x,float z,Vector2 edge)
    {
        float distance=Mathf.Min(Mathf.Min(x-edge.x,edge.y-x),Mathf.Min(z-850,2265-z));
        float lip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,140f,distance));
        float Rise(float cx,float cz,float width,float length)
        {
            float u=(x-cx)/width,v=(z-cz)/length;
            return Mathf.Exp(-u*u-v*v);
        }
        float swell=64f*Rise(-740,1700,360,365)+48f*Rise(-770,1130,310,245)+
            75f*Rise(538,1430,350,320)+45f*Rise(400,1825,255,285);
        float drift=18f*(Mathf.PerlinNoise(x*.0027f+19,z*.0027f+11)-.5f)+
            5f*(Mathf.PerlinNoise(x*.015f+4,z*.015f+39)-.5f);
        float outer=2390f+swell+drift+32f*lip;

        // Keep the combat and traversal network close to its existing world-space elevations.
        float gameplay=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(270,670,Mathf.Abs(x+20))))*
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(1260,1530,z));
        // The northern lip reaches right up to the Drifting Path take-off.
        float takeoff=1-Mathf.SmoothStep(0,1,Vector2.Distance(new Vector2(x,z),new Vector2(-151,2198))/48f);
        float route=Mathf.Max(gameplay,takeoff);
        if (route<=0 || !Ground(source,x,z,out var sample)) return outer;
        // Taper any legacy cliffs into the new outer ridges without affecting the central paths.
        float delta=sample.point.y-outer;
        float limit=Mathf.Lerp(48f,420f,route*route);
        return outer+Mathf.Clamp(delta,-limit,limit)*route;
    }

    static Mesh Generate(Transform local,Collider source)
    {
        const int rows=354,columns=270,sideColumns=56;
        int stride=columns+1;
        var world=new List<Vector3>((rows+1)*stride+7*(rows+columns)*2);
        var uv=new List<Vector2>(world.Capacity);
        var top=new List<int>(rows*columns*6);
        for(int row=0;row<=rows;row++)
        {
            float z=Mathf.Lerp(850,2265,row/(float)rows);
            Vector2 edge=Edge(z);
            float padding=(edge.y-edge.x)*.15f;
            float left=Mathf.Clamp(-255,edge.x+padding,edge.y-padding);
            float right=Mathf.Clamp(260,left,edge.y-padding);
            // Retain dense triangles near all player paths and let the remote lobes use a lower density.
            for(int col=0;col<=columns;col++)
            {
                float x=col<=sideColumns?Mathf.Lerp(edge.x,left,col/(float)sideColumns):
                    col<=columns-sideColumns?Mathf.Lerp(left,right,(col-sideColumns)/(float)(columns-2*sideColumns)):
                    Mathf.Lerp(right,edge.y,(col-columns+sideColumns)/(float)sideColumns);
                if (right-left<1f) x=Mathf.Lerp(edge.x,edge.y,col/(float)columns);
                world.Add(new Vector3(x,SurfaceHeight(source,x,z,edge),z));
                uv.Add(new Vector2(x*.08f,z*.08f));
                if(row==0||col==0)continue;
                int a=(row-1)*stride+col-1,b=a+1,c=a+stride,d=c+1;
                top.Add(a);top.Add(c);top.Add(b);
                top.Add(b);top.Add(c);top.Add(d);
            }
        }
        var border=new List<int>();
        for(int x=0;x<=columns;x++)border.Add(x);
        for(int z=1;z<=rows;z++)border.Add(z*stride+columns);
        for(int x=columns-1;x>=0;x--)border.Add(rows*stride+x);
        for(int z=rows-1;z>0;z--)border.Add(z*stride);

        float[] scales={1f,1.009f,.978f,.934f,.83f,.66f,.42f,.16f};
        float[] depths={0,14,46,83,129,195,267,345};
        var strata=new[]{new List<int>(),new List<int>(),new List<int>()};
        int rim=world.Count,count=border.Count;
        for(int ring=0;ring<scales.Length;ring++)
        for(int col=0;col<=count;col++)
        {
            var p=world[border[col%count]];
            float a=col/(float)count;
            float noise=Mathf.Sin(a*Mathf.PI*28f)*3.7f+Mathf.Cos(a*Mathf.PI*12f)*6f;
            float spread=scales[ring]*(1+(ring==0?0:.018f*Mathf.Sin(a*Mathf.PI*18f+ring*.32f)));
            float lower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,7,ring));
            world.Add(new Vector3(Mathf.Lerp(-109,p.x,spread),
                Mathf.Lerp(p.y,2412f,lower)-depths[ring]+noise*(ring==0?0:Mathf.Min(1f,ring*.42f)),
                Mathf.Lerp(1520,p.z,spread)));
            uv.Add(new Vector2(a*24f,ring*.55f));
            if(ring==0||col==0)continue;
            var triangles=strata[ring<=2?0:ring<=4?1:2];
            int previous=rim+(ring-1)*(count+1)+col-1,current=previous+count+1;
            triangles.Add(previous);triangles.Add(previous+1);triangles.Add(current);
            triangles.Add(previous+1);triangles.Add(current+1);triangles.Add(current);
        }
        int cap=world.Count;
        world.Add(new Vector3(-109,2045,1520));uv.Add(Vector2.zero);
        int last=rim+(scales.Length-1)*(count+1);
        for(int i=0;i<count;i++){strata[2].Add(last+i);strata[2].Add(last+i+1);strata[2].Add(cap);}

        var mesh=new Mesh {name="Marshmallow Island - closed geological shell",indexFormat=IndexFormat.UInt32,subMeshCount=4};
        var points=new Vector3[world.Count];
        for(int i=0;i<points.Length;i++)points[i]=local.InverseTransformPoint(world[i]);
        mesh.vertices=points;mesh.SetUVs(0,uv);mesh.SetTriangles(top,0,false);
        for(int i=0;i<3;i++)mesh.SetTriangles(strata[i],i+1,false);
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh SaveMesh(Mesh mesh)
    {
        string path=Folder+"/Floating island shell.asset";
        var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!asset){AssetDatabase.CreateAsset(mesh,path);return mesh;}
        EditorUtility.CopySerialized(mesh,asset);EditorUtility.SetDirty(asset);
        Object.DestroyImmediate(mesh);return asset;
    }

    static Material[] MakeMaterials()
    {
        var source=AssetDatabase.LoadAssetAtPath<Material>(SurfaceMaterial);
        var surface=MaterialAt("Marshmallow crown",source.shader);
        surface.CopyPropertiesFromMaterial(source);surface.SetFloat("_RebuiltIsland",1);EditorUtility.SetDirty(surface);
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(StrataTexture);
        Material Band(string name,Color color,float shine)
        {
            var material=MaterialAt(name,lit);
            material.SetColor("_BaseColor",color);material.SetFloat("_Smoothness",shine);
            if(texture)material.SetTexture("_BaseMap",texture);
            EditorUtility.SetDirty(material);return material;
        }
        return new[]{surface,
            Band("Vanilla sugarstone ledges",new Color(.78f,.61f,.50f),.28f),
            Band("Amber crystal seam",new Color(.73f,.37f,.22f),.46f),
            Band("Violet kiln bedrock",new Color(.27f,.24f,.37f),.24f)};
    }

    public static Material MaterialAt(string name,Shader shader)
    {
        string path=Folder+"/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){material=new Material(shader){name=name};AssetDatabase.CreateAsset(material,path);}
        return material;
    }

    static void Reground(ThirdPersonPlayerController actor,Collider before,Collider after)
    {
        void Move(Transform t,float? offset=null)
        {
            var at=t.position;
            if(!Ground(after,at.x,at.z,out var floor))return;
            float rise=offset??(Ground(before,at.x,at.z,out var prior)?at.y-prior.point.y:0f);
            Undo.RecordObject(t,"Reseat island gameplay object");
            t.position=new Vector3(at.x,floor.point.y+rise,at.z);
            Record(t);
        }
        Move(actor.transform);
        var camp=Object.FindFirstObjectByType<GravityWristbandReward>();
        foreach(var enemy in camp.enemyRoot.GetComponentsInChildren<MarshmallowEnemyHealth>(true))Move(enemy.transform);
        var hunt=Object.FindFirstObjectByType<CandyHuntQuest>();
        if(hunt && hunt.candies.Length>3)
        {
            Undo.RecordObject(hunt.candies[3],"Move the northwest candy onto the new ridge");
            hunt.candies[3].position=new Vector3(-648,2440,2130);
            Record(hunt.candies[3]);
            foreach(var candy in hunt.candies)if(candy)Move(candy,1.45f);
            if(hunt.fairy)Move(hunt.fairy);
        }
        var cottage=Object.FindFirstObjectByType<CandyHouseMarker>();
        if(cottage)Move(cottage.transform);
        var pig=Object.FindFirstObjectByType<ZhuBaJieVisualOnly>();
        if(pig)Move(pig.transform,.05f);
        var opening=Object.FindFirstObjectByType<SecondIslandArrivalTrail>();
        if(opening)Move(opening.transform);
        var ferry=Object.FindFirstObjectByType<MarshmallowChallengeGuide>();
        if(ferry)Move(ferry.transform);
        var board=Object.FindFirstObjectByType<SkyboardReward>();
        if(board)
        {
            var sign=SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(o=>o.name=="Marshmallow Challenge Blackboard");
            if(sign)Move(sign.transform);
        }
        var fairy=SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(o=>o.name=="Neal Fairy");
        if(fairy)Move(fairy.transform);
    }
}

