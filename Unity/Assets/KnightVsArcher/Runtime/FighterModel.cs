using System.Collections.Generic;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class FighterModel
    {
        private struct Limb {public Transform Upper,Lower,Joint,End,Pad;}
        private readonly bool knight,mercenary,riggedArcher;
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
        private readonly BipedSkin rig;
        private readonly Mesh bowWood;
        private readonly Vector3[] bowRest,bowPose;
        private float bendBefore=-1;
        public int RigBones=>rig?.BoneCount??0;
        public int RigMeshes=>rig?.SkinnedParts??0;
        public int GripHandSign=>mercenary&&rig!=null?rig.PrimaryHand*2-1:1;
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

        public FighterModel(Transform actor,Side side)
        {
            Prepare();
            bool heavy=side==Side.Knight;
            root=actor;knight=heavy;mercenary=side==Side.Mercenary;
            Figure=Group("Anatomical rig",root);
            if(mercenary){
                sword=Group("Pollaxe weapon pivot",root);
                rig=BipedSkin.Build(Figure,sword,null,Side.Mercenary);
                if(rig==null)throw new System.InvalidOperationException("The mercenary rig or its pollaxe is missing.");
                return;
            }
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
                bowWood=bow.GetComponentInChildren<MeshFilter>().sharedMesh;
                bowRest=bowWood.vertices;
                bowPose=new Vector3[bowRest.Length];
                bowWood.MarkDynamic();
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
                var back=Group("Leather quiver",torso,new Vector3(.117f,1.24f,-.21f));
                back.localRotation=Quaternion.Euler(-5,0,-18);
                Skin("Quiver sleeve",back,Lathe("Quiver sleeve",new (float,float)[]{(.077f,-.34f),(.085f,-.31f),(.126f,.36f),(.135f,.41f),(.103f,.416f),(.095f,.368f)},.77f,16),leather);
                foreach(float y in new[]{-.31f,.28f,.365f}) Skin("Quiver binding",back,Lathe("Binding",new (float,float)[]{(.102f,y),(.139f,y+.017f),(.138f,y+.054f)},.81f,12),brown);
                quiver=new Transform[7];
                for(int i=0;i<quiver.Length;i++){
                    var a=quiver[i]=Arrow(back);
                    a.localPosition=new Vector3((i%4-1.6f)*.046f,.035f+(i*3%4)*.072f,(i%2-.5f)*.084f);
                    a.localRotation=Quaternion.Euler(83+(i%3)*7,0,(i-3)*4);
                }
                // Rigged Archer (generated v3 body + bow): the skinned mesh replaces the
                // procedural body, but the live equipment systems stay procedural and
                // animated by Pose/PoseBow below (string pull, nock arrow, ammo quiver,
                // scabbard sword). Hide only the primitive body parts.
                rig=BipedSkin.Build(Figure,bow,null,Side.Archer);
                if(rig!=null){
                    riggedArcher=true;
                    rig.AttachGear(back,caseRoot);
                    foreach(var r in torso.GetComponentsInChildren<Renderer>(true))
                        if(!r.transform.IsChildOf(caseRoot)&&!r.transform.IsChildOf(back))r.enabled=false;
                    foreach(var r in head.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                    foreach(var limb in arms)HideLimb(limb);
                    foreach(var limb in legs)HideLimb(limb);
                    foreach(var r in bow.GetComponentsInChildren<Renderer>(true)){
                        if(r.transform.IsChildOf(arrowNock)||r is LineRenderer||r.transform.name=="Archer_Bow")continue;
                        r.enabled=false;
                    }
                }
            }
            cape=MakeCape();
            capeVertices=cape.vertices;
            if(riggedArcher)foreach(var filter in torso.GetComponentsInChildren<MeshFilter>(true))
                if(filter.sharedMesh==cape&&filter.TryGetComponent<Renderer>(out var capeRenderer))capeRenderer.enabled=false; // v3 coat tails are part of the skinned body
            firstPersonHide=Figure.GetComponentsInChildren<MeshRenderer>(true);
            if(heavy)rig=BipedSkin.Build(Figure,sword,Shield,Side.Knight);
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
            DuelGait gait=DuelGait.Sample(f,root);
            float go=1-Mathf.Exp(-f.Death*2.8f);
            float rollProgress=f.Roll&&f.DodgeLeft>0?Mathf.SmoothStep(0,1,Mathf.Clamp01(f.DodgeAge/.43f)):0;
            float dip=Mathf.Sin(rollProgress*Mathf.PI);
            Figure.localRotation=Quaternion.Euler(rollProgress*360-f.Recoil*8,0,-go*88);
            // Rotate about the tucked waist so the head stays above the floor.
            Vector3 waist=Vector3.up*.98f;
            Figure.localPosition=new Vector3(go*.22f,go*.21f-dip*.035f,0)
                +waist-Quaternion.Euler(rollProgress*360,0,0)*waist;
            if(mercenary){
                var polearm=PollaxePose.Sample(f,f.AttackTime);
                Vector3 grip=polearm.Grip;
                Quaternion rotate=polearm.Rotation;
                if(f.Dead){
                    grip=Vector3.Lerp(grip,root.position+root.right*.65f+root.forward*.54f+Vector3.up*.12f,go);
                    rotate=Quaternion.Slerp(rotate,Quaternion.LookRotation(root.forward,Vector3.up),go);
                }
                sword.SetPositionAndRotation(grip,rotate);
                rig.Pose(f,gait,Vector3.zero,Vector3.zero,clock,first,polearm);
                return;
            }
            torso.localPosition=Vector3.up*gait.Pelvis;
            torso.localRotation=Quaternion.Euler(gait.Lean*.82f+(f.Drawing?5:0),gait.Twist+f.AimBlend*21+f.GuardBlend*7,-f.Recoil*12);
            head.localPosition=new Vector3(0,1.87f+gait.Pelvis,0);
            head.localRotation=Quaternion.Euler((f.Drawing?-5:0)-gait.Lean*.61f-f.Recoil*12,f.Drawing?-13:-gait.Twist*.5f,0);
            // Rigged archer: procedural body parts were hidden at build; preserve each
            // renderer's build-time state instead of blanketing (quiver/scabbard stay live).
            foreach(var renderer in firstPersonHide)renderer.enabled=riggedArcher?renderer.enabled:!first&&rig==null;
            if(!first&&rig==null) {
                for(int i=0;i<capeVertices.Length;i++)capeVertices[i]=CapeVertex(i%13/12f,i/13/14f,clock,gait.Motion);
                cape.vertices=capeVertices;cape.RecalculateNormals();
            }

            f.BladePose(f.AttackTime,out var hand,out var tip);
            if(!f.Attack.HasValue&&!f.Guard) {
                var carrying=Figure.TransformPoint(gait.FreeHand(1));
                float blend=gait.Motion*Mathf.Lerp(.50f,.74f,gait.Run);
                var move=(carrying-hand)*blend;
                hand+=move;tip+=move;
            }
            var direction=tip-hand;
            sword.SetPositionAndRotation(hand,Quaternion.LookRotation(direction));
            sword.localScale=new Vector3(1,1,direction.magnitude);
            sword.gameObject.SetActive(!f.Bow);
            if(f.Dead) {
                sword.position=new Vector3(hand.x+go*.36f,Mathf.Lerp(hand.y,.09f,go),hand.z);
                sword.rotation=Quaternion.Slerp(sword.rotation,Quaternion.Euler(0,f.Yaw+79,0),go);
            }
            Vector3 left,right=Figure.InverseTransformPoint(hand);
            if(knight) {
                f.ShieldPose(out var pivot,out float facing);
                if(!f.Attack.HasValue&&f.GuardBlend<.45f)
                    pivot+=root.forward*gait.FreeHand(0).z*.38f*gait.Motion+Vector3.up*gait.Pelvis*.5f;
                if(f.Attack==Technique.Bash)pivot=Vector3.Lerp(hand,tip,.7f);
                Shield.SetPositionAndRotation(pivot,Quaternion.Euler(f.Recoil*Mathf.Sin(clock*60)*18,facing,f.Shield<=0?-20:0));
                if(f.Dead) {
                    Shield.position+=new Vector3(-go*.45f,-go*.94f,0);
                    Shield.rotation=Quaternion.Euler(go*85,facing,0);
                }
                left=Figure.InverseTransformPoint(pivot-Shield.forward*.093f);
            } else if(f.Bow) {
                PoseBow(f,gait,go,out left,out right);
                sheath.gameObject.SetActive(true);
            } else {
                bow.gameObject.SetActive(false);
                sheath.gameObject.SetActive(false);
                left=gait.FreeHand(0);
            }
            if(!knight) {
                for(int i=0;i<quiver.Length;i++)quiver[i].gameObject.SetActive(i<f.Ammo);
                if(f.Swap>0){
                    float reach=Mathf.Sin(Mathf.Clamp01(f.Swap/.34f)*Mathf.PI);
                    right=Vector3.Lerp(right,new Vector3(-.22f,1.16f,-.065f),reach*.81f);
                }
            }
            if(rig!=null){
                rig.Pose(f,gait,left,right,clock,first);
                return;
            }
            for(int i=0;i<2;i++){
                int side=2*i-1;
                Vector3 hip=new(side*.145f,.94f+gait.Pelvis,-gait.Lean*.0016f);
                DuelGait.Solve(hip,gait.Foot(i),new Vector3(side*.12f,0,1),.428f,.426f,out var knee,out var ankle);
                Limb a=legs[i];
                Segment(a.Upper,knee,hip);Segment(a.Lower,ankle,knee);
                a.Joint.localPosition=knee;a.Pad.localPosition=knee+Vector3.forward*.069f;
                a.End.localPosition=ankle+new Vector3(0,-.034f,.073f);
                a.End.localEulerAngles=new Vector3(gait.FootPitch(i),side*7+gait.Direction.x*gait.Motion*14,0);
                Vector3 shoulder=torso.localRotation*new Vector3(side*.286f,.45f,0)+new Vector3(0,1.06f+gait.Pelvis,0);
                Vector3 pole=new(side*(f.Drawing?.78f:.66f),f.Drawing&&i==1?.035f:-.66f,-.38f);
                DuelGait.Solve(shoulder,i==0?left:right,pole,.327f,.309f,out var elbow,out var glove);
                a=arms[i];Segment(a.Upper,elbow,shoulder);Segment(a.Lower,glove,elbow);
                a.Joint.localPosition=elbow;a.End.localPosition=glove;a.Pad.localPosition=shoulder;
                a.End.localRotation=Quaternion.FromToRotation(Vector3.up,glove-elbow);
            }
        }

        private void PoseBow(Fighter f,DuelGait gait,float down,out Vector3 left,out Vector3 right)
        {
            bow.gameObject.SetActive(true);
            float aim=Mathf.Clamp01(f.AimBlend+(f.Drawing?.12f:0));
            Vector3 upright=f.Aim.sqrMagnitude>.1f?f.Aim:f.Facing;
            Vector3 resting=(f.Facing+Vector3.down*.45f+root.right*.18f).normalized;
            Vector3 axis=Vector3.Slerp(resting,upright,aim).normalized;
            var origin=f.BowGrip-root.right*(1-aim)*.012f+Vector3.up*gait.Pelvis*(1-aim);
            origin+=root.forward*gait.FreeHand(0).z*(1-aim)*.52f;
            float released=Mathf.Clamp01(f.Release/.27f);
            float tremor=released*Mathf.Sin(released*16)*2.7f;
            var rotation=Quaternion.LookRotation(axis)*Quaternion.Euler(tremor,0,Mathf.Lerp(12,-5,aim));
            bow.SetPositionAndRotation(origin,rotation);
            float bend=f.Draw+f.LastDraw*released*.25f;
            BendBow(bend);
            float pull=.155f+f.Draw*.56f;
            pull+=f.LastDraw*Mathf.Pow(released,7)*.12f;
            stringLine.SetPosition(1,new Vector3(0,0,-pull));
            bool ready=f.Drawing&&!f.Nocking&&f.Ammo>0;
            arrowNock.localPosition=new Vector3(0,.045f,.713f-pull);
            arrowNock.gameObject.SetActive(ready);
            left=Figure.InverseTransformPoint(origin);
            Vector3 trailingHand=bow.TransformPoint(new Vector3(.154f,.049f,-pull));
            Vector3 quiverReach=Figure.TransformPoint(new Vector3(.30f,1.62f,-.28f));
            if(f.Nocking)
                trailingHand=Vector3.Lerp(quiverReach,trailingHand,Mathf.SmoothStep(0,1,f.Nock));
            else if(released>0)
                trailingHand+=bow.forward*(-.33f*f.LastDraw*Mathf.Pow(released,1.6f))+bow.up*.035f*released;
            float brace=f.Drawing||f.Release>0?1:aim*.72f;
            right=Vector3.Lerp(gait.FreeHand(1),Figure.InverseTransformPoint(trailingHand),brace);
            if(f.Dead) {
                bow.position+=new Vector3(0,-down*1.13f,0);
                bow.rotation=Quaternion.Euler(down*83,f.Yaw,0);
            }
        }

        private static void HideLimb(Limb limb)
        {
            foreach(var part in new[]{limb.Upper,limb.Lower,limb.Joint,limb.End,limb.Pad})
                foreach(var r in part.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        }

        private void BendBow(float amount)
        {
            if(riggedArcher){
                // Generated bow is a rigid loft: keep it stiff, move only the string
                // endpoints (tips at +-0.78 along local Y, pulled back -Z with draw).
                if(Mathf.Abs(bendBefore-amount)<.004f)return;
                bendBefore=amount;
                stringLine.SetPosition(0,new Vector3(0,-.78f,-.21f-.08f*amount));
                stringLine.SetPosition(2,new Vector3(0,.78f,-.21f-.08f*amount));
                return;
            }
            if(Mathf.Abs(bendBefore-amount)<.004f)return;
            bendBefore=amount;
            for(int i=0;i<bowRest.Length;i++){
                Vector3 v=bowRest[i];
                float flex=Mathf.Pow(Mathf.Clamp01(Mathf.Abs(v.y)/.79f),2)*amount;
                bowPose[i]=new Vector3(v.x,v.y*(1-.046f*amount),v.z-.106f*flex);
            }
            bowWood.vertices=bowPose;bowWood.RecalculateNormals();
            stringLine.SetPosition(0,new Vector3(0,-.79f*(1-.046f*amount),-.16f-.106f*amount));
            stringLine.SetPosition(2,new Vector3(0,.79f*(1-.046f*amount),-.16f-.106f*amount));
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
                if(!mesh||mesh==arrowPoint||mesh==arrowFeather||filter.name.StartsWith("Gothic_")||filter.name=="Archer_Bow"||filter.name=="Mercenary_Pollaxe"||IsSharedPrimitive(mesh)||!removed.Add(mesh))continue;
                Object.Destroy(mesh);
            }
        }
    }
}
