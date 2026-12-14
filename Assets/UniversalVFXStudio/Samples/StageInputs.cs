using UnityEngine;

namespace UniversalVFXStudio.Samples
{
    // Only supplies example input to ordinary players. No effect logic lives in this scene.
    public sealed class StageInputs : MonoBehaviour
    {
        public VFXPlayer[] players;
        public Camera view;
        public GameObject backdrop;
        public Transform startPoint,endPoint;
        public bool animate=true;
        int background;
        public void Pose(float time)
        {
            startPoint.position=new Vector3(-1.55f,1.45f+.22f*Mathf.Sin(time*2),0);
            endPoint.position=new Vector3(1.62f,1.43f+.38f*Mathf.Cos(time*3),0);
        }
        public bool Impact(Vector3 local,bool broken=false)
        {
            var player=players[0];
            var normal=local.normalized;
            return player.Handle.Send(broken?VFXEvent.OnBreak:VFXEvent.OnHit,
                new VFXPayload{position=player.transform.TransformPoint(normal*1.16f),normal=normal,
                    direction=normal,strength=1,source=transform,target=player.transform});
        }
        void Update()
        {
            if(animate)Pose(Time.time);
            if(Input.GetKeyDown(KeyCode.R))foreach(var p in players)p.Play();
            if(Input.GetKeyDown(KeyCode.B))Impact(Vector3.back,true);
            if(Input.GetKeyDown(KeyCode.Space))Impact(new Vector3(-.4f,.25f,-.88f));
            if(Input.GetMouseButtonDown(0))
            {
                var v=view.ScreenToWorldPoint(Input.mousePosition)-players[0].transform.position;
                v.z=0;
                if(v.sqrMagnitude<=1.16f*1.16f)
                {
                    v.z=-Mathf.Sqrt(Mathf.Max(0,1.16f*1.16f-v.sqrMagnitude));Impact(v);
                }
            }
            if(Input.GetKeyDown(KeyCode.G))
            {
                background=(background+1)%3;backdrop.SetActive(background==0);
                view.backgroundColor=background==2?new Color(.78f,.84f,.92f):new Color(.04f,.06f,.1f);
            }
            if(Input.GetKeyDown(KeyCode.D))
                foreach(var p in players){p.allowDistortion=!p.allowDistortion;p.Play();}
        }
        void OnGUI()
        {
            GUI.Label(new Rect(18,12,Screen.width-36,24),
                "Click shield / Space   Hit       B   Break       R   Replay       D   Refraction + replay       G   Background");
        }
    }
}
