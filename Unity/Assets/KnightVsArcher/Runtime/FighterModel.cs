using System.Collections.Generic;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class FighterModel
    {
        private struct Limb {public Transform Upper,Lower,Joint,End,Pad;}
        private readonly bool knight,mercenary,archer,axeman,swordsman,crossbow,singleEdged;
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
        private readonly Material cloth,capeCloth;
        private readonly float capeLength;
        private float bendBefore=-1;
        internal Quaternion WristFrame=>rig.WristFrame;
        internal Vector3 GripAxis=>rig.WristFrame*BipedSkin.GloveSpan;
        internal Vector3 ForearmAxis=>rig.ForearmAxis;
        internal Transform DisplayWeapon=>sword;
        internal bool KnightGrip=>rig!=null&&rig.KnightRig;
        internal Vector3 SwordPalm=>rig.KnightPalm;
        internal Vector3 SwordGrip=>rig.KnightGrip;
        internal float GripGap=>Vector3.Distance(sword.TransformPoint(Vector3.forward*.055f),rig.SwordPalm);
        internal Transform ImpactBone(Region region,Vector3 point)=>rig?.ImpactBone(region,point)??Figure;
        internal Vector3 Hip=>rig.Hip;
        internal Vector3 Crown=>rig.Crown;
        public int RigBones=>rig?.BoneCount??0;
        public int RigMeshes=>rig?.SkinnedParts??0;
        public int GripHandSign=>mercenary&&rig!=null?rig.PrimaryHand*2-1:1;
        private static Material steel,edge,mid,mail,burnished,blood,green,felt,leather,brown,black,skin,bark,feather,navy,ochre,linen,iron;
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
        navy=Material("Indigo wool",Hex(0x2b3a55),0,.14f);
        ochre=Material("Ochre wool",Hex(0x8b6b2f),0,.15f);
        linen=Material("Undyed linen",Hex(0x8d8571),0,.12f);
        iron=Material("Blackened iron",Hex(0x3b4046),.72f,.45f);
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
            root=actor;
            knight=side is Side.Knight or Side.Lion;mercenary=side==Side.Mercenary;archer=side==Side.Archer;
            axeman=side==Side.Axeman;swordsman=side is Side.Swordsman or Side.Huscarl;crossbow=side==Side.Crossbowman;
            singleEdged=axeman||swordsman||side==Side.Lion;
            Figure=Group("Anatomical rig",root);
            if(side==Side.Elmin){
                rig=BipedSkin.Build(Figure,null,null,side)??throw new System.InvalidOperationException("Missing Elmin rig");
                return;
            }
            if(mercenary){
                sword=Group("Pollaxe weapon pivot",root);
                rig=BipedSkin.Build(Figure,sword,null,Side.Mercenary);
                if(rig==null)throw new System.InvalidOperationException("The mercenary rig or its pollaxe is missing.");
                return;
            }
            cloth=knight||axeman?mail:archer?green:swordsman?ochre:linen;
            capeCloth=knight?blood:archer?felt:axeman?navy:swordsman?ochre:linen;
            capeLength=knight?1.02f:archer?.58f:axeman?.50f:swordsman?.44f:.52f;
            torso=Group("Torso and waist",Figure);head=Group("Head",Figure,new Vector3(0,1.87f,0));
            if(axeman||swordsman||crossbow||side==Side.Lion){
                rig=BipedSkin.Build(Figure,null,null,side);
                if(rig==null)throw new System.InvalidOperationException("Missing company rig for "+side);
            }
            if(rig==null){
                var chest=Lathe("Fitted torso",new (float,float)[]{(.21f,.98f),(.239f,1.06f),(.233f,1.19f),(.287f,1.31f),(.347f,1.49f),(.30f,1.60f),(.17f,1.68f),(.122f,1.76f)},.70f,22);
                Skin("Jack under cuirass",torso,chest,cloth);
                Skin("Waist skirt",torso,Lathe("Skirt",new (float,float)[]{(.234f,.83f),(.272f,.9f),(.24f,1.07f),(.233f,1.14f)},.83f),knight||axeman?mail:brown);
                Skin("Waist belt",torso,Lathe("Belt",new (float,float)[]{(.253f,1.047f),(.26f,1.057f),(.261f,1.128f),(.249f,1.14f)},.79f),brown);
                Cube(torso,burnished,new Vector3(0,1.09f,.22f),new Vector3(.088f,.066f,.025f));
                Cube(torso,brown,new Vector3(0,1.09f,.236f),new Vector3(.055f,.036f,.01f));
                if(knight) KnightTorso();
                else if(archer) Jacket(leather,brown,brown);
                else if(axeman) Jacket(navy,mail,brown);
                else if(swordsman) Jacket(ochre,leather,brown);
                else Jacket(linen,brown,brown);
                BuildHead();
                for(int i=0;i<2;i++) {
                    int s=2*i-1;
                    arms[i]=MakeLimb($"Arm {s}",false,knight,cloth);
                    legs[i]=MakeLimb($"Leg {s}",true,knight,cloth);
                }
            }
            sword=axeman?BuildAxe(root):swordsman||side==Side.Lion?BuildFalchion(root):BuildSword(root,knight);
            if(knight||axeman) {
                Shield=Group(knight?"Heraldic heater shield":"Round shield",root);
                if(side==Side.Lion)ShieldHull=LionKit.Shield(Shield);
                else if(knight){
                    ShieldHull=Plate("Shield collision hull",Heater,.08f);
                    Skin("Shield backing",Shield,ShieldHull,mid);
                    var border=Skin("Brass binding",Shield,Plate("Bezel",Scaled(Heater,.958f),.042f),burnished);
                    border.localPosition=new Vector3(0,0,.045f);
                    var field=Skin("Painted face",Shield,Plate("Painted face",Scaled(Heater,.903f),.030f),blood);
                    field.localPosition=new Vector3(0,0,.074f);
                    var heraldry=Plate("Heraldic falcon",new[]{new Vector2(-.059f,-.32f),new Vector2(-.059f,.093f),new Vector2(-.235f,.31f),new Vector2(-.18f,.369f),new Vector2(0,.28f),new Vector2(.18f,.369f),new Vector2(.235f,.31f),new Vector2(.059f,.093f),new Vector2(.059f,-.32f)},.016f);
                    Skin("Heraldic falcon",Shield,heraldry,burnished).localPosition=Vector3.forward*.113f;
                    Egg(Shield,burnished,new Vector3(0,0,.128f),new Vector3(.176f,.176f,.086f));
                    Egg(Shield,mid,new Vector3(0,0,.171f),new Vector3(.10f,.10f,.044f));
                    foreach(var v in Heater)Egg(Shield,edge,new Vector3(v.x*.943f,v.y*.937f,.099f),Vector3.one*.031f);
                } else {
                    const float radius=.41f;
                    var disc=Circle(radius,32);
                    ShieldHull=Plate("Shield collision hull",disc,.08f);
                    Skin("Shield backing",Shield,ShieldHull,bark);
                    // Iron rim, brass band and painted face layered over the lime boards.
                    Skin("Iron rim",Shield,Plate("Rim",Scaled(disc,.985f),.045f),iron).localPosition=new Vector3(0,0,.040f);
                    Skin("Brass band",Shield,Plate("Band",Scaled(disc,.92f),.040f),burnished).localPosition=new Vector3(0,0,.062f);
                    Skin("Indigo face",Shield,Plate("Painted face",Scaled(disc,.885f),.034f),navy).localPosition=new Vector3(0,0,.080f);
                    float face=radius*.885f;
                    // Plank seams and a chased brass ring around the boss.
                    foreach(float x in new[]{-.216f,-.072f,.072f,.216f}){
                        float half=Mathf.Sqrt(face*face-x*x)*.995f;
                        Cube(Shield,mid,new Vector3(x,0,.112f),new Vector3(.006f,half*2f,.006f));
                    }
                    for(int i=0;i<28;i++){
                        float a=i*Mathf.PI*2/28;
                        var link=Cube(Shield,burnished,new Vector3(Mathf.Cos(a)*.232f,Mathf.Sin(a)*.232f,.114f),new Vector3(.054f,.017f,.008f));
                        link.localEulerAngles=new Vector3(0,0,a*Mathf.Rad2Deg+90);
                    }
                    Cube(Shield,iron,new Vector3(0,0,.116f),new Vector3(.048f,.724f,.016f));
                    Cube(Shield,iron,new Vector3(0,0,.116f),new Vector3(.724f,.048f,.016f));
                    foreach(var end in new[]{new Vector2(0,.362f),new Vector2(0,-.362f),new Vector2(.362f,0),new Vector2(-.362f,0)})
                        Egg(Shield,burnished,new Vector3(end.x,end.y,.122f),Vector3.one*.028f);
                    Egg(Shield,iron,new Vector3(0,0,.122f),new Vector3(.30f,.30f,.052f));
                    Egg(Shield,iron,new Vector3(0,0,.136f),new Vector3(.20f,.20f,.115f));
                    Egg(Shield,edge,new Vector3(0,0,.184f),new Vector3(.085f,.085f,.04f));
                    for(int i=0;i<6;i++){
                        float a=i*Mathf.PI/3+.3f;
                        Egg(Shield,burnished,new Vector3(Mathf.Cos(a)*.128f,Mathf.Sin(a)*.128f,.140f),Vector3.one*.021f);
                    }
                    for(int i=0;i<12;i++){
                        float a=i*Mathf.PI/6;
                        Egg(Shield,edge,new Vector3(Mathf.Cos(a)*.318f,Mathf.Sin(a)*.318f,.113f),Vector3.one*.028f);
                    }
                    for(int i=0;i<16;i++){
                        float a=(i+.5f)*Mathf.PI/8;
                        Egg(Shield,steel,new Vector3(Mathf.Cos(a)*.390f,Mathf.Sin(a)*.390f,.085f),Vector3.one*.024f);
                    }
                    // Back: riveted brace, forearm strap and leather-wrapped grip behind the boss.
                    Cube(Shield,bark,new Vector3(0,0,-.014f),new Vector3(.66f,.07f,.028f));
                    Cube(Shield,leather,new Vector3(0,-.045f,-.030f),new Vector3(.46f,.055f,.022f));
                    foreach(float x in new[]{-.185f,.185f})Cube(Shield,burnished,new Vector3(x,-.045f,-.042f),new Vector3(.034f,.07f,.014f));
                    foreach(float y in new[]{-.105f,.105f})Cube(Shield,iron,new Vector3(0,y,-.048f),new Vector3(.042f,.042f,.096f));
                    Cube(Shield,bark,new Vector3(0,0,-.086f),new Vector3(.036f,.29f,.038f));
                    foreach(float y in new[]{-.098f,-.033f,.033f,.098f})Cube(Shield,leather,new Vector3(0,y,-.086f),new Vector3(.046f,.046f,.046f));
                    foreach(float y in new[]{-.105f,.105f})Egg(Shield,burnished,new Vector3(0,y,.118f),Vector3.one*.024f);
                }
            }
            if(archer||crossbow) {
                if(archer){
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
                } else {
                    bow=Group("Crossbow",root);
                    Cube(bow,bark,new Vector3(0,0,.20f),new Vector3(.052f,.062f,.76f));
                    Cube(bow,leather,new Vector3(0,-.002f,.02f),new Vector3(.06f,.07f,.22f));
                    Cube(bow,iron,new Vector3(0,.03f,.535f),new Vector3(.075f,.05f,.075f));
                    CurvedRod(bow,new[]{new Vector3(-.39f,.03f,.44f),new Vector3(-.22f,.03f,.51f),new Vector3(0,.03f,.55f),new Vector3(.22f,.03f,.51f),new Vector3(.39f,.03f,.44f)},steel,.016f);
                    Cube(bow,iron,new Vector3(0,0,.625f),new Vector3(.11f,.012f,.10f));
                    Egg(bow,burnished,new Vector3(0,-.05f,.03f),new Vector3(.03f,.09f,.04f));
                    stringGuide=Group("Crossbow string",bow);
                    stringLine=stringGuide.gameObject.AddComponent<LineRenderer>();
                    stringLine.useWorldSpace=false;stringLine.positionCount=3;
                    stringLine.startWidth=stringLine.endWidth=.006f;
                    stringLine.sharedMaterial=feather;
                    stringLine.SetPosition(0,new Vector3(-.39f,.03f,.44f));stringLine.SetPosition(1,new Vector3(0,.036f,.19f));stringLine.SetPosition(2,new Vector3(.39f,.03f,.44f));
                    arrowNock=Bolt(bow);
                }
                Transform caseRoot=Group("Side scabbard",torso,new Vector3(-.294f,1.02f,-.08f));
                caseRoot.localRotation=Quaternion.Euler(0,0,-18);
                Skin("Scabbard",caseRoot,Lathe("Scabbard shell",new (float,float)[]{(.024f,-.49f),(.047f,-.43f),(.05f,.19f),(.058f,.22f)},.52f,12),brown);
                sheath=BuildSword(caseRoot,false);
                sheath.localPosition=Vector3.up*.31f;sheath.localRotation=Quaternion.Euler(90,0,0);sheath.localScale=new Vector3(.7f,.7f,.31f);
                var back=Group(archer?"Leather quiver":"Bolt case",torso,archer?new Vector3(.117f,1.24f,-.21f):new Vector3(.145f,1.17f,-.215f));
                back.localRotation=archer?Quaternion.Euler(-5,0,-18):Quaternion.Euler(-9,0,-24);
                Skin("Quiver sleeve",back,Lathe("Quiver sleeve",new (float,float)[]{(.077f,-.34f),(.085f,-.31f),(.126f,.36f),(.135f,.41f),(.103f,.416f),(.095f,.368f)},.77f,16),leather);
                foreach(float y in new[]{-.31f,.28f,.365f}) Skin("Quiver binding",back,Lathe("Binding",new (float,float)[]{(.102f,y),(.139f,y+.017f),(.138f,y+.054f)},.81f,12),brown);
                quiver=new Transform[archer?7:10];
                for(int i=0;i<quiver.Length;i++){
                    var a=quiver[i]=archer?Arrow(back):Bolt(back);
                    // Bolts are short, so they ride high enough for their fletchings to clear the case.
                    a.localPosition=new Vector3((i%4-1.6f)*.046f,archer?.035f+(i*3%4)*.072f:.223f+(i*3%4)*.04f,(i%2-.5f)*.084f);
                    a.localRotation=Quaternion.Euler(83+(i%3)*7,0,(i-3)*4);
                }
                if(crossbow)rig.AttachGear(back,caseRoot);
                // Rigged Archer: the skinned mesh replaces the
                // procedural body, but the live equipment systems stay procedural and
                // animated by Pose/PoseBow below (string pull, nock arrow, ammo quiver,
                // scabbard sword). Hide only the primitive body parts.
                if(archer){
                    rig=BipedSkin.Build(Figure,bow,null,Side.Archer);
                    if(rig!=null){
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
            }
            if(rig!=null){firstPersonHide=System.Array.Empty<MeshRenderer>();return;}
            cape=MakeCape();
            capeVertices=cape.vertices;
            firstPersonHide=Figure.GetComponentsInChildren<MeshRenderer>(true);
            if(knight)rig=BipedSkin.Build(Figure,sword,Shield,Side.Knight);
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
        private void Jacket(Material jack,Material tile,Material strap)
        {
            var plate=Plate("Leather jack",new[]{new Vector2(-.232f,1.54f),new Vector2(-.15f,1.62f),new Vector2(.15f,1.62f),new Vector2(.232f,1.54f),new Vector2(.166f,1.13f),new Vector2(-.166f,1.13f)},.056f);
            Skin("Leather jack",torso,plate,jack).localPosition=Vector3.forward*.15f;
            for(int row=0;row<6;row++)for(int col=-2;col<=2;col++) {
                var scale=Cube(torso,row%2==0?jack:tile,new Vector3(col*.066f,1.49f-row*.058f,.213f),new Vector3(.058f,.046f,.024f));
                scale.localEulerAngles=new Vector3(0,0,col*7);
                Egg(torso,burnished,scale.localPosition+Vector3.forward*.017f,Vector3.one*.012f);
            }
            CurvedRod(torso,new[]{new Vector3(-.219f,1.63f,.15f),new Vector3(-.092f,1.43f,.251f),new Vector3(.044f,1.27f,.236f),new Vector3(.177f,1.079f,.16f)},strap,.026f);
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
            } else if(archer) {
                Egg(head,felt,new Vector3(0,.03f,-.021f),new Vector3(.356f,.423f,.354f));
                Egg(head,black,new Vector3(0,.015f,.113f),new Vector3(.265f,.295f,.129f));
                Egg(head,skin,new Vector3(0,-.008f,.141f),new Vector3(.192f,.227f,.130f));
                Egg(head,skin,new Vector3(0,-.014f,.209f),new Vector3(.047f,.057f,.057f));
                Egg(head,brown,new Vector3(0,-.102f,.172f),new Vector3(.146f,.083f,.072f));
                for(int s=-1;s<=1;s+=2) {
                    Egg(head,black,new Vector3(s*.045f,.015f,.193f),new Vector3(.048f,.018f,.017f));
                    CurvedRod(head,new[]{new Vector3(0,.187f,.105f),new Vector3(s*.101f,.144f,.144f),new Vector3(s*.145f,.048f,.113f),new Vector3(s*.109f,-.124f,.137f),new Vector3(s*.059f,-.144f,.17f)},green,.027f);
                }
            } else {
                // Mail coif or padded arming cap under a nasal helm or a wide-brimmed kettle hat.
                Egg(head,cloth,new Vector3(0,.01f,-.02f),new Vector3(.34f,.39f,.34f));
                Egg(head,skin,new Vector3(0,-.012f,.128f),new Vector3(.185f,.215f,.125f));
                Egg(head,skin,new Vector3(0,-.014f,.186f),new Vector3(.044f,.054f,.05f));
                for(int s=-1;s<=1;s+=2)Egg(head,black,new Vector3(s*.045f,.012f,.180f),new Vector3(.048f,.018f,.017f));
                if(axeman){
                    Skin("Nasal helm",head,Lathe("Nasal helm",new (float,float)[]{(.196f,.035f),(.202f,.08f),(.186f,.14f),(.14f,.195f),(.075f,.228f),(0,.238f)},.96f,22),steel);
                    Cube(head,steel,new Vector3(0,-.035f,.19f),new Vector3(.032f,.16f,.035f));
                } else {
                    Skin("Kettle bowl",head,Lathe("Kettle bowl",new (float,float)[]{(.198f,.04f),(.196f,.085f),(.165f,.15f),(.105f,.20f),(.04f,.222f),(0,.225f)},.96f,22),iron);
                    Skin("Kettle brim",head,Lathe("Kettle brim",new (float,float)[]{(.198f,.04f),(.275f,.012f),(.282f,.026f),(.198f,.064f)},.96f,22),iron);
                }
            }
        }
        private Limb MakeLimb(string label,bool leg,bool plate,Material cloth)
        {
            float w=leg?.112f:.085f;
            var profile=new (float,float)[]{(w*.65f,0),(w*.95f,.12f),(w*1.09f,.38f),(w*.98f,.77f),(w*.78f,1)};
            var upper=Skin(label+" upper",Figure,Lathe(label+" upper shell",profile,.90f,13),plate?steel:leg?brown:cloth);
            var lower=Skin(label+" lower",Figure,Lathe(label+" tapered shell",profile,.88f,13),plate?steel:leg?leather:cloth);
            foreach(var l in new[]{upper,lower})foreach(float y in new[]{.12f,.75f}){
                Skin("Trim band",l,Lathe("Flange",new (float,float)[]{(w*.94f,y),(w*1.08f,y+.027f),(w*1.06f,y+.072f)},.92f,11),plate?mid:brown);
            }
            var joint=Egg(Figure,plate?mid:leather,Vector3.zero,Vector3.one*(leg?.22f:.159f));
            var end=Egg(Figure,plate?mid:brown,Vector3.zero,leg?new Vector3(.206f,.151f,.341f):new Vector3(.151f,.169f,.149f));
            var pad=leg?Egg(Figure,plate?edge:leather,Vector3.zero,new Vector3(.17f,.188f,.12f)):Egg(Figure,plate?steel:cloth,Vector3.zero,plate?new Vector3(.322f,.24f,.29f):new Vector3(.247f,.20f,.231f));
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
        public static Transform Bolt(Transform parent)
        {
            Prepare();
            var node=Group("Iron bolt",parent);
            Cube(node,bark,new Vector3(0,0,-.19f),new Vector3(.015f,.015f,.38f));
            var point=Skin("Steel head",node,arrowPoint,mid);
            point.localPosition=new Vector3(0,0,-.07f);point.localEulerAngles=new Vector3(90,0,0);
            for(int i=0;i<2;i++) {
                var turn=Group("Fletching",node,new Vector3(0,0,.05f));turn.localEulerAngles=new Vector3(0,0,90+i*180);
                var quill=Skin("Quill",turn,arrowFeather,feather);
                quill.localEulerAngles=new Vector3(90,0,0);quill.localScale=Vector3.one*.62f;
            }
            return node;
        }
        // A mirrored ribbon between two profiles. Separate vertex sets preserve
        // the sharp changes of normal between the flat, ridge and bright edge.
        private static void Facet(Transform parent,string label,Material finish,Vector3[] a,Vector3[] b)
        {
            var points=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            foreach(int sign in new[]{-1,1}){
                for(int i=0;i<a.Length;i++){
                    int k=points.Count;
                    points.Add(new Vector3(sign*a[i].x,a[i].y,a[i].z));
                    points.Add(new Vector3(sign*b[i].x,b[i].y,b[i].z));
                    uv.Add(new Vector2(0,i));uv.Add(new Vector2(1,i));
                    if(i==0)continue;
                    tris.AddRange(sign>0?new[]{k-2,k-1,k,k,k-1,k+1}:new[]{k,k-1,k-2,k+1,k-1,k});
                }
            }
            Skin(label,parent,DuelMeshes.Mesh(label,points,uv,tris),finish);
        }

        private static void Fitting(Transform parent,Material metal,params (float,float)[] profile)
        {
            var t=Skin("Fitting",parent,Lathe("Fitting",profile,.87f,20),metal);
            t.localRotation=Quaternion.Euler(90,0,0);
        }
        private static Transform BuildAxe(Transform parent)
        {
            var h=Group("Raven",parent);
            Fitting(h,bark,(.024f,-.115f),(.026f,.14f),(.02f,.48f),(.027f,.76f),(.032f,.963f));
            Fitting(h,brown,(.031f,-.085f),(.03f,.21f));
            for(int i=0;i<10;i++){
                float z=-.08f+i*.029f;
                Fitting(h,leather,(.031f,z),(.032f,z+.003f),(.031f,z+.025f));
            }
            Fitting(h,iron,(0,-.126f),(.031f,-.114f),(.034f,-.083f),(.031f,-.077f));
            Fitting(h,mid,(.027f,.68f),(.036f,.737f),(.047f,.812f),(.046f,.949f),(.037f,.974f),(0,.977f));
            foreach(float z in new[]{-.09f,.2f,.72f,.794f,.946f}){
                float r=z>.77f?.048f:.035f;
                Fitting(h,burnished,(r-.003f,z),(r,z+.003f),(r,z+.012f),(r-.003f,z+.014f));
            }
            const int n=41;
            var back=new Vector3[n];var face=new Vector3[n];var bright=new Vector3[n];
            var rim=new Vector3[n];var seam=new Vector3[n];var centre=new Vector3[n];
            for(int i=0;i<n;i++){
                float t=i/(n-1f),s=i==0||i==n-1?0:Mathf.Sin(t*Mathf.PI);
                float z=.559f+.488f*t;
                float y=.19f+.052f*t+.081f*s;
                float w=Mathf.Pow(s,.72f);
                rim[i]=new Vector3(0,y,z);
                bright[i]=new Vector3(.008f*w,y-.033f*w,z);
                seam[i]=new Vector3(.012f*w,y-.049f*w,z);
                face[i]=new Vector3(.013f*w,y-.055f*w,z);
                float bend=t<.55f?Mathf.Pow(t/.55f,3.1f):t>.775f?Mathf.Pow((1-t)/.225f,2.1f):1;
                float inside=Mathf.Lerp(.19f,.242f,t)-.209f*bend-.038f*s;
                back[i]=new Vector3(.012f*w+.023f*bend,inside,z);
                centre[i]=new Vector3(0,inside,z);
            }
            Facet(h,"Return",iron,centre,back);
            Facet(h,"Blue-grey face",mid,back,face);
            Facet(h,"Gilt sweep",burnished,face,seam);
            Facet(h,"Honed border",steel,seam,bright);
            Facet(h,"Silver crescent",edge,bright,rim);
            Fitting(h,iron,(.037f,.807f),(.048f,.819f),(.048f,.936f),(.037f,.948f));
            foreach(int sign in new[]{-1,1}){
                Egg(h,burnished,new Vector3(sign*.036f,.062f,.875f),new Vector3(.02f,.063f,.063f));
                Egg(h,iron,new Vector3(sign*.044f,.062f,.875f),new Vector3(.013f,.046f,.046f));
                Egg(h,edge,new Vector3(sign*.05f,.062f,.875f),Vector3.one*.019f);
                for(int j=0;j<3;j++)
                    Egg(h,burnished,new Vector3(sign*(.032f-j*.003f),.108f+.023f*j,.88f),Vector3.one*(.012f-.002f*j));
            }
            return h;
        }
        private static Transform BuildFalchion(Transform parent)
        {
            var h=Group("Falchion",parent);
            // Restrained polished bevel and recessed central channel.
            float[] station={.133f,.18f,.235f,.46f,.65f,.77f,.85f,.928f,.98f,1};
            float[] width={.032f,.032f,.03f,.028f,.027f,.026f,.023f,.016f,.006f,0};
            Vector3[] Profile(float ratio,float depth){
                var row=new Vector3[station.Length];
                for(int i=0;i<row.Length;i++){
                    float z=station[i],bow=Mathf.Max(0,z-.51f);
                    row[i]=new Vector3(depth*Mathf.Min(1,width[i]/.024f),ratio*width[i]-.086f*bow*bow,z);
                }
                return row;
            }
            var spine=Profile(-1,0);var ridge=Profile(-.77f,.008f);
            var lip=Profile(-.46f,.0085f);var channel=Profile(-.31f,.0055f);
            var inner=Profile(-.12f,.0055f);var flat=Profile(.03f,.0085f);
            var shoulder=Profile(.62f,.006f);var cutting=Profile(1,0);
            Facet(h,"Spine",edge,spine,ridge);
            Facet(h,"Raised flat",steel,ridge,lip);
            Facet(h,"Channel shadow",mid,lip,channel);
            Facet(h,"Fuller",steel,channel,inner);
            Facet(h,"Channel light",edge,inner,flat);
            Facet(h,"Blade face",steel,flat,shoulder);
            Facet(h,"Bright edge",edge,shoulder,cutting);
            Fitting(h,brown,(.021f,-.041f),(.026f,.039f),(.022f,.126f));
            for(int i=0;i<9;i++){
                float z=-.032f+i*.017f,r=.025f+.003f*Mathf.Sin(i*.393f);
                Fitting(h,leather,(r-.002f,z),(r,z+.003f),(r-.001f,z+.015f));
            }
            Fitting(h,mid,(0,-.094f),(.028f,-.086f),(.034f,-.059f),(.024f,-.04f));
            Fitting(h,burnished,(.033f,-.076f),(.034f,-.07f),(.034f,-.066f));
            Fitting(h,burnished,(.024f,.11f),(.029f,.114f),(.029f,.123f));
            Fitting(h,iron,(.027f,.118f),(.044f,.131f),(.041f,.149f),(.027f,.159f));
            foreach(int s in new[]{-1,1}){
                CurvedRod(h,new[]{new Vector3(0,0,.135f),new Vector3(0,s*.057f,.137f),
                    new Vector3(0,s*.097f,.15f),new Vector3(0,s*.122f,.175f)},mid,.011f);
                Egg(h,burnished,new Vector3(0,s*.122f,.175f),new Vector3(.026f,.025f,.033f));
                Egg(h,burnished,new Vector3(s*.039f,0,.135f),new Vector3(.013f,.026f,.026f));
            }
            return h;
        }
        private static Vector2[] Circle(float radius,int count)
        {
            var points=new Vector2[count];
            for(int i=0;i<count;i++){
                float a=i*Mathf.PI*2/count;
                points[i]=new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius);
            }
            return points;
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
            Skin("Riding mantle",torso,mesh,capeCloth);
            return mesh;
        }
        private Vector3 CapeVertex(float u,float v,float time,float running)
        {
            float x=u*2-1;
            return new Vector3(x*(.17f+.19f*Mathf.Sin(v*2.3f)),1.63f-v*capeLength-v*v*.12f*(1-Mathf.Abs(x)),
                -.176f-.061f*Mathf.Cos(x*1.47f)-.018f*v*(Mathf.Cos(x*12)+Mathf.Cos(x*26))-.238f*v*v*running+Mathf.Sin(time*5+x*4+v*3)*v*.027f);
        }
        // Visual carry, guard and recovery. Active attacks sample the same path
        // as Sweep. The wrist solver subsequently centres the rigid prop in the fist.
        private void Carry(Fighter f,DuelGait gait,float clock,out Vector3 hand,out Quaternion rotation)
        {
            float breath=Mathf.Sin(clock*2.15f)*.012f*(1-gait.Motion);
            float stride=Mathf.Cos(gait.Phase+.08f)*gait.Motion*gait.Direction.z;
            float guard=f.Side==Side.Lion?0:Mathf.SmoothStep(0,1,f.GuardBlend);
            Vector3 local;
            Quaternion pose;
            if(axeman){
                float lower=Mathf.Max(guard,gait.Run*gait.Motion);
                local=Vector3.Lerp(new Vector3(.374f,1.217f,.332f),new Vector3(.433f,1.123f,.285f),lower);
                local+=new Vector3(gait.Sway,breath+gait.Pelvis,.044f*stride);
                Vector3 axis=Vector3.Slerp(new Vector3(-.064f,.69f,-.71f),new Vector3(.23f,.54f,.82f),lower);
                axis.z+=.036f*stride;
                pose=Quaternion.LookRotation(axis,new Vector3(.98f,.07f,.18f));
            }else{
                float kick=Mathf.Sin(f.ParryPulse*Mathf.PI)*f.ParryPulse;
                Vector4 w=f.GuardPose.sqrMagnitude<.001f?Fighter.GuardWeights(f.GuardLine):f.GuardPose;
                Vector3 rest=new Vector3(.336f+gait.Sway+.045f*gait.Run,1.142f+.046f*gait.Run+breath+.022f*stride,.31f+.04f*gait.Run+.052f*stride);
                Vector3 block=w.x*new Vector3(-.082f,1.335f,.43f)+w.y*new Vector3(.322f,1.775f,.385f)
                    +w.z*new Vector3(.563f,1.356f,.35f)+w.w*new Vector3(.198f,1.015f,.411f);
                Vector3 guardAxis=w.x*new Vector3(-.49f,.83f,.25f)+w.y*new Vector3(-.94f,.23f,.24f)
                    +w.z*new Vector3(.118f,.96f,.23f)+w.w*new Vector3(-.74f,-.58f,.34f);
                local=Vector3.Lerp(rest,block,guard);
                local.y+=gait.Pelvis+.09f*Mathf.Sin(guard*Mathf.PI)+kick*.046f;
                local.z+=.087f*Mathf.Sin(guard*Mathf.PI)-kick*.109f;
                guardAxis.z-=kick*.24f;
                var neutral=Quaternion.LookRotation(new Vector3((f.Side==Side.Lion?.44f:.15f)+.18f*gait.Run,.96f-.21f*gait.Run+.063f*stride,.65f),new Vector3(.18f,-.7f,.65f));
                var axis=Vector3.Slerp(neutral*Vector3.forward,guardAxis.normalized,guard);
                pose=Quaternion.LookRotation(axis,Quaternion.Slerp(neutral,Quaternion.LookRotation(guardAxis,Vector3.forward),guard)*Vector3.up);
            }
            hand=Figure.TransformPoint(local);
            rotation=Figure.rotation*pose;
            if(f.Stance>.001f&&f.GuardBlend<.999f){
                // Resting stance: cant the weapon toward the selected cut line. It stays
                // in the base pose so the wind-up blend starts from the held weapon.
                f.StanceBlend(out var hold,out var point);
                float k=f.Stance*(1-guard);
                Vector3 axis=point-hold;
                hand=Vector3.Lerp(hand,hold,k);
                if(axis.sqrMagnitude>.0001f)
                    rotation=Quaternion.Slerp(rotation,Quaternion.LookRotation(axis,Mathf.Abs(Vector3.Dot(axis.normalized,Vector3.up))>.95f?root.forward:root.up),k);
            }
            if(!(f.Attack is Technique move))return;
            Strike strike=DuelRules.Move(f.Side,move);
            float t=f.AttackTime;
            bool windup=t<strike.Wind;
            // Reach the held telegraph pose early, then settle into the true swing start.
            float enter=Mathf.SmoothStep(0,1,t/(strike.Wind*(windup?.42f:1)));
            float exit=Mathf.SmoothStep(0,1,(t-strike.Wind-strike.Active)/strike.Recovery);
            float mix=enter*(1-exit);
            Vector3 grip,tip;
            if(windup)f.CuePose(move,t,out grip,out tip,strike.Poke?.42f:.52f);
            else f.BladePose(t,out grip,out tip);
            Vector3 line=tip-grip;
            if(swordsman&&strike.Poke){
                // Avoid a steep tip angle at the start of extension; the wind-up cue
                // stays low until the settle into the forward line at the swing start.
                line=windup?Vector3.Lerp(line.normalized,root.forward,Mathf.SmoothStep(0,1,(t-strike.Wind*.55f)/(strike.Wind*.45f)))
                    :Vector3.Lerp(root.forward,line.normalized,Mathf.SmoothStep(0,1,(t-strike.Wind)/.07f));
            }
            f.BladePose(strike.Wind,out _,out var start);
            f.BladePose(strike.Wind+strike.Active,out _,out var end);
            Vector3 sweep=Vector3.ProjectOnPlane(end-start,line);
            if(strike.Poke||sweep.sqrMagnitude<.001f)sweep=-root.up;
            // Lift the forearm during preparation, then release into a low follow-through.
            hand=Vector3.Lerp(hand,grip,mix)+root.up*(.115f*Mathf.Sin(enter*Mathf.PI)-.07f*Mathf.Sin(exit*Mathf.PI));
            Vector3 flight=Vector3.Slerp(rotation*Vector3.forward,line.normalized,mix);
            rotation=Quaternion.Slerp(rotation,Quaternion.LookRotation(line,sweep),mix);
            if(swordsman)rotation=Quaternion.FromToRotation(rotation*Vector3.forward,flight)*rotation;
        }

        public void Pose(Fighter f,bool first,float clock)
        {
            DuelGait gait=DuelGait.Sample(f,root);
            float go=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,.61f,f.Death));
            float rollProgress=!f.Dead&&f.Roll&&f.DodgeLeft>0?Mathf.SmoothStep(0,1,Mathf.Clamp01(f.DodgeAge/.43f)):0;
            float dip=Mathf.Sin(rollProgress*Mathf.PI);
            Figure.localRotation=Quaternion.Euler(rollProgress*360-(f.Dead?0:f.Recoil*8),0,0);
            // Rotate about the tucked waist so the head stays above the floor.
            Vector3 waist=Vector3.up*.98f;
            Figure.localPosition=Vector3.down*(dip*.035f)
                +waist-Quaternion.Euler(rollProgress*360,0,0)*waist;
            if(f.Side==Side.Elmin){
                float bob=gait.Pelvis+.016f*Mathf.Sin(clock*3.2f);
                float pump=.087f*Mathf.Sin(gait.Phase)*gait.Motion;
                rig.Pose(f,gait,Boxing.Hand(f,-1,f.AttackTime,bob+pump),Boxing.Hand(f,1,f.AttackTime,bob-pump),clock,first);
                if(f.Dead)rig.Collapse(f);
                return;
            }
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
                if(f.Dead)rig.Collapse(f);
                return;
            }
            torso.localPosition=Vector3.up*gait.Pelvis;
            torso.localRotation=Quaternion.Euler(gait.Lean*.82f+(f.Drawing?5:0),gait.Twist+f.AimBlend*21+f.GuardBlend*7,-f.Recoil*12);
            head.localPosition=new Vector3(0,1.87f+gait.Pelvis,0);
            head.localRotation=Quaternion.Euler((f.Drawing?-5:0)-gait.Lean*.61f-f.Recoil*12,f.Drawing?-13:-gait.Twist*.5f,0);
            // Rigged archer: procedural body parts were hidden at build; preserve each
            // renderer's build-time state instead of blanketing (quiver/scabbard stay live).
            foreach(var renderer in firstPersonHide)renderer.enabled=archer&&rig!=null?renderer.enabled:!first&&rig==null;
            if(!first&&rig==null) {
                for(int i=0;i<capeVertices.Length;i++)capeVertices[i]=CapeVertex(i%13/12f,i/13/14f,clock,gait.Motion);
                cape.vertices=capeVertices;cape.RecalculateNormals();
            }

            Vector3 hand,tip,direction=Vector3.forward;
            // The rigged Knight carries the sword in the gauntlet: the hilt follows the
            // hand bone's palm and grip axis instead of the raw sweep target.
            bool knightGrip=rig!=null&&rig.KnightRig&&!f.Bow;
            if(singleEdged){
                Carry(f,gait,clock,out hand,out var rotation);
                tip=hand+rotation*Vector3.forward;
                sword.SetPositionAndRotation(hand,rotation);
                sword.localScale=Vector3.one;
                direction=rotation*Vector3.forward;
            }else{
                f.BladePose(f.AttackTime,out hand,out tip);
                if(!f.Attack.HasValue&&!f.Guard){
                    var move=(Figure.TransformPoint(gait.FreeHand(1))-hand)*gait.Motion*Mathf.Lerp(.50f,.74f,gait.Run);
                    hand+=move;tip+=move;
                }
                direction=tip-hand;
                if(!knightGrip){
                    sword.SetPositionAndRotation(hand,Quaternion.LookRotation(direction,Vector3.up));
                    sword.localScale=new Vector3(1,1,direction.magnitude);
                }
            }
            sword.gameObject.SetActive(!f.Bow);
            if(f.Dead&&!knightGrip) {
                sword.position=new Vector3(hand.x+go*.36f,Mathf.Lerp(hand.y,.09f,go),hand.z);
                sword.rotation=Quaternion.Slerp(sword.rotation,Quaternion.Euler(0,f.Yaw+79,axeman?90:0),go);
            }
            Vector3 left,right=Figure.InverseTransformPoint(hand);
            if(knight||axeman) {
                f.ShieldPose(out var pivot,out float facing);
                if(!f.Attack.HasValue&&f.GuardBlend<.45f)
                    pivot+=root.forward*gait.FreeHand(0).z*.38f*gait.Motion+Vector3.up*gait.Pelvis*.5f;
                if(f.Attack==Technique.Bash)pivot=Vector3.Lerp(hand,tip,.7f);
                // The round shield leans its top edge toward the shoulder while carried.
                float shieldTilt=axeman?Mathf.Lerp(-5f,0,f.GuardBlend)*(1-f.ShieldOpen):0;
                Shield.SetPositionAndRotation(pivot,Quaternion.Euler(shieldTilt+f.Recoil*Mathf.Sin(clock*60)*18,facing,f.Shield<=0?-20:0));
                if(f.Dead) {
                    Shield.position=Vector3.Lerp(pivot,root.position-root.right*.72f+Vector3.up*.105f,go);
                    Shield.rotation=Quaternion.Euler(go*85,facing,0);
                }
                left=Figure.InverseTransformPoint(pivot-Shield.forward*.093f);
            } else if(f.Bow) {
                if(crossbow)PoseCrossbow(f,gait,go,out left,out right); else PoseBow(f,gait,go,out left,out right);
                sheath.gameObject.SetActive(true);
            } else {
                if(bow)bow.gameObject.SetActive(false);
                if(sheath)sheath.gameObject.SetActive(false);
                left=gait.FreeHand(0);
            }
            if(quiver!=null) {
                for(int i=0;i<quiver.Length;i++)quiver[i].gameObject.SetActive(i<f.Ammo);
                if(f.Swap>0){
                    float reach=Mathf.Sin(Mathf.Clamp01(f.Swap/.34f)*Mathf.PI);
                    right=Vector3.Lerp(right,new Vector3(-.22f,1.16f,-.065f),reach*.81f);
                }
            }
            if(rig!=null){
                if(swordsman){
                    float brace=Mathf.Max(f.GuardBlend,f.Attack.HasValue?.75f:0);
                    left=Vector3.Lerp(left,new Vector3(-.32f,1.08f+gait.Pelvis,.18f),1-gait.Motion);
                    left=Vector3.Lerp(left,new Vector3(-.38f,1.31f+gait.Pelvis,.16f),brace);
                }
                rig.Pose(f,gait,left,right,clock,first,heldItem:singleEdged&&!f.Dead?sword:null,
                    swordAim:knightGrip?direction.normalized:(Vector3?)null);
                if(knightGrip){
                    Vector3 blade=rig.KnightGrip,palm=rig.KnightPalm;
                    float length=Mathf.Clamp(Vector3.Distance(palm,tip)/(BipedSkin.SwordTip-BipedSkin.GripCentre),.5f,2.2f);
                    sword.SetPositionAndRotation(palm-blade*(BipedSkin.GripCentre*length),Quaternion.LookRotation(blade,rig.KnightFlat));
                    sword.localScale=new Vector3(1,1,length);
                    if(f.Dead){
                        sword.position=new Vector3(palm.x+go*.36f,Mathf.Lerp(palm.y,.09f,go),palm.z);
                        sword.rotation=Quaternion.Slerp(sword.rotation,Quaternion.Euler(0,f.Yaw+79,0),go);
                    }
                }
                if(f.Dead)rig.Collapse(f);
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
                bow.position=Vector3.Lerp(origin,root.position-root.right*.65f+Vector3.up*.115f,down);
                bow.rotation=Quaternion.Slerp(rotation,Quaternion.Euler(90,f.Yaw,0),down);
            }
        }

        private void PoseCrossbow(Fighter f,DuelGait gait,float down,out Vector3 left,out Vector3 right)
        {
            bow.gameObject.SetActive(true);
            float aim=Mathf.Clamp01(f.AimBlend+(f.Drawing?.12f:0));
            Vector3 upright=f.Aim.sqrMagnitude>.1f?f.Aim:f.Facing;
            Vector3 resting=(f.Facing+Vector3.down*.38f+root.right*.22f).normalized;
            Vector3 axis=Vector3.Slerp(resting,upright,aim).normalized;
            Vector3 origin=f.BowGrip+Vector3.up*gait.Pelvis*(1-aim);
            float released=Mathf.Clamp01(f.Release/.32f);
            float tremor=released*Mathf.Sin(released*16)*2.2f;
            bow.SetPositionAndRotation(origin,Quaternion.LookRotation(axis)*Quaternion.Euler(tremor,0,0));
            // The string rests on the latch; drawing only walks it back to the trigger.
            float pull=f.Draw*.13f;
            stringLine.SetPosition(1,new Vector3(0,.036f,.19f-pull));
            bool ready=f.Drawing&&!f.Nocking&&f.Ammo>0;
            arrowNock.localPosition=new Vector3(0,.045f,.56f-pull);
            arrowNock.gameObject.SetActive(ready);
            left=Figure.InverseTransformPoint(bow.TransformPoint(new Vector3(0,-.02f,Mathf.Lerp(.16f,.22f,aim))));
            Vector3 triggerHand=bow.TransformPoint(new Vector3(0,-.05f,.03f));
            Vector3 pouchReach=Figure.TransformPoint(new Vector3(.30f,1.50f,-.28f));
            if(f.Nocking)triggerHand=Vector3.Lerp(pouchReach,triggerHand,Mathf.SmoothStep(0,1,f.Nock));
            else if(released>0)triggerHand+=bow.forward*(-.10f*f.LastDraw*Mathf.Pow(released,1.6f));
            right=Vector3.Lerp(gait.FreeHand(1),Figure.InverseTransformPoint(triggerHand),f.Drawing||f.Release>0?1:.9f);
            if(f.Dead) {
                bow.position=Vector3.Lerp(origin,root.position-root.right*.65f+Vector3.up*.115f,down);
                bow.rotation=Quaternion.Slerp(bow.rotation,Quaternion.Euler(0,f.Yaw,0),down);
            }
        }

        private static void HideLimb(Limb limb)
        {
            foreach(var part in new[]{limb.Upper,limb.Lower,limb.Joint,limb.End,limb.Pad})
                foreach(var r in part.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        }

        private void BendBow(float amount)
        {
            if(archer&&rig!=null){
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
