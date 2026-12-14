using UnityEngine;
using UnityEditor;

namespace UniversalVFXStudio.Editor
{
    public sealed class VFXShaderGUI : ShaderGUI
    {
        public static void Blend(Material m,int mode)
        {
            m.SetFloat("_SrcBlend",mode==2?1:5);
            m.SetFloat("_DstBlend",mode==1?1:10);
            m.SetFloat("_Premultiply",mode==2?1:0);
        }
        public override void OnGUI(MaterialEditor editor,MaterialProperty[] properties)
        {
            var m=(Material)editor.target;
            int mode=m.GetFloat("_Premultiply")>.5f?2:m.GetFloat("_DstBlend")==1?1:0;
            EditorGUI.BeginChangeCheck();
            int chosen=EditorGUILayout.Popup("混合",mode,new[]{"Alpha","Additive","Premultiply"});
            if(EditorGUI.EndChangeCheck())
            {
                editor.RegisterPropertyChangeUndo("VFX blend");
                foreach(Material target in editor.targets) Blend(target,chosen);
            }
            base.OnGUI(editor,properties);
        }
    }
}
