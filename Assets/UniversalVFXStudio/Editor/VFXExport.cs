using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace UniversalVFXStudio.Editor
{
    public static class VFXExport
    {
        public static GameObject GeneratePrefab(VFXProfile p,string path)
        {
            VFXCommands.CheckPath(path,".prefab");
            VFXCommands.Folder(path);
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(File.Exists(path))
            {
                var old=existing?existing.GetComponent<VFXPlayer>():null;
                if(!old || old.generatedFrom!=p.profileId || old.profile!=p || old.transform.childCount!=0 ||
                   old.GetComponents<Component>().Length!=2 || old.generatorVersion!=1 || !old.playOnEnable ||
                   old.motionTarget || old.startpoint || !old.allowDistortion || old.endpoint || old.bladeRoot || old.tip || old.facingCamera ||
                   old.name!=Path.GetFileNameWithoutExtension(path) || old.gameObject.layer!=0 || !old.CompareTag("Untagged") ||
                   old.gameObject.isStatic || old.speed!=1 || !old.enabled || !old.gameObject.activeSelf || old.transform.localScale!=Vector3.one ||
                   old.transform.localPosition!=Vector3.zero || old.transform.localRotation!=Quaternion.identity)
                    throw new InvalidOperationException("目标包含手工改动或属于其他配置，请换用新路径");
                VFXCommands.Save(p);
                return existing;
            }
            VFXCommands.Save(p);
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var go=new GameObject(Path.GetFileNameWithoutExtension(path));
                SceneManager.MoveGameObjectToScene(go,scene);
                var player=go.AddComponent<VFXPlayer>();
                player.profile=p; player.generatedFrom=p.profileId; player.generatorVersion=1;
                var prefab=PrefabUtility.SaveAsPrefabAsset(go,path,out bool ok);
                if(!ok || !prefab) throw new IOException(path);
                return prefab;
            }
            finally {EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
