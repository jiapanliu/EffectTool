using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UniversalVFXStudio.Editor
{
    // Preserve native list ordering, gradient/curve popups, prefab controls and Undo.
    [CustomPropertyDrawer(typeof(EventRule))]
    [CustomPropertyDrawer(typeof(MotionStep))]
    [CustomPropertyDrawer(typeof(ParameterLink))]
    [CustomPropertyDrawer(typeof(ExposedParameter))]
    sealed class AnimationFields : PropertyDrawer
    {
        static IEnumerable<string> Fields(SerializedProperty item)
        {
            var action=item.FindPropertyRelative("action");
            if(action!=null)
            {
                yield return "trigger";yield return "filter";yield return "action";
                switch((Response)action.intValue)
                {
                    case Response.Spawn:yield return "child";break;
                    case Response.SetFloat:yield return "key";yield return "value";break;
                    case Response.Notify:case Response.ChangeState:yield return "key";break;
                }
                yield break;
            }
            var kind=item.FindPropertyRelative("kind");
            if(kind!=null)
            {
                yield return "kind";
                var k=(MotionKind)kind.intValue;
                switch(k)
                {
                    case MotionKind.PathStart:case MotionKind.PathEnd:
                    case MotionKind.LookAt:case MotionKind.Billboard:yield break;
                    case MotionKind.Tint:yield return "gradient";yield break;
                    case MotionKind.Translate:case MotionKind.Rotate:case MotionKind.Noise:case MotionKind.Wave:
                        yield return "space";yield return "axis";break;
                    case MotionKind.DemoTravel:case MotionKind.Orbit:case MotionKind.Follow:yield return "axis";break;
                    case MotionKind.Spline:yield return "space";yield return "points";break;
                    case MotionKind.ShaderFloat:yield return "property";break;
                    case MotionKind.ShaderVector:yield return "property";yield return "vector";break;
                }
                yield return "amount";
                if(k==MotionKind.Pulse || k==MotionKind.Wave || k==MotionKind.Noise || k==MotionKind.Orbit)
                {yield return "cycles";yield return "phase";}
                else if(k!=MotionKind.Follow)yield return "curve";
                yield break;
            }
            yield return "key";
            var target=item.FindPropertyRelative("target");
            if(target!=null)
            {
                yield return "target";
                var channel=(Channel)target.intValue;
                if(channel==Channel.ShaderFloat)yield return "property";
                if(channel==Channel.Tint || channel==Channel.Offset || channel==Channel.Visible)yield break;
                yield return "multiplier";yield return "offset";yield return "remap";
                if(item.FindPropertyRelative("remap").boolValue)yield return "outputRange";
                yield break;
            }
            yield return "type";
            switch((ValueKind)item.FindPropertyRelative("type").intValue)
            {
                case ValueKind.Float:yield return "min";yield return "max";yield return "number";break;
                case ValueKind.Color:yield return "color";break;
                case ValueKind.Vector:yield return "vector";break;
                case ValueKind.Bool:yield return "toggle";break;
            }
            yield return "unit";yield return "description";
        }
        public override float GetPropertyHeight(SerializedProperty item,GUIContent label)
        {
            float h=0;
            foreach(var field in Fields(item))h+=EditorGUI.GetPropertyHeight(item.FindPropertyRelative(field),true)+2;
            return h;
        }
        public override void OnGUI(Rect position,SerializedProperty item,GUIContent label)
        {
            using var scope=new EditorGUI.PropertyScope(position,label,item);
            float bottom=position.yMax;
            foreach(var field in Fields(item))
            {
                var prop=item.FindPropertyRelative(field);
                position.height=EditorGUI.GetPropertyHeight(prop,true);
                if(position.yMax>bottom+1)break;
                EditorGUI.PropertyField(position,prop,true);
                position.y+=position.height+2;
            }
        }
    }
}
