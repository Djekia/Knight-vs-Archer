
using UnityEngine;

namespace KnightVsArcher
{
    [RequireComponent(typeof(Camera))]
    public sealed class DuelPost : MonoBehaviour
    {
        private Material effect;
        private Camera view;
        private float lastX,lastY;
        private bool fresh=true;
        private bool blur;
        private float occlusion;
        private RenderTexture scaled;
        private float scale=1;
        private int samples=1;
        public RenderTexture Output=>scaled;
        public void Setup(bool ao,bool motionBlur,int quality,float resolution)
        {
            if(!view)view=GetComponent<Camera>();
            occlusion=ao&&quality>0?quality>1?1:.63f:0;
            if(occlusion>0)view.depthTextureMode|=DepthTextureMode.Depth;
            else view.depthTextureMode&=~DepthTextureMode.Depth;
            blur=motionBlur;
            scale=resolution;
            samples=Mathf.Max(1,QualitySettings.antiAliasing);
            enabled=blur||occlusion>0||scale<.99f;
            if(enabled&&!effect) {
                var shader=Resources.Load<Shader>("DuelPost");
                if(shader&&shader.isSupported)effect=new Material(shader);
            }
            ResizeBuffer();
            fresh=true;
        }
        private void LateUpdate()=>ResizeBuffer();
        private void ResizeBuffer()
        {
            if(scale>=.99f){ReleaseBuffer();return;}
            int width=Mathf.Max(128,Mathf.RoundToInt(Screen.width*scale)),height=Mathf.Max(96,Mathf.RoundToInt(Screen.height*scale));
            if(scaled&&scaled.width==width&&scaled.height==height&&scaled.antiAliasing==samples)return;
            ReleaseBuffer();
            if(!isActiveAndEnabled||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            scaled=new RenderTexture(width,height,24,RenderTextureFormat.DefaultHDR){
                name="Duel camera render buffer",filterMode=FilterMode.Bilinear,antiAliasing=samples,
            };
            view.targetTexture=scaled;
        }
        private void OnRenderImage(RenderTexture src,RenderTexture dst)
        {
            if(!effect){Graphics.Blit(src,dst);return;}
            var euler=transform.eulerAngles;
            var motion=new Vector2(Mathf.DeltaAngle(euler.y,lastY),Mathf.DeltaAngle(lastX,euler.x))*.0018f;
            if(fresh||Time.timeScale==0||!blur)motion=Vector2.zero;
            motion=Vector2.ClampMagnitude(motion,.021f);
            lastX=euler.x;lastY=euler.y;fresh=false;
            effect.SetVector("_Motion",motion);effect.SetFloat("_Occlusion",occlusion);
            Graphics.Blit(src,dst,effect);
        }
        private void ReleaseBuffer()
        {
            if(!scaled)return;
            if(view&&view.targetTexture==scaled)view.targetTexture=null;
            scaled.Release();Destroy(scaled);scaled=null;
        }
        private void OnDisable()=>ReleaseBuffer();
        private void OnDestroy(){ReleaseBuffer();if(effect)Destroy(effect);}
    }
}
