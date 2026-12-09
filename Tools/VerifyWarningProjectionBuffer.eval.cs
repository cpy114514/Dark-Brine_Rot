if(!Application.isPlaying)throw new System.Exception("Play Mode required");
var holder=new GameObject("Temporary warning projection checks");
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
try
{
    for(int i=0;i<30;i++)
    {
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.SetParent(holder.transform);
        floor.transform.position=new Vector3(2200,100+i,2200);floor.transform.localScale=new Vector3(20,.1f,20);
    }
    var go=new GameObject("Temporary warning owner");go.transform.SetParent(holder.transform);
    var warning=go.AddComponent<Mavis.BossAttackWarning>();Physics.SyncTransforms();
    warning.Circle(new Vector3(2200,100,2200),4.3f,2);
    var line=go.GetComponentInChildren<LineRenderer>();
    for(int i=0;i<line.positionCount;i++)if(Mathf.Abs(line.GetPosition(i).y-129.17f)>.002f)throw new System.Exception("Full raycast buffer lost the top ground surface");
    var buffer=(RaycastHit[])typeof(Mavis.BossAttackWarning).GetField("groundHits",flags).GetValue(warning);
    if(buffer.Length<32)throw new System.Exception("Raycast buffer failed to grow");
    warning.Clear();if(line.enabled)throw new System.Exception("Warning cleanup failed");
    return "30 overlapping ground surfaces: complete outline projected onto the top floor, buffer growth and cleanup passed";
}
finally{UnityEngine.Object.DestroyImmediate(holder);}
