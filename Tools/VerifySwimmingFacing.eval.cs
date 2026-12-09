if(!UnityEngine.Application.isPlaying)throw new System.Exception("Requires Play Mode.");
var holder=new UnityEngine.GameObject("Temporary swim orientation QA");holder.SetActive(false);
var actor=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab"),holder.transform);
actor.transform.position=new UnityEngine.Vector3(7000,500,7000);
foreach(var b in actor.GetComponentsInChildren<UnityEngine.MonoBehaviour>(true))b.enabled=false;
holder.SetActive(true);actor.AddComponent<Mavis.GameSaveExcluded>();
try
{
    var a=actor.GetComponent<Mavis.SahurAttack>().animator;float minimum=float.PositiveInfinity;int samples=0;
    foreach(float heading in new[]{0f,90f,180f,270f})
    {
        actor.transform.rotation=UnityEngine.Quaternion.Euler(0,heading,0);
        foreach(string state in new[]{"Swim Forward","Swim Fast","Swimming"})
        foreach(float fastBlend in state=="Swimming"?new[]{0f,.5f,1f}:new[]{0f})
        foreach(float phase in new[]{0f,.125f,.25f,.375f,.5f,.625f,.75f,.875f})
        {
            a.SetFloat("SwimAmount",1);a.SetFloat("SwimFastBlend",fastBlend);
            a.Play(state,0,phase);a.Update(0);
            var head=a.GetBoneTransform(UnityEngine.HumanBodyBones.Head).position;
            var feet=(a.GetBoneTransform(UnityEngine.HumanBodyBones.LeftFoot).position+a.GetBoneTransform(UnityEngine.HumanBodyBones.RightFoot).position)*.5f;
            float ahead=UnityEngine.Vector3.Dot(head-feet,actor.transform.forward);
            if(ahead<2)throw new System.Exception(state+" faces backwards at heading "+heading+", phase "+phase+", blend "+fastBlend+": "+ahead);
            minimum=UnityEngine.Mathf.Min(minimum,ahead);samples++;
        }
    }
    var result=new{samples,allHeadFirst=true,minimumHeadAheadMetres=minimum,ordinarySeconds=1.2f,fastSeconds=.8f};
    System.IO.File.WriteAllText("ProjectRepairBackups/SwimmingFacing-20261012/verification.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
    return result;
}
finally{UnityEngine.Object.DestroyImmediate(holder);}
