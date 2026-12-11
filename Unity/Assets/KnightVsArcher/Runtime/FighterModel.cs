
using System.Collections.Generic;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class FighterModel
    {
        private struct Limb {public Transform Upper,Lower,Joint,End,Pad;}
        private readonly bool knight;
        private readonly Transform root,torso,head,sword,bow,stringGuide,sheath;
        private readonly Transform[] quiver;
        private readonly Transform arrowNock;
        public readonly Transform Figure,Shield;
        public readonly Mesh ShieldHull;
        private readonly Limb[] arms=new Limb[2],legs=new Limb[2];
        private readonly LineRenderer stringLine;
        private readonly Mesh cape;
        private readonly Vector3[] capeVertices;
        private readonly MeshRenderer[] firstPersonHide;
        private static Material steel,edge,mid,mail,burnished,blood,green,felt,leather,brown,black,skin,bark,feather;
        private static Mesh arrowFeather,arrowPoint;
        private static readonly Vector2[] Heater={
            new(-.35f,.29f),new(-.32f,.44f),new(-.20f,.50f),new(0,.535f),new(.20f,.50f),new(.32f,.44f),new(.35f,.29f),
            new(.36f,.08f),new(.324f,-.17f),new(.22f,-.36f),new(0,-.55f),new(-.22f,-.36f),new(-.324f,-.17f),new(-.36f,.08f)
        };
        public static void Prepare()
        {
            if(steel)return;
            steel=Material("Forged steel",Hex(0x85949c),.78f,.65f);
            edge=Material("Polished steel edges",Hex(0xc3ced0),.83f,.68f);
            mid=Material("Oxidized plate joints",Hex(0x43535d),.73f,.53f);
            mail=Material("Riveted chainmail",Hex(0x282f32),.66f,.38f);
            burnished=Material("Burnished brass",Hex(0xb68b50),.69f,.52f);
            blood=Material("Crimson canvas",Hex(0x682828),0,.17f);
            green=Material("Forest-dyed wool",Hex(0x546043),0,.12f);
            felt=Material("Wool folds",Hex(0x303d31),0,.16f);
            brown=Material("Boot leather",Hex(0x392d25),0,.22f);
            leather=Material("Weathered leather",Hex(0x725031),.02f,.28f);
            black=Material("Helmet shadow",Hex(0x141819),0,.02f);
            skin=Material("Skin",Hex(0xc48d6e),0,.3f);
            bark=Material("Ash wood",Hex(0x786044),0,.35f);
            feather=Material("Feather fletching",Hex(0xe0ce9c),0,.16f);
            arrowFeather=Plate("Feather",new[]{new Vector2(0,-.67f),new Vector2(.047f,-.59f),new Vector2(.041f,-.52f),new Vector2(0,-.49f)},.003f);
            arrowPoint=Lathe("Bodkin",new (float,float)[]{(.016f,0),(.019f,.043f),(0,.103f)},1,4);
            var texture=new Texture2D(64,64,TextureFormat.RGBA32,true){name="Chain links",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[64*64];
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float a=((x+(y/8%2)*4)%8-3.5f)/3.6f,b=(y%8-3.5f)/2.5f;
                byte v=(byte)(Mathf.Abs(a*a+b*b-1)<.42f?223:98);
                pixels[x+64*y]=new Color32(v,v,v,255);
            }
            texture.SetPixels32(pixels);texture.Apply();
            mail.mainTexture=texture;mail.mainTextureScale=new Vector2(2,2);
        }

        public FighterModel(Transform actor,bool heavy)
        {
            Prepare();
            root=actor;knight=heavy;
            Figure=Group("Anatomical rig",root);
            torso=Group("Torso and waist",Figure);head=Group("Head",Figure,new Vector3(0,1.87f,0));
            var chest=Lathe("Fitted torso",new (float,float)[]{(.21f,.98f),(.239f,1.06f),(.233f,1.19f),(.287f,1.31f),(.347f,1.49f),(.30f,1.60f),(.17f,1.68f),(.122f,1.76f)},.70f,22);
            Skin("Jack under cuirass",torso,chest,heavy?mail:green);
            Skin("Waist skirt",torso,Lathe("Skirt",new (float,float)[]{(.234f,.83f),(.272f,.9f),(.24f,1.07f),(.233f,1.14f)},.83f),heavy?mail:brown);
            Skin("Waist belt",torso,Lathe("Belt",new (float,float)[]{(.253f,1.047f),(.26f,1.057f),(.261f,1.128f),(.249f,1.14f)},.79f),brown);
            Cube(torso,burnished,new Vector3(0,1.09f,.22f),new Vector3(.088f,.066f,.025f));
            Cube(torso,brown,new Vector3(0,1.09f,.236f),new Vector3(.055f,.036f,.01f));
            if(heavy) KnightTorso(); else ArcherTorso();
            BuildHead();
            for(int i=0;i<2;i++) {
                int s=2*i-1;
                arms[i]=MakeLimb($"Arm {s}",false,heavy);
                legs[i]=MakeLimb($"Leg {s}",true,heavy);
            }
            sword=BuildSword(root,heavy);
            if(heavy) {
                Shield=Group("Heraldic heater shield",root);
                ShieldHull=Plate("Shield collision hull",Heater,.08f);
                Skin("Shield backing",Shield,ShieldHull,mid);
                var border=Skin("Brass binding",Shield,Plate("Bezel",Scaled(Heater,.958f),.042f),burnished);
                border.localPosition=new Vector3(0,0,.045f);
                var field=Skin("Oxblood face",Shield,Plate("Painted face",Scaled(Heater,.903f),.030f),blood);
                field.localPosition=new Vector3(0,0,.074f);
                var heraldry=Plate("Heraldic falcon",new[]{new Vector2(-.059f,-.32f),new Vector2(-.059f,.093f),new Vector2(-.235f,.31f),new Vector2(-.18f,.369f),new Vector2(0,.28f),new Vector2(.18f,.369f),new Vector2(.235f,.31f),new Vector2(.059f,.093f),new Vector2(.059f,-.32f)},.016f);
                Skin("Brass falcon",Shield,heraldry,burnished).localPosition=Vector3.forward*.113f;
                Egg(Shield,burnished,new Vector3(0,0,.128f),new Vector3(.176f,.176f,.086f));
                Egg(Shield,mid,new Vector3(0,0,.171f),new Vector3(.10f,.10f,.044f));
                foreach(var v in Heater)Egg(Shield,edge,new Vector3(v.x*.943f,v.y*.937f,.099f),Vector3.one*.031f);
            } else {
                bow=Group("Longbow",root);
                var bend=new [] {new Vector3(0,-.79f,-.16f),new Vector3(0,-.67f,.025f),new Vector3(0,-.43f,.10f),new Vector3(0,-.21f,.082f),new Vector3(0,0,.026f),
                    new Vector3(0,.21f,.082f),new Vector3(0,.43f,.10f),new Vector3(0,.67f,.025f),new Vector3(0,.79f,-.16f)};
                CurvedRod(bow,bend,bark,.027f);
                Egg(bow,brown,new Vector3(0,0,.032f),new Vector3(.081f,.237f,.081f));
                stringGuide=Group("Bowstring",bow);
                stringLine=stringGuide.gameObject.AddComponent<LineRenderer>();
                stringLine.useWorldSpace=false;stringLine.positionCount=3;
                stringLine.startWidth=stringLine.endWidth=.007f;
                stringLine.sharedMaterial=feather;
                stringLine.SetPosition(0,bend[0]);stringLine.SetPosition(2,bend[^1]);
                arrowNock=Arrow(bow);
                Transform caseRoot=Group("Side scabbard",torso,new Vector3(-.294f,1.02f,-.08f));
                caseRoot.localRotation=Quaternion.Euler(0,0,-18);
                Skin("Scabbard",caseRoot,Lathe("Scabbard shell",new (float,float)[]{(.024f,-.49f),(.047f,-.43f),(.05f,.19f),(.058f,.22f)},.52f,12),brown);
                sheath=BuildSword(caseRoot,false);
                sheath.localPosition=Vector3.up*.31f;sheath.localRotation=Quaternion.Euler(90,0,0);sheath.localScale=new Vector3(.7f,.7f,.31f);
                var back=Group("Leather quiver",torso,new Vector3(.246f,1.22f,-.27f));
                back.localRotation=Quaternion.Euler(-7,0,17);
                Skin("Quiver sleeve",back,Lathe("Quiver sleeve",new (float,float)[]{(.077f,-.34f),(.085f,-.31f),(.126f,.36f),(.135f,.41f),(.103f,.416f),(.095f,.368f)},.77f,16),leather);
                foreach(float y in new[]{-.31f,.28f,.365f}) Skin("Quiver binding",back,Lathe("Binding",new (float,float)[]{(.102f,y),(.139f,y+.017f),(.138f,y+.054f)},.81f,12),brown);
                quiver=new Transform[7];
                for(int i=0;i<quiver.Length;i++){
                    var a=quiver[i]=Arrow(back);
                    a.localPosition=new Vector3((i%4-1.6f)*.046f,.035f+(i*3%4)*.072f,(i%2-.5f)*.084f);
                    a.localRotation=Quaternion.Euler(83+(i%3)*7,0,(i-3)*4);
                }
            }
            cape=MakeCape();
            capeVertices=cape.vertices;
            firstPersonHide=Figure.GetComponentsInChildren<MeshRenderer>(true);
        }

        private void KnightTorso()
        {
            Skin("Rounded cuirass",torso,Lathe("Cuirass",new (float,float)[]{(.235f,1.13f),(.252f,1.20f),(.285f,1.29f),(.326f,1.43f),(.344f,1.51f),(.311f,1.62f),(.173f,1.65f)},.73f,23),steel);
            CurvedRod(torso,new[]{new Vector3(-.29f,1.54f,.133f),new Vector3(-.15f,1.49f,.226f),new Vector3(0,1.44f,.253f),new Vector3(.15f,1.49f,.226f),new Vector3(.29f,1.54f,.133f)},edge,.011f);
            CurvedRod(torso,new[]{new Vector3(0,1.59f,.228f),new Vector3(0,1.37f,.253f),new Vector3(0,1.22f,.203f)},mid,.012f);
            for(int row=0;row<4;row++){
                float y=1.11f-row*.063f, r=.231f+row*.013f;
                Skin("Articulated fauld",torso,Lathe("Fauld",new (float,float)[]{(r+.024f,y-.045f),(r+.028f,y),(r,y+.014f)},.79f),row%2==0?mid:steel);
            }
            var banner=Plate("Tabard",new[]{new Vector2(-.125f,1.052f),new Vector2(.125f,1.052f),new Vector2(.122f,.62f),new Vector2(.045f,.576f),new Vector2(-.05f,.62f),new Vector2(-.122f,.596f)},.021f);
            Skin("Tabard",torso,banner,blood).localPosition=Vector3.forward*.223f;
            for(int s=-1;s<=1;s+=2)for(int i=0;i<4;i++) Egg(torso,burnished,new Vector3(s*(.22f-.015f*i),1.54f-i*.075f,.187f+i*.008f),Vector3.one*.028f);
        }
        private void ArcherTorso()
        {
            var jack=Plate("Leather jack",new[]{new Vector2(-.232f,1.54f),new Vector2(-.15f,1.62f),new Vector2(.15f,1.62f),new Vector2(.232f,1.54f),new Vector2(.166f,1.13f),new Vector2(-.166f,1.13f)},.056f);
            Skin("Leather jack",torso,jack,leather).localPosition=Vector3.forward*.15f;
            for(int row=0;row<6;row++)for(int col=-2;col<=2;col++) {
                var plate=Cube(torso,row%2==0?leather:brown,new Vector3(col*.066f,1.49f-row*.058f,.213f),new Vector3(.058f,.046f,.024f));
                plate.localEulerAngles=new Vector3(0,0,col*7);
                Egg(torso,burnished,plate.localPosition+Vector3.forward*.017f,Vector3.one*.012f);
            }
            CurvedRod(torso,new[]{new Vector3(-.219f,1.63f,.15f),new Vector3(-.092f,1.43f,.251f),new Vector3(.044f,1.27f,.236f),new Vector3(.177f,1.079f,.16f)},brown,.026f);
        }
        private void BuildHead()
        {
            if(knight) {
                Skin("Helmet bowl",head,Lathe("Raised helmet bowl",new (float,float)[]{(.103f,-.169f),(.159f,-.152f),(.19f,-.031f),(.184f,.077f),(.143f,.157f),(.077f,.210f),(0,.223f)},.917f,24),steel);
                Skin("Helmet band",head,Lathe("Helmet band",new (float,float)[]{(.178f,-.087f),(.191f,-.039f),(.188f,.018f)},.94f,24),mid);
                var visor=Plate("Visor",new[]{new Vector2(-.161f,.095f),new Vector2(-.11f,.116f),new Vector2(.11f,.116f),new Vector2(.16f,.094f),new Vector2(.174f,-.029f),new Vector2(.112f,-.143f),new Vector2(0,-.173f),new Vector2(-.112f,-.143f),new Vector2(-.174f,-.029f)},.046f);
                Skin("Beaked visor",head,visor,steel).localPosition=Vector3.forward*.127f;
                Cube(head,black,new Vector3(0,.04f,.176f),new Vector3(.309f,.029f,.013f));
                CurvedRod(head,new[]{new Vector3(0,-.143f,.18f),new Vector3(0,-.045f,.217f),new Vector3(0,.056f,.199f),new Vector3(0,.155f,.104f)},edge,.017f);
                for(int i=-4;i<=4;i++)if(i!=0)Cube(head,black,new Vector3(i*.026f,-.073f+(i%2)*.019f,.178f),new Vector3(.010f,.025f,.010f));
                foreach(int s in new[]{-1,1})Egg(head,burnished,new Vector3(s*.162f,.021f,.123f),Vector3.one*.043f);
                CurvedRod(head,new[]{new Vector3(0,.172f,-.12f),new Vector3(0,.223f,-.073f),new Vector3(0,.224f,.025f),new Vector3(0,.193f,.083f)},edge,.013f);
            } else {
                Egg(head,felt,new Vector3(0,.03f,-.021f),new Vector3(.356f,.423f,.354f));
                Egg(head,black,new Vector3(0,.015f,.113f),new Vector3(.265f,.295f,.129f));
                Egg(head,skin,new Vector3(0,-.008f,.141f),new Vector3(.192f,.227f,.130f));
                Egg(head,skin,new Vector3(0,-.014f,.209f),new Vector3(.047f,.057f,.057f));
                Egg(head,brown,new Vector3(0,-.102f,.172f),new Vector3(.146f,.083f,.072f));
                for(int s=-1;s<=1;s+=2) {
                    Egg(head,black,new Vector3(s*.045f,.015f,.193f),new Vector3(.048f,.018f,.017f));
                    CurvedRod(head,new[]{new Vector3(0,.187f,.105f),new Vector3(s*.101f,.144f,.144f),new Vector3(s*.145f,.048f,.113f),new Vector3(s*.109f,-.124f,.137f),new Vector3(s*.059f,-.144f,.17f)},green,.027f);
                }
            }
        }
        private Limb MakeLimb(string label,bool leg,bool heavy)
        {
            float w=leg?.112f:.085f;
            var profile=new (float,float)[]{(w*.65f,0),(w*.95f,.12f),(w*1.09f,.38f),(w*.98f,.77f),(w*.78f,1)};
            var upper=Skin(label+" upper",Figure,Lathe(label+" upper shell",profile,.90f,13),heavy?steel:leg?brown:green);
            var lower=Skin(label+" lower",Figure,Lathe(label+" tapered shell",profile,.88f,13),heavy?steel:leg?leather:green);
            foreach(var l in new[]{upper,lower})foreach(float y in new[]{.12f,.75f}){
                Skin("Trim band",l,Lathe("Flange",new (float,float)[]{(w*.94f,y),(w*1.08f,y+.027f),(w*1.06f,y+.072f)},.92f,11),heavy?mid:brown);
            }
            var joint=Egg(Figure,heavy?mid:leather,Vector3.zero,Vector3.one*(leg?.22f:.159f));
            var end=Egg(Figure,heavy?mid:brown,Vector3.zero,leg?new Vector3(.206f,.151f,.341f):new Vector3(.151f,.169f,.149f));
            var pad=leg?Egg(Figure,heavy?edge:leather,Vector3.zero,new Vector3(.17f,.188f,.12f)):Egg(Figure,heavy?steel:green,Vector3.zero,heavy?new Vector3(.322f,.24f,.29f):new Vector3(.247f,.20f,.231f));
            return new Limb{Upper=upper,Lower=lower,Joint=joint,End=end,Pad=pad};
        }
        private static Transform BuildSword(Transform parent,bool heavy)
        {
            var handle=Group(heavy?"Longsword":"Short sword",parent);
            float w=heavy?.056f:.044f;
            var blade=Plate("Tapered sword steel",new[]{new Vector2(-w,.135f),new Vector2(-w*.68f,.78f),new Vector2(0,1),new Vector2(w*.68f,.78f),new Vector2(w,.135f)},.026f);
            var bladeSkin=Skin("Blade",handle,blade,edge);
            bladeSkin.localRotation=Quaternion.Euler(90,0,0);
            var guard=Egg(handle,burnished,new Vector3(0,0,.145f),new Vector3(heavy?.32f:.22f,.044f,.063f));
            guard.localEulerAngles=new Vector3(0,0,-9);
            Cube(handle,brown,new Vector3(0,0,.052f),new Vector3(.050f,.054f,.156f));
            for(int i=0;i<5;i++)Egg(handle,leather,new Vector3(0,0,i*.024f),new Vector3(.064f,.065f,.018f));
            Egg(handle,burnished,new Vector3(0,0,-.049f),Vector3.one*.069f);
            return handle;
        }
        public static Transform Arrow(Transform parent)
        {
            Prepare();
            var node=Group("Ash arrow",parent);
            Cube(node,bark,new Vector3(0,0,-.353f),new Vector3(.012f,.012f,.706f));
            var point=Skin("Steel bodkin",node,arrowPoint,mid);
            point.localPosition=new Vector3(0,0,-.079f);point.localEulerAngles=new Vector3(90,0,0);
            for(int i=0;i<3;i++) {
                var turn=Group("Fletching",node);turn.localEulerAngles=new Vector3(0,0,i*120);
                Skin("Quill",turn,arrowFeather,feather).localEulerAngles=new Vector3(90,0,0);
            }
            return node;
        }

        private Mesh MakeCape()
        {
            List<Vector3> positions=new();List<Vector2> uv=new();List<int> indices=new();
            const int horizontal=12,vertical=14;
            for(int i=0;i<=vertical;i++)for(int j=0;j<=horizontal;j++){
                float x=(float)j/horizontal,y=(float)i/vertical;
                positions.Add(CapeVertex(x,y,0,0));uv.Add(new Vector2(x,1-y));
                if(i==vertical||j==horizontal)continue;
                int a=i*(horizontal+1)+j,b=a+horizontal+1;
                indices.Add(a);indices.Add(a+1);indices.Add(b);
                indices.Add(b);indices.Add(a+1);indices.Add(b+1);
            }
            var mesh=Mesh("Tailored mantle",positions,uv,indices);mesh.MarkDynamic();
            Skin("Riding mantle",torso,mesh,knight?blood:felt);
            return mesh;
        }
        private Vector3 CapeVertex(float u,float v,float time,float running)
        {
            float x=u*2-1;
            return new Vector3(x*(.17f+.19f*Mathf.Sin(v*2.3f)),1.63f-v*(knight?1.02f:.58f)-v*v*.12f*(1-Mathf.Abs(x)),
                -.176f-.061f*Mathf.Cos(x*1.47f)-.018f*v*(Mathf.Cos(x*12)+Mathf.Cos(x*26))-.238f*v*v*running+Mathf.Sin(time*5+x*4+v*3)*v*.027f);
        }
        public void Pose(Fighter f,bool first,float clock)
        {
            float moving=Mathf.Clamp01(f.Velocity.magnitude/4.65f),wave=f.StepCycle;
            float go=1-Mathf.Exp(-f.Death*2.8f);
            float roll=f.Roll&&f.DodgeLeft>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(f.DodgeAge/.43f)):0;
            Figure.localRotation=Quaternion.Euler(roll*170-f.Recoil*11,0,-go*88);
            Figure.localPosition=new Vector3(go*.22f,-go*.205f-roll*.38f+Mathf.Sin(wave*2)*moving*.031f,0);
            torso.localRotation=Quaternion.Euler(f.Sprint?8:f.Drawing?4:0,0,Mathf.Sin(wave)*3.5f*moving+f.Recoil*9);
            head.localRotation=Quaternion.Euler(f.Drawing?-8:-f.Recoil*22,f.Drawing?12:0,0);
            foreach(var renderer in firstPersonHide)renderer.enabled=!first;
            if(!first) {
                for(int i=0;i<capeVertices.Length;i++)capeVertices[i]=CapeVertex(i%13/12f,i/13/14f,clock,moving);
                cape.vertices=capeVertices;cape.RecalculateNormals();
            }
            f.BladePose(f.AttackTime,out var hand,out var tip);
            var direction=tip-hand;
            sword.SetPositionAndRotation(hand,Quaternion.LookRotation(direction));
            sword.localScale=new Vector3(1,1,direction.magnitude);
            sword.gameObject.SetActive(!f.Bow);
            if(f.Dead) {
                sword.position=new Vector3(hand.x+go*.36f,Mathf.Lerp(hand.y,.09f,go),hand.z);
                sword.rotation=Quaternion.Slerp(sword.rotation,Quaternion.Euler(0,f.Yaw+79,0),go);
            }
            Vector3 left=Vector3.zero,right=Vector3.zero;
            if(knight) {
                f.ShieldPose(out var pivot,out float facing);
                if(f.Attack==Technique.Bash)pivot=Vector3.Lerp(hand,tip,.7f);
                Shield.SetPositionAndRotation(pivot,Quaternion.Euler(f.Recoil*Mathf.Sin(clock*60)*18,facing,f.Shield<=0?-20:0));
                if(f.Dead) {
                    Shield.position+=new Vector3(-go*.45f,-go*.94f,0);
                    Shield.rotation=Quaternion.Euler(go*85,facing,0);
                }
                left=root.InverseTransformPoint(pivot)-new Vector3(0,0,.086f);
            } else {
                Vector3 axis=f.Drawing||f.Release>.13f?f.Aim:(f.Facing+Vector3.down*.28f+Vector3.right*.16f).normalized;
                Vector3 origin=f.BowOrigin+Vector3.down*(f.Drawing||f.Release>.13f?0:.25f);
                bow.SetPositionAndRotation(origin,Quaternion.LookRotation(axis)*Quaternion.Euler(0,0,f.Drawing?-7:-22));
                if(f.Dead) {
                    bow.position+=new Vector3(0,-go*1.13f,0);
                    bow.rotation=Quaternion.Euler(go*83,f.Yaw,0);
                }
                bow.gameObject.SetActive(f.Bow);sheath.gameObject.SetActive(f.Bow);
                float pull=.157f+f.Draw*.55f;
                stringLine.SetPosition(1,new Vector3(0,0,-pull));
                arrowNock.localPosition=new Vector3(0,0,.70f-pull);
                arrowNock.gameObject.SetActive(f.Drawing);
                left=root.InverseTransformPoint(origin);
                right=root.InverseTransformPoint(origin-axis*pull)+Vector3.right*.18f;
                for(int i=0;i<quiver.Length;i++)quiver[i].gameObject.SetActive(i<f.Ammo);
            }
            for(int i=0;i<2;i++){
                int side=2*i-1;
                float step=wave+i*Mathf.PI,sin=Mathf.Sin(step);
                Vector3 hip=new(side*.145f,.98f,0),ankle=new(side*.152f,.115f+Mathf.Max(0,Mathf.Cos(step))*.16f*moving,sin*.28f*moving);
                Vector3 knee=Vector3.Lerp(hip,ankle,.52f)+Vector3.forward*(.079f+roll*.14f);
                Limb a=legs[i];
                Segment(a.Upper,knee,hip);Segment(a.Lower,ankle,knee);
                a.Joint.localPosition=knee;a.Pad.localPosition=knee+Vector3.forward*.066f;
                a.End.localPosition=ankle+new Vector3(0,-.031f,.076f);a.End.localEulerAngles=new Vector3(-sin*moving*10,side*8,0);
                Vector3 shoulder=new(side*.301f,1.52f,0);
                Vector3 glove=f.Bow?(i==0?left:right):i==1?root.InverseTransformPoint(hand):knight?left:new Vector3(-.344f,1.12f,sin*.25f*moving);
                if(f.Swap>0)glove=Vector3.Lerp(glove,new Vector3(side*.35f,1.1f,-.18f),Mathf.Clamp01(f.Swap*3));
                Vector3 elbow=Vector3.Lerp(shoulder,glove,.52f)+new Vector3(side*.116f,-.092f,-.075f);
                a=arms[i];Segment(a.Upper,elbow,shoulder);Segment(a.Lower,glove,elbow);
                a.Joint.localPosition=elbow;a.End.localPosition=glove;a.Pad.localPosition=shoulder;
            }
        }
        private static Transform Egg(Transform parent,Material m,Vector3 p,Vector3 s)=>Shape("Tailored volume",parent,PrimitiveType.Sphere,m,p,s);
        private static Transform Cube(Transform parent,Material m,Vector3 p,Vector3 s)=>Shape("Hardware",parent,PrimitiveType.Cube,m,p,s);
        private static void CurvedRod(Transform parent,Vector3[] points,Material m,float r)
        {
            int segments=(points.Length-1)*3;
            var v=new List<Vector3>();var uv=new List<Vector2>();var faces=new List<int>();
            for(int i=0;i<=segments;i++){
                Vector3 p=Curve(points,i/(float)segments);
                Vector3 forward=(Curve(points,Mathf.Min(1,(i+.1f)/segments))-Curve(points,Mathf.Max(0,(i-.1f)/segments))).normalized;
                Vector3 a=Vector3.Cross(forward,Mathf.Abs(Vector3.Dot(forward,Vector3.right))>.90f?Vector3.up:Vector3.right).normalized;
                Vector3 b=Vector3.Cross(a,forward);
                for(int j=0;j<7;j++){
                    float theta=j*Mathf.PI*2/7;
                    v.Add(p+r*(a*Mathf.Cos(theta)+b*Mathf.Sin(theta)));uv.Add(new Vector2(j/7f,i/(float)segments));
                    if(i==segments)continue;
                    int u=i*7+j,w=i*7+(j+1)%7;
                    faces.Add(u);faces.Add(w);faces.Add(u+7);faces.Add(w);faces.Add(w+7);faces.Add(u+7);
                }
            }
            Skin("Curved trim",parent,Mesh("Curved trim",v,uv,faces),m);
        }
        private static Vector3 Curve(Vector3[] pts,float ratio)
        {
            float pos=ratio*(pts.Length-1);
            int i=Mathf.Min(pts.Length-2,(int)pos);
            float t=pos-i;var a=pts[Mathf.Max(0,i-1)];var b=pts[i];var c=pts[i+1];var d=pts[Mathf.Min(pts.Length-1,i+2)];
            return .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
        }
        public void Dispose()
        {
            var removed=new HashSet<Mesh>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true)){
                Mesh mesh=filter.sharedMesh;
                if(!mesh||mesh==arrowPoint||mesh==arrowFeather||IsSharedPrimitive(mesh)||!removed.Add(mesh))continue;
                Object.Destroy(mesh);
            }
        }
    }
}
