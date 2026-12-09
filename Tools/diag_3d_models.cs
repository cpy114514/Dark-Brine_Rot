using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Text;

internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var sb = new StringBuilder();

        // 1) 列出 Assets/3d model 下所有 .blend/.fbx 资产 + 关键 importer 设置
        string[] folder = { "Assets/3d model" };
        var guids = AssetDatabase.FindAssets(string.Empty, folder);
        sb.AppendLine("== Assets/3d model inventory ==");
        int meshCount = 0, missingMatCount = 0;
        foreach (var g in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(g);
            var ext = System.IO.Path.GetExtension(path).ToLower();
            if (ext != ".blend" && ext != ".fbx") continue;

            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { sb.AppendLine("  [NO-IMPORTER] " + path); continue; }
            meshCount++;

            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            string meshName = "<none>";
            if (go != null)
            {
                var mf0 = go.GetComponentInChildren<MeshFilter>();
                if (mf0 != null && mf0.sharedMesh != null) meshName = mf0.sharedMesh.name;
            }

            int matCount = 0;
            int nullMat = 0;
            if (go != null)
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        matCount++;
                        if (m == null) nullMat++;
                    }
                }
            }

            var deps = AssetDatabase.GetDependencies(path, true);
            int texN = 0, missingN = 0;
            foreach (var d in deps)
            {
                if (d.EndsWith(".jpg", true, null) || d.EndsWith(".png", true, null) ||
                    d.EndsWith(".exr", true, null) || d.EndsWith(".tga", true, null))
                {
                    texN++;
                    if (AssetDatabase.LoadAssetAtPath<Texture>(d) == null) missingN++;
                }
            }

            sb.AppendLine(string.Format("  {0,-50} scale={1} mat={2} nullMat={3} tex={4} missTex={5} sampleMesh={6}",
                System.IO.Path.GetFileName(path), imp.useFileScale, matCount, nullMat, texN, missingN, meshName));

            if (matCount == 0) missingMatCount++;
        }
        sb.AppendLine("total mesh assets: " + meshCount + "  with-0-mat: " + missingMatCount);

        // 2) MainScene 内容
        sb.AppendLine("");
        sb.AppendLine("== MainScene contents ==");
        var open = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);
        var roots = open.GetRootGameObjects();
        int goCount = 0;
        foreach (var r in roots)
        {
            var all = r.GetComponentsInChildren<Transform>(true);
            foreach (var t in all)
            {
                goCount++;
                var mf = t.GetComponent<MeshFilter>();
                var mr = t.GetComponent<MeshRenderer>();
                string meshName = "-";
                if (mf != null && mf.sharedMesh != null) meshName = mf.sharedMesh.name;
                string flag = "";
                if (mf != null && mf.sharedMesh != null)
                {
                    var nm = mf.sharedMesh.name;
                    if (nm != "" && nm != "Cube" && nm != "Sphere" && nm != "Plane")
                        flag = " [HAS-MODEL-MESH]";
                }
                sb.AppendLine(string.Format("  {0} pos={1} mesh={2}{3}",
                    GetPath(t), t.position.ToString("F2"), meshName, flag));
            }
        }
        sb.AppendLine("total transforms: " + goCount);

        // 3) 项目里所有 .mat
        sb.AppendLine("");
        sb.AppendLine("== Materials in project ==");
        var matGuids = AssetDatabase.FindAssets("t:Material");
        sb.AppendLine("count: " + matGuids.Length);
        foreach (var g in matGuids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            string shader = m != null && m.shader != null ? m.shader.name : "<null>";
            sb.AppendLine(string.Format("  {0,-70} shader={1}", p, shader));
        }

        Debug.Log(sb.ToString());
        result.Log(sb.ToString());
    }

    static string GetPath(Transform t)
    {
        var sb = new StringBuilder(t.name);
        var p = t.parent;
        while (p != null) { sb.Insert(0, p.name + "/"); p = p.parent; }
        return sb.ToString();
    }
}