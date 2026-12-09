var folder="Assets/Game/Equipment/Resources/Equipment/Nailong";
var modelPath=folder+"/WeaknessGlassesModel.prefab";
var model=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(modelPath);
if(!model)
{
    var root=new UnityEngine.GameObject("Weakness glasses");
    try
    {
        var mat=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor",new UnityEngine.Color(.05f,.7f,.65f));
        UnityEditor.AssetDatabase.CreateAsset(mat,folder+"/WeaknessGlasses.mat");
        void Bar(string name,UnityEngine.Vector3 pos,UnityEngine.Vector3 scale)
        {
            var part=UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);part.name=name;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<UnityEngine.Collider>());
            part.transform.SetParent(root.transform,false);part.transform.localPosition=pos;part.transform.localScale=scale;
            part.GetComponent<UnityEngine.Renderer>().sharedMaterial=mat;
        }
        foreach(float side in new[]{-1f,1f})
        {
            foreach(float y in new[]{-.13f,.13f})Bar("Lens rim",new UnityEngine.Vector3(side*.26f,y,0),new UnityEngine.Vector3(.43f,.045f,.05f));
            foreach(float x in new[]{-.21f,.21f})Bar("Lens side",new UnityEngine.Vector3(side*.26f+x,0,0),new UnityEngine.Vector3(.045f,.26f,.05f));
            Bar("Temple",new UnityEngine.Vector3(side*.48f,0,-.2f),new UnityEngine.Vector3(.045f,.05f,.45f));
        }
        Bar("Bridge",UnityEngine.Vector3.zero,new UnityEngine.Vector3(.12f,.04f,.05f));
        model=UnityEditor.PrefabUtility.SaveAsPrefabAsset(root,modelPath);
    }
    finally{UnityEngine.Object.DestroyImmediate(root);}
}
var itemPath=folder+"/WeaknessGlasses.asset";
var item=UnityEditor.AssetDatabase.LoadAssetAtPath<Mavis.EquipmentItem>(itemPath);
if(!item){item=UnityEngine.ScriptableObject.CreateInstance<Mavis.EquipmentItem>();UnityEditor.AssetDatabase.CreateAsset(item,itemPath);}
item.id="nailong_weakness_glasses";item.displayName=Mavis.WeaknessGlasses.DisplayName;item.slot=Mavis.SahurLoadoutUI.EquipmentSlot.Head;item.worldModel=model;
UnityEditor.EditorUtility.SetDirty(item);
var paths=new[]{"Assets/Game/Prefabs/Characters/Sahur/SahurPlayer.prefab","Assets/Game/Prefabs/Bosses/Nailong/Nailong.prefab","Assets/Game/Prefabs/Bosses/CappuccinoAssassino/CappuccinoAssassino.prefab","Assets/Game/Prefabs/Bosses/BombardinoCrocodilo/BombardinoCrocodilo.prefab"};
foreach(var path in paths)
{
    var p=UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try
    {
        if(p.GetComponent<Mavis.SahurAttack>()) {if(!p.GetComponent<Mavis.WeaknessGlasses>())p.AddComponent<Mavis.WeaknessGlasses>();}
        else {if(!p.GetComponent<Mavis.BossWeaknessSetup>())p.AddComponent<Mavis.BossWeaknessSetup>();}
        var loot=p.GetComponent<Mavis.NailongLoot>();
        if(loot)
        {
            var drops=(loot.drops??new Mavis.EquipmentItem[0]).Where(x=>x!=null).ToList();
            if(!drops.Contains(item))drops.Add(item);loot.drops=drops.ToArray();
        }
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(p,path);
    }
    finally{UnityEditor.PrefabUtility.UnloadPrefabContents(p);}
}
UnityEditor.AssetDatabase.SaveAssets();return new{installed=true,prefabs=paths.Length,drop=item.id};
