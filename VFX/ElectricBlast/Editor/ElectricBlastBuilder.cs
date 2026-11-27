using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class ElectricBlastBuilder
{
    internal const string Folder="Assets/VFX/ElectricBlast/";
    internal const string PrefabPath=Folder+"VFX_ElectricBlast.prefab";
    internal const string PreviewPath=Folder+"ElectricBlastPreview.unity";

    [MenuItem("Tools/VFX/Create Electric Blast",true)]
    static bool Available() => !EditorApplication.isPlayingOrWillChangePlaymode;

    [MenuItem("Tools/VFX/Create Electric Blast")]
    internal static void Build()
    {
        string meshPath=Folder+"Lightning Channels.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(!mesh)
        {
            mesh=new Mesh {name="Lightning Channels"};
            AssetDatabase.CreateAsset(mesh,meshPath);
        }
        new ElectricChannelMesh().Bake(mesh);
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"ElectricChannel.shader");
        if(!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Electric channel shader failed to import.");
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Electric Plasma.mat");
        if(!material)
        {
            material=new Material(shader) { name="Electric Plasma" };
            AssetDatabase.CreateAsset(material,Folder+"Electric Plasma.mat");
        }
        material.shader=shader;
        EditorUtility.SetDirty(material);
        bool exists=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var root=exists?PrefabUtility.LoadPrefabContents(PrefabPath):new GameObject("VFX_ElectricBlast");
        try
        {
            var effect=root.GetComponent<ElectricBlast>() ?? root.AddComponent<ElectricBlast>();
            var so=new SerializedObject(effect);
            so.FindProperty("channels").objectReferenceValue=mesh;
            so.FindProperty("plasma").objectReferenceValue=material;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath,out bool ok);
            if(!ok) throw new InvalidOperationException("Could not save Electric Blast.");
        }
        finally
        {
            if(exists) PrefabUtility.UnloadPrefabContents(root);
            else Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        MakePreview(AssetDatabase.LoadAssetAtPath<ElectricBlast>(PrefabPath));
    }

    static void MakePreview(ElectricBlast prefab)
    {
        var previous=SceneManager.GetActiveScene();
        var scene=SceneManager.GetSceneByPath(PreviewPath);
        bool open=scene.IsValid() && scene.isLoaded;
        if(open && scene.isDirty) throw new InvalidOperationException("Save the open Electric Blast preview before rebuilding.");
        if(!open) scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            foreach(var obj in scene.GetRootGameObjects())
                if(obj.name=="Electric Blast Preview") Object.DestroyImmediate(obj);
            var stage=new GameObject("Electric Blast Preview");
            var slate=AssetDatabase.LoadAssetAtPath<Material>("Assets/VFX/IceBlast/Preview Slate.mat");
            var flat=Target(stage.transform,"Floor",new Vector3(-1.9f,0,0),Quaternion.identity,slate);
            var slope=Target(stage.transform,"Slope",new Vector3(1.9f,.65f,.4f),Quaternion.Euler(-24,0,8),slate);
            var so=new SerializedObject(stage.AddComponent<ElectricBlastPreview>());
            so.FindProperty("prefab").objectReferenceValue=prefab;
            var array=so.FindProperty("targets");
            array.arraySize=2;
            array.GetArrayElementAtIndex(0).objectReferenceValue=flat;
            array.GetArrayElementAtIndex(1).objectReferenceValue=slope;
            so.ApplyModifiedPropertiesWithoutUndo();
            var cam=new GameObject("Preview Camera").AddComponent<Camera>();
            cam.transform.SetParent(stage.transform);
            cam.transform.position=new Vector3(1.4f,3.1f,-8.8f);
            cam.transform.LookAt(new Vector3(0,2.05f,0));
            cam.fieldOfView=38;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.028f,.038f,.065f);
            if(!EditorSceneManager.SaveScene(scene,PreviewPath)) throw new InvalidOperationException("Could not save preview.");
        }
        finally
        {
            SceneManager.SetActiveScene(previous);
            if(!open) EditorSceneManager.CloseScene(scene,true);
        }
    }

    static Transform Target(Transform stage,string name,Vector3 point,Quaternion rotation,Material slate)
    {
        var target=new GameObject(name+" Impact").transform;
        target.SetParent(stage);
        target.SetPositionAndRotation(point,rotation);
        var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name=name;
        platform.transform.SetParent(target,false);
        platform.transform.localPosition=Vector3.down*.09f;
        platform.transform.localScale=new Vector3(3.6f,.18f,3.6f);
        platform.GetComponent<Renderer>().sharedMaterial=slate;
        return target;
    }
}
