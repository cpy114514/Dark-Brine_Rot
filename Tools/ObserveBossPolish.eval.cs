if(!Application.isPlaying)throw new System.Exception("Requires Play Mode");
Time.timeScale=1;
var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var scene=UnityEngine.SceneManagement.SceneManager.CreateScene("Boss polish movement review");
var old=UnityEngine.SceneManagement.SceneManager.GetActiveScene();UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(10,499.5f,0);floor.transform.localScale=new Vector3(100,1,100);
var groundMaterial=new Material(Shader.Find("Universal Render Pipeline/Lit"));groundMaterial.color=new Color(.26f,.28f,.23f);floor.GetComponent<Renderer>().sharedMaterial=groundMaterial;
GameObject Victim(Vector3 p){var go=new GameObject("Verification victim");go.tag="Player";go.transform.position=p;var cc=go.AddComponent<CharacterController>();cc.height=2;cc.center=Vector3.up;cc.radius=.3f;var hp=go.AddComponent<Mavis.PlayerHealth>();hp.maxHealth=hp.currentHealth=1000;return go;}
var victim=Victim(new Vector3(0,500,5));
var nail=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab"),new Vector3(0,500,0),Quaternion.identity);
var ai=nail.GetComponent<Mavis.NailongAI>();typeof(Mavis.NailongAI).GetField("target",flags).SetValue(ai,victim.transform);
var capriVictim=Victim(new Vector3(20,500,3));
var capri=UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Bosses/CappuccinoAssassino/CappuccinoAssassino.prefab"),new Vector3(20,500,0),Quaternion.identity);
var capriAI=capri.GetComponent<Mavis.CappuccinoAI>();capriAI.target=capriVictim.transform;
var camera=new GameObject("Boss polish isolated camera").AddComponent<Camera>();camera.fieldOfView=43;camera.farClipPlane=70;camera.backgroundColor=new Color(.12f,.17f,.21f);camera.clearFlags=CameraClearFlags.SolidColor;
var priorMain=Camera.main;if(priorMain)priorMain.tag="Untagged";camera.tag="MainCamera";camera.transform.position=new Vector3(20,503,-8);
UnityEngine.SceneManagement.SceneManager.SetActiveScene(old);
var names=new System.Collections.Generic.HashSet<string>();bool slamShot=false,capriShot=false;float beginning=Time.time;Vector3 start=nail.transform.position;float moved=0;int maxTrailVertices=0;
void Capture(string name,Vector3 center){camera.transform.position=center+new Vector3(5,2.4f,-6);camera.transform.LookAt(center+Vector3.up*1.1f);var rt=new RenderTexture(1100,700,24);var prior=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1100,700,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1100,700),0,0);image.Apply();System.IO.File.WriteAllBytes("ProjectRepairBackups/BossCombatPolish-20261006/"+name+".png",image.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=prior;UnityEngine.Object.Destroy(rt);UnityEngine.Object.Destroy(image);}
UnityEditor.EditorApplication.CallbackFunction tick=null;tick=()=>{
 try{
    if(!Application.isPlaying||!nail){UnityEditor.EditorApplication.update-=tick;return;}
    moved=Mathf.Max(moved,Vector3.ProjectOnPlane(nail.transform.position-start,Vector3.up).magnitude);
    if(ai.CurrentState==Mavis.NailongAI.State.Attack){names.Add(ai.AttackName);float elapsed=Time.time-(float)typeof(Mavis.NailongAI).GetField("attackStartedAt",flags).GetValue(ai);if(ai.AttackName=="GROUND SLAM"&&elapsed>.72f&&elapsed<1&&!slamShot){Capture("nailong-windup",nail.transform.position);slamShot=true;}}
    int vertices=capri.GetComponentsInChildren<MeshFilter>().Where(x=>x.sharedMesh&&x.sharedMesh.name=="Short blade history").Sum(x=>x.sharedMesh.vertexCount);maxTrailVertices=Mathf.Max(maxTrailVertices,vertices);
    if(capriAI.DamageWindowActive&&vertices>=6&&!capriShot){Capture("capri-blades",capri.transform.position);capriShot=true;}
    if(Time.time-beginning>13){UnityEditor.EditorApplication.update-=tick;if(priorMain)priorMain.tag="MainCamera";camera.tag="Untagged";var result="Nailong moves="+string.Join(", ",names)+"; chase distance="+moved+"; Capri trail vertices="+maxTrailVertices+"; victim HP="+victim.GetComponent<Mavis.PlayerHealth>().currentHealth;System.IO.File.WriteAllText("ProjectRepairBackups/BossCombatPolish-20261006/live-observation.txt",result);UnityEngine.Object.Destroy(groundMaterial);UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);Debug.Log(result);}
    else UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
 }catch(System.Exception error){UnityEditor.EditorApplication.update-=tick;Debug.LogException(error);UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);}
};UnityEditor.EditorApplication.update+=tick;UnityEditor.EditorApplication.QueuePlayerLoopUpdate();return "Started 13-second movement, attack-selection and blade-trail review";
