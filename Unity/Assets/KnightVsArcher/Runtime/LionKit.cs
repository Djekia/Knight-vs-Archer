using System.Collections.Generic;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    internal static class LionKit
    {
        private static Material paint,steel,black,rim,leather,brass,red,wood;
        private static void Prepare()
        {
            if(paint)return;
            paint=Material("Lion on linen",Color.white,0,.21f);
            paint.mainTexture=Resources.Load<Texture2D>("Characters/LionHeraldry");
            steel=Material("Jointed steel",Hex(0x89939c),.84f,.64f);
            black=Material("Glove leather",Hex(0x281f1b),0,.26f);
            rim=Material("Blued edging",Hex(0x515354),.74f,.43f);
            leather=Material("Straps",Hex(0x573625),0,.24f);
            brass=Material("Old brass",Hex(0xad854d),.75f,.43f);
            red=Material("Red ochre",Hex(0x722926),0,.18f);
            wood=Material("Timber",Hex(0x614531),0,.17f);
        }

        // The local origin is the wrist. Y follows the knuckle line and Z points
        // from the wrist toward the palm. All plates share the hand transform.
        internal static void Glove(Transform joint,Quaternion bind)
        {
            Prepare();
            var wrist=Group("Lion gauntlet",joint);
            wrist.localRotation=Quaternion.Inverse(bind);
            wrist.localScale=Vector3.one/Mathf.Abs(joint.lossyScale.x);
            var grip=Group("Grip",wrist,Vector3.forward*(.075f*1.06f));
            grip.localRotation=Quaternion.AngleAxis(35,Vector3.right);
            void Shell(Transform parent,Material m,Vector3 pos,Vector3 dimensions,float tilt=0){
                var o=Shape("Gauntlet",parent,PrimitiveType.Sphere,m,pos,dimensions);
                o.localRotation=Quaternion.Euler(tilt,0,0);
            }
            Shell(wrist,black,new Vector3(0,0,.019f),new Vector3(.091f,.094f,.115f));
            Shell(wrist,steel,new Vector3(0,0,-.009f),new Vector3(.113f,.116f,.082f));
            for(int i=0;i<3;i++){
                var t=Skin("Wrist lame",wrist,Lathe("Wrist",new(float,float)[]{(.048f,-.011f),(.058f,-.008f),(.056f,.005f),(.049f,.009f)},.94f,24),i==0?rim:steel);
                t.localRotation=Quaternion.Euler(90,0,0);
                t.localPosition=Vector3.forward*(i*.013f-.021f);
            }
            Shell(grip,black,new Vector3(.032f,0,-.014f),new Vector3(.056f,.117f,.086f));
            Shell(grip,steel,new Vector3(.046f,0,-.017f),new Vector3(.036f,.122f,.091f));
            for(int i=0;i<4;i++){
                float y=.043f-i*.028f;
                var p=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
                // Curved finger shells follow the handle, with dark seams between joints.
                const int count=12;
                for(int j=0;j<=24;j++){
                    float angle=Mathf.Lerp(-.24f,3.93f,j/24f);
                    float radius=.039f;
                    float tube=(i==3?.013f:.0145f)*(j==24?.48f:1);
                    for(int k=0;k<count;k++){
                        float t=k*2*Mathf.PI/count;
                        float d=radius+tube*Mathf.Cos(t);
                        p.Add(new Vector3(d*Mathf.Cos(angle),y+tube*Mathf.Sin(t),d*Mathf.Sin(angle)));
                        uv.Add(new Vector2(k/(float)count,j/24f));
                        if(j==0)continue;
                        int a=j*count+k,b=j*count+(k+1)%count;
                        tris.Add(a-count);tris.Add(b-count);tris.Add(a);
                        tris.Add(a);tris.Add(b-count);tris.Add(b);
                    }
                }
                Skin("Curled finger",grip,Mesh("Glove",p,uv,tris),black);
                for(int j=0;j<4;j++){
                    float a=.24f+j*.86f;
                    var o=Shape("Finger plate",grip,PrimitiveType.Sphere,j==3?rim:steel,
                        new Vector3(.043f*Mathf.Cos(a),y,.043f*Mathf.Sin(a)),new Vector3(.029f,.027f,.044f));
                    o.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
                }
                Shell(grip,brass,new Vector3(.062f,y,-.012f),Vector3.one*.007f);
            }
            Shell(grip,black,new Vector3(-.035f,.032f,-.03f),new Vector3(.049f,.057f,.079f),-28);
            Shell(grip,steel,new Vector3(-.053f,.027f,-.012f),new Vector3(.034f,.049f,.067f),28);
            Shell(grip,rim,new Vector3(-.057f,.006f,.018f),new Vector3(.03f,.035f,.057f),41);
        }

        // The same curved face supplies the collision hull and the painted surface.
        internal static Mesh Shield(Transform root)
        {
            Prepare();
            var outline=new List<Vector2>();
            for(int i=0;i<=16;i++){
                float u=i/8f-1;
                outline.Add(new Vector2(.28f*u,.412f-.018f*u*u));
            }
            for(int i=1;i<=32;i++){
                float t=i/32f;
                outline.Add(new Vector2(.28f*(1-t*t*t)+.009f*Mathf.Sin(t*Mathf.PI),.394f-.83f*t));
            }
            for(int i=47;i>=17;i--)outline.Add(new Vector2(-outline[i].x,outline[i].y));
            int count=outline.Count;
            Vector3 Point(int i,float scale,float z){
                var q=outline[i]*scale;
                return new Vector3(q.x,q.y,z+.038f-.51f*q.x*q.x);
            }
            Mesh Surface(string label,Material finish,params (float scale,float depth)[] rings){
                var p=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
                for(int r=0;r<rings.Length;r++)for(int i=0;i<count;i++){
                    var v=Point(i,rings[r].scale,rings[r].depth);
                    p.Add(v);uv.Add(new Vector2(.5f-v.x/.6f,.5f+v.y/.88f));
                    if(r==0)continue;
                    int a=r*count+i,b=r*count+(i+1)%count;
                    tris.Add(a-count);tris.Add(b-count);tris.Add(a);
                    tris.Add(a);tris.Add(b-count);tris.Add(b);
                }
                var mesh=Mesh(label,p,uv,tris);Skin(label,root,mesh,finish);return mesh;
            }
            var face=new (float,float)[17];
            for(int i=0;i<face.Length;i++)face[i]=(i/16f,.011f);
            var hull=Surface("Painted linen",paint,face);
            for(int i=0;i<face.Length;i++)face[i]=(1-i/16f,-.011f);
            Surface("Timber backing",wood,face);
            Surface("Rolled edge",rim,(.954f,.012f),(.988f,.014f),(1,.009f),(1,-.009f),(.987f,-.014f),(.946f,-.012f));
            Surface("Oxide border",red,(.884f,.0119f),(.96f,.0119f));
            Surface("Gilt thread",brass,(.912f,.0126f),(.921f,.0126f));
            Surface("Inner keyline",red,(.858f,.012f),(.865f,.012f));
            for(int i=0;i<count;i+=4)
                Shape("Rivet",root,PrimitiveType.Sphere,steel,Point(i,.975f,.014f),new Vector3(.012f,.012f,.006f));
            foreach(int side in new[]{-1,1}){
                var handle=Group("Leather loop",root,new Vector3(side==1?0:-.164f,0,.016f));
                for(int j=0;j<12;j++){
                    float t=(j+.5f)*Mathf.PI/12;
                    var strap=Shape("Strap",handle,PrimitiveType.Cube,leather,new Vector3(0,.126f*Mathf.Cos(t),-.119f*Mathf.Sin(t)),new Vector3(.042f,.034f,.009f));
                    strap.localRotation=Quaternion.Euler(90-t*Mathf.Rad2Deg,0,0);
                }
            }
            return hull;
        }
    }
}

