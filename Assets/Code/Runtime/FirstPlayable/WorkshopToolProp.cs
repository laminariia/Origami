using System.Collections.Generic;
using UnityEngine;
namespace Origami.Runtime.FirstPlayable
{
    // The collider lives on this object. Only the visual child can lift, so the pointer
    // sees the exact same silhouette and depth throughout the hover animation.
    public sealed class WorkshopToolProp : MonoBehaviour
    {
        public const int PickLayer=8;
        static readonly int Emission=Shader.PropertyToID("_EmissionColor");
        [SerializeField] PaperInk.Tool tool;
        [SerializeField] Color32 ink;
        [SerializeField] string paintName;
        [SerializeField] Transform visual;
        public PaperInk.Tool Tool=>tool;
        public Color32 Ink=>ink;
        public string PaintName=>paintName;
        public Transform Visual=>visual;
        public bool IsHovered=>hover;
        public float Lift=>lift;
        readonly List<Material> temporaryMaterials=new List<Material>();
        readonly List<Renderer> lit=new List<Renderer>();
        MaterialPropertyBlock block;
        Vector3 seated;
        bool hover;
        float lift;

        public void Configure(PaperInk.Tool value,Color32 selectedInk,string displayName,Transform view)
        {tool=value;ink=selectedInk;paintName=displayName;visual=view;}

        void Awake()
        {
            if(!visual||visual==transform)return;
            seated=visual.localPosition;block=new MaterialPropertyBlock();
            foreach(var renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;
                bool changed=false;
                for(int i=0;i<materials.Length;i++)
                {
                    var source=materials[i];
                    if(!source||!source.HasProperty(Emission))continue;
                    var m=new Material(source){name=source.name+" / hover instance"};
                    m.EnableKeyword("_EMISSION");m.SetColor(Emission,Color.black);
                    temporaryMaterials.Add(m);materials[i]=m;changed=true;
                }
                if(changed){renderer.sharedMaterials=materials;lit.Add(renderer);}
            }
        }

        public void SetHover(bool value)=>hover=value;

        void Update()
        {
            if(!visual||visual==transform)return;
            float next=Mathf.MoveTowards(lift,hover?1f:0f,9f*Time.unscaledDeltaTime);
            if(Mathf.Approximately(lift,next))return;
            lift=next;float e=Mathf.SmoothStep(0f,1f,lift);
            visual.localPosition=seated+visual.parent.InverseTransformVector(Vector3.up*.0043f*e);
            foreach(var renderer in lit)
            {
                if(!renderer)continue;
                renderer.GetPropertyBlock(block);
                block.SetColor(Emission,new Color(.10f,.075f,.045f)*e);
                renderer.SetPropertyBlock(block);
            }
        }

        void OnDestroy()
        { foreach(var m in temporaryMaterials)if(m)Destroy(m); }
    }
}
