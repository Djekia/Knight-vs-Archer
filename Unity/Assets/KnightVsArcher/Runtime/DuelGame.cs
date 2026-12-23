
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelGame : MonoBehaviour
    {
        public sealed class Projectile
        {
            public Fighter Owner;
            public Transform Visual;
            public TrailRenderer Trail;
            public Vector3 Position,Velocity;
            public float Age,Gravity,Drag,Pierce;
            public bool Removed,Stuck, Rebounded, Heard;
            private Transform anchor;
            private Vector3 offset;
            private Quaternion orientation;
            internal bool Embedded=>anchor!=null;
            internal void Embed(Transform bone)
            {
                // A first-person head can be scaled down. Keep world-size offsets.
                anchor=bone;
                var inverse=Quaternion.Inverse(bone.rotation);
                offset=inverse*(Visual.position-bone.position);
                orientation=inverse*Visual.rotation;
            }
            internal void Follow()
            {
                if(!anchor)return;
                Position=anchor.position+anchor.rotation*offset;
                Visual.SetPositionAndRotation(Position,anchor.rotation*orientation);
            }
        }

        private struct Hit
        {
            public Region Part;
            public bool World,Bard;
            public Vector3 Point,Normal;
            public float Distance;
        }

        public enum ScreenState { Menu, Match, Pause, Settings, Finish, Results, Replay }
        public DuelSettings Settings {get;private set;}
        public DuelSettings Rules {get;private set;}
        public DuelArena Arena {get;private set;}
        public DuelAudio Audio {get;private set;}
        public DuelCamera View {get;private set;}
        public Fighter Left {get;private set;}
        public Fighter Right {get;private set;}
        public Fighter Controlled=>Left?.Side==Role?Left:Right?.Side==Role?Right:null;
        public Side Role {get;private set;}
        public Side? Winner {get;private set;}
        public ScreenState State {get;private set;}
        public bool Training {get;private set;}
        public Gauntlet Run {get;private set;}
        public int PersonalBest=>PlayerPrefs.GetInt("KVA-gauntlet-"+Role,0);
        public bool MovingTarget {get;private set;}
        private static int layoutSeed=System.Environment.TickCount;
        public bool Stationary {get;private set;}
        public bool Slow {get;private set;}
        public bool Ended {get;private set;}
        public bool Replaying=>State==ScreenState.Replay;
        public bool SettingsFromMenu=>previousState==ScreenState.Menu;
        public bool ReplayAvailable=>tape.Count>4;
        public int RoundNumber {get;private set;}
        public int LeftScore {get;private set;}
        public int RightScore {get;private set;}
        public int HistoryCount=>PlayerPrefs.GetInt("KVA-finished",0);
        public int HistoryKnight=>PlayerPrefs.GetInt("KVA-winsKnight",0);
        public int HistoryArcher=>PlayerPrefs.GetInt("KVA-winsArcher",0);
        public int HistoryMercenary=>PlayerPrefs.GetInt("KVA-winsMercenary",0);
        public int HistoryHuscarl=>PlayerPrefs.GetInt("KVA-winsHuscarl",0);
        public int HistoryLion=>PlayerPrefs.GetInt("KVA-winsLion",0);
        public int HistoryElmin=>PlayerPrefs.GetInt("KVA-winsElmin",0);
        public int HistoryAxeman=>PlayerPrefs.GetInt("KVA-winsAxeman",0);
        public int HistorySwordsman=>PlayerPrefs.GetInt("KVA-winsSwordsman",0);
        public int HistoryCrossbowman=>PlayerPrefs.GetInt("KVA-winsCrossbowman",0);
        public RenderTexture ScaledFrame=>post.Output;
        public bool NextRound=>!Training&&RoundNumber<Rules.rounds&&Mathf.Max(LeftScore,RightScore)<Rules.rounds/2+1;
        public float Clock {get;private set;}
        public float Range => Left!=null&&Right!=null?DuelRules.Flat(Left.Position-Right.Position).magnitude:0;
        public float FPS {get;private set;}=60;
        public float ReplaySeconds=>playhead-tapeOrigin;
        public Vector3 LastImpact {get;private set;}
        public float LastImpactUntil {get;private set;}
        public float Flash {get;private set;}
        public string Announcement {get;private set;}="";
        public string Toast {get;private set;}="";
        public float AnnounceUntil {get;private set;}
        public float ToastUntil {get;private set;}
        private Transform matchRoot;
        private DuelBrain leftBrain,rightBrain;
        private DuelInterface hud;
        internal DuelInterface Interface=>hud;
        internal void ReviewGuide(bool open)=>hud.Guide=open;
        private DuelPost post;
        private ArmoryDisplay armory;
        internal float? StudyTime;
        private bool automated;
        internal bool Benchmark {get;private set;}
        internal Intent? TestLeft,TestRight;
        // The editor harness starts the native checks after Awake, with no command-line switch.
        internal void Automate(){automated=true;Benchmark=false;gameObject.AddComponent<DuelSmoke>();}
        private ScreenState previousState;
        private float finishWall,lastCapture,visualClock,playhead,tapeOrigin;
        private int replayFrame;
        private bool queuedDodge,queuedSwap,queuedRelease,queuedJump,queuedCancelDraw;
        private bool drawHeld,drawPressed;
        // Keep all edges in Update. A physics step can run before the frame's
        // button-up event, or several frames can pass before a physics step.
        internal void SampleDraw(bool held,bool down,bool up)
        {
            drawPressed|=down;
            queuedRelease|=up||(drawHeld&&!held);
            drawHeld=held;
        }
        private Technique? queuedAttack;
        public Line SelectedLine {get;private set;}
        private Vector2 gesture;
        public string Contact {get;private set;}
        public float ContactUntil {get;private set;}
        private void Feedback(Fighter source,string label)
        {
            if(source!=Controlled&&Role!=Side.Spectator)return;
            Contact=label;ContactUntil=Time.unscaledTime+.44f;
        }
        private void SelectLine(float dx,float dy)
        {
            if(Down(Button.LineLeft))SelectedLine=Line.Left;
            else if(Down(Button.LineUp))SelectedLine=Line.Up;
            else if(Down(Button.LineRight))SelectedLine=Line.Right;
            else if(Down(Button.LineDown))SelectedLine=Line.Down;
            else if(View.Lock){
                gesture=gesture*Mathf.Exp(-Time.unscaledDeltaTime*13)+new Vector2(dx,dy);
                if(gesture.sqrMagnitude<1.15f)return;
                SelectedLine=Mathf.Abs(gesture.x)>Mathf.Abs(gesture.y)?
                    gesture.x>0?Line.Right:Line.Left:gesture.y>0?Line.Up:Line.Down;
            }
            gesture=Vector2.zero;
        }
        private readonly List<Projectile> projectiles=new();
        private readonly List<DuelSnapshot> tape=new();
        private readonly RaycastHit[] query=new RaycastHit[48];
        private readonly Collider[] overlap=new Collider[24];
        private float leftStep,rightStep;
        private ParticleSystem effects;
        private Material trailMat;
        private const float Step=.01f;
        private readonly List<(Vector3 position,int amount,float expires)> numbers=new();
        public IReadOnlyList<(Vector3 position,int amount,float expires)> DamageNumbers=>numbers;

        private void Awake()
        {
            Time.fixedDeltaTime=Step;
            Settings=DuelSettings.Read();
            Audio=new DuelAudio(transform);Audio.Apply(Settings);
            var cam=GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
            if(!cam){
                cam=DuelMeshes.Group("Main Camera",transform).gameObject.AddComponent<Camera>();
                cam.tag="MainCamera";cam.gameObject.AddComponent<AudioListener>();
            }
            cam.nearClipPlane=.065f;cam.farClipPlane=150;cam.clearFlags=CameraClearFlags.Skybox;
            cam.backgroundColor=DuelMeshes.Hex(0x101717);cam.allowHDR=true;
            post=cam.gameObject.AddComponent<DuelPost>();post.enabled=false;
            View=new DuelCamera(this,cam);
            hud=new DuelInterface(this);
            State=ScreenState.Menu;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            Benchmark=Array.Exists(Environment.GetCommandLineArgs(),v=>v=="-kva-balance");
            automated=Benchmark||Array.Exists(Environment.GetCommandLineArgs(),value=>value=="-kva-smoke");
            var args=Environment.GetCommandLineArgs();
            bool gallery=Array.Exists(args,a=>a=="-kva-gallery");
            if(!Application.isEditor){
                if(automated||gallery)ApplyFrameCap(120,false);
                else ApplyFrameCap(Settings.fpsCap,Settings.vSync);
                if(!automated&&!gallery&&!Array.Exists(args,a=>a=="-screen-fullscreen"||a=="-window-mode"))
                    ApplyDisplay(Settings.displayMode);
            }
            if(!automated&&SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null){
                armory=new ArmoryDisplay(transform,cam,Settings);
                armory.Show();
            }
            if(automated)gameObject.AddComponent<DuelSmoke>();
            else if(Array.Exists(Environment.GetCommandLineArgs(),value=>value=="-kva-gallery"))gameObject.AddComponent<DuelGallery>();
        }

        public void StartRun(Side hero)
        {
            if(hero==Side.Spectator)return;
            StartDuel(hero,run:new Gauntlet(hero));
        }
        public void LeaveCamp(bool rest)
        {
            if(Run==null||!Run.AtCamp||State!=ScreenState.Results)return;
            Run.Advance(rest);StartDuel(Run.Hero,run:Run);
        }
        public void StartDuel(Side side,bool training=false,bool series=false,bool preserveRules=false,Gauntlet run=null)
        {
            armory?.Hide();
            Audio.ClearImpacts();
            if(!preserveRules||Rules==null)Rules=Settings.Snapshot();
            Run=run;
            Run?.Configure(Rules);
            MovingTarget=false;
            Side rival=DuelRules.GetRival(side,Rules.opponent);
            // Ranged fighters always stand on the right so the facing and camera layout stay the same.
            bool rangedRole=DuelRules.Ranged(side);
            Side leftSide=side==Side.Spectator?Side.Knight:rangedRole?rival:side;
            Side rightSide=rangedRole?side:rival;
            if(Left!=null&&(Left.Side!=leftSide||Right.Side!=rightSide))series=false;
            if(!series){ LeftScore=0;RightScore=0;RoundNumber=1; Stationary=training; }
            drawHeld=false;SelectedLine=Line.Left;gesture=Vector2.zero;ContactUntil=0;
            Role=side; Training=training; Ended=false; Slow=false; Winner=null;
            TestLeft=TestRight=null;
            Clock=finishWall=lastCapture=visualClock=Flash=0;LastImpactUntil=0;leftStep=rightStep=0;
            tape.Clear();numbers.Clear();projectiles.Clear();ClearQueue();
            if(matchRoot){
                Left.Model.Dispose();Right.Model.Dispose();
                matchRoot.gameObject.SetActive(false);Destroy(matchRoot.gameObject);
            }
            bool rebuild=Arena==null||Arena.Venue!=Rules.venue||!preserveRules;
            if(rebuild){Arena?.Dispose();Arena=new DuelArena(transform,Rules,Benchmark?1776+(int)Rules.venue:unchecked(++layoutSeed));}
            Arena.ResetSupplies();Arena.Bard.Reset();Audio.BardPlaying=true;
            matchRoot=DuelMeshes.Group("Current round",transform);
            Left=Spawn(leftSide,new Vector3(0,.016f,-Rules.distance/2f),0);
            Right=Spawn(rightSide,new Vector3(0,.016f,Rules.distance/2f),180);
            Run?.Enter(Controlled,Controlled==Left?Right:Left);
            leftBrain=new DuelBrain();rightBrain=new DuelBrain();
            CreateEffects();
            ApplyGraphics();
            Audio.Apply(Rules);
            View.Reset(Role);
            State=ScreenState.Match;
            Time.timeScale=1;Time.fixedDeltaTime=Step;
            if(side==Side.Spectator)AnnounceUntil=0;
            else if(Run!=null)ShowCall(Run.Title,1.22f);
            else ShowCall(training?"Training":"Fight",.82f);
            if(training) ShowToast(side switch {
                Side.Archer=>"Hold attack to draw, then release to shoot.",
                Side.Elmin=>"Alternate hands, then land an uppercut or haymaker for +12 damage and 10 stamina.",
                Side.Crossbowman=>"Hold attack to span the crossbow, then release to shoot.",
                Side.Mercenary or Side.Huscarl or Side.Swordsman=>"Flick to choose a cut; the weapon leans toward it. Match the red mark and guard to parry.",
                _=>"Flick to choose a cut; the weapon leans toward it. Match the red mark for a stronger block.",
            },6);
            else ToastUntil=0;
            Physics.SyncTransforms();
            View.Step(.016f,Vector3.zero);
            LockCursor();
        }

        internal Fighter Spawn(Side side,Vector3 pos,float yaw)
        {
            var root=DuelMeshes.Group(side.ToString(),matchRoot,pos);
            root.localEulerAngles=new Vector3(0,yaw,0);
            var fighter=root.gameObject.AddComponent<Fighter>();
            fighter.Bind(side,Rules,new FighterModel(root,side));
            return fighter;
        }
        public void MainMenu()
        {
            Run=null;
            Audio.ClearImpacts();Audio.Apply(Settings,Weather.Cloudy);
            State=ScreenState.Menu;
            Time.timeScale=0;
            View.Camera.clearFlags=CameraClearFlags.SolidColor;
            View.Camera.cullingMask=0;
            post.enabled=false;
            FreeCursor();ClearQueue();
            if(matchRoot)matchRoot.gameObject.SetActive(false);
            if(Arena!=null)Arena.Root.gameObject.SetActive(false);
            armory?.Show();
        }
        internal static int SyncInterval(double hz)
        {
            // Every second refresh at 120 Hz, every third at 180 Hz, etc.
            // Other refresh rates use one refresh per frame for even pacing.
            int interval=Mathf.Clamp(Mathf.RoundToInt((float)hz/60),1,4);
            return Math.Abs(hz/interval-60)<1?interval:1;
        }
        internal static void ApplyFrameCap(int cap,bool sync)
        {
            QualitySettings.vSyncCount=sync?SyncInterval(Screen.currentResolution.refreshRateRatio.value):0;
            Application.targetFrameRate=sync?60:cap;
        }
        internal void SetFrameTiming(bool sync,int manualCap)
        {
            Settings.vSync=sync;
            Settings.fpsCap=manualCap;
            ApplyFrameCap(manualCap,sync);
        }

        internal void ApplyDisplay(FullScreenMode mode)=>ApplyDisplay(mode,false);
        private void ApplyDisplay(FullScreenMode mode,bool resetSize)
        {
            Settings.displayMode=mode;
            if(Application.isEditor||SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
            if(!resetSize&&Screen.fullScreenMode==mode)return;
            if(!resetSize&&Screen.fullScreenMode==FullScreenMode.Windowed){
                Settings.windowWidth=Screen.width;
                Settings.windowHeight=Screen.height;
            }
            var display=Screen.mainWindowDisplayInfo;
            int width=display.width,height=display.height;
            if(width<=0||height<=0){width=Screen.currentResolution.width;height=Screen.currentResolution.height;}
            if(mode==FullScreenMode.Windowed){
                width=Mathf.Clamp(Settings.windowWidth,640,Mathf.Max(640,width-32));
                height=Mathf.Clamp(Settings.windowHeight,400,Mathf.Max(400,height-80));
            }
            Screen.SetResolution(width,height,mode);
        }

        public void MenuSettings()
        {
            // Account for Alt+Enter and the player's launch overrides.
            if(!Application.isEditor&&Array.IndexOf(DuelSettings.DisplayModes,Screen.fullScreenMode)>=0)
                Settings.displayMode=Screen.fullScreenMode;
            previousState=State;
            State=ScreenState.Settings;
            hud.ResetSettingsScroll();
            FreeCursor();
        }
        internal void RestoreDefaults()
        {
            Settings.RestoreDefaults();
            ApplyDisplay(Settings.displayMode,true);
            SetFrameTiming(Settings.vSync,Settings.fpsCap);
            SettingsChanged();
            Settings.Save();
        }
        public void CloseSettings()
        {
            hud.ReleaseSlider();
            Settings.Save();Audio.Apply(Settings,SettingsFromMenu?Weather.Cloudy:Rules?.weather);
            State=previousState;
        }
        public void Pause()
        {
            if(State!=ScreenState.Match)return;
            if(Controlled?.Bow==true)Controlled.CancelDraw();
            drawHeld=false;
            State=ScreenState.Pause;Time.timeScale=0;FreeCursor();ClearQueue();
        }
        public void Resume()
        {
            if(State!=ScreenState.Pause)return;
            State=ScreenState.Match;ApplyTime();LockCursor();
        }
        public void Restart()
        {
            if(Run!=null)StartRun(Role);
            else StartDuel(Role,Training,true);
        }
        public void ToggleTarget()
        {
            if(!Training)return;
            MovingTarget=!MovingTarget;Stationary=true;Resume();
            ShowToast(MovingTarget?"Moving practice target":"Stationary practice target");
        }
        public void ToggleSpar(){
            MovingTarget=false;Stationary=!Stationary;Resume();
            ShowToast(Stationary?"Practice target":"Sparring AI active",2);
        }
        public void Advance(){RoundNumber++;StartDuel(Role,false,true,true);}
        public void NewSeries()=>StartDuel(Role,Training);
        public void SettingsChanged()=>Audio.Apply(Settings,SettingsFromMenu?Weather.Cloudy:Rules?.weather);
        private void LockCursor()
        {
            bool active=Role!=Side.Spectator||View.Mode==ViewMode.Free;
            Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!active;
        }
        private static void FreeCursor(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        private void ApplyTime(){Time.timeScale=Slow?Settings.slow:1;Time.fixedDeltaTime=Step;}
        private void ApplyGraphics()
        {
            QualitySettings.shadows=Rules.shadows?ShadowQuality.All:ShadowQuality.Disable;
            QualitySettings.shadowDistance=Rules.shadowQuality switch{0=>18,1=>28,2=>47,_=>72};
            QualitySettings.shadowResolution=Rules.shadowQuality switch{0=>ShadowResolution.Low,1=>ShadowResolution.Medium,2=>ShadowResolution.High,_=>ShadowResolution.VeryHigh};
            QualitySettings.antiAliasing=Rules.antialias?(Rules.graphics>=3?8:4):0;
            QualitySettings.anisotropicFiltering=Rules.graphics>0?AnisotropicFiltering.ForceEnable:AnisotropicFiltering.Disable;
            View.Camera.cullingMask=-1;View.Camera.clearFlags=CameraClearFlags.Skybox;
            post.Setup(Rules.contact,Rules.blur&&Role==Side.Spectator,Rules.graphics,Rules.resolution);
        }
        public void ShowToast(string text,float duration=2){Toast=text;ToastUntil=Time.unscaledTime+duration;}
        private void ShowCall(string text,float duration){Announcement=text;AnnounceUntil=Time.unscaledTime+duration;}
        private void ClearQueue(){drawPressed=false;queuedDodge=queuedSwap=queuedRelease=queuedJump=queuedCancelDraw=false;queuedAttack=null;}
        private bool Down(Button key)=>Input.GetKeyDown(Settings.Key(key));
        private bool Held(Button key)=>Input.GetKey(Settings.Key(key));

        private void Update()
        {
            float real=Time.unscaledDeltaTime;
            Audio.Mix(real,State==ScreenState.Menu||State==ScreenState.Settings&&SettingsFromMenu,State==ScreenState.Pause||State==ScreenState.Results);
            if(Arena!=null&&Arena.Root.gameObject.activeInHierarchy){
                var bard=Arena.Bard;
                Audio.LocateBard(bard.Root.position+Vector3.up*.78f,View.Camera.transform.position);
                float at=Replaying?playhead:visualClock;
                bard.Perform(Audio.SongTime,at);
                Audio.BardPlaying=!bard.FallenAt(at);
            }
            if(real>0)FPS=Mathf.Lerp(FPS,1/real,.09f);
            Flash=Mathf.Max(0,Flash-real*3.3f);
            if(hud.Guide){
                if(Down(Button.Pause))hud.Guide=false;
                return;
            }
            if(hud.BindingActive)return;
            if(State==ScreenState.Settings){
                if(hud.ConfirmingReset){
                    if(Input.GetKeyDown(KeyCode.Escape)||Down(Button.Pause))hud.CancelReset();
                }else if(Down(Button.Pause))CloseSettings();
                return;
            }
            if(State==ScreenState.Pause){if(Down(Button.Pause))Resume();return;}
            if(State==ScreenState.Results){if(Down(Button.Pause))MainMenu();return;}
            if(State==ScreenState.Replay){
                if(Down(Button.Pause)){StopReplay();return;}
                UpdateReplay(real);return;
            }
            if(State==ScreenState.Finish){
                finishWall+=real;
                if(finishWall>.85f)Time.timeScale=.86f;
                if(finishWall>=1.83f){State=ScreenState.Results;Time.timeScale=0;}
                return;
            }
            if(State!=ScreenState.Match)return;
            if(Down(Button.Pause)){Pause();return;}
            if(Down(Button.Reset)){
                if(Run!=null){Pause();ShowToast("Restarting ends this run");}
                else Restart();
                return;
            }
            if(Down(Button.Camera)){View.Flip();LockCursor();}
            if(Down(Button.Arrow)){View.Arrow();LockCursor();}
            if(Down(Button.Slow)){Slow=!Slow;ApplyTime();ShowToast(Slow?"Slow motion":"Normal speed");}
            if(Controlled?.Bow==true)View.Lock=false;
            if(Down(Button.Target)&&Controlled?.Bow==false){View.Lock=!View.Lock;ShowToast(View.Lock?"Target locked":"Target unlocked");}
            View.Aiming=Controlled?.Bow==true&&Held(Button.Guard);
            if(Cursor.lockState==CursorLockMode.Locked){
                float dx=Input.GetAxisRaw("Mouse X"),dy=Input.GetAxisRaw("Mouse Y");
                if(Controlled?.Bow==false)SelectLine(dx,dy);
                if(!View.Lock)View.Mouse(dx,dy);
            }
            if(Role==Side.Spectator)return;
            queuedDodge|=Down(Button.Dodge);queuedSwap|=Down(Button.Switch);
            queuedJump|=Down(Button.Jump);queuedCancelDraw|=Down(Button.CancelDraw);
            if(Controlled?.Bow==true){
                KeyCode attack=Settings.Key(Button.Attack);
                int mouse=(int)attack-(int)KeyCode.Mouse0;
                if(mouse>=0&&mouse<=6)
                    SampleDraw(Input.GetMouseButton(mouse),Input.GetMouseButtonDown(mouse),Input.GetMouseButtonUp(mouse));
                else SampleDraw(Input.GetKey(attack),Input.GetKeyDown(attack),Input.GetKeyUp(attack));
                if(drawPressed&&Controlled.Ammo==0)ShowToast(Controlled.Side==Side.Crossbowman?"No bolts left":"No arrows left",.75f);
            }else drawHeld=false;
            if(Down(Button.Vertical))queuedAttack=Technique.Vertical;
            else if(Down(Button.Diagonal))queuedAttack=Technique.Diagonal;
            else if(Down(Button.Thrust))queuedAttack=Technique.Thrust;
            else if(Down(Button.Heavy))queuedAttack=Technique.Heavy;
            else if(Down(Button.Quick))queuedAttack=Technique.Quick;
            else if(Down(Button.Bash))queuedAttack=Technique.Bash;
            else if(Down(Button.Attack)&&Controlled?.Bow==false)
                queuedAttack=Controlled.Riposte>0||Controlled.Side==Side.Elmin&&Controlled.Sprint&&Vector3.Dot(Controlled.Motion,Controlled.Facing)>2.1f?
                    Technique.Horizontal:DuelRules.Cut(SelectedLine);
        }
        private void OnApplicationFocus(bool focus)
        {
            if(!focus&&State==ScreenState.Match&&Role!=Side.Spectator)Pause();
        }

        private void OnGUI()=>hud?.Draw();

        private Vector3 MoveVector(float yaw,float pitch=0)
        {
            int x=(Held(Button.Right)?1:0)-(Held(Button.Left)?1:0);
            int z=(Held(Button.Forward)?1:0)-(Held(Button.Back)?1:0);
            return Quaternion.Euler(pitch,yaw,0)*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
        }
        private Intent Human(Fighter unit,Fighter other)
        {
            float yaw=View.Lock?DuelRules.Yaw(other.Position-unit.Position):View.Yaw;
            return new Intent{Walk=Held(Button.Walk),GuardLine=SelectedLine,Move=MoveVector(yaw),Orbit=View.Lock,Aim=View.Aim(unit,other),Yaw=yaw,Sprint=Held(Button.Sprint),Guard=Held(Button.Guard),
                Draw=unit.Bow&&(drawHeld||drawPressed),Release=unit.Bow&&queuedRelease,Swap=queuedSwap,Dodge=queuedDodge,Strike=queuedAttack,
                Jump=queuedJump,AimHeld=unit.Bow&&Held(Button.Guard),CancelDraw=queuedCancelDraw};
        }
        private void FixedUpdate()
        {
            if(State!=ScreenState.Match&&State!=ScreenState.Finish)return;
            StepRound(Step);
        }
        public void StepRound(float dt)
        {
            visualClock+=dt;
            if(Ended){
                var fallen=Left.Dead?Left:Right.Dead?Right:null;
                if(fallen!=null){
                    float previous=fallen.Death;
                    fallen.Death+=dt;
                    if(previous<.58f&&fallen.Death>=.58f)Audio.SurfaceImpact("fall",fallen.Position);
                }
                return;
            }
            Clock+=dt;
            Intent a=!Benchmark&&Role==Left.Side?Human(Left,Right):leftBrain.Choose(this,Left,Right,Training&&Stationary);
            Intent b=!Benchmark&&Role==Right.Side?Human(Right,Left):rightBrain.Choose(this,Right,Left,Training&&Stationary);
            if(Training&&MovingTarget&&Controlled!=null){
                Fighter dummy=Controlled==Left?Right:Left;
                Vector3 path=new Vector3(Mathf.Sin(Clock*.94f)*3.4f,0,(dummy==Left?-1:1)*Rules.distance*.5f);
                Intent drill=new Intent{Yaw=DuelRules.Yaw(Controlled.Position-dummy.Position),
                    Move=Vector3.ClampMagnitude(DuelRules.Flat(path-dummy.Position)*1.5f,.84f)};
                dummy.TacticalState="Moving target";
                if(dummy==Left)a=drill;else b=drill;
            }
            if(automated){a=TestLeft??a;b=TestRight??b;}
            ClearQueue();
            Left.Simulate(a,dt,this);Right.Simulate(b,dt,this);
            Physics.SyncTransforms();
            Sweep(Left,Right,dt);
            if(!Ended)Sweep(Right,Left,dt);
            if(!Ended)AdvanceArrows(dt);
            if(!Ended){Collect(Left);Collect(Right);}
            Foot(Left,ref leftStep);Foot(Right,ref rightStep);
            if(!Training&&!Ended&&Clock>=Rules.seconds){
                float ratio=Left.Health/Left.MaxHealth-Right.Health/Right.MaxHealth;
                End(Mathf.Abs(ratio)<.004f?null:ratio>0?Left.Side:Right.Side);
            }
        }
        private void Collect(Fighter unit)
        {
            if(unit.Energy>unit.MaxEnergy-10||!Arena.Collect(unit.Position))return;
            unit.Energy=Mathf.Min(unit.MaxEnergy,unit.Energy+28);
            Audio.Play("supply");
            if(unit==Controlled)ShowToast("Provisions collected   •   Stamina restored",1.5f);
        }
        private void Foot(Fighter u,ref float last)
        {
            int beat=Mathf.FloorToInt(u.StepCycle/Mathf.PI);
            if(beat<=(int)last)return;
            last=beat;
            if(u.Grounded&&u.Velocity.sqrMagnitude>.65f){
                Vector3 sole=u.transform.TransformPoint(DuelGait.Sample(u,u.transform).Foot(beat%2));
                sole.y=u.Position.y+.024f;
                Audio.Footfall(sole,u.Velocity.magnitude,Rules.venue,beat%2==0);
                if(u.Sprint)Fx(sole,false,4);
            }
        }

        private void Sweep(Fighter attacker,Fighter defender,float dt)
        {
            if(!(attacker.Attack is Technique style)||defender.Dead)return;
            Strike move=DuelRules.Move(attacker.Side,style);
            if(attacker.Feinting){
                attacker.AttackTime=Mathf.Max(0,attacker.AttackTime-dt*1.65f);
                if(attacker.AttackTime==0){attacker.Attack=null;attacker.Feinting=false;}
                return;
            }
            float previous=attacker.AttackTime;
            // Rebase the last physics sample into the defender's current frame.
            Vector3 travel=defender.Position-attacker.LastTarget;
            Vector3 hand0=attacker.LastNear+travel,tip0=attacker.LastFar+travel;
            attacker.AttackTime+=dt;
            if(previous<move.Wind&&attacker.AttackTime>=move.Wind)
                Audio.Swing(attacker.Side,style,attacker.Position+Vector3.up*1.24f+attacker.Facing*.44f);
            if(attacker.AttackTime>=move.Duration){attacker.Attack=null;return;}
            if(attacker.AttackSpent||attacker.AttackTime<move.Wind||attacker.AttackTime>move.Wind+move.Active)return;
            if(previous<move.Wind)attacker.BladePose(move.Wind,out hand0,out tip0);
            attacker.BladePose(attacker.AttackTime,out var hand,out var tip);
            attacker.LastNear=hand;attacker.LastFar=tip;attacker.LastTarget=defender.Position;
            bool blocked=false,found=false;
            Hit best=default;
            if(Cast(hand,tip,.071f,defender,attacker,false,out var radial)){
                best=radial;found=true;blocked=radial.Part==Region.Shield;
            }
            int steps=Mathf.Max(3,Mathf.CeilToInt(Vector3.Distance(hand,tip)/.105f));
            for(int n=0;n<=steps&&!blocked;n++){
                float k=n/(float)steps;
                Vector3 p=Vector3.Lerp(hand,tip,k),q=Vector3.Lerp(hand0,tip0,k);
                if(!Cast(q,p,.071f,defender,attacker,false,out var path))
                    if(!TryOverlap(p,.071f,defender,out path))continue;
                if(!found||path.Part==Region.Shield){best=path;found=true;blocked=path.Part==Region.Shield;}
            }
            // In a clinch the outer segment can already be beyond the target.
            // Test the inside of the swing once it travels through the centre.
            float phase=(attacker.AttackTime-move.Wind)/move.Active;
            if(!blocked&&phase>=.30f&&phase<=.70f&&
                InsideContact(attacker,defender,hand,tip,out var inner)&&(!found||inner.Part==Region.Shield)){
                best=inner;found=true;blocked=inner.Part==Region.Shield;
            }
            if(!found&&!Arena.Bard.Dead&&phase>=.3f&&phase<=.7f){
                var from=attacker.Position+Vector3.up*1.26f;
                if(Arena.Bard.Body.Raycast(new Ray(from,attacker.Facing),out var nearSeat,.93f)){
                    found=true;best=new Hit{Bard=true,Point=nearSeat.point};
                }
            }
            if(!found)return;
            Vector3 origin=attacker.Position+Vector3.up*1.32f;
            if(WorldCast(origin,best.Point-origin,.024f,out _))return;
            attacker.AttackSpent=true;
            if(best.Bard){
                HitBard(attacker,best.Point,move.Damage*DuelRules.Melee(attacker.Side));
                return;
            }
            bool matched=defender.GuardLine==DuelRules.Direction(style);
            bool perfect=matched&&defender.TimedGuard;
            if(blocked){
                defender.Block((attacker.Side==Side.Elmin&&style==Technique.Bash?42:move.Damage)*(perfect?.14f:matched?.34f:.55f),attacker.Position);
                if(!matched)defender.Riposte=0;
                if(perfect&&defender.Guard)defender.Deflect(attacker);
                Feedback(attacker,"BLOCKED");
                Feedback(defender,perfect?"PERFECT BLOCK":matched?"BLOCK":"WEAK BLOCK");
                attacker.Stagger=Mathf.Max(attacker.Stagger,.19f);
                if(perfect)Audio.SurfaceImpact("snap",best.Point);
                BladeImpact(attacker.Side,style,best.Point,true);
                if(defender.Shield<=0)ShowToast("Shield broken");
                return;
            }
            if(defender.DodgeLeft>0&&defender.DodgeAge>.04f&&defender.DodgeAge<.23f){defender.Stats.Dodged++;Feedback(attacker,"EVADED");return;}
            float parryCost=defender.Side==Side.Elmin?16:defender.Side is Side.Mercenary or Side.Huscarl or Side.Swordsman?Mathf.Lerp(11,19,move.Damage/55):10;
            if(matched&&!DuelRules.Shielded(defender.Side)&&!defender.Bow&&defender.Guard&&Vector3.Dot(defender.Facing,DuelRules.Flat(attacker.Position-defender.Position).normalized)>.56f&&defender.Spend(perfect?parryCost*.45f:parryCost)){
                defender.Riposte=.63f;attacker.Stagger=.17f;
                if(defender.Side is Side.Huscarl or Side.Swordsman)defender.ParryPulse=1;
                if(perfect)defender.Deflect(attacker);
                Feedback(attacker,"PARRIED");Feedback(defender,perfect?"PERFECT PARRY":"PARRY");
                if(perfect)Audio.SurfaceImpact("snap",best.Point);
                BladeImpact(attacker.Side,style,best.Point,true);return;
            }
            float force=style==Technique.Bash?1.30f:Mathf.Min(.87f,move.Damage/56);
            float armorScale=attacker.Side switch {Side.Elmin=>DuelRules.Shielded(defender.Side)?.76f:.5f,Side.Mercenary=>.30f,Side.Axeman=>.38f,_=>.50f};
            bool finisher=false;
            float amount=move.Damage*DuelRules.Melee(attacker.Side)*(1-DuelRules.Armor(defender.Side,best.Part)*armorScale);
            if(best.Part==Region.Head)amount*=1.18f;
            if(attacker.Side==Side.Elmin){
                if(style==Technique.Diagonal)defender.Energy=Mathf.Max(0,defender.Energy-8);
                if(attacker.ConnectPunch(style)){
                    amount+=12;force=1.45f;finisher=true;
                }
            }
            attacker.Stats.Hits++;
            Deal(attacker,defender,amount,best.Point,force,style);
            if(finisher)Feedback(attacker,"FINISHER   +10 STA");
        }
        private bool InsideContact(Fighter attacker,Fighter defender,Vector3 near,Vector3 tip,out Hit contact)
        {
            contact=default;
            Vector3 delta=DuelRules.Flat(defender.Position-attacker.Position);
            if(delta.sqrMagnitude>1.08f*1.08f||Vector3.Dot(attacker.Facing,delta.normalized)<.60f)return false;
            Vector3 sweep=DuelRules.Flat((near+tip)*.5f-attacker.Position).normalized;
            if(Vector3.Dot(sweep,delta.normalized)<.66f)return false;
            Vector3 start=attacker.Position+Vector3.up*Mathf.Clamp(near.y-attacker.Position.y,.94f,1.52f);
            Vector3 end=start+sweep*.80f;
            int count=Physics.OverlapCapsuleNonAlloc(start,end,.09f,overlap,~0,QueryTriggerInteraction.Collide);
            float best=float.PositiveInfinity;
            for(int i=0;i<count;i++){
                Collider col=overlap[i];
                if(!defender.HitParts.TryGetValue(col,out Region part))continue;
                if(part==Region.Shield&&Vector3.Dot(defender.Facing,delta)>=0)continue;
                Vector3 point=col.ClosestPoint(start);
                float distance=(point-start).sqrMagnitude;
                if(part!=Region.Shield&&distance>=best)continue;
                contact=new Hit{Point=point,Part=part,Normal=-sweep};
                if(part==Region.Shield)return true;
                best=distance;
            }
            return best<float.PositiveInfinity;
        }
        private bool TryOverlap(Vector3 p,float radius,Fighter target,out Hit hit)
        {
            int count=Physics.OverlapSphereNonAlloc(p,radius,overlap,~0,QueryTriggerInteraction.Collide);
            bool found=false;hit=default;
            for(int i=0;i<count;i++){
                if(Arena.Bard.Contains(overlap[i])){
                    hit=new Hit{Point=p,Bard=true};found=true;continue;
                }
                if(!target.HitParts.TryGetValue(overlap[i],out Region region))continue;
                if(!found||region==Region.Shield){
                    hit=new Hit{Point=p,Normal=-target.Facing,Part=region};found=true;
                    if(region==Region.Shield)break;
                }
            }
            return found;
        }

        private bool Cast(Vector3 from,Vector3 to,float radius,Fighter target,Fighter source,bool world,out Hit best)
        {
            Vector3 delta=to-from;float length=delta.magnitude;
            best=default;best.Distance=float.PositiveInfinity;
            if(length<.00001f)return false;
            int n=radius>0?Physics.SphereCastNonAlloc(from,radius,delta/length,query,length,~0,QueryTriggerInteraction.Collide):
                Physics.RaycastNonAlloc(from,delta/length,query,length,~0,QueryTriggerInteraction.Collide);
            for(int i=0;i<n;i++){
                RaycastHit sample=query[i];
                if(sample.distance>=best.Distance)continue;
                if(source!=null&&Arena.Bard.Contains(sample.collider)){
                    best=new Hit{Point=sample.distance<.00001f?sample.collider.ClosestPoint(from):sample.point,
                        Normal=sample.normal,Distance=sample.distance,Bard=true};
                }else if(target!=null&&target.HitParts.TryGetValue(sample.collider,out Region part)){
                    if(part==Region.Shield&&Vector3.Dot(delta,target.Facing)>0)continue;
                    // Initial sphere overlaps report a zero contact point. Using it
                    // for the obstruction check sends a ray into the arena floor.
                    Vector3 point=sample.distance<=.00001f?sample.collider.ClosestPoint(from):sample.point;
                    best=new Hit{Point=point,Normal=sample.normal,Distance=sample.distance,Part=part};
                } else if(world&&!sample.collider.isTrigger&&sample.collider.attachedRigidbody!=Left.Body&&sample.collider.attachedRigidbody!=Right.Body)
                    best=new Hit{Point=sample.point,Normal=sample.normal,Distance=sample.distance,World=true};
            }
            return !float.IsPositiveInfinity(best.Distance);
        }

        public bool WorldCast(Vector3 from,Vector3 offset,float radius,out float distance)
        {
            bool found=Cast(from,from+offset,radius,null,null,true,out Hit best);
            distance=best.Distance;return found;
        }
        public void Loose(Fighter shooter)
        {
            bool crossbow=shooter.Side==Side.Crossbowman;
            var node=crossbow?FighterModel.Bolt(matchRoot):FighterModel.Arrow(matchRoot);
            var trail=node.gameObject.AddComponent<TrailRenderer>();
            if(!trailMat)trailMat=DuelFx.Material??Resources.Load<Material>("DuelParticles");
            if(trailMat)trail.sharedMaterial=trailMat;
            trail.time=.068f;trail.minVertexDistance=.11f;trail.startWidth=.024f;trail.endWidth=.002f;
            trail.startColor=new Color(1,.85f,.59f,.49f);trail.endColor=new Color(1,.82f,.58f,0);
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows=false;
            float speed=crossbow?DuelRules.BoltSpeed(shooter.Draw):DuelRules.Speed(shooter.Draw);
            Vector3 v=shooter.Aim.normalized*speed;
            if(v.sqrMagnitude<1)v=shooter.Facing*speed;
            Vector3 origin=shooter.BowOrigin;
            node.SetPositionAndRotation(origin,Quaternion.LookRotation(v));
            projectiles.Add(new Projectile{Owner=shooter,Visual=node,Trail=trail,Position=origin,Velocity=v,
                Gravity=DuelRules.GravityScale(shooter.Side),Drag=DuelRules.Drag(shooter.Side),Pierce=crossbow?.60f:.22f*Mathf.Clamp01(shooter.Draw)});
            Audio.Play("release",shooter.Side==Role?1:.7f);
        }
        public Projectile FlyingArrow()
        {
            for(int i=projectiles.Count-1;i>=0;i--)if(!projectiles[i].Stuck)return projectiles[i];
            return null;
        }
        public Vector2 ProjectileThreat(Fighter u)
        {
            Vector3 here=u.Position+Vector3.up*1.27f;
            foreach(var a in projectiles) {
                if(a.Owner==u||a.Stuck||a.Rebounded)continue;
                var approach=a.Velocity-u.Velocity;
                float t=Vector3.Dot(here-a.Position,approach)/approach.sqrMagnitude;
                if(t<.023f||t>.53f)continue;
                Vector3 candidate=a.Position+approach*t+Physics.gravity*(a.Gravity*t*t*.5f);
                if(Vector3.Distance(candidate,here)<.9f)return new Vector2(t,candidate.y-u.Position.y);
            }
            return Vector2.zero;
        }
        private void AdvanceArrows(float dt)
        {
            foreach(var a in projectiles){
                if(a.Stuck)continue;
                a.Age+=dt;
                a.Velocity=(a.Velocity+Physics.gravity*(a.Gravity*dt))*(1-a.Drag*dt);
                var target=a.Owner==Left?Right:Left;
                Vector3 next=a.Position+a.Velocity*dt;
                if(!Cast(a.Position,next,0,target.Dead||a.Rebounded?null:target,a.Owner,true,out Hit hit)){
                    a.Position=next;
                    a.Visual.SetPositionAndRotation(next,Quaternion.LookRotation(a.Velocity));
                    if(a.Age>.055f&&!a.Heard&&Vector3.Distance(next,View.Camera.transform.position)<1.21f){a.Heard=true;Audio.Play("whoosh",.75f);}
                    if(a.Age>5||next.y<-2)Stick(a,null,next);
                    continue;
                }
                float speed=a.Velocity.magnitude;
                Vector3 direction=a.Velocity/speed;
                if(hit.Bard){
                    a.Removed=a.Stuck=true;a.Visual.gameObject.SetActive(false);
                    HitBard(a.Owner,hit.Point,Mathf.Clamp(speed*.95f,8f,55f));
                    continue;
                }
                if(hit.World){
                    bool stone=(Rules.venue==Venue.CastleCourtyard||Rules.venue==Venue.AshenRuins)&&hit.Point.y>.24f;
                    if(stone&&speed>15&&!a.Rebounded){Bounce(a,hit);continue;}
                    Stick(a,null,hit.Point+direction*.034f);Impact(hit.Point,stone,stone?"steel":"wood");continue;
                }
                if(hit.Part==Region.Shield){
                    target.Block(2+speed*.30f,a.Owner.Position);target.Stats.Blocked++;
                    Stick(a,target.Model.Shield,hit.Point+direction*.037f);Impact(hit.Point,true,"shield");
                    if(target.Shield<=0)ShowToast("Shield broken");
                    continue;
                }
                float incidence=Mathf.Clamp01(-Vector3.Dot(direction,hit.Normal));
                if(!DuelRules.Ranged(target.Side)&&a.Pierce<.5f&&DuelRules.Armor(target.Side,hit.Part)>.42f&&(incidence<.33f||speed<20)){
                    Bounce(a,hit);continue;
                }
                a.Owner.Stats.Landed++;
                Stick(a,null,hit.Point+direction*Mathf.Lerp(.044f,.12f,incidence));
                a.Embed(target.Model.ImpactBone(hit.Part,hit.Point));
                if(hit.Part==Region.Head)a.Owner.Stats.HeadHits++;
                if(hit.Part==Region.Arm)a.Owner.Stats.ArmHits++;
                if(hit.Part==Region.Leg)a.Owner.Stats.LegHits++;
                int damageBefore=a.Owner.Stats.Damage;
                Deal(a.Owner,target,DuelRules.ArrowDamage(speed,incidence,hit.Part,target.Side,a.Pierce),hit.Point,.34f);
                Feedback(a.Owner,hit.Part.ToString().ToUpperInvariant()+"   "+(a.Owner.Stats.Damage-damageBefore));
                if(Ended)break;
            }
        }
        private void Bounce(Projectile a,Hit hit)
        {
            a.Position=hit.Point+hit.Normal*.042f;
            a.Velocity=Vector3.Reflect(a.Velocity,hit.Normal)*.29f;
            a.Rebounded=true;
            a.Visual.SetPositionAndRotation(a.Position,Quaternion.LookRotation(a.Velocity));
            Impact(hit.Point,true,"steel");
        }
        private void Stick(Projectile a,Transform host,Vector3 p)
        {
            a.Stuck=true;a.Position=p;
            a.Visual.SetPositionAndRotation(p,Quaternion.LookRotation(a.Velocity));
            a.Trail.emitting=false;
            if(host)a.Visual.SetParent(host,true);
        }
        private void HitBard(Fighter attacker,Vector3 point,float damage)
        {
            var bard=Arena.Bard;
            int dealt=bard.Hurt(Mathf.RoundToInt(damage*Rules.damage*DuelRules.Variance()),visualClock,Audio.SongTime);
            if(dealt==0)return;
            numbers.Add((point,dealt,Time.unscaledTime+.64f));
            Feedback(attacker,bard.Dead?"BARD FALLEN":$"BARD   {bard.Health} / {CourtBard.MaxHealth} HP");
            Impact(point,false,bard.Dead?"fall":"wood");
            if(bard.Dead)Audio.BardPlaying=false;
            if(attacker==Controlled)ShowToast(bard.Dead?"The bard has fallen":$"Bard   {bard.Health} / {CourtBard.MaxHealth} HP",1.4f);
        }
        private void Deal(Fighter attacker,Fighter target,float baseDamage,Vector3 p,float force,Technique? technique=null)
        {
            bool previouslyBraced=target.Braced;
            // Every landed blow rolls within ten percent either side of its listed damage.
            int dealt=target.Hurt(baseDamage*Rules.damage*DuelRules.Variance(),attacker.Position,force,Training&&Rules.friendly);
            if(!previouslyBraced&&target.Braced)Feedback(target,"BRACED");
            attacker.Stats.Damage+=dealt;
            Feedback(attacker,"HIT   "+dealt);
            numbers.Add((p,dealt,Time.unscaledTime+.64f));
            bool metal=target.Side!=Side.Elmin&&!DuelRules.Ranged(target.Side);
            if(technique is Technique move)BladeImpact(attacker.Side,move,p,metal);
            else Impact(p,metal,metal?"steel":"wood");
            if(target.Side==Role)Flash=1;
            if(target.Dead) End(attacker.Side);
        }
        private void Impact(Vector3 position,bool metallic,string audio)
        {
            Audio.SurfaceImpact(audio,position);
            ImpactFeedback(position,metallic);
        }
        private void BladeImpact(Side attacker,Technique move,Vector3 position,bool metallic)
        {
            Audio.MeleeImpact(attacker,move,metallic,position);
            ImpactFeedback(position,metallic);
        }
        private void ImpactFeedback(Vector3 position,bool metallic)
        {
            Fx(position,metallic,metallic?24:13);
            View.Impact(metallic?.15f:.094f);LastImpact=position;LastImpactUntil=Clock+.55f;
        }
        private void End(Side? winner)
        {
            if(Ended)return;
            Winner=winner;Ended=true;State=ScreenState.Finish;finishWall=0;
            if(!Training){
                if(winner==Left.Side)LeftScore++;
                if(winner==Right.Side)RightScore++;
            }
            Run?.Resolve(winner==Role,Clock,Controlled);
            if(!Training&&!automated){
                if(Run!=null&&Run.Score>PersonalBest)PlayerPrefs.SetInt("KVA-gauntlet-"+Role,Run.Score);
                PlayerPrefs.SetInt("KVA-finished",HistoryCount+1);
                if(winner.HasValue){
                    string key="KVA-wins"+winner.Value;
                    PlayerPrefs.SetInt(key,PlayerPrefs.GetInt(key,0)+1);
                }
                PlayerPrefs.Save();
            }
            ShowCall(winner.HasValue?winner+" wins":"Draw",1.45f);
            Audio.Play(DuelAudio.ResultCue(Role,winner));FreeCursor();ClearQueue();Time.timeScale=.30f;
        }
        private void CreateEffects()
        {
            effects=DuelMeshes.Group("Combat debris",matchRoot).gameObject.AddComponent<ParticleSystem>();
            effects.Stop();
            var main=effects.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;main.startLifetime=.51f;main.startSpeed=0;main.startSize=.036f;
            main.gravityModifier=.61f;main.maxParticles=620;
            var emission=effects.emission;emission.enabled=false;
            var renderer=effects.GetComponent<ParticleSystemRenderer>();
            var mat=DuelFx.Material??Resources.Load<Material>("DuelParticles");
            if(mat)renderer.sharedMaterial=mat;
            renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=2.4f;
            var fade=effects.colorOverLifetime;fade.enabled=true;
            var fadeGradient=new Gradient();
            fadeGradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.92f,.32f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(fadeGradient);
            var shrink=effects.sizeOverLifetime;shrink.enabled=true;
            shrink.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0,1),new Keyframe(.35f,.85f),new Keyframe(1,.18f)));
            effects.Play();
        }
        public void Fx(Vector3 world,bool sparks,int count)
        {
            if(!effects)return;
            for(int i=0;i<Mathf.RoundToInt(count*Rules.particles);i++){
                float life=sparks?UnityEngine.Random.Range(.22f,.64f):UnityEngine.Random.Range(.36f,.82f);
                float size=sparks?UnityEngine.Random.Range(.030f,.068f):UnityEngine.Random.Range(.055f,.115f);
                Vector3 velocity=sparks
                    ?UnityEngine.Random.onUnitSphere*UnityEngine.Random.Range(2.1f,5.3f)+Vector3.up*UnityEngine.Random.Range(.35f,1.55f)
                    :UnityEngine.Random.insideUnitSphere*1.15f+Vector3.up*UnityEngine.Random.Range(.22f,.92f);
                Color tint=sparks
                    ?new Color(1f,UnityEngine.Random.Range(.58f,.80f),UnityEngine.Random.Range(.16f,.36f),.95f)
                    :new Color(.72f,.63f,.48f,.52f);
                var emit=new ParticleSystem.EmitParams{position=world+UnityEngine.Random.insideUnitSphere*.035f,velocity=velocity,
                    startLifetime=life,startSize=size,startColor=tint};
                effects.Emit(emit,1);
            }
        }
        private void LateUpdate()
        {
            if(State==ScreenState.Menu||State==ScreenState.Settings&&SettingsFromMenu){
                armory?.Tick(StudyTime??Time.unscaledTime,StudyTime.HasValue);
                return;
            }
            if(Arena==null||!matchRoot||!matchRoot.gameObject.activeSelf)return;
            if(State is ScreenState.Match or ScreenState.Finish or ScreenState.Replay){
                Vector3 fly=Vector3.zero;
                if(View.Mode==ViewMode.Free&&State==ScreenState.Match){
                    fly=MoveVector(View.Yaw,View.Pitch)+(Held(Button.Rise)?Vector3.up:Vector3.zero)-(Held(Button.Descend)?Vector3.up:Vector3.zero);
                    fly=Vector3.ClampMagnitude(fly,1)*(Held(Button.Sprint)?2.2f:1);
                }
                bool first=View.Mode==ViewMode.FirstPerson&&!Ended;
                if(!Replaying) {
                    Left.Model.Pose(Left,first&&Role==Left.Side,visualClock);
                    Right.Model.Pose(Right,first&&Role==Right.Side,visualClock);
                    foreach(var shot in projectiles)shot.Follow();
                    if(visualClock>=lastCapture+.042f||tape.Count==0)Capture();
                }
                Arena.Tick(Replaying?playhead:visualClock);
                View.Step(Mathf.Min(.075f,Time.unscaledDeltaTime),fly);
            }
            numbers.RemoveAll(x=>x.expires<Time.unscaledTime);
        }

        private void Capture()
        {
            lastCapture=visualClock;
            tape.Add(new DuelSnapshot(visualClock,Clock,Left,Right,projectiles));
            while(tape.Count>2&&tape[1].At<visualClock-10.04f)tape.RemoveAt(0);
        }
        public void Replay()
        {
            if(!ReplayAvailable)return;
            State=ScreenState.Replay;replayFrame=0;playhead=tapeOrigin=tape[0].At;
            Left.Body.isKinematic=true;Right.Body.isKinematic=true;
            View.Cinema();FreeCursor();Time.timeScale=0;
        }
        private void UpdateReplay(float dt)
        {
            playhead+=dt;
            while(replayFrame+1<tape.Count&&tape[replayFrame+1].At<=playhead)replayFrame++;
            if(replayFrame+1>=tape.Count){StopReplay();return;}
            var a=tape[replayFrame];var b=tape[replayFrame+1];
            a.Apply(b,Mathf.InverseLerp(a.At,b.At,playhead),Left,Right,projectiles,playhead);
        }
        private void StopReplay()
        {
            var end=tape[^1];end.Apply(end,1,Left,Right,projectiles,end.At);
            State=ScreenState.Results;
            View.Step(.04f,Vector3.zero);
        }
    }
}
