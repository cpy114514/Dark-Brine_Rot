using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class ChairLiftModelPostprocessor : AssetPostprocessor
{
    const string Model = "Assets/Art/ChairLift/source/Sketchfab_2017_09_02_17_41_10.blend";
    void OnPostprocessModel(GameObject root)
    {
        if (assetPath != Model) return;
        var source = new ChairLiftSourceReader(assetPath).Objects().ToDictionary(o=>o.name);
        // Unity's legacy Blender conversion mirrors X in the mesh; its root converts Blender Z-up to Unity Y-up.
        var meshAxes=Matrix4x4.Scale(new Vector3(-1,1,1));
        var axes=Matrix4x4.identity;
        axes.SetColumn(0,new Vector4(-1,0,0,0));
        axes.SetColumn(1,new Vector4(0,0,-1,0));
        axes.SetColumn(2,new Vector4(0,1,0,0));
        foreach(var t in root.GetComponentsInChildren<Transform>(true))
        {
            if(t==root.transform || !source.TryGetValue(t.name,out var original))continue;
            var m=axes*original.matrix*meshAxes;
            t.localPosition=m.GetColumn(3);
            t.localRotation=m.rotation;
            t.localScale=m.lossyScale;
            if(t.TryGetComponent<Renderer>(out var renderer))renderer.enabled=true;
        }
        foreach(var material in root.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct())
            ConnectTextures(material);
    }
    static readonly Dictionary<string,string> TextureNames = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase)
    {
        {"Attache Siège","Attache_Siège"},{"Bar Panneaux","Bar_Panneaux"},{"Barrière Pil Haut Bas","Barrière_Pil_Haut_et_Bas"},
        {"Barrière St Haut Bas","Barrière_St_Haut__Bas"},{"Echelle","echelle"},{"Fenetre Cote","fenetre_cote"},
        {"Fennetre Rectangle","fenetre_rect"},{"Fix roues pil haut bas","Fix_roues_Pil_haut_bas"},{"Guide cable","Guide_cable"},
        {"Neige","neige"},{"Panneaux","panneaux"},{"Therm bas haut","Therm_Bas_Haut"},{"pil bas 01","pil_bas_01"},
        {"pil bas 02","pil_bas_02"},{"pil deco","pil_deco"},{"pil haut 01","pil_haut_01"},{"pil haut 02","pil_haut02"},
        {"pil st haut bas 01","pil_st_haut_et_bas_01"},{"pil st haut bas 02","pil_st_haut_et_bas_02"},
        {"plateforme bois bas","Plateforme_Bois_Bas"},{"plateforme bois haut","Plateforme_Bois_Haut"},
        {"plateforme pil bas","plateforme_pil_bas"},{"plateforme pil haut","plateforme_pil_Haut"},
        {"roues pil haut bas","roues_Pil_Haut_Bas"},{"roues z","Roues_z"},{"siège","Siège"},
        {"socle betton","socle_beton"},{"st bois haut bas","St_Bois_Haut_bas"},{"st verre  bas","St_Verre_Bas"},
        {"st verre haut","St_Verre_Haut"}
    };
    static void ConnectTextures(Material material)
    {
        if(!TextureNames.TryGetValue(material.name,out var prefix))return;
        const string folder="Assets/Art/ChairLift/textures/";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(folder+prefix+"_Albedo.png");
        if(!texture)return;
        material.SetTexture("_BaseMap",texture);
        material.SetColor("_BaseColor",Color.white);
        material.SetFloat("_Smoothness",material.name.Contains("verre") ? .7f : .3f);
        material.SetFloat("_Metallic",material.name.Contains("roues") ? .55f : .05f);
        string normalPath=folder+prefix+"_Albedo_Normal.png";
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        // Normal maps are connected after Unity has classified them as normal maps.
        if(normal && AssetImporter.GetAtPath(normalPath) is TextureImporter importer && importer.textureType==TextureImporterType.NormalMap)
        {material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");}
    }
}
