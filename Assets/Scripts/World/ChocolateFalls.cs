using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways,DisallowMultipleComponent]
public sealed class ChocolateFalls : MonoBehaviour
{
    public Material chocolate;
    [Min(4)]public float width=34;
    [Min(8)]public float drop=68;
    [Min(3)]public float lipDepth=15;
    [Min(5)]public float outflowReach=40;
    [Min(8)]public float poolRadius=28;
    [Min(.1f)]public float flowSpeed=1.2f;
    public bool sound=true;
    // World-space path down the actual mountainside (raycast-fitted, never airborne).
    readonly System.Collections.Generic.List<Vector3> flowPath = new System.Collections.Generic.List<Vector3>();
    static readonly Vector3 Summit = new Vector3(-338f, 2660.42f, 1642f);
    static readonly Vector3 Basin = new Vector3(-543.09f, 2549.16f, 1815.15f);
    // Quad the user marked with four clicks (xz footprint), split into two triangles.
    static readonly Vector2 QuadA = new Vector2(-434.00f, 1994.37f);
    static readonly Vector2 QuadB = new Vector2(-361.91f, 1720.40f);
    static readonly Vector2 QuadC = new Vector2(-673.44f, 1615.45f);
    static readonly Vector2 QuadD = new Vector2(-702.48f, 1930.60f);
    static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x-b.x)*(a.y-b.y)-(a.x-b.x)*(p.y-b.y);
        float d2 = (p.x-c.x)*(b.y-c.y)-(b.x-c.x)*(p.y-c.y);
        float d3 = (p.x-a.x)*(c.y-a.y)-(c.x-a.x)*(p.y-a.y);
        bool neg = (d1<0)||(d2<0)||(d3<0);
        bool pos = (d1>0)||(d2>0)||(d3>0);
        return !(neg && pos);
    }
    static bool InQuad(Vector2 p)
    {
        return InTri(p, QuadA, QuadB, QuadC) || InTri(p, QuadA, QuadC, QuadD);
    }
    Vector3[] trackPoints = new Vector3[0];
    void CollectTracks()
    {
        var list = new System.Collections.Generic.List<Vector3>();
        foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(t.name.Contains("Tracks")) list.Add(t.position);
        trackPoints = list.ToArray();
    }
    float DistanceToTracks(Vector3 world)
    {
        float best = float.MaxValue;
        foreach(var tp in trackPoints)
            best = Mathf.Min(best, Vector2.Distance(new Vector2(world.x,world.z), new Vector2(tp.x,tp.z)));
        return best;
    }
    readonly List<GameObject> pieces=new List<GameObject>();
    readonly List<Mesh> meshes=new List<Mesh>();
    Material fallback;
    Collider groundSurface;
    MaterialPropertyBlock block;
    Renderer curtain,pool;
    AudioClip soundClip;
    bool rebuild=true;
    void OnEnable(){rebuild=true;}
    void OnValidate(){rebuild=true;}
    void Update()
    {
        if(!gameObject.scene.IsValid())return;
        if(rebuild){rebuild=false;Build();}
        if(block==null)block=new MaterialPropertyBlock();
        float time=Time.time;
#if UNITY_EDITOR
        if(!Application.isPlaying)time=(float)UnityEditor.EditorApplication.timeSinceStartup;
#endif
        block.SetFloat("_FlowTime",time);
        block.SetVector("_Impact",new Vector4(0,outflowReach*.14f,0,0));
        block.SetFloat("_FlowSpeed",flowSpeed);
        block.SetFloat("_Pool",0);
        if(curtain)curtain.SetPropertyBlock(block);
        block.SetFloat("_Pool",1);
        if(pool)pool.SetPropertyBlock(block);
    }
    void Clear()
    {
        foreach(var go in pieces)if(go)Dispose(go);pieces.Clear();
        foreach(var mesh in meshes)if(mesh)Dispose(mesh);meshes.Clear();
        if(soundClip){Dispose(soundClip);soundClip=null;}
        if(fallback){Dispose(fallback);fallback=null;}
    }
    static void Dispose(Object item){if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}
    GameObject Part(string name)
    {
        var go=new GameObject(name);go.hideFlags=HideFlags.DontSave;
        go.transform.SetParent(transform,false);pieces.Add(go);return go;
    }
    Renderer Surface(string name,Mesh mesh,Material material)
    {
        meshes.Add(mesh);
        var go=Part(name);go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        return renderer;
    }
    Material Liquid()
    {
        if(chocolate)return chocolate;
        var shader=Shader.Find("DarkBrine/Flowing Chocolate");
        if(!shader)return null;
        fallback=new Material(shader){name="Chocolate falls preview",hideFlags=HideFlags.DontSave};
        return fallback;
    }
    void Build()
    {
        Clear();
        var island=GameObject.Find("CottonCandy_HighRes");
        groundSurface=island?island.GetComponentInChildren<Collider>():null;
        CollectTracks();
        BuildFlowPath();
        var material=Liquid();if(!material)return;
        curtain=Surface("Cocoa falls - flowing curtain",MakeCurtain(),material);
        pool=Surface("Cocoa falls - rippling basin",MakePool(),material);
        var volume=Part("Cocoa falls - liquid contact");
        var trigger=volume.AddComponent<BoxCollider>();trigger.isTrigger=true;
        trigger.center=new Vector3(0,-drop*.5f,outflowReach*.5f);
        trigger.size=new Vector3(width,drop+3,lipDepth+outflowReach+10);
        var basin=Part("Cocoa falls - basin contact");
        var basinTrigger=basin.AddComponent<BoxCollider>();basinTrigger.isTrigger=true;
        basinTrigger.center=new Vector3(0,-drop-.7f,outflowReach+8);
        basinTrigger.size=new Vector3(poolRadius*2,3,poolRadius*1.6f);
        if(Application.isPlaying){MakeDroplets(material);if(sound)MakeSound();}
    }
    void BuildFlowPath()
    {
        flowPath.Clear();
        if(groundSurface==null)return;
        Vector3 p = Summit;
        Vector3 track = new Vector3(-496.48f, 2609.70f, 1605.16f);
        flowPath.Add(transform.InverseTransformPoint(p));
        for(int step=0;step<400;step++)
        {
            const float d = 4f;
            float hx = GroundWorld(p + new Vector3(d,0,0)) - GroundWorld(p - new Vector3(d,0,0));
            float hz = GroundWorld(p + new Vector3(0,0,d)) - GroundWorld(p - new Vector3(0,0,d));
            Vector3 downhill = new Vector3(-hx, 0, -hz);
            Vector3 toBasin = Basin - p; toBasin.y = 0;
            Vector3 dir = (toBasin.normalized * 1.3f + (downhill.sqrMagnitude > .0001f ? downhill.normalized : toBasin.normalized) * 0.7f).normalized;
            p += dir * 1.5f;
            p.y = GroundWorld(p);
            flowPath.Add(transform.InverseTransformPoint(p));
            // Stop at the quad's upper edge so the falls pour into the lake, not over it.
            if(p.z >= QuadA.y - 50f) break;
        }
        // No artificial vertical pillars: the sheet simply follows the terrain.
    }
    float GroundWorld(Vector3 world)
    {
        // Prefer the visual island terrain the player actually sees (its collider shares
        // the render mesh). Rocks/props above it must not push the chocolate upwards.
        if(groundSurface != null && groundSurface.Raycast(new Ray(new Vector3(world.x, 3000f, world.z), Vector3.down), out var islandHit, 1200))
            return islandHit.point.y + .85f;
        // Fallback for areas outside the island collider; ignore our own triggers.
        if(Physics.Raycast(new Vector3(world.x, 3000f, world.z), Vector3.down, out var hit, 1200, ~0, QueryTriggerInteraction.Ignore))
            return hit.point.y + .85f;
        return world.y;
    }
    Vector3 CurtainPath(float t)
    {
        if(flowPath.Count < 2) return Vector3.zero;
        float f = Mathf.Clamp01(t) * (flowPath.Count - 1);
        int i = Mathf.Min(flowPath.Count - 2, Mathf.FloorToInt(f));
        return Vector3.Lerp(flowPath[i], flowPath[i + 1], f - i);
    }
    Mesh MakeCurtain()
    {
        const int columns=96,rows=160;
        var vertices=new Vector3[(columns+1)*(rows+1)];
        var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];
        var triangles=new int[columns*rows*6];
        for(int y=0;y<=rows;y++)
        {
            float t=y/(float)rows,fall=Mathf.Clamp01((t-.18f)/.82f);
            Vector3 path=CurtainPath(t);
            Vector3 tangent=(CurtainPath(Mathf.Min(1,t+.002f))-CurtainPath(Mathf.Max(0,t-.002f))).normalized;
            Vector3 normal=new Vector3(0,tangent.z,-tangent.y);
            // A falling sheet, not a tube: it widens slightly, then fans out at the base.
            float w=width*(1f+.10f*fall+.28f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,fall)));
            // Narrow near any track so the sheet never floods across the rails.
            Vector3 pathWorld=transform.TransformPoint(path);
            float railDist=DistanceToTracks(pathWorld);
            w=Mathf.Min(w,Mathf.Max(12f,railDist*1.8f));
            for(int x=0;x<=columns;x++)
            {
                float u=x/(float)columns;
                float side=(u-.5f)*w;
                Vector3 v=path+Vector3.right*side;
                // Convert to WORLD space before raycasting: v is authored in the prefab's
                // local space, and GroundWorld expects world coordinates.
                v=transform.TransformPoint(v);
                v.y=GroundWorld(v);
                v=transform.InverseTransformPoint(v);
                // Small flow ripples on top of the fitted surface (kept subtle).
                v.y+=(Mathf.Sin(u*Mathf.PI*3f+fall*2.2f)*.35f+Mathf.Sin(u*29f+fall*9f)*.15f)*(.2f+fall*.5f);
                int i=y*(columns+1)+x;
                vertices[i]=v;uv[i]=new Vector2(u*width*.18f,t*drop*.15f);
                colors[i]=new Color(Mathf.SmoothStep(0,1,Mathf.InverseLerp(.80f,1,t)),0,0,1);
            }
        }
        int at=0;
        for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
        {
            int i=y*(columns+1)+x;
            triangles[at++]=i;triangles[at++]=i+columns+1;triangles[at++]=i+1;
            triangles[at++]=i+1;triangles[at++]=i+columns+1;triangles[at++]=i+columns+2;
        }
        return Finish("Flowing chocolate curtain",vertices,uv,colors,triangles);
    }
    Mesh MakePool()
    {
        // Chocolate spread over the basin floor, following the terrain itself (NOT a
        // flat floating plane). Each vertex is raycast-fitted; higher knolls stay dry
        // so they never turn into spires, and there is no hovering sheet.
        // Lake = the quad the user marked with four clicks, fully filled.
        const float step=4f;
        float minX=Mathf.Min(QuadA.x,Mathf.Min(QuadB.x,Mathf.Min(QuadC.x,QuadD.x)));
        float maxX=Mathf.Max(QuadA.x,Mathf.Max(QuadB.x,Mathf.Max(QuadC.x,QuadD.x)));
        float minZ=Mathf.Min(QuadA.y,Mathf.Min(QuadB.y,Mathf.Min(QuadC.y,QuadD.y)));
        float maxZ=Mathf.Max(QuadA.y,Mathf.Max(QuadB.y,Mathf.Max(QuadC.y,QuadD.y)));
        var vertices=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var colors=new System.Collections.Generic.List<Color>();
        var triangles=new System.Collections.Generic.List<int>();
        Vector3 end = flowPath.Count>0 ? transform.TransformPoint(flowPath[flowPath.Count-1]) : Vector3.zero;
        for(float x=minX;x<maxX;x+=step)for(float z=minZ;z<maxZ;z+=step)
        {
            if(!InQuad(new Vector2(x,z))) continue; // inside the marked quad only
            if(DistanceToTracks(new Vector3(x,0,z)) < 8f) continue; // keep the rails dry
            float h00=GroundWorld(new Vector3(x,0,z));
            float h10=GroundWorld(new Vector3(x+step,0,z));
            float h01=GroundWorld(new Vector3(x,0,z+step));
            float h11=GroundWorld(new Vector3(x+step,0,z+step));
            int b=vertices.Count;
            Vector3[] quad={new Vector3(x,h00,z),new Vector3(x+step,h10,z),new Vector3(x,h01,z+step),new Vector3(x+step,h11,z+step)};
            foreach(var q0 in quad)
            {
                Vector3 q = q0;
                q.y += .45f; // thin chocolate layer hugging the terrain
                vertices.Add(transform.InverseTransformPoint(q));
                uv.Add(new Vector2(q.x*.14f,q.z*.14f));
                float impact=new Vector2(q.x-end.x,q.z-end.z).magnitude;
                colors.Add(new Color(Mathf.Exp(-impact*.06f),0,0,1));
            }
            triangles.Add(b);triangles.Add(b+2);triangles.Add(b+1);
            triangles.Add(b+1);triangles.Add(b+2);triangles.Add(b+3);
        }
        var mesh=new Mesh{name="Chocolate lake",hideFlags=HideFlags.DontSave};
        mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }
    float GroundHeight(Vector3 local)
    {
        if(!groundSurface)return local.y+.15f;
        Vector3 world=transform.TransformPoint(local);
        if(groundSurface.Raycast(new Ray(new Vector3(world.x,groundSurface.bounds.max.y+30,world.z),Vector3.down),out var hit,groundSurface.bounds.size.y+80))
            return transform.InverseTransformPoint(hit.point+Vector3.up*.18f).y;
        return local.y+.15f;
    }
    Mesh Finish(string name,Vector3[] vertices,Vector2[] uv,Color[] colors,int[] triangles)
    {
        var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
        mesh.vertices=vertices;mesh.uv=uv;mesh.colors=colors;mesh.triangles=triangles;
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
    }
    void MakeDroplets(Material material)
    {
        var go=Part("Cocoa falls - splash droplets");go.transform.localPosition=new Vector3(0,GroundHeight(new Vector3(0,-drop,outflowReach))+.2f,outflowReach);
        go.transform.localRotation=Quaternion.Euler(-90,0,0);
        var particles=go.AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=particles.main;main.playOnAwake=false;main.duration=3;main.loop=true;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.7f,1.5f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(3,8);main.startSize=new ParticleSystem.MinMaxCurve(.12f,.5f);
        main.gravityModifier=1;main.maxParticles=90;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=particles.emission;emission.rateOverTime=38;
        var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=65;shape.radius=width*.3f;
        var renderer=particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode=ParticleSystemRenderMode.Mesh;renderer.mesh=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
        renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;particles.Play();
    }
    void MakeSound()
    {
        const int rate=22050,count=rate*4;
        var samples=new float[count];var random=new System.Random(906);
        float low=0;
        for(int i=0;i<count;i++)
        {
            float white=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,white,.045f);
            samples[i]=low*.55f+Mathf.Sin(i*2*Mathf.PI*83/rate)*.013f;
        }
        // Crossfade the boundary so the loop never clicks.
        for(int i=0;i<512;i++){float t=i/511f;float a=samples[i],b=samples[count-512+i];samples[count-512+i]=Mathf.Lerp(b,a,t);}
        soundClip=AudioClip.Create("Cocoa falls",count,1,rate,false);soundClip.SetData(samples,0);
        var go=Part("Cocoa falls - sound");go.transform.localPosition=new Vector3(0,-drop*.7f,outflowReach);
        var audio=go.AddComponent<AudioSource>();audio.clip=soundClip;audio.loop=true;audio.spatialBlend=1;
        audio.volume=.4f;audio.minDistance=15;audio.maxDistance=180;audio.rolloffMode=AudioRolloffMode.Logarithmic;audio.Play();
    }
    void OnDisable(){Clear();}
}
