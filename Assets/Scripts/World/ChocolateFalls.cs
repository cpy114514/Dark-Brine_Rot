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
    Vector3 CurtainPath(float t)
    {
        float fall=Mathf.Clamp01((t-.18f)/.82f);
        float z=t<.18f?Mathf.Lerp(-lipDepth,0,t/.18f):Mathf.Sin(fall*Mathf.PI*.5f)*outflowReach;
        float h=t<.18f?-1.4f*Mathf.Pow(t/.18f,3):-1.4f-(drop-1.4f)*Mathf.Pow(fall,1.12f);
        return new Vector3(0,h,z);
    }
    Mesh MakeCurtain()
    {
        const int columns=72,rows=128;
        var vertices=new Vector3[(columns+1)*(rows+1)];
        var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];
        var triangles=new int[columns*rows*6];
        for(int y=0;y<=rows;y++)
        {
            float t=y/(float)rows,fall=Mathf.Clamp01((t-.18f)/.82f);
            Vector3 path=CurtainPath(t);
            Vector3 tangent=(CurtainPath(Mathf.Min(1,t+.002f))-CurtainPath(Mathf.Max(0,t-.002f))).normalized;
            Vector3 normal=new Vector3(0,tangent.z,-tangent.y);
            float w=width*(.88f+.06f*Mathf.Sin(t*8)+.025f*Mathf.Cos(t*19));
            float thickness=Mathf.Lerp(.55f,1.15f,Mathf.Sin(fall*Mathf.PI));
            thickness=Mathf.Lerp(thickness,.16f,Mathf.Pow(fall,5));
            for(int x=0;x<=columns;x++)
            {
                float angle=x/(float)columns*Mathf.PI*2,u=(Mathf.Cos(angle)+1)*.5f;
                Vector3 v=path+Vector3.right*(Mathf.Cos(angle)*w*.5f)+normal*(Mathf.Sin(angle)*thickness);
                v+=normal*(Mathf.Sin(u*17+t*10)*.7f+Mathf.Sin(u*31-t*7)*.22f)*Mathf.Sin(t*Mathf.PI);
                v.y+=Mathf.Sin(u*13)*.65f*(1-fall);
                float bottom=GroundHeight(new Vector3(v.x,-drop,outflowReach));
                v.y+=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,fall))*(bottom+drop);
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
        const int rings=22,segments=96;
        var vertices=new Vector3[(rings+1)*(segments+1)];
        var uv=new Vector2[vertices.Length];var colors=new Color[vertices.Length];
        var triangles=new int[rings*segments*6];
        for(int r=0;r<=rings;r++)for(int s=0;s<=segments;s++)
        {
            float radius=r/(float)rings,a=s/(float)segments*Mathf.PI*2;
            float irregular=1+.045f*Mathf.Sin(a*5)+.025f*Mathf.Cos(a*9);
            float x=Mathf.Cos(a)*radius*poolRadius*irregular,z=outflowReach+8+Mathf.Sin(a)*radius*poolRadius*.8f*irregular;
            int i=r*(segments+1)+s;
            vertices[i]=new Vector3(x,GroundHeight(new Vector3(x,-drop,z))+.45f+Mathf.Sin(radius*17)*.045f*(1-radius),z);
            uv[i]=new Vector2(x*.14f,z*.14f);
            float impact=new Vector2(x,z-outflowReach).magnitude;
            colors[i]=new Color(Mathf.Exp(-impact*.12f),0,0,1);
        }
        int at=0;
        for(int r=0;r<rings;r++)for(int s=0;s<segments;s++)
        {
            int i=r*(segments+1)+s;
            triangles[at++]=i;triangles[at++]=i+1;triangles[at++]=i+segments+1;
            triangles[at++]=i+1;triangles[at++]=i+segments+2;triangles[at++]=i+segments+1;
        }
        return Finish("Chocolate pool",vertices,uv,colors,triangles);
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
