// Local authoring pass: changes only existing Environment grass renderers/transforms.
if(Application.isPlaying)throw new System.Exception("Stop Play Mode before authoring grass");
const string scenePath="Assets/Scenes/First Island/Environment.unity";
string folder=System.IO.Path.Combine(Application.dataPath,"../Temp/CombatReadability-20261020");
System.IO.Directory.CreateDirectory(folder);
if(System.IO.File.Exists(System.IO.Path.Combine(folder,"applied-report.json")))
    throw new System.Exception("This pass was already applied. Restore its recorded baseline before applying again.");
var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
if(!scene.IsValid() || !scene.isLoaded || scene.isDirty)throw new System.Exception("A clean, loaded Environment scene is required");
System.IO.File.Copy(scenePath,System.IO.Path.Combine(folder,"Environment.before.unity"),true);
var zones=new[]{
    new{name="Capri",center=new Vector3(238.95f,0,498.18f),core=42f,outer=68f},
    new{name="Nailong",center=new Vector3(18,0,868),core=38f,outer=60f},
    new{name="Bombardino",center=new Vector3(108.6f,0,635.9f),core=80f,outer=115f}};
var utility=System.AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("GrassPlacementTools")).First(t=>t!=null);
var roots=(System.Collections.Generic.List<Transform>)utility.GetMethod("FindGrass",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{scene});
float Distance(Bounds b,Vector3 point)
{
    float x=Mathf.Max(0,Mathf.Abs(b.center.x-point.x)-b.extents.x);
    float z=Mathf.Max(0,Mathf.Abs(b.center.z-point.z)-b.extents.z);
    return Mathf.Sqrt(x*x+z*z);
}
float Hash(string id)
{
    uint hash=2166136261;foreach(char c in id){hash^=c;hash*=16777619;}
    hash^=hash>>16;hash*=2246822519;hash^=hash>>13;
    return (hash&0xffffff)/(float)0x1000000;
}
var changes=new System.Collections.Generic.List<object>();
float[] V(Vector3 v)=>new[]{v.x,v.y,v.z};
var counts=zones.ToDictionary(z=>z.name,z=>new int[3]); // edited, hidden, shortened
int candidates=0,changed=0;float largestAnchorError=0,largestHeightError=0;
int undo=UnityEditor.Undo.GetCurrentGroup();UnityEditor.Undo.SetCurrentGroupName("Improve combat grass readability");
foreach(var root in roots)
{
    string rootId=null;
    foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
    {
        if(!renderer.enabled || !renderer.gameObject.activeInHierarchy)continue;
        bool scatter=renderer.name=="rostlinka_7c_scater";
        bool blade=renderer.name=="rostlinka_07c";
        bool cover=renderer.name=="Forest001";
        if(!scatter && !blade && !cover)continue;
        var zone=zones.Select(z=>new{zone=z,distance=Distance(renderer.bounds,z.center)})
            .Where(z=>z.distance<z.zone.outer).OrderBy(z=>z.distance/z.zone.outer).FirstOrDefault();
        if(zone==null)continue;
        candidates++;
        var transform=renderer.transform;var mesh=renderer.GetComponent<MeshFilter>()?.sharedMesh;
        if(mesh==null || transform.GetComponentsInChildren<Collider>(true).Length>0)continue;
        // FBX grass uses local Z as its upright axis. Derive it instead of
        // flattening the whole tilted prefab (which would move ground/rocks).
        int axis=0;float projection=0;
        for(int a=0;a<3;a++)
        {
            var unit=Vector3.zero;unit[a]=1;
            float value=Vector3.Dot(transform.TransformVector(unit),root.up);
            if(Mathf.Abs(value)>Mathf.Abs(projection)){projection=value;axis=a;}
        }
        if(Mathf.Abs(projection)<.000001f)continue;
        float originalHeight=mesh.bounds.size[axis]*Mathf.Abs(projection);
        float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(zone.zone.core,zone.zone.outer,zone.distance));
        float target=Mathf.Lerp(cover?.20f:.35f,originalHeight,blend);
        float factor=Mathf.Min(1,target/Mathf.Max(.001f,originalHeight));
        rootId??=UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(root).ToString();
        float keep=cover?1:Mathf.Lerp(scatter?.28f:.45f,1,blend);
        bool visible=Hash(rootId)<keep;
        if(visible && factor>.99999f)continue;
        var oldScale=transform.localScale;var oldPosition=transform.localPosition;
        float anchor=projection>=0?mesh.bounds.min[axis]:mesh.bounds.max[axis];
        var localAnchor=Vector3.zero;localAnchor[axis]=anchor;
        Vector3 beforeAnchor=transform.TransformPoint(localAnchor);
        var scale=oldScale;scale[axis]*=factor;
        var correction=Vector3.zero;correction[axis]=(oldScale[axis]-scale[axis])*anchor;
        UnityEditor.Undo.RecordObject(transform,"Shorten combat grass");
        UnityEditor.Undo.RecordObject(renderer,"Thin combat grass");
        transform.localScale=scale;
        transform.localPosition=oldPosition+transform.localRotation*correction;
        renderer.enabled=visible;
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(transform);
        UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        float anchorError=Vector3.Distance(beforeAnchor,transform.TransformPoint(localAnchor));
        largestAnchorError=Mathf.Max(largestAnchorError,anchorError);
        largestHeightError=Mathf.Max(largestHeightError,originalHeight*factor-target);
        counts[zone.zone.name][0]++;if(!visible)counts[zone.zone.name][1]++;if(factor<.99999f)counts[zone.zone.name][2]++;
        changes.Add(new{id=UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(transform).ToString(),rootId,renderer=renderer.name,zone=zone.zone.name,
            oldPosition=V(oldPosition),oldScale=V(oldScale),oldEnabled=true,newPosition=V(transform.localPosition),newScale=V(scale),newEnabled=visible,
            originalHeight,targetHeight=target,height=originalHeight*factor,anchorError});
        changed++;
    }
}
if(changed==0)throw new System.Exception("No combat grass was found");
if(largestAnchorError>.001f || largestHeightError>.001f)
{
    UnityEditor.Undo.RevertAllDownToGroup(undo);
    throw new System.Exception("Grass grounding/height validation failed; reverted");
}
UnityEditor.Undo.CollapseUndoOperations(undo);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
if(!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))throw new System.Exception("Environment save failed");
var report=new{scene=scenePath,candidates,changed,largestAnchorError,largestHeightError,
    zones=zones.Select(z=>new{z.name,center=V(z.center),z.core,z.outer,edited=counts[z.name][0],hidden=counts[z.name][1],shortened=counts[z.name][2]}).ToArray(),changes};
System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"applied-report.json"),Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
return new{changed,largestAnchorError,zones=report.zones};
