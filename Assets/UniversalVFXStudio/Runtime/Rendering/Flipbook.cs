using System;
using UnityEngine;

namespace UniversalVFXStudio
{
    public enum SheetMode { Loop, Hold, PingPong }
    [Serializable] public sealed class Flipbook : VFXModule
    {
        public int columns=4,rows=4,start;
        public float fps=16;
        public SheetMode mode;
        public bool blend=true;
        public override string Error()=>columns>=1&&columns<=64&&rows>=1&&rows<=64&&start>=0&&start<columns*rows
            &&Rules.Range(fps,0,120)&&Enum.IsDefined(typeof(SheetMode),mode)?null:"序列帧行列、起始帧、帧率或模式无效";
        internal void Write(MaterialPropertyBlock block)
        {
            block.SetVector("_Sheet",new Vector4(columns,rows,fps,start));
            block.SetFloat("_FrameBlend",blend?1:0);
            block.SetFloat("_FrameMode",(float)mode);
        }
    }
}
