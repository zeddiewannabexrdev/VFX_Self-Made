using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class IceBlastBuilder
{
    const string Folder = "Assets/VFX/IceBlast/";
    const string PrefabPath = Folder + "VFX_IceBlast.prefab";
    const string PreviewPath = Folder + "IceBlastPreview.unity";

    [MenuItem("Tools/VFX/Create Ice Blast", true)]
    static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/VFX/Create Ice Blast")]
    internal static void Build()
    {
        var solid = new IceBlastGeometry();
        solid.BuildSolids();
        var frost = new IceBlastGeometry();
        frost.BuildFrost();
        var solidMesh = BakeMesh(solid, "Ice Facets");
        var frostMesh = BakeMesh(frost, "Surface Frost");
        var solidMat = MakeMaterial("Ice Facets", "VFX/Ice Blast/Solid");
        var frostMat = MakeMaterial("Surface Frost", "VFX/Ice Blast/Frost");
        var slate = MakeMaterial("Preview Slate", "Universal Render Pipeline/Unlit",
            new Color(.18f,.23f,.29f));
        var wall = MakeMaterial("Preview Wall", "Universal Render Pipeline/Unlit",
            new Color(.12f,.16f,.21f));

        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var root = existing ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("VFX_IceBlast");
        try
        {
            var blast = root.GetComponent<IceBlast>() ?? root.AddComponent<IceBlast>();
            var settings = new SerializedObject(blast);
            settings.FindProperty("solidMesh").objectReferenceValue = solidMesh;
            settings.FindProperty("frostMesh").objectReferenceValue = frostMesh;
            settings.FindProperty("solidMaterial").objectReferenceValue = solidMat;
            settings.FindProperty("frostMaterial").objectReferenceValue = frostMat;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool ok);
            if (!ok) throw new InvalidOperationException("Could not save Ice Blast prefab.");
        }
        finally
        {
            if (existing) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        MakePreview(prefab, slate, wall);
        AssetDatabase.SaveAssets();
        Selection.activeObject = prefab;
    }

    internal static Mesh BakeMesh(IceBlastGeometry geometry, string name)
    {
        string path = Folder + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            mesh = new Mesh { name = name };
            AssetDatabase.CreateAsset(mesh,path);
        }
        geometry.WriteTo(mesh);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        return mesh;
    }

    static T Save<T>(T asset, string filename) where T : Object
    {
        string path = Folder + filename;
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!existing)
        {
            AssetDatabase.CreateAsset(asset,path);
            return asset;
        }
        EditorUtility.CopySerialized(asset,existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(asset);
        return existing;
    }

    static Material MakeMaterial(string name, string shaderName, Color? color = null)
    {
        var shader = Shader.Find(shaderName);
        if (!shader) throw new InvalidOperationException("Missing shader " + shaderName);
        var material = new Material(shader) { name = name };
        if (color.HasValue) material.SetColor("_BaseColor",color.Value);
        return Save(material,name+".mat");
    }

    static void MakePreview(GameObject prefab, Material slate, Material wall)
    {
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(PreviewPath);
        bool open = scene.IsValid() && scene.isLoaded;
        if (open && scene.isDirty)
            throw new InvalidOperationException("Save your IceBlastPreview scene edits before rebuilding.");
        if (!open)
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "Ice Blast Preview") Object.DestroyImmediate(go);
            var stage = new GameObject("Ice Blast Preview").transform;
            var loop = new SerializedObject(stage.gameObject.AddComponent<IceBlastPreviewLoop>());
            loop.FindProperty("prefab").objectReferenceValue = prefab.GetComponent<IceBlast>();
            loop.ApplyModifiedPropertiesWithoutUndo();
            Surface(stage,"Floor",new Vector3(0,-.1f,0),new Vector3(11,.2f,8),slate);
            Surface(stage,"Wall",new Vector3(0,2.4f,2.6f),new Vector3(11,4.8f,.2f),wall);
            Example(stage,prefab,new Vector3(-1.7f,0,-.25f),Vector3.up);
            Example(stage,prefab,new Vector3(1.55f,2.15f,2.5f),Vector3.back);
            var camera = new GameObject("Preview Camera",typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(stage);
            camera.transform.position = new Vector3(.1f,4.25f,-8.6f);
            camera.transform.LookAt(new Vector3(0,1.15f,.55f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.08f,.105f,.14f);
            camera.fieldOfView = 43;
            if (!EditorSceneManager.SaveScene(scene,PreviewPath))
                throw new InvalidOperationException("Could not save Ice Blast preview.");
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            if (!open) EditorSceneManager.CloseScene(scene,true);
        }
    }

    static void Surface(Transform stage,string name,Vector3 position,Vector3 size,Material slate)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(stage);
        go.transform.position = position;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = slate;
    }

    static void Example(Transform stage,GameObject prefab,Vector3 position,Vector3 normal)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab,stage);
        go.transform.SetPositionAndRotation(position,Quaternion.FromToRotation(Vector3.up,normal));
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
    }
}
