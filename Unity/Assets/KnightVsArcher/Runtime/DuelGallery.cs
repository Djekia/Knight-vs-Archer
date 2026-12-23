
using System.Collections;
using System.IO;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelGallery : MonoBehaviour
    {
        // Render the live rigs and arena at a fixed sample rate for visual review.
        private IEnumerator MotionStudy(DuelGame game,string temp)
        {
            string folder=Path.Combine(temp,"kva-motion");
            Directory.CreateDirectory(folder);
            game.Settings.opponent=OpponentChoice.Mercenary;
            game.Settings.venue=Venue.CastleCourtyard;
            game.Settings.resolution=1;
            game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
            game.Settings.shadows=true;game.Settings.shadowQuality=2;
            game.StartDuel(Side.Knight,true);
            game.Pause();
            var cast=new[]{game.Left,game.Spawn(Side.Archer,Vector3.zero,90),game.Right};
            var camera=game.View.Camera;
            camera.fieldOfView=32;camera.enabled=false;
            var target=new RenderTexture(960,540,24){antiAliasing=4};
            var image=new Texture2D(960,540,TextureFormat.RGB24,false);
            camera.targetTexture=target;
            float x=-11,phase=0;
            for(int frame=0;frame<168;frame++){
                float t=frame/24f;
                float speed=Mathf.SmoothStep(1.54f,5.56f,(t-2.6f)/1.26f);
                x+=speed/24;
                phase+=speed*Mathf.PI*2/(DuelGait.CycleLength(speed)*24);
                for(int i=0;i<cast.Length;i++){
                    Fighter f=cast[i];f.Body.interpolation=RigidbodyInterpolation.None;
                    f.Yaw=90;f.Motion=Vector3.right*speed;f.StepCycle=phase+i*.86f;f.Sprint=speed>4;
                    f.Body.position=f.transform.position=new Vector3(x+(i-1)*2.35f,.012f,2.7f);
                    f.Body.rotation=f.transform.rotation=Quaternion.Euler(0,90,0);
                    f.Aim=Vector3.right;
                    f.Model.Pose(f,false,t);
                }
                game.Arena.Tick(t);
                camera.transform.position=new Vector3(x+1.12f,1.42f,-4.9f);
                camera.transform.LookAt(new Vector3(x+.15f,1.06f,2.7f));
                yield return new WaitForEndOfFrame();
                camera.Render();
                RenderTexture.active=target;
                image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
                File.WriteAllBytes(Path.Combine(folder,$"frame{frame:000}.jpg"),image.EncodeToJPG(96));
                RenderTexture.active=null;

            }
            camera.targetTexture=null;target.Release();Destroy(target);Destroy(image);
            Debug.Log("Motion study complete");
        }

        // Deterministic half-speed study. Sample the real guard blend and pose solver
        // before LateUpdate, then capture the fully skinned frame.
        private IEnumerator GuardStudy(DuelGame game,string temp)
        {
            bool wrist=System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-wrist-study");
            string folder=Path.Combine(temp,wrist?"kva-wrist-study":"kva-guard-study");
            Directory.CreateDirectory(folder);
            var cam=game.View.Camera;
            var target=new RenderTexture(960,960,24){antiAliasing=4};
            var image=new Texture2D(960,960,TextureFormat.RGB24,false);
            int index=0;
            foreach(var role in wrist?new[]{Side.Swordsman}:new[]{Side.Swordsman,Side.Axeman}){
                game.Settings.role=role;
                yield return new WaitForSecondsRealtime(.35f);
                var actor=Object.FindAnyObjectByType<Fighter>();
                for(int frame=0;frame<(wrist?300:role==Side.Swordsman?200:100);frame++){
                    float t=frame*.02f;
                    bool sword=role==Side.Swordsman;
                    if(wrist){
                        float speed=5.6f*Mathf.SmoothStep(0,1,(t-1.1f)/1.18f)*(1-Mathf.SmoothStep(0,1,(t-4.1f)/1.12f));
                        actor.Motion=actor.Facing*speed;
                        actor.Sprint=speed>4;
                        actor.StepCycle+=speed*.02f*2*Mathf.PI/DuelGait.CycleLength(speed);
                    }
                    actor.Guard=wrist?false:sword?t>.32f&&t<2.61f:t>.52f&&t<1.23f;
                    actor.GuardLine=t<.9f?Line.Left:t<1.48f?Line.Up:t<2.06f?Line.Right:Line.Down;
                    actor.AnimateGuard(.01f);actor.AnimateGuard(.01f);
                    if(!wrist&&sword&&frame==58)actor.ParryPulse=1;
                    float cut=t-2.95f;
                    if(!wrist&&sword&&cut>=0&&cut<DuelRules.Move(role,Technique.Horizontal).Duration){
                        actor.Attack=Technique.Horizontal;actor.AttackTime=cut;
                    }else actor.Attack=null;
                    game.StudyTime=t;
                    yield return new WaitForEndOfFrame();
                    Vector3 focus=actor.transform.position+Vector3.up*1.135f+actor.Facing*.23f;
                    cam.transform.position=focus+new Vector3(-1.5f,.36f,-4.48f);
                    if(wrist){
                        float close=Mathf.SmoothStep(0,1,(t-.2f)*1.4f)*(1-Mathf.SmoothStep(0,1,(t-4.8f)*1.3f));
                        focus+=actor.transform.right*(.33f*close)+actor.Facing*(.10f*close);
                        cam.transform.position=focus+Vector3.Lerp(new Vector3(-1.65f,.11f,-4.32f),
                            new Vector3(-1.19f,.06f,-.81f),close);
                    }
                    cam.transform.LookAt(focus);cam.fieldOfView=32;
                    cam.targetTexture=target;cam.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,960,960),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(folder,$"pose{index++:000}.jpg"),image.EncodeToJPG(96));
                    RenderTexture.active=null;cam.targetTexture=null;
                    yield return null;
                }
                game.StudyTime=null;
            }
            target.Release();Destroy(target);Destroy(image);
        }

        private IEnumerator Portraits(DuelGame game,string temp)
        {
            var cam=game.View.Camera;
            var target=new RenderTexture(920,1120,24){antiAliasing=4};
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            foreach(var side in new[]{Side.Knight,Side.Swordsman,Side.Axeman,Side.Mercenary,Side.Archer,Side.Crossbowman,Side.Huscarl}){
                game.Settings.role=side;
                yield return new WaitForSecondsRealtime(.36f);
                yield return new WaitForEndOfFrame();
                var actor=Object.FindAnyObjectByType<Fighter>();
                var shots=side switch {
                    Side.Swordsman=>new[]{"","-face","-detail","-cut","-Left","-Right","-Up","-Down"},
                    Side.Axeman=>new[]{"","-face","-detail","-cut"},
                    Side.Knight=>new[]{"","-chest","-back"},
                    Side.Huscarl or Side.Archer or Side.Crossbowman=>new[]{"","-boots","-face"},
                    Side.Mercenary=>new[]{"","-chest","-boots"},
                    _=>new[]{"","-face"}
                };
                foreach(string shot in shots){
                    bool close=shot=="-face";
                    if(shot=="-cut"){
                        actor.Attack=Technique.Horizontal;actor.AttackYaw=actor.Yaw;
                        actor.AttackTime=DuelRules.Move(side,Technique.Horizontal).Wind+.09f;
                        // Let LateUpdate and the skinning pass see the same pose as the equipment.
                        yield return null;
                        yield return new WaitForEndOfFrame();
                    }
                    if(shot.Length>1&&System.Enum.TryParse<Line>(shot.Substring(1),out var guard)){
                        actor.Guard=true;actor.GuardLine=guard;actor.GuardPose=Fighter.GuardWeights(guard);
                        yield return null;
                        yield return new WaitForEndOfFrame();
                    }
                    var focus=actor.transform.position+Vector3.up*(close?1.706f:1.055f);
                    cam.transform.position=focus+new Vector3(close?.14f:.58f,.06f,close?-1.68f:-4.2f);
                    if(shot=="-detail"){
                        var item=actor.Model.DisplayWeapon;
                        focus=side==Side.Axeman?item.TransformPoint(new Vector3(0,.1f,.83f)):item.TransformPoint(new Vector3(0,0,.45f));
                        cam.transform.position=focus+(side==Side.Axeman?item.right*1.4f+item.forward*.34f:item.right*(-1.81f)-item.up*.31f+item.forward*.13f);
                    }
                    if(shot=="-cut"){
                        focus+=Vector3.up*.23f+actor.Facing*.5f;
                        cam.transform.position=focus+new Vector3(-4.5f,.8f,-2.35f);
                    }
                    if(shot=="-chest"||shot=="-boots"){
                        focus=actor.transform.position+Vector3.up*(shot=="-boots"?.39f:1.38f);
                        cam.transform.position=focus+(side==Side.Knight?new Vector3(.12f,.12f,-1.58f):new Vector3(.43f,.26f,-1.94f));
                    }
                    var original=actor.transform.rotation;
                    if(shot=="-back")actor.transform.Rotate(0,180,0);
                    if(actor.Guard){
                        focus+=Vector3.up*.22f;
                        cam.transform.position=focus+new Vector3(-1.6f,.45f,-4.45f);
                    }
                    if(side==Side.Swordsman&&shot==""){
                        focus+=actor.transform.right*.15f;
                        cam.transform.position=focus+new Vector3(.24f,.08f,-4.37f);
                    }
                    cam.transform.LookAt(focus);
                    cam.fieldOfView=close?24:31;
                    cam.targetTexture=target;
                    cam.Render();
                    RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(temp,"company-"+side+shot+".png"),image.EncodeToPNG());
                    RenderTexture.active=null;
                    cam.targetTexture=null;
                    if(shot=="-back")actor.transform.rotation=original;
                    if(shot=="-cut"){actor.Attack=null;actor.AttackTime=0;}
                    actor.Guard=false;
                }
            }
            target.Release();Destroy(target);Destroy(image);
        }
        private IEnumerator BardStudy(DuelGame game,string temp)
        {
            string folder=Path.Combine(temp,"kva-bard");
            Directory.CreateDirectory(folder);
            var cam=game.View.Camera;
            var target=new RenderTexture(960,960,24){antiAliasing=4};
            var image=new Texture2D(960,960,TextureFormat.RGB24,false);
            game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
            game.Settings.shadows=true;game.Settings.graphics=2;
            foreach(Venue venue in System.Enum.GetValues(typeof(Venue))){
                game.Settings.venue=venue;
                game.StartDuel(Side.Knight,true);
                game.Pause();
                var bard=game.Arena.Bard;
                var center=bard.Root.position+Vector3.up*.73f;
                Debug.Log("Bard "+venue+" at "+bard.Root.position+" wrist "+bard.Hand.position);
                int count=venue==Venue.CastleCourtyard&&System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-kva-bard-film")?240:0;
                for(int i=-2;i<count;i++){
                    // Pose before Unity skins the mesh for this frame.
                    yield return null;
                    float t=Mathf.Max(0,i)/30f;
                    bard.Pose(t);
                    game.Arena.Tick(t);
                    yield return new WaitForEndOfFrame();
                    bool detail=i==-1;
                    var focus=center+Vector3.up*(detail?.43f:0);
                    cam.transform.position=focus+new Vector3(detail?-1.38f:-3.24f,detail?.03f:.29f,detail?.14f:.54f*Mathf.Cos(t*.57f));
                    cam.transform.LookAt(focus);cam.fieldOfView=detail?27:32;
                    cam.targetTexture=target;cam.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,960,960),0,0);image.Apply();
                    if(i<0)File.WriteAllBytes(Path.Combine(folder,venue+(detail?"-face":"")+".png"),image.EncodeToPNG());
                    else File.WriteAllBytes(Path.Combine(folder,$"frame{i:000}.jpg"),image.EncodeToJPG(96));
                    RenderTexture.active=null;cam.targetTexture=null;
                }
            }
            target.Release();Destroy(target);Destroy(image);
        }
        private IEnumerator FallStudy(DuelGame game,string temp)
        {
            var folder=Directory.CreateDirectory(Path.Combine(temp,"kva-falls")).FullName;
            var cam=game.View.Camera;
            var target=new RenderTexture(960,640,24){antiAliasing=4};
            var image=new Texture2D(960,640,TextureFormat.RGB24,false);
            game.Settings.venue=Venue.CastleCourtyard;
            game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
            game.Settings.opponent=OpponentChoice.Default;
            foreach(var name in new[]{"victory","defeat","fall"}){
                var clip=game.Audio.Cue(name);
                var samples=new float[clip.samples];
                clip.GetData(samples,0);
                var bytes=new byte[samples.Length*sizeof(float)];
                System.Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);
                File.WriteAllBytes(Path.Combine(folder,name+".f32"),bytes);
            }
            int index=0;
            foreach(var role in new[]{Side.Knight,Side.Archer,Side.Mercenary,Side.Axeman,Side.Swordsman,Side.Crossbowman,Side.Spectator}){
                bool musician=role==Side.Spectator;
                game.StartDuel(musician?Side.Knight:role,true);game.Pause();
                var unit=game.Controlled;
                var bard=game.Arena.Bard;
                if(musician)bard.Hurt(50,.15f,.15f);
                for(int i=0;i<48;i++){
                    yield return null;
                    float now=i/30f,t=Mathf.Max(0,now-.15f);
                    if(musician)bard.Perform(now,now);
                    else{
                        unit.Health=t>0?0:unit.MaxHealth;unit.Death=t;
                        unit.Model.Pose(unit,false,now);
                        if(i%8==0||i==47)Debug.Log($"Fall {role} {t:F2}, pelvis {unit.Model.Hip.y:F3}, head {unit.Model.Crown.y:F3}");
                    }
                    yield return new WaitForEndOfFrame();
                    var center=musician?bard.Root.position+Vector3.up*.75f:
                        unit.Position+Vector3.up*(.95f-.48f*Mathf.SmoothStep(0,1,t/.95f))-unit.Facing*.4f;
                    cam.transform.position=center+(musician?new Vector3(-3.45f,.43f,1.32f):
                        unit.transform.right*(index%2==0?3.85f:-3.82f)+unit.Facing*1.6f+Vector3.up*1.19f);
                    cam.transform.LookAt(center);cam.fieldOfView=musician?31:34;
                    cam.targetTexture=target;cam.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,960,640),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(folder,$"fall{index*48+i:000}.jpg"),image.EncodeToJPG(94));
                    RenderTexture.active=null;cam.targetTexture=null;
                }
                index++;
            }
            target.Release();Destroy(target);Destroy(image);
        }
        // Resting stance per selected cut line, captured from the front so the
        // weapon cant, wind-up and grip can be reviewed together.
        private IEnumerator StanceStudy(DuelGame game,string temp)
        {
            string folder=Path.Combine(temp,"kva-stance");
            Directory.CreateDirectory(folder);
            game.Settings.venue=Venue.CastleCourtyard;game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
            game.Settings.shadows=true;game.Settings.graphics=2;game.Settings.opponent=OpponentChoice.Default;
            var cam=game.View.Camera;
            var target=new RenderTexture(640,760,24){antiAliasing=4};
            var image=new Texture2D(640,760,TextureFormat.RGB24,false);
            foreach(var side in new[]{Side.Knight,Side.Lion,Side.Swordsman,Side.Huscarl,Side.Axeman,Side.Mercenary,Side.Elmin}){
                game.Settings.role=side;
                game.StartDuel(side,true);
                game.Pause();
                var f=game.Controlled;
                void Shot(string name,Line line){
                    Vector3 focus=f.Position+Vector3.up*1.12f+f.Facing*.2f;
                    float lean=line==Line.Right?1.05f:line==Line.Left?-1.05f:.5f;
                    cam.transform.position=focus+f.Facing*3.5f+f.transform.right*lean+Vector3.up*.2f;
                    cam.transform.LookAt(focus);cam.fieldOfView=34;
                    cam.targetTexture=target;cam.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,640,760),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(folder,side+"-"+line+name+".png"),image.EncodeToPNG());
                    RenderTexture.active=null;cam.targetTexture=null;
                }
                foreach(Line line in System.Enum.GetValues(typeof(Line))){
                    for(int tick=0;tick<32;tick++)f.Simulate(new Intent{Yaw=f.Yaw,GuardLine=line},.01f,game);
                    f.Model.Pose(f,false,0);
                    yield return new WaitForEndOfFrame();
                    Shot("",line);
                    f.ShieldOpen=0;
                    Technique move=DuelRules.Cut(line);
                    var strike=DuelRules.Move(side,move);
                    f.Attack=move;f.AttackYaw=f.Yaw;
                    foreach(var pose in new[]{("-wind",strike.Wind*.55f),("-settle",strike.Wind*.88f),("-hit",strike.Wind+strike.Active*.45f)}){
                        f.AttackTime=pose.Item2;
                        f.ShieldOpen=DuelRules.Direction(move)==Line.Left?Mathf.Clamp01(pose.Item2/(strike.Wind*.5f)):0;
                        f.Model.Pose(f,false,0);
                        yield return new WaitForEndOfFrame();
                        Shot(pose.Item1,line);
                    }
                    f.Attack=null;f.AttackTime=0;f.ShieldOpen=0;
                }
            }
            target.Release();Destroy(target);Destroy(image);
        }
        // Captures the redesigned pause panel and Elmin's first-person hands
        // while looking left and right.
        private IEnumerator UiStudy(DuelGame game,string temp)
        {
            game.Settings.venue=Venue.CastleCourtyard;game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
            game.Settings.opponent=OpponentChoice.Default;game.Settings.firstPerson=true;game.Settings.role=Side.Elmin;
            game.Settings.distance=8;game.Settings.graphics=2;
            game.StartDuel(Side.Elmin,true);
            yield return new WaitForSecondsRealtime(.9f);
            game.View.Lock=false;game.View.Pitch=16f;
            yield return new WaitForSecondsRealtime(.25f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-ui-fp-center.png"));
            yield return new WaitForSecondsRealtime(.35f);
            foreach(var look in new[]{("right",38f),("left",-38f)}){
                game.View.Yaw=look.Item2;
                yield return new WaitForSecondsRealtime(.10f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-ui-fp-"+look.Item1+"-turn.png"));
                yield return new WaitForSecondsRealtime(.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-ui-fp-"+look.Item1+".png"));
                yield return new WaitForSecondsRealtime(.35f);
            }
            game.View.Yaw=0;game.View.Pitch=4f;
            yield return new WaitForSecondsRealtime(.45f);
            game.Pause();
            yield return new WaitForSecondsRealtime(.35f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-ui-pause.png"));
            yield return new WaitForSecondsRealtime(.35f);
        }
        private IEnumerator Start()
        {
            string temp=Path.GetTempPath();
            var game=GetComponent<DuelGame>();
            game.Settings.master=0;game.Settings.role=Side.Knight;
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-ui")){
                yield return UiStudy(game,temp);
                Application.Quit(0);yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-stance")){
                yield return StanceStudy(game,temp);
                Application.Quit(0);yield break;
            }
            bool lion=System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-lion");
            bool huscarl=System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-huscarl");
            if(huscarl||lion||System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-elmin")){
                string label=huscarl?"Huscarl":lion?"Lion":"Elmin";
                game.Settings.role=huscarl?Side.Huscarl:lion?Side.Lion:Side.Elmin;game.Settings.venue=Venue.CastleCourtyard;game.Settings.daylight=Daylight.Day;game.Settings.weather=Weather.Sunny;
                yield return new WaitForSecondsRealtime(1.8f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,label+"Menu.png"));
                yield return new WaitForSecondsRealtime(.36f);
                game.StartDuel(game.Settings.role,true);
                yield return new WaitForSecondsRealtime(.8f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,label+"Arena.png"));
                yield return new WaitForSecondsRealtime(.35f);
                game.Pause();
                var cam=game.View.Camera;
                var f=game.Controlled;
                if(huscarl){
                    var mats=f.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials;
                    if(!System.Array.Exists(mats,m=>m&&m.name=="wool_olive"&&m.mainTexture&&m.GetTexture("_BumpMap"))){
                        Debug.LogError("Huscarl missing wool maps");Application.Quit(3);yield break;
                    }
                    Debug.Log("Huscarl rendered with mapped wool");
                }
                if(lion){
                    var plate=f.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
                    if(!plate.mainTexture||!plate.GetTexture("_BumpMap")||!plate.GetTexture("_MetallicGlossMap")){
                        Debug.LogError("Lion Knight missing material maps");Application.Quit(3);yield break;
                    }
                    Debug.Log("Lion Knight rendered with albedo, normal and metallic-smoothness maps");
                }
                var target=new RenderTexture(860,860,24);
                var image=new Texture2D(860,860,TextureFormat.RGB24,false);
                cam.targetTexture=target;cam.fieldOfView=40;
                foreach(var style in new[]{Technique.Horizontal,Technique.Rising,Technique.Heavy,Technique.Quick,Technique.Bash,Technique.Thrust}){
                    var a=DuelRules.Move(f.Side,style);
                    f.Attack=style==Technique.Quick?null:style;f.AttackTime=a.Wind+a.Active*.57f;f.Model.Pose(f,false,0);
                    yield return null;yield return new WaitForEndOfFrame();
                    cam.transform.position=f.Position+(style==Technique.Quick?new Vector3(-1.1f,1.48f,3.7f):new Vector3(1.82f,1.55f,1.34f));
                    if(lion||huscarl)cam.transform.position=f.Position+new Vector3(1.42f,1.32f,3.25f);
                    cam.transform.LookAt(f.Position+new Vector3(0,lion||huscarl?1f:1.26f,.24f));
                    cam.Render();RenderTexture.active=target;
                    image.ReadPixels(new Rect(0,0,860,860),0,0);image.Apply();
                    File.WriteAllBytes(Path.Combine(temp,label+style+".png"),image.EncodeToPNG());
                    if(lion&&style==Technique.Quick){
                        foreach(bool grip in new[]{true,false}){
                            var focus=grip?f.Model.DisplayWeapon.TransformPoint(Vector3.forward*.055f):f.Model.Shield.position;
                            cam.transform.position=focus+(grip?new Vector3(.44f,.18f,.29f):f.Model.Shield.forward*1.52f);
                            cam.transform.LookAt(focus);cam.Render();RenderTexture.active=target;
                            image.ReadPixels(new Rect(0,0,860,860),0,0);image.Apply();
                            File.WriteAllBytes(Path.Combine(temp,grip?"LionGrip.png":"LionShield.png"),image.EncodeToPNG());
                        }
                    }
                }
                if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-film")){
                    string folder=Directory.CreateDirectory(Path.Combine(temp,label+"Motion")).FullName;
                    int frame=0;
                    foreach(Technique? punch in new Technique?[]{null,Technique.Quick,Technique.Thrust,Technique.Rising,null,Technique.Horizontal,Technique.Reverse,Technique.Heavy,null,Technique.Diagonal,Technique.Vertical,Technique.Bash,null}){
                        float duration=punch.HasValue?DuelRules.Move(f.Side,punch.Value).Duration:.75f;
                        for(int k=0;k<duration*30;k++){
                            f.Attack=punch;f.AttackTime=k/30f;
                            f.GuardBlend=punch==null&&frame>30?Mathf.Pow(Mathf.Sin(Mathf.PI*k/(duration*30)),2):0;
                            f.GuardPose=Fighter.GuardWeights(Line.Up);
                            f.Model.Pose(f,false,frame/30f);
                            yield return null;
                            yield return new WaitForEndOfFrame();
                            float angle=.78f*Mathf.Cos(frame*.019f);
                            float radius=lion||huscarl?3.45f:2.55f;
                            cam.transform.position=f.Position+new Vector3(Mathf.Sin(angle)*radius,1.48f,Mathf.Cos(angle)*radius+.26f);
                            cam.transform.LookAt(f.Position+new Vector3(0,lion||huscarl?1.01f:1.23f,.24f));
                            cam.Render();RenderTexture.active=target;
                            image.ReadPixels(new Rect(0,0,860,860),0,0);image.Apply();
                            File.WriteAllBytes(Path.Combine(folder,$"motion-{frame++:D4}.jpg"),image.EncodeToJPG(95));
                            RenderTexture.active=null;
                        }
                    }
                }
                RenderTexture.active=null;cam.targetTexture=null;
                Application.Quit(0);yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-falls")){
                yield return FallStudy(game,temp);
                Application.Quit(0);yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-bard")){
                yield return BardStudy(game,temp);
                Application.Quit(0);yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-guard-study"||v=="-kva-wrist-study")){
                yield return GuardStudy(game,temp);
                Application.Quit(0);yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-portraits")){
                yield return Portraits(game,temp);
                if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-lamps")){
                    game.Settings.venue=Venue.CastleCourtyard;
                    game.Settings.daylight=Daylight.Day;
                    game.Settings.weather=Weather.Sunny;
                    game.StartDuel(Side.Knight,true);
                    yield return new WaitForSecondsRealtime(.7f);
                    game.Pause();
                    var cam=game.View.Camera;
                    var target=new RenderTexture(800,450,24);
                    var image=new Texture2D(800,450,TextureFormat.RGB24,false);
                    var wall=new Vector3(-3.1f,2.25f,game.Arena.Limit);
                    for(int d=4;d<=32;d++){
                        yield return new WaitForEndOfFrame();
                        cam.targetTexture=target;cam.fieldOfView=38;
                        cam.transform.position=wall-Vector3.forward*d;
                        cam.transform.LookAt(wall);cam.Render();RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,800,450),0,0);image.Apply();
                        float energy=0;int pixels=0;
                        for(int y=-80;y<=80;y+=4)for(int x=-80;x<=80;x+=4){
                            if(x*x+y*y<1400)continue;
                            energy+=image.GetPixel(400+Mathf.RoundToInt(x*6f/d),225+Mathf.RoundToInt(y*6f/d)).grayscale;
                            pixels++;
                        }
                        Debug.Log($"Torch surround {d} m mean {energy/pixels:F3}");
                        if(d==4||d==16||d==32)File.WriteAllBytes(Path.Combine(temp,"Torch"+d+".png"),image.EncodeToPNG());
                        RenderTexture.active=null;cam.targetTexture=null;
                    }
                    target.Release();Destroy(target);Destroy(image);
                }
                Application.Quit(0);yield break;
            }
            if(System.Array.Exists(System.Environment.GetCommandLineArgs(),v=>v=="-kva-motion")){
                yield return MotionStudy(game,temp);
                Application.Quit(0);yield break;
            }
            yield return new WaitForSecondsRealtime(1.2f);
            Debug.Log(game.Audio.MusicStatus);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-menu.png"));
            yield return new WaitForSecondsRealtime(.45f);
            foreach(var side in new[]{Side.Archer,Side.Mercenary,Side.Axeman,Side.Swordsman,Side.Crossbowman}){
                game.Settings.role=side;
                yield return new WaitForSecondsRealtime(.45f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-"+side+".png"));
                yield return new WaitForSecondsRealtime(.35f);
            }
            game.ReviewGuide(true);
            yield return new WaitForSecondsRealtime(.3f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-guide.png"));
            yield return new WaitForSecondsRealtime(.35f);
            game.ReviewGuide(false);
            game.Settings.opponent=OpponentChoice.Default;
            game.Settings.graphics=2;game.Settings.contact=true;game.Settings.blur=false;
            game.Settings.shadows=true;game.Settings.fps=true;game.Settings.seconds=60;
            game.Settings.distance=5;game.Settings.venue=Venue.CastleCourtyard;
            game.StartDuel(Side.Spectator);
            yield return new WaitForSecondsRealtime(1.38f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-arena.png"));
            yield return new WaitForSecondsRealtime(.4f);
            game.Pause();
            game.MenuSettings();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-settings.png"));
            yield return new WaitForSecondsRealtime(.4f);
            foreach(var venue in new[]{Venue.PinewoodClearing,Venue.TournamentGrounds,Venue.AshenRuins}){
                game.Settings.venue=venue;
                game.Settings.opponent=OpponentChoice.Mercenary;
                game.StartDuel(Side.Spectator);
                yield return new WaitForSecondsRealtime(.9f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-"+venue+".png"));
                yield return new WaitForSecondsRealtime(.4f);
            }
            game.Settings.venue=Venue.CastleCourtyard;
            game.Settings.distance=5;
            foreach(var pair in new[]{(Side.Axeman,OpponentChoice.Knight),(Side.Swordsman,OpponentChoice.Axeman),(Side.Crossbowman,OpponentChoice.Knight)}){
                game.Settings.opponent=pair.Item2;
                game.StartDuel(pair.Item1,true);
                yield return new WaitForSecondsRealtime(1.1f);
                ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-duel-"+pair.Item1+".png"));
                yield return new WaitForSecondsRealtime(.4f);
            }
            game.Settings.opponent=OpponentChoice.Default;
            game.Settings.firstPerson=false;
            game.StartDuel(Side.Knight,true);
            yield return new WaitForSecondsRealtime(1.1f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-lock.png"));
            yield return new WaitForSecondsRealtime(.45f);
            game.Right.Body.position=game.Left.Position+Vector3.forward*1.18f;
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-close.png"));
            yield return new WaitForSecondsRealtime(.35f);
            game.StartRun(Side.Mercenary);
            yield return new WaitForSecondsRealtime(1.65f);
            ScreenCapture.CaptureScreenshot(Path.Combine(temp,"kva-native-gauntlet.png"));
            yield return new WaitForSecondsRealtime(.38f);
            Debug.Log(game.Audio.MusicStatus);
            Debug.Log("KVA rendered gallery. Graphics device: "+SystemInfo.graphicsDeviceName);
            Application.Quit(0);
        }
    }
}
