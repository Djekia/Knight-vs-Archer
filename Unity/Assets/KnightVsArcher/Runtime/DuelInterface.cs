using System;
using System.Collections.Generic;
using UnityEngine;
using static KnightVsArcher.DuelMeshes;

namespace KnightVsArcher
{
    public sealed class DuelInterface
    {
        private readonly DuelGame game;
        private DuelSettings S=>game.Settings;
        private readonly Texture2D shade,vignette,menuVignette,topFade,bottomFade;
        private readonly Texture2D goldBase,goldOver,darkBase,darkOver,cardSel,cardHover,tabActive,panelGrad,hudPlate,diamond;
        private GUIStyle sliderValue,title,display,body,muted,button,solid,center,bigCenter,small,tags,hudName,choice,hudText,hudTitle;
        private GUIStyle buttonText,buttonPrimary,buttonHot,tabOn,tabOff,tabHot,overline,subtitle,vs;
        private Font serif,normal;
        private float height,width,scale;
        private int tab;
        public bool Guide {get;set;}
        private Vector2 scroll;
        private Button? capture;
        public bool BindingActive=>capture.HasValue;
        private readonly Color ink=Hex(0xf3e9d6),goldText=Hex(0xe3c48c),subtle=Hex(0xd6cbb6),rule=new(.73f,.60f,.36f,.32f),brass=new(.80f,.66f,.42f);
        private readonly Color panel=new(.055f,.070f,.070f,.985f),overlay=new(.018f,.027f,.028f,.88f);
        internal readonly struct Setting
        {
            public readonly string Label,Value;
            public readonly Action Move;
            public readonly Action<float> Set;
            public readonly float Current,Min,Max,Step;
            public Setting(string label,string value,Action move):this()
            {Label=label;Value=value;Move=move;}
            public Setting(string label,string value,float current,float min,float max,float step,Action<float> set):this()
            {Label=label;Value=value;Current=current;Min=min;Max=max;Step=step;Set=set;}

            public float FromPosition(float fraction)
            {
                float raw=Mathf.Lerp(Min,Max,fraction);
                return Mathf.Clamp(Min+Mathf.Round((raw-Min)/Step)*Step,Min,Max);
            }
            public float Nudge(int direction)=>Mathf.Clamp(Current+direction*Step,Min,Max);
        }

        private int activeSlider;
        public void ReleaseSlider()
        {
            if(activeSlider!=0&&GUIUtility.hotControl==activeSlider)GUIUtility.hotControl=0;
            activeSlider=0;
        }
        private void Slider(Rect area,Setting data,int index,bool inside)
        {
            int id=GUIUtility.GetControlID(0x4b5600+tab*100+index,FocusType.Keyboard,area);
            bool over=inside&&area.Contains(Event.current.mousePosition);
            float left=area.x+10,right=area.xMax-10,y=area.center.y;
            if(GUI.enabled){
                int hot=GUIUtility.hotControl,focus=GUIUtility.keyboardControl;
                var e=Event.current;
                var input=new SliderEvent(e.type,Mathf.InverseLerp(left,right,e.mousePosition.x),over,e.delta,e.button,e.keyCode);
                if(SliderInput(data,id,input,ref hot,ref focus))e.Use();
                if(hot!=GUIUtility.hotControl)activeSlider=GUIUtility.hotControl=hot;
                if(focus!=GUIUtility.keyboardControl)GUIUtility.keyboardControl=focus;
            }
            if(Event.current.type!=EventType.Repaint)return;
            float fraction=Mathf.InverseLerp(data.Min,data.Max,data.Current);
            float thumb=Mathf.Lerp(left,right,fraction);
            bool selected=over||GUIUtility.hotControl==id||GUIUtility.keyboardControl==id;
            Color accent=selected?Hex(0xffdd96):goldText;
            Fill(new Rect(left,y-2,right-left,4),Hex(0x2c2720));
            Fill(new Rect(left,y-2,right-left,1),new Color(0,0,0,.45f));
            if(thumb-left>1){
                Fill(new Rect(left,y-2,thumb-left,4),selected?Hex(0xd8ae6c):Hex(0xa98753));
                Fill(new Rect(left,y-2,thumb-left,1),new Color(1,.95f,.82f,.28f));
            }
            int steps=Mathf.RoundToInt((data.Max-data.Min)/data.Step);
            if(steps<=10)for(int i=0;i<=steps;i++){
                var tick=new Rect(Mathf.Lerp(left,right,(float)i/steps)-1,y-5,2,10);
                Fill(tick,new Color(0,0,0,.40f));
                Fill(new Rect(tick.x,tick.y,1,10),selected?subtle:new Color(.78f,.72f,.60f,.72f));
            }
            Fill(new Rect(thumb-7,y-11,14,22),new Color(0,0,0,.45f));
            Fill(new Rect(thumb-6,y-10,12,20),Hex(0x231a11));
            Fill(new Rect(thumb-5,y-9,10,18),accent);
            Fill(new Rect(thumb-5,y-9,10,1),new Color(1,.98f,.88f,.55f));
            Fill(new Rect(thumb-1,y-5,2,10),Hex(0x76502d));
        }

        internal readonly struct SliderEvent
        {
            internal readonly EventType Type;
            internal readonly float Position;
            internal readonly bool Over;
            internal readonly Vector2 Delta;
            internal readonly int Button;
            internal readonly KeyCode Key;
            internal SliderEvent(EventType type,float position,bool over,Vector2 delta,int button=0,KeyCode key=KeyCode.None)
            {Type=type;Position=position;Over=over;Delta=delta;Button=button;Key=key;}
        }

        internal bool SliderInput(Setting data,int id,SliderEvent e,ref int hot,ref int focus)
        {
            float next=data.Current;
            switch(e.Type){
                case EventType.MouseDown when hot==0&&e.Over&&e.Button==0:
                    hot=focus=id;
                    next=data.FromPosition(e.Position);
                    break;
                case EventType.MouseDrag when hot==id:
                    next=data.FromPosition(e.Position);
                    break;
                case EventType.MouseUp when hot==id&&e.Button==0:
                    hot=0;return true;
                case EventType.ScrollWheel when e.Over&&hot==0:
                    float delta=Mathf.Abs(e.Delta.x)>Mathf.Abs(e.Delta.y)?e.Delta.x:-e.Delta.y;
                    if(delta==0)return false;
                    next=data.Nudge(delta>0?1:-1);
                    focus=id;break;
                case EventType.KeyDown when focus==id:
                    if(e.Key==KeyCode.LeftArrow)next=data.Nudge(-1);
                    else if(e.Key==KeyCode.RightArrow)next=data.Nudge(1);
                    else if(e.Key==KeyCode.Home)next=data.Min;
                    else if(e.Key==KeyCode.End)next=data.Max;
                    else return false;
                    break;
                default:return false;
            }
            if(!Mathf.Approximately(data.Current,next)){
                data.Set(next);
                game.SettingsChanged();
            }
            return true;
        }
        public DuelInterface(DuelGame game)
        {
            this.game=game;
            shade=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            vignette=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int x=0;x<256;x++){
                float u=x/255f;
                Color c=Color.Lerp(new Color(.046f,.058f,.060f),new Color(.020f,.030f,.034f),u);
                c.a=.992f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.70f,u)));
                shade.SetPixel(x,0,c);
            }
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float r=Vector2.Distance(new Vector2(x/63f,y/63f),Vector2.one*.5f);
                vignette.SetPixel(x,y,new Color(.51f,.12f,.077f,Mathf.SmoothStep(0,1,Mathf.Clamp01((r-.28f)*2.2f))*.52f));
            }
            shade.Apply();vignette.Apply();
            menuVignette=new Texture2D(96,96,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float r=Vector2.Distance(new Vector2((x+.5f)/96f*2-1,(y+.5f)/96f*2-1),Vector2.zero)/1.4142f;
                menuVignette.SetPixel(x,y,new Color(.008f,.012f,.014f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,1f,r))*.60f));
            }
            menuVignette.Apply();
            topFade=Gradient(new Color(0,0,0,.42f),new Color(0,0,0,0));
            bottomFade=Gradient(new Color(0,0,0,0),new Color(0,0,0,.62f));
            goldBase=Gradient(new Color(.93f,.80f,.55f,1),new Color(.70f,.53f,.30f,1));
            goldOver=Gradient(new Color(1f,.89f,.66f,1),new Color(.82f,.65f,.38f,1));
            darkBase=Gradient(new Color(.108f,.128f,.122f,.94f),new Color(.058f,.074f,.072f,.94f));
            darkOver=Gradient(new Color(.20f,.205f,.155f,.98f),new Color(.115f,.125f,.10f,.98f));
            cardSel=Gradient(new Color(.46f,.15f,.12f,.94f),new Color(.23f,.062f,.054f,.94f));
            cardHover=Gradient(new Color(.24f,.225f,.17f,.86f),new Color(.12f,.128f,.112f,.86f));
            tabActive=Gradient(new Color(.33f,.27f,.18f,.60f),new Color(.16f,.15f,.12f,0f));
            panelGrad=Gradient(new Color(.086f,.102f,.100f,.988f),new Color(.042f,.055f,.056f,.988f));
            hudPlate=Gradient(new Color(.072f,.086f,.086f,.90f),new Color(.028f,.038f,.040f,.86f));
            diamond=DiamondTexture();
        }
        private static Texture2D Gradient(Color top,Color bottom)
        {
            var t=new Texture2D(1,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int y=0;y<64;y++)t.SetPixel(0,y,Color.Lerp(bottom,top,y/63f));
            t.Apply();return t;
        }
        private static Texture2D DiamondTexture()
        {
            const int n=32;
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=Mathf.Abs((x+.5f)/n*2-1),v=Mathf.Abs((y+.5f)/n*2-1);
                float a=Mathf.Clamp01((1f-u-v)*n*.5f+.5f);
                t.SetPixel(x,y,new Color(1,1,1,a));
            }
            t.Apply();return t;
        }
        internal bool ConfirmingReset {get;private set;}
        internal void CancelReset()=>ConfirmingReset=false;
        public void ResetSettingsScroll(){scroll=Vector2.zero;capture=null;ConfirmingReset=false;}
        private void Setup()
        {
            if(body!=null)return;
            serif=Font.CreateDynamicFontFromOSFont(new[]{"Palatino Linotype","Book Antiqua","Georgia","Times New Roman"},40);
            normal=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI","Arial"},18);
            title=Label(serif,68,ink,FontStyle.Normal);
            vs=Label(serif,24,goldText,FontStyle.Italic);
            choice=Label(serif,22,Hex(0xffe3ad),FontStyle.Bold);
            display=Label(serif,38,ink,FontStyle.Bold);
            body=Label(normal,16,ink);
            muted=Label(normal,14,subtle);
            sliderValue=Label(normal,14,goldText,FontStyle.Bold);
            small=Label(normal,12,Hex(0xded5c0));
            tags=Label(normal,11,goldText,FontStyle.Bold);
            overline=Label(normal,11,Hex(0xb99b6d),FontStyle.Bold);
            subtitle=Label(normal,14,Hex(0xa9b0a4));
            center=Label(normal,16,ink);center.alignment=TextAnchor.MiddleCenter;
            bigCenter=Label(serif,54,goldText,FontStyle.Bold);bigCenter.alignment=TextAnchor.MiddleCenter;
            hudText=Label(normal,11,Hex(0xe9e1d0));
            hudTitle=Label(serif,17,ink,FontStyle.Bold);
            hudName=Label(serif,21,ink,FontStyle.Bold);
            buttonText=Label(normal,15,ink);buttonText.alignment=TextAnchor.MiddleCenter;
            buttonHot=Label(normal,15,Hex(0xfff0d2));buttonHot.alignment=TextAnchor.MiddleCenter;
            buttonPrimary=Label(normal,17,Hex(0x241a0f),FontStyle.Bold);buttonPrimary.alignment=TextAnchor.MiddleCenter;
            tabOn=Label(normal,14,ink,FontStyle.Bold);tabOn.alignment=TextAnchor.MiddleCenter;
            tabOff=Label(normal,14,Hex(0xb8b4a4));tabOff.alignment=TextAnchor.MiddleCenter;
            tabHot=Label(normal,14,Hex(0xf2e7d2));tabHot.alignment=TextAnchor.MiddleCenter;
            button=ButtonStyle(darkBase,darkOver,ink,FontStyle.Normal);
            solid=ButtonStyle(goldBase,goldOver,Hex(0x281e12),FontStyle.Bold);
        }
        private static GUIStyle Label(Font font,int size,Color color,FontStyle style=FontStyle.Normal)
        {
            return new GUIStyle(GUI.skin.label){font=font,fontSize=size,fontStyle=style,alignment=TextAnchor.MiddleLeft,
                normal={textColor=color},padding=new RectOffset(0,0,0,0),wordWrap=false,clipping=TextClipping.Clip};
        }
        private GUIStyle ButtonStyle(Texture2D bg,Texture2D over,Color text,FontStyle weight)
        {
            var skin=new GUIStyle(GUI.skin.button){font=normal,fontSize=16,fontStyle=weight,alignment=TextAnchor.MiddleCenter,
                border=new RectOffset(0,0,0,0),normal={background=bg,textColor=text},hover={background=over,textColor=text},
                focused={background=over,textColor=text},active={background=over,textColor=text}};
            return skin;
        }
        private static Texture2D Pixel(Color c)
        {
            var texture=new Texture2D(1,1,TextureFormat.ARGB32,false);texture.SetPixel(0,0,c);texture.Apply();return texture;
        }
        private static void Fill(Rect rect,Color color)
        {
            Color old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        private static void Plate(Rect rect,Texture2D texture)
        {
            Color old=GUI.color;GUI.color=Color.white;GUI.DrawTexture(rect,texture,ScaleMode.StretchToFill,true);GUI.color=old;
        }
        private void Gem(Rect rect,Color color)
        {
            Color old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,diamond,ScaleMode.StretchToFill,true);GUI.color=old;
        }
        private void Edge(Rect rect,Color color)
        {
            Fill(new Rect(rect.x,rect.y,rect.width,1),color);Fill(new Rect(rect.x,rect.yMax-1,rect.width,1),color);
            Fill(new Rect(rect.x,rect.y,1,rect.height),color);Fill(new Rect(rect.xMax-1,rect.y,1,rect.height),color);
        }
        private void Inset(Rect rect,float inset,Color color)=>Edge(new Rect(rect.x+inset,rect.y+inset,rect.width-inset*2,rect.height-inset*2),color);
        private bool Press(Rect r,string text,bool primary=false)
        {
            bool over=GUI.enabled&&r.Contains(Event.current.mousePosition);
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(primary){
                Plate(r,over?goldOver:goldBase);
                Fill(new Rect(r.x+1,r.y+1,r.width-2,1),new Color(1,.97f,.84f,.60f));
                Fill(new Rect(r.x+1,r.yMax-3,r.width-2,2),new Color(.33f,.21f,.08f,.45f));
                Edge(r,over?new Color(1,.94f,.74f,.95f):new Color(1,.86f,.60f,.58f));
                Text(r,text,buttonPrimary);
            }else{
                Plate(r,over?darkOver:darkBase);
                Fill(new Rect(r.x+1,r.y+1,r.width-2,1),new Color(1,.92f,.74f,over?.20f:.08f));
                Edge(r,over?new Color(.94f,.79f,.52f,.72f):rule);
                Text(r,text,over?buttonHot:buttonText);
            }
            return hit;
        }
        private bool Tab(Rect r,string label,bool active)
        {
            bool over=GUI.enabled&&r.Contains(Event.current.mousePosition);
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(active){
                Plate(r,tabActive);
                Fill(new Rect(r.x+8,r.yMax-2,r.width-16,2),goldText);
                Fill(new Rect(r.x+8,r.yMax-3,r.width-16,1),new Color(1,.92f,.70f,.28f));
            }else if(over){
                Fill(r,new Color(.82f,.68f,.46f,.08f));
                Fill(new Rect(r.x+22,r.yMax-1,r.width-44,1),new Color(.86f,.72f,.48f,.45f));
            }
            Text(r,label,active?tabOn:over?tabHot:tabOff);
            return hit;
        }
        private static void Text(Rect r,string text,GUIStyle st)=>GUI.Label(r,text,st);
        private void Shadow(Rect r,string text,GUIStyle st,float dx=1.5f,float dy=2f)
        {
            Color old=st.normal.textColor;
            st.normal.textColor=new Color(0,0,0,.58f);
            Text(new Rect(r.x+dx,r.y+dy,r.width,r.height),text,st);
            st.normal.textColor=old;
            Text(r,text,st);
        }
        private void CenterTitle(float y,string text,int font=42)
        {
            int old=bigCenter.fontSize;bigCenter.fontSize=font;
            Shadow(new Rect(0,y,width,80),text,bigCenter,2,3);
            bigCenter.fontSize=old;
        }
        private void CenterAt(Rect r,string text,GUIStyle source)
        {
            var old=source.alignment;source.alignment=TextAnchor.MiddleCenter;Text(r,text,source);source.alignment=old;
        }
        private void RightAt(Rect r,string text,GUIStyle source)
        {
            var old=source.alignment;source.alignment=TextAnchor.MiddleRight;Text(r,text,source);source.alignment=old;
        }
        private void Ornament(float center,float y,float half)
        {
            Fill(new Rect(center-half,y,half-9,1),new Color(.73f,.60f,.36f,.50f));
            Fill(new Rect(center+9,y,half-9,1),new Color(.73f,.60f,.36f,.50f));
            Gem(new Rect(center-4,y-4,8,8),goldText);
        }

        public void Draw()
        {
            Setup();
            scale=Mathf.Min(Screen.width/1280f,Screen.height/780f);
            if(scale<=0)return;
            width=Screen.width/scale;height=Screen.height/scale;
            var matrix=GUI.matrix;GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
            GUI.depth=0;
            var state=game.State;
            bool enabled=GUI.enabled;if(Guide)GUI.enabled=false;
            if(state==DuelGame.ScreenState.Menu||state==DuelGame.ScreenState.Settings&&game.SettingsFromMenu)Menu(state==DuelGame.ScreenState.Menu);
            else if(game.Left!=null){
                if(game.ScaledFrame)GUI.DrawTexture(new Rect(0,0,width,height),game.ScaledFrame,ScaleMode.StretchToFill,false);
                Hud();
            }
            if(state==DuelGame.ScreenState.Pause)PausePanel();
            if(state==DuelGame.ScreenState.Results)Results();
            if(state==DuelGame.ScreenState.Settings)Settings();
            GUI.enabled=enabled;
            if(Guide)FieldGuide();
            GUI.matrix=matrix;
        }

        private static string NameOf(Side side)=>side==Side.Lion?"Lion Knight":side.ToString();
        private void VersionStamp()
        {
            string text="Knight vs Archer   ·   v"+Application.version;
            var r=new Rect(width-372,height-38,346,24);
            var old=small.alignment;small.alignment=TextAnchor.MiddleRight;
            Shadow(r,text,small,1,1.5f);
            small.alignment=old;
        }
        private void Menu(bool interactive)
        {
            bool enabled=GUI.enabled;
            GUI.enabled=interactive;
            GUI.DrawTexture(new Rect(0,0,width,height),shade);
            Plate(new Rect(0,0,width,height),menuVignette);
            Plate(new Rect(0,0,width,66),topFade);
            Plate(new Rect(0,height-78,width,78),bottomFade);
            float x=width*.058f,y=(height-724)*.5f,w=520;
            // Masthead: oxblood bar, overline, stacked title.
            Fill(new Rect(x-27,y+34,3,112),Hex(0x9a3b31));
            Fill(new Rect(x-27,y+34,3,20),goldText);
            Fill(new Rect(x-12,y+12,18,1),goldText);
            Text(new Rect(x+14,y+4,360,20),"A  D U E L  O F  S T E E L  A N D  N E R V E",overline);
            Shadow(new Rect(x,y+18,w,84),"Knight",title);
            Text(new Rect(x+4,y+92,58,32),"vs.",vs);
            Shadow(new Rect(x+60,y+76,w-60,84),"Archer",title);
            Fill(new Rect(x,y+166,w,1),rule);
            Gem(new Rect(x+w-5,y+161,10,10),goldText);
            // Roster.
            Text(new Rect(x,y+178,w,20),"C H O O S E   Y O U R   F I G H T E R",tags);
            Fill(new Rect(x+214,y+188,w-214,1),new Color(.73f,.60f,.36f,.22f));
            Side player=S.role==Side.Spectator?Side.Knight:S.role;
            float top=y+204,step=48;
            FighterChoice(new Rect(x,top,256,46),Side.Knight,"Longsword and shield");
            FighterChoice(new Rect(x+264,top,256,46),Side.Axeman,"Axe and shield");
            FighterChoice(new Rect(x,top+step,256,46),Side.Archer,"Longbow and short sword");
            FighterChoice(new Rect(x+264,top+step,256,46),Side.Swordsman,"Falchion");
            FighterChoice(new Rect(x,top+step*2,256,46),Side.Mercenary,"Two-handed pollaxe");
            FighterChoice(new Rect(x+264,top+step*2,256,46),Side.Crossbowman,"Crossbow");
            FighterChoice(new Rect(x,top+step*3,256,46),Side.Elmin,"Bare fists");
            FighterChoice(new Rect(x+264,top+step*3,256,46),Side.Lion,"Falchion and shield");
            FighterChoice(new Rect(x,top+step*4,256,46),Side.Huscarl,"Mercenary · Falchion");
            // Field and rival.
            Text(new Rect(x+1,y+450,243,18),"B A T T L E G R O U N D",overline);
            Text(new Rect(x+265,y+450,255,18),"O P P O N E N T",overline);
            if(Press(new Rect(x,y+470,256,40),DuelRules.Venues[(int)S.venue]+"   ›"))
                S.venue=(Venue)(((int)S.venue+1)%DuelRules.Venues.Length);
            if(Press(new Rect(x+264,y+470,256,40),NameOf(DuelRules.GetRival(player,S.opponent))+"   ›")){
                Side rival=DuelRules.GetRival(player,S.opponent);
                do S.opponent=(OpponentChoice)(((int)S.opponent+1)%Enum.GetValues(typeof(OpponentChoice)).Length);
                while(DuelRules.GetRival(player,S.opponent)==rival);
            }
            // Actions.
            if(Press(new Rect(x,y+522,256,58),"Begin duel",true)){
                S.role=player;S.Save();game.StartDuel(player);
            }
            if(Press(new Rect(x+264,y+522,256,58),"Gauntlet   /   4 duels"))game.StartRun(player);
            if(Press(new Rect(x,y+590,256,42),"Training"))game.StartDuel(player,true);
            if(Press(new Rect(x+264,y+590,256,42),"Watch AI battle"))game.StartDuel(Side.Spectator);
            // Footer links.
            Fill(new Rect(x,y+650,w,1),rule);
            if(Link(new Rect(x,y+658,96,32),"Settings")){tab=0;game.MenuSettings();}
            if(Link(new Rect(x+108,y+658,104,32),"Controls")){tab=4;game.MenuSettings();}
            if(Link(new Rect(x+220,y+658,120,32),"Field guide"))Guide=true;
            if(Link(new Rect(x+w-46,y+658,46,32),"Quit"))Application.Quit();
            VersionStamp();
            GUI.enabled=enabled;
        }
        private bool Link(Rect r,string label)
        {
            bool over=GUI.enabled&&r.Contains(Event.current.mousePosition);
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            Text(r,label,over?body:muted);
            if(over)Fill(new Rect(r.x+2,r.yMax-5,Mathf.Min(r.width-4,64),1),goldText);
            return hit;
        }
        private void FighterChoice(Rect r,Side side,string gear)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(hit)S.role=side;
            bool selected=(S.role==Side.Spectator?Side.Knight:S.role)==side,over=r.Contains(Event.current.mousePosition);
            if(selected){
                Plate(r,cardSel);
                Edge(r,new Color(1,.82f,.52f,.34f));
                Fill(new Rect(r.x,r.y,3,r.height),goldText);
                Fill(new Rect(r.x+3,r.y,1,r.height),new Color(1,.94f,.78f,.25f));
            }else if(over){
                Plate(r,cardHover);
                Edge(r,new Color(.88f,.74f,.50f,.38f));
            }else{
                Fill(r,new Color(.07f,.09f,.09f,.46f));
                Fill(new Rect(r.x,r.yMax-1,r.width,1),new Color(.73f,.60f,.36f,.18f));
            }
            Gem(new Rect(r.x+20,r.center.y-5,10,10),selected?Hex(0xffd98e):over?Hex(0xd0b487):new Color(.73f,.60f,.36f,.66f));
            Text(new Rect(r.x+44,r.y+1,r.width-52,25),NameOf(side),selected?choice:hudName);
            Text(new Rect(r.x+45,r.y+24,r.width-52,20),gear,selected?body:muted);
        }
        private void Hud()
        {
            bool replay=game.Replaying;
            if(game.Flash>0){
                var last=GUI.color;GUI.color=new Color(1,1,1,game.Flash);GUI.DrawTexture(new Rect(0,0,width,height),vignette);GUI.color=last;
            }
            const float boxWidth=236;
            bool spectatorButton=game.State==DuelGame.ScreenState.Match&&game.Role==Side.Spectator&&game.View.Mode!=ViewMode.Free;
            UnitHud(new Rect(18,12,boxWidth,59),game.Left,FighterColor(game.Left.Side));
            UnitHud(new Rect(width-boxWidth-(spectatorButton?62:18),12,boxWidth,59),game.Right,FighterColor(game.Right.Side));
            var clockArea=new Rect(width*.5f-76,12,152,55);
            Plate(clockArea,hudPlate);
            Edge(clockArea,rule);
            Fill(new Rect(clockArea.x+18,clockArea.y,clockArea.width-36,2),new Color(.90f,.76f,.50f,.40f));
            string round=replay?"REPLAY":game.Run!=null?$"GAUNTLET   {game.Run.Stage+1} / 4":game.Training?"TRAINING":game.Rules.rounds>1?$"ROUND {game.RoundNumber}  /  {game.LeftScore}–{game.RightScore}":"DUEL";
            CenterAt(new Rect(clockArea.x,clockArea.y+5,clockArea.width,14),round,tags);
            CenterAt(new Rect(clockArea.x+7,clockArea.y+21,72,26),DuelRules.Clock(replay?game.ReplaySeconds:game.Training?game.Clock:game.Rules.seconds-game.Clock),hudTitle);
            CenterAt(new Rect(clockArea.x+80,clockArea.y+22,64,24),$"{game.Range:0.0} m",hudText);
            if(spectatorButton&&Press(new Rect(width-51,12,34,33),"Ⅱ"))game.Pause();
            var player=game.Controlled;
            bool bow=player?.Bow==true&&!game.Ended;
            if(bow&&game.State==DuelGame.ScreenState.Match)Crosshair(player);
            if(!replay&&game.State==DuelGame.ScreenState.Match){
                if(player!=null&&!bow)Compass(player,player==game.Left?game.Right:game.Left);
                string cue=Time.unscaledTime<game.ContactUntil?game.Contact:
                    player!=null&&player.LowEnergyUntil>Time.unscaledTime?"LOW STAMINA":null;
                if(cue!=null){
                    var banner=new Rect(width*.5f-86,height*.60f,172,30);
                    Plate(banner,hudPlate);Edge(banner,rule);CenterAt(banner,cue,tags);
                }
            }
            if(!replay&&player!=null&&player.Riposte>0&&!player.Bow&&!player.Dead){
                var prompt=new Rect(width*.5f-107,height*.68f,214,37);
                Plate(prompt,hudPlate);Edge(prompt,rule);
                CenterAt(prompt,Key(Button.Attack)+"   RIPOSTE",tags);
                Fill(new Rect(prompt.x+1,prompt.yMax-4,(prompt.width-2)*Mathf.Clamp01(player.Riposte/.8f),3),goldText);
            }
            foreach(var marker in game.DamageNumbers){
                Vector3 p=game.View.Camera.WorldToScreenPoint(marker.position);
                if(p.z<=0)continue;
                float rise=Mathf.Clamp01((marker.expires-Time.unscaledTime)/.64f);
                float px=game.ScaledFrame?p.x*width/game.ScaledFrame.width:p.x/scale;
                float py=game.ScaledFrame?p.y*height/game.ScaledFrame.height:p.y/scale;
                CenterAt(new Rect(px-30,height-py-34-(1-rise)*31,60,34),marker.amount.ToString(),hudName);
            }
            if(Time.unscaledTime<game.AnnounceUntil&&game.State!=DuelGame.ScreenState.Results)CenterTitle(height*.28f,game.Announcement.ToUpperInvariant(),55);
            if(Time.unscaledTime<game.ToastUntil)
                CenterAt(new Rect(0,height*.76f,width,34),game.Toast,body);
            var bar=new Rect(16,height-38,154,26);
            Fill(bar,new Color(.030f,.040f,.040f,.72f));
            bool crossbow=player?.Side==Side.Crossbowman;
            string weapon=replay?"Final exchange":player==null?ViewLabel(game.View.Mode):player.Side switch {
                Side.Elmin=>"Bare fists",Side.Lion=>"Falchion & shield",Side.Knight=>"Longsword & shield",Side.Mercenary=>"Pollaxe",Side.Axeman=>"Axe & shield",Side.Swordsman or Side.Huscarl=>"Falchion",
                _=>player.Bow?player.Nocking?(crossbow?"Spanning":"Nocking"):player.Drawing?$"Draw {Mathf.RoundToInt(player.Draw*100)}%":crossbow?"Crossbow":"Longbow":"Short sword",
            };
            CenterAt(bar,weapon,hudText);
            string instructions=replay?$"{Key(Button.Pause)}  End replay":game.Role==Side.Spectator?
                $"{Key(Button.Camera)}  Camera     {Key(Button.Slow)}  Slow motion     {Key(Button.Arrow)}  Arrow view     {Key(Button.Pause)}  Pause":
                player.Side==Side.Elmin?$"{Key(Button.Attack)}  Punch    {Key(Button.Guard)}  Guard    {Key(Button.Quick)}  Jab    {Key(Button.Thrust)}  Cross    {Key(Button.Heavy)}  Haymaker    {Key(Button.Bash)}  Shove":
                bow?$"{Key(Button.Attack)}  {(crossbow?"Span":"Draw")} / release    {Key(Button.Guard)}  Aim    {Key(Button.CancelDraw)}  Cancel    {Key(Button.Switch)}  Sword    {Key(Button.Jump)}  Jump    {Key(Button.Dodge)}  Dodge":
                $"{(game.View.Lock?"Mouse / arrows":"Arrow keys")}  Direction     {Key(Button.Attack)}  Cut     {Key(Button.Guard)}  Match guard     {Key(Button.Target)}  {(game.View.Lock?"Unlock":"Lock")}     "+
                (DuelRules.Ranged(game.Role)?$"{Key(Button.Switch)}  {(crossbow?"Crossbow":"Bow")}":$"{Key(Button.Bash)}  Bash");
            float hintWidth=Mathf.Min(width-366,hudText.CalcSize(new GUIContent(instructions)).x+24);
            var hints=new Rect((width-hintWidth)*.5f,height-38,hintWidth,26);
            Fill(hints,new Color(.022f,.030f,.034f,.62f));
            CenterAt(hints,instructions,hudText);
            string effect=game.Slow?$"Slow motion · {S.slow:0.00}×":ViewLabel(game.View.Mode);
            if(S.fps)effect+=$"  /  {Mathf.RoundToInt(game.FPS)} FPS";
            RightAt(new Rect(width-179,height-38,163,26),effect,hudText);
        }
        private void Compass(Fighter player,Fighter rival)
        {
            Line chosen=player.Attack is Technique move?DuelRules.Direction(move):game.SelectedLine;
            Line? danger=rival.Attack is Technique attack&&!rival.AttackSpent&&game.Range<3.6f?
                DuelRules.Direction(attack):null;
            Vector2 origin=new(width*.5f,height*.5f);
            for(int i=0;i<4;i++){
                Vector2 axis=i switch {0=>Vector2.left,1=>Vector2.up,2=>Vector2.right,_=>Vector2.down};
                // GUI coordinates increase downward.
                axis.y=-axis.y;
                bool selected=(int)chosen==i,incoming=danger==(Line)i;
                var point=origin+axis*37;
                bool vertical=axis.x==0;
                float w=vertical?21:5,h=vertical?5:21;
                var mark=new Rect(point.x-w/2,point.y-h/2,w,h);
                Fill(new Rect(mark.x-1,mark.y-1,w+2,h+2),overlay);
                Fill(mark,selected?player.Guard?Hex(0x71e8cb):Hex(0xffce68):new Color(.89f,.86f,.76f,.56f));
                if(incoming){
                    mark.position+=axis*10;
                    Fill(mark,Hex(0xff4935));
                }
            }
        }
        private string Key(Button id)=>S.Key(id) switch{
            KeyCode.Mouse0=>"LMB",KeyCode.Mouse1=>"RMB",KeyCode.Mouse2=>"MMB",KeyCode.LeftShift=>"Shift",KeyCode.LeftControl=>"Ctrl",KeyCode.Escape=>"Esc",
            var k=>k.ToString().Replace("Alpha",""),
        };
        private static string ViewLabel(ViewMode mode)=>mode switch{
            ViewMode.ThirdPerson=>"Third-person",ViewMode.FirstPerson=>"First-person",ViewMode.Free=>"Free camera",ViewMode.Arrow=>"Arrow camera",_=>"Cinematic",
        };
        private static Color FighterColor(Side side)=>side switch {
            Side.Huscarl=>Hex(0x98a16d),Side.Lion=>Hex(0xcda45b),Side.Knight=>Hex(0xa94e40),Side.Axeman=>Hex(0x4d6a9a),Side.Mercenary=>Hex(0xbb975a),Side.Swordsman=>Hex(0xb8893a),
            Side.Elmin=>Hex(0x387874),Side.Crossbowman=>Hex(0x8a8172),_=>Hex(0x859359),
        };
        private void UnitHud(Rect r,Fighter f,Color hp)
        {
            Plate(r,hudPlate);Edge(r,rule);
            Fill(new Rect(r.x,r.y,3,r.height),new Color(hp.r,hp.g,hp.b,.95f));
            Fill(new Rect(r.x+3,r.y,1,r.height),new Color(1,1,1,.10f));
            Text(new Rect(r.x+12,r.y+2,130,22),NameOf(f.Side),hudTitle);
            RightAt(new Rect(r.x+134,r.y+4,90,20),$"{Mathf.CeilToInt(f.Health)} / {f.MaxHealth:0}",hudText);
            Meter(new Rect(r.x+12,r.y+24,r.width-24,7),f.Health/f.MaxHealth,hp);
            Meter(new Rect(r.x+12,r.y+34,r.width-24,4),f.Energy/f.MaxEnergy,Hex(0xc5a568));
            string resource=f.Side switch {
                Side.Knight or Side.Lion or Side.Axeman=>f.Shield>0?$"Shield  {Mathf.CeilToInt(f.Shield)}":"Shield broken",
                Side.Elmin=>f.Momentum==2?"Finisher ready":$"Momentum  {f.Momentum}/2",Side.Mercenary=>"Pollaxe",Side.Swordsman or Side.Huscarl=>"Falchion",Side.Crossbowman=>$"{f.Ammo} bolts",_=>$"{f.Ammo} arrows",
            };
            Text(new Rect(r.x+12,r.y+40,94,16),resource,hudText);
            string state=f.Dead?"Fallen":f.Exhausted?"Exhausted":f.Stagger>0?"Staggered":f.Riposte>0?"Riposte ready":f.Attack is Technique strike?DuelRules.Move(f.Side,strike).Name:f.Drawing?(f.Side==Side.Crossbowman?"Spanning":"Drawing"):f.Guard?"Guarding":game.Role==f.Side?$"{Mathf.CeilToInt(f.Energy)} stamina":f.TacticalState;
            RightAt(new Rect(r.x+104,r.y+40,r.width-116,16),state,hudText);
        }
        private static void Meter(Rect r,float amount,Color bar)
        {
            float fill=Mathf.Clamp01(amount)*r.width;
            Fill(new Rect(r.x-1,r.y-1,r.width+2,r.height+2),new Color(0,0,0,.42f));
            Fill(r,new Color(.17f,.17f,.145f,1));
            Fill(new Rect(r.x,r.y,fill,r.height),bar);
            Fill(new Rect(r.x,r.y,fill,1),new Color(1,1,1,.26f));
            Fill(new Rect(r.x,r.y+r.height-1,fill,1),new Color(0,0,0,.24f));
        }
        private void Crosshair(Fighter player)
        {
            float draw=player.Draw;
            if(player.Drawing){
                var charge=new Rect(width*.5f-30,height*.5f+22,60,4);
                Meter(charge,player.Nocking?player.Nock*.12f:.12f+draw*.88f,draw>=.999f?Hex(0x86dbb2):goldText);
            }
            float r=Mathf.Lerp(14,8,draw),x=width*.5f,y=height*.5f;
            Color c=new(.96f,.88f,.72f,Mathf.Lerp(.55f,.96f,draw));
            Fill(new Rect(x-r,y,8,1),c);Fill(new Rect(x+r-8,y,8,1),c);
            Fill(new Rect(x,y-r,1,8),c);Fill(new Rect(x,y+r-8,1,8),c);
            Fill(new Rect(x-1,y-1,2,2),c);
        }
        private Rect Modal(float w,float h)
        {
            Fill(new Rect(0,0,width,height),overlay);
            Plate(new Rect(0,0,width,height),menuVignette);
            Rect box=new((width-w)*.5f,(height-h)*.5f,w,h);
            Fill(new Rect(box.x+8,box.y+10,w,h),new Color(0,0,0,.45f));
            Plate(box,panelGrad);
            Edge(box,new Color(.82f,.68f,.44f,.62f));
            Inset(box,5,new Color(.82f,.68f,.44f,.15f));
            Fill(new Rect(box.x+w*.5f-54,box.y+1,108,2),new Color(.96f,.80f,.52f,.55f));
            Gem(new Rect(box.x+w*.5f-5,box.y-5,10,10),goldText);
            return box;
        }
        // The release line follows Player Settings instead of a typed label.
        private static readonly string release=MajorMinor(Application.version);
        private static string MajorMinor(string version)
        {
            var parts=version.Split('.');
            return parts.Length>1?parts[0]+"."+parts[1]:version;
        }
        private void FieldGuide()
        {
            Rect p=Modal(854,646);
            float x=p.x+42,y=p.y+34,w=p.width-84;
            Shadow(new Rect(x,y,w,52),"Field guide",display);
            RightAt(new Rect(x,y,w,52),"THE FOUR LISTS    /    v"+release,tags);
            Fill(new Rect(x,y+62,w,1),rule);
            void Entry(float top,string heading,string first,string second){
                Fill(new Rect(x,y+top+2,2,18),goldText);
                Text(new Rect(x+12,y+top,w-12,26),heading,tags);
                Text(new Rect(x+12,y+top+26,w-12,23),first,body);
                Text(new Rect(x+12,y+top+51,w-12,23),second,muted);
            }
            Entry(79,"FOOTWORK",
                $"Hold {Key(Button.Walk)} to walk, {Key(Button.Sprint)} to sprint. Use {Key(Button.Target)} to lock onto your rival in melee.",
                $"Tap {Key(Button.Dodge)} to dodge, or combine it with sprint to roll. Gold-marked chests restore up to 28 stamina.");
            Entry(170,"DIRECTION AND TIMING",
                $"Flick while locked or use direction keys. {Key(Button.Attack)} strikes; the weapon leans toward the coming cut.",
                $"Match red with gold and hold {Key(Button.Guard)} to guard. {Key(Button.CancelDraw)} feints; guard just before contact to counter.");
            if(S.role==Side.Elmin)Entry(261,"ELMIN   /   MOMENTUM",
                $"Land a jab ({Key(Button.Quick)}) and a cross ({Key(Button.Thrust)}), then use down + attack or {Key(Button.Heavy)} for +12 damage and 10 stamina.",
                $"Taking a hit or waiting 1.85s breaks the chain. {Key(Button.Diagonal)} drains stamina. {Key(Button.Bash)} pushes back and pressures shields.");
            else Entry(261,"FIGHTERS",
                "The Knight and Axeman carry shields. The Mercenary braces through one light hit for 9 stamina.",
                $"As Archer or Crossbowman, hold {Key(Button.Attack)} to draw, release to shoot or press {Key(Button.CancelDraw)} to cancel. Switch with {Key(Button.Switch)}.");
            Entry(352,"GAUNTLET",
                "Win four duels in changing conditions. Your remaining health carries into the next arena.",
                "Rest to heal or train for more stamina. Defeat, a draw or leaving the run ends it.");
            Entry(443,"MUSIC",
                "Medieval Dream and Medieval Story by Frank Schröter",
                "CC BY 4.0    /    Sources and license in Music Credits.txt beside the game.");
            if(Press(new Rect(x+w-164,y+535,164,43),"Back",true))Guide=false;
        }
        private void PausePanel()
        {
            float h=game.Training?448:344;
            Rect p=Modal(440,h);
            CenterAt(new Rect(p.x,p.y+24,p.width,18),"T H E   D U E L   W A I T S",tags);
            // Centered title needs its own alignment pass.
            var dOld=display.alignment;display.alignment=TextAnchor.MiddleCenter;
            Shadow(new Rect(p.x,p.y+44,p.width,52),"Battle paused",display);
            display.alignment=dOld;
            Ornament(p.x+p.width*.5f,p.y+106,130);
            float x=p.x+40,w=p.width-80,y=p.y+124;
            if(Press(new Rect(x,y,w,46),"Resume battle",true))game.Resume();
            if(Press(new Rect(x,y+54,w,42),game.Run!=null?"Restart Gauntlet":"Restart round"))game.Restart();
            if(Press(new Rect(x,y+102,w,42),"Settings")){tab=0;game.MenuSettings();}
            if(Press(new Rect(x,y+150,w,42),"Main menu"))game.MainMenu();
            if(game.Training){
                if(Press(new Rect(x,y+200,w,42),game.Stationary?"Enable sparring AI":"Use practice target"))game.ToggleSpar();
                if(Press(new Rect(x,y+248,w,42),game.MovingTarget?"Stop moving target":"Practice against moving target"))game.ToggleTarget();
            }
        }
        private void RunResults(Gauntlet run)
        {
            Rect p=Modal(610,530);
            float x=p.x+36,w=p.width-72;
            CenterAt(new Rect(x,p.y+25,w,30),"G A U N T L E T    /    "+run.Title.ToUpperInvariant(),tags);
            var old=display.alignment;display.alignment=TextAnchor.MiddleCenter;
            Shadow(new Rect(x,p.y+62,w,60),run.Finished?"Champion":run.AtCamp?"Victory":"Run ended",display);
            display.alignment=old;
            for(int i=0;i<4;i++){
                var mark=new Rect(x+i*136,p.y+140,129,6);
                Fill(mark,i<run.Cleared?goldText:new Color(.73f,.60f,.36f,.22f));
            }
            CenterAt(new Rect(x,p.y+165,w,34),$"{run.Cleared} of 4 won     /     {DuelRules.Clock(run.Elapsed)}     /     {run.Score} points",body);
            CenterAt(new Rect(x,p.y+208,w,30),$"{game.Role} best   {game.PersonalBest}     •     Bonus stamina   +{run.StaminaBonus}",muted);
            if(run.AtCamp){
                CenterAt(new Rect(x,p.y+259,w,38),$"Health remaining   {run.Health:P0}     •     Choose your next stop",body);
                if(Press(new Rect(x,p.y+310,w,45),"Rest    /    Recover 50% of max health",true))game.LeaveCamp(true);
                if(Press(new Rect(x,p.y+364,w,45),"Train    /    Recover 18% and gain 15 max stamina"))game.LeaveCamp(false);
            }else if(Press(new Rect(x,p.y+322,w,54),"New Gauntlet",true))game.StartRun(run.Hero);
            if(game.ReplayAvailable&&Press(new Rect(x,p.y+443,260,42),"Replay"))game.Replay();
            if(Press(new Rect(x+277,p.y+443,261,42),"Main menu"))game.MainMenu();
        }
        private void Results()
        {
            if(game.Run!=null){RunResults(game.Run);return;}
            Rect p=Modal(573,585);
            string title=game.Winner.HasValue?game.Winner+" wins":"Draw";
            var old=display.alignment;display.alignment=TextAnchor.MiddleCenter;
            Shadow(new Rect(p.x,p.y+24,p.width,52),title,display);
            display.alignment=old;
            string series=game.Rules.rounds>1?$"   /   Series {game.LeftScore}–{game.RightScore}":"";
            CenterAt(new Rect(p.x,p.y+83,p.width,27),DuelRules.Clock(game.Clock)+" battle duration"+series,muted);
            Ornament(p.x+p.width*.5f,p.y+112,90);
            var a=game.Left.Stats;var b=game.Right.Stats;
            Detail(p,126,"ROUND STATISTICS",NameOf(game.Left.Side),NameOf(game.Right.Side));
            Detail(p,158,"Damage dealt",a.Damage.ToString(),b.Damage.ToString());
            Detail(p,191,"Arrows / bolts fired",a.Fired.ToString(),b.Fired.ToString());
            Detail(p,224,"Arrows / bolts blocked",a.Blocked.ToString(),b.Blocked.ToString());
            Detail(p,257,"Successful dodges",a.Dodged.ToString(),b.Dodged.ToString());
            Detail(p,290,"Melee hits",a.Hits.ToString(),b.Hits.ToString());
            Detail(p,323,"Shot accuracy",a.Accuracy,b.Accuracy);
            Detail(p,356,"Hits: head / arm / leg",$"{a.HeadHits} / {a.ArmHits} / {a.LegHits}",$"{b.HeadHits} / {b.ArmHits} / {b.LegHits}");
            CenterAt(new Rect(p.x+4,p.y+396,p.width-8,21),$"{game.HistoryCount} battles  ·  {game.HistoryLion} Lion wins  ·  {game.HistoryKnight} Knight wins  ·  {game.HistoryArcher} Archer wins  ·  {game.HistoryMercenary} Mercenary wins",small);
            CenterAt(new Rect(p.x+4,p.y+416,p.width-8,21),$"{game.HistoryAxeman} Axeman wins  ·  {game.HistorySwordsman} Swordsman wins  ·  {game.HistoryCrossbowman} Crossbowman wins  ·  {game.HistoryElmin} Elmin wins  ·  {game.HistoryHuscarl} Huscarl wins",small);
            if(Press(new Rect(p.x+35,p.y+442,p.width-70,42),game.NextRound?"Next round":"Play again",true)){
                if(game.NextRound)game.Advance();else game.NewSeries();
            }
            if(game.ReplayAvailable&&Press(new Rect(p.x+35,p.y+495,246,42),"Watch final 10 seconds"))game.Replay();
            if(Press(new Rect(p.x+292,p.y+495,246,42),"Main menu"))game.MainMenu();
        }
        private void Detail(Rect p,float y,string label,string a,string b)
        {
            Fill(new Rect(p.x+36,p.y+y+31,p.width-72,1),new Color(.71f,.62f,.43f,.24f));
            Text(new Rect(p.x+40,p.y+y,217,28),label,muted);
            CenterAt(new Rect(p.x+270,p.y+y,110,28),a,body);
            CenterAt(new Rect(p.x+418,p.y+y,110,28),b,body);
        }
        private void ResetPrompt()
        {
            Rect p=Modal(590,254);
            var old=display.alignment;display.alignment=TextAnchor.MiddleCenter;
            Shadow(new Rect(p.x,p.y+24,p.width,50),"Reset all settings?",display);
            display.alignment=old;
            CenterAt(new Rect(p.x,p.y+84,p.width,26),"This restores all five tabs, including display mode and keybindings.",body);
            CenterAt(new Rect(p.x,p.y+113,p.width,26),"Your match history and Gauntlet record will stay intact.",muted);
            Fill(new Rect(p.x+28,p.y+157,p.width-56,1),rule);
            if(Press(new Rect(p.x+28,p.y+179,258,46),"Cancel"))CancelReset();
            if(Press(new Rect(p.x+304,p.y+179,258,46),"Reset all settings",true)){
                game.RestoreDefaults();
                ResetSettingsScroll();
                GUIUtility.keyboardControl=0;
            }
        }
        private void Settings()
        {
            if(ConfirmingReset){ResetPrompt();return;}
            Rect p=Modal(815,Mathf.Min(height-40,716));
            Shadow(new Rect(p.x+34,p.y+20,320,52),"Settings",display);
            Text(new Rect(p.x+36,p.y+66,620,26),tab==4?"Select a binding and press a key.":"Drag a slider or scroll over it to adjust. Scroll over labels to move the page.",subtitle);
            if(Press(new Rect(p.xMax-276,p.y+26,198,38),"Reset to defaults")){
                capture=null;ReleaseSlider();GUIUtility.keyboardControl=0;
                ConfirmingReset=true;return;
            }
            if(Press(new Rect(p.xMax-68,p.y+26,40,38),"×")){capture=null;game.CloseSettings();return;}
            string[] tabs={"Battle","Graphics","Camera","Audio","Controls"};
            for(int i=0;i<tabs.Length;i++){
                if(Tab(new Rect(p.x+28+i*144,p.y+102,136,36),tabs[i],tab==i)){tab=i;scroll=Vector2.zero;capture=null;GUIUtility.keyboardControl=0;}
            }
            Fill(new Rect(p.x+28,p.y+139,p.width-56,1),rule);
            if(capture.HasValue)CaptureBinding();
            Rect viewport=new(p.x+25,p.y+152,p.width-50,p.height-232);
            List<Setting> entries=Fields(tab);
            int rows=Mathf.CeilToInt(entries.Count/2f);
            bool inside=viewport.Contains(Event.current.mousePosition);
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,viewport.width-21,Mathf.Max(viewport.height-5,rows*62f+6)));
            const float blockW=355;
            for(int i=0;i<entries.Count;i++){
                Setting data=entries[i];float x=5+i%2*368,y=4+i/2*62;
                if(data.Set!=null){
                    Text(new Rect(x+3,y,blockW-110,23),data.Label,muted);
                    RightAt(new Rect(x+blockW-112,y,109,23),data.Value,sliderValue);
                    Slider(new Rect(x,y+23,blockW,31),data,i,inside);
                    continue;
                }
                Text(new Rect(x+3,y,blockW,23),data.Label,small);
                if(Press(new Rect(x,y+23,blockW,31),data.Value,data.Value=="Press a key")){data.Move();game.SettingsChanged();}
            }
            GUI.EndScrollView();
            Fill(new Rect(p.x+25,p.yMax-70,p.width-50,1),rule);
            if(tab!=4)Text(new Rect(p.x+30,p.yMax-58,450,40),tab==1?(S.vSync?"Turn off VSync to choose an FPS cap.":"Display changes apply immediately."):game.SettingsFromMenu?"Changes save on this device.":"Round rules and graphics apply on restart.",small);
            if(game.SettingsFromMenu){
                if(Press(new Rect(p.xMax-271,p.yMax-58,243,40),"Start configured duel",true)){
                    S.Save();game.StartDuel(S.role);
                }
            } else if(Press(new Rect(p.xMax-153,p.yMax-58,125,40),"Done",true))game.CloseSettings();
            if(tab==4&&Press(new Rect(p.x+29,p.yMax-58,176,40),"Reset keybindings")){S.bindings=DuelSettings.StandardKeys();capture=null;}
        }
        private void CaptureBinding()
        {
            Event e=Event.current;
            if(!capture.HasValue||e.type!=EventType.KeyDown&&e.type!=EventType.MouseDown)return;
            KeyCode key=e.type==EventType.MouseDown?(KeyCode)((int)KeyCode.Mouse0+e.button):e.keyCode;
            if(key!=KeyCode.None&&key!=KeyCode.Escape){
                int index=(int)capture.Value, conflict=Array.IndexOf(S.bindings,key);
                if(conflict>=0&&conflict!=index)S.bindings[conflict]=S.bindings[index];
                S.bindings[index]=key;
            }
            capture=null;e.Use();
        }
        internal List<Setting> Fields(int page)
        {
            var found=new List<Setting>();
            void Add(string label,string val,Action pressed)=>found.Add(new Setting(label,val,pressed));
            void Choice<T>(string label,T now,T[] choices,Action<T> setter,Func<T,string> displayValue=null)
                =>Add(label,(displayValue==null?now.ToString():displayValue(now))+"  ›",()=>setter(choices[(Array.IndexOf(choices,now)+1+choices.Length)%choices.Length]));
            void Amount(string label,float value,float min,float max,float amount,Action<float> setter,string unit="",bool percentage=false)
                =>found.Add(new Setting(label,(percentage?Mathf.RoundToInt(value*100).ToString():value.ToString("0.##"))+unit,
                    value,min,max,amount,setter));
            void Steps<T>(string label,T now,T[] choices,Action<T> setter,Func<T,string> displayValue=null)
            {
                int index=Mathf.Max(0,Array.IndexOf(choices,now));
                found.Add(new Setting(label,displayValue==null?now.ToString():displayValue(now),index,0,choices.Length-1,1,
                    value=>setter(choices[Mathf.RoundToInt(value)])));
            }
            void Toggle(string label,bool value,Action<bool> setter)=>Add(label,value?"On  ✓":"Off",()=>setter(!value));
            switch(page)
            {
                case 0:
                    Choice("Arena",S.venue,(Venue[])Enum.GetValues(typeof(Venue)),x=>S.venue=x,x=>DuelRules.Venues[(int)x]);
                    Steps("Starting distance",S.distance,new[]{5,15,20},x=>S.distance=x,x=>x+" meters");
                    Steps("AI difficulty",S.difficulty,(Difficulty[])Enum.GetValues(typeof(Difficulty)),x=>S.difficulty=x);
                    Choice("Player character",S.role,new[]{Side.Knight,Side.Archer,Side.Mercenary,Side.Axeman,Side.Swordsman,Side.Crossbowman,Side.Elmin,Side.Lion,Side.Huscarl,Side.Spectator},x=>S.role=x,NameOf);
                    Choice("Opponent",S.opponent,(OpponentChoice[])Enum.GetValues(typeof(OpponentChoice)),x=>S.opponent=x,x=>x==OpponentChoice.Lion?"Lion Knight":x.ToString());
                    Steps("Match format",S.rounds,new[]{1,3,5,7},x=>S.rounds=x,x=>x==1?"Single round":"Best of "+x);
                    Amount("Round duration",S.seconds,30,300,15,x=>S.seconds=(int)x," s");
                    Choice("Weather",S.weather,(Weather[])Enum.GetValues(typeof(Weather)),x=>S.weather=x);
                    Choice("Time of day",S.daylight,(Daylight[])Enum.GetValues(typeof(Daylight)),x=>S.daylight=x);
                    Amount("Archer starting arrows",S.arrows,4,36,2,x=>S.arrows=(int)x);
                    Amount("Crossbow starting bolts",S.bolts,4,30,2,x=>S.bolts=(int)x);
                    Amount("Shield durability",S.shield,20,180,5,x=>S.shield=(int)x);
                    Amount("Knight health",S.knightHealth,50,300,10,x=>S.knightHealth=(int)x);
                    Amount("Archer health",S.archerHealth,50,280,10,x=>S.archerHealth=(int)x);
                    Amount("Mercenary health",S.mercenaryHealth,55,295,10,x=>S.mercenaryHealth=(int)x);
                    Amount("Axeman health",S.axemanHealth,50,300,10,x=>S.axemanHealth=(int)x);
                    Amount("Swordsman health",S.swordsmanHealth,50,300,10,x=>S.swordsmanHealth=(int)x);
                    Amount("Crossbowman health",S.crossbowmanHealth,50,280,10,x=>S.crossbowmanHealth=(int)x);
                    Amount("Huscarl health",S.huscarlHealth,50,280,5,x=>S.huscarlHealth=(int)x);
                    Amount("Huscarl stamina",S.huscarlStamina,40,200,5,x=>S.huscarlStamina=(int)x);
                    Amount("Lion Knight health",S.lionHealth,50,280,10,x=>S.lionHealth=(int)x);
                    Amount("Lion Knight stamina",S.lionStamina,40,200,10,x=>S.lionStamina=(int)x);
                    Amount("Elmin health",S.elminHealth,50,280,10,x=>S.elminHealth=(int)x);
                    Amount("Elmin stamina",S.elminStamina,40,200,10,x=>S.elminStamina=(int)x);
                    Amount("Knight stamina",S.knightStamina,40,200,10,x=>S.knightStamina=(int)x);
                    Amount("Archer stamina",S.archerStamina,40,200,10,x=>S.archerStamina=(int)x);
                    Amount("Mercenary stamina",S.mercenaryStamina,45,205,10,x=>S.mercenaryStamina=(int)x);
                    Amount("Axeman stamina",S.axemanStamina,40,200,10,x=>S.axemanStamina=(int)x);
                    Amount("Swordsman stamina",S.swordsmanStamina,40,200,10,x=>S.swordsmanStamina=(int)x);
                    Amount("Crossbowman stamina",S.crossbowmanStamina,40,200,10,x=>S.crossbowmanStamina=(int)x);
                    Amount("Recovery rate",S.recovery,.25f,2.5f,.25f,x=>S.recovery=x,"×");
                    Amount("Damage multiplier",S.damage,.25f,2.5f,.25f,x=>S.damage=x,"×");
                    Amount("Slow-motion speed",S.slow,.15f,.75f,.05f,x=>S.slow=x,"×");
                    Toggle("Friendly training",S.friendly,x=>S.friendly=x);
                    break;
                case 1:
                    Choice("Display mode",S.displayMode,DuelSettings.DisplayModes,game.ApplyDisplay,
                        mode=>mode switch {FullScreenMode.ExclusiveFullScreen=>"Fullscreen (exclusive)",
                            FullScreenMode.FullScreenWindow=>"Borderless fullscreen",_=>"Windowed"});
                    Toggle("VSync",S.vSync,on=>game.SetFrameTiming(on,S.fpsCap));
                    if(S.vSync){
                        double hz=Screen.currentResolution.refreshRateRatio.value;
                        int synced=hz>0?Mathf.RoundToInt((float)hz/DuelGame.SyncInterval(hz)):60;
                        Add("FPS cap",synced+" FPS (VSync)  ›",()=>game.SetFrameTiming(false,S.fpsCap));
                    }else Steps("FPS cap",S.fpsCap,DuelSettings.FrameCaps,cap=>game.SetFrameTiming(false,cap),
                        cap=>cap<0?"Unlimited":cap+" FPS");
                    Steps("Graphics preset",S.graphics,new[]{0,1,2,3},x=>{
                        S.graphics=x;S.shadowQuality=x;S.textureQuality=x;S.contact=x>0;
                        S.shadows=x>0;S.antialias=x>0;S.particles=new[]{.35f,.6f,.8f,1f}[x];S.resolution=1;
                    },x=>new[]{"Low","Medium","High","Ultra"}[x]);
                    Toggle("Dynamic shadows",S.shadows,x=>S.shadows=x);
                    Steps("Shadow quality",S.shadowQuality,new[]{0,1,2,3},x=>S.shadowQuality=x,x=>new[]{"Low","Medium","High","Ultra"}[x]);
                    Steps("Texture quality",S.textureQuality,new[]{0,1,2,3},x=>S.textureQuality=x,x=>new[]{"Low","Medium","High","Ultra"}[x]);
                    Toggle("MSAA",S.antialias,x=>S.antialias=x);
                    Amount("Render scale",S.resolution,.55f,1f,.05f,x=>S.resolution=x,"%",true);
                    Amount("Particle density",S.particles,0,1f,.10f,x=>S.particles=x,"%",true);
                    Toggle("Atmospheric fog",S.fog,x=>S.fog=x);
                    Toggle("Spectator motion blur",S.blur,x=>S.blur=x);
                    Toggle("Depth-based ambient occlusion",S.contact,x=>S.contact=x);
                    Toggle("Frame rate counter",S.fps,x=>S.fps=x);
                    break;
                case 2:
                    Add("Starting camera",S.firstPerson?"First-person  ›":"Third-person  ›",()=>S.firstPerson=!S.firstPerson);
                    Amount("Mouse sensitivity",S.sensitivity,.2f,3,.01f,x=>S.sensitivity=x,"×");
                    Amount("Archer aim sensitivity",S.aimSensitivity,.2f,1.25f,.01f,x=>S.aimSensitivity=x,"×");
                    Amount("Camera distance",S.cameraDistance,2.2f,8,.2f,x=>S.cameraDistance=x," m");
                    Amount("Field of view",S.fov,48,100,2,x=>S.fov=x,"°");
                    Amount("Camera shake",S.shake,0,1,.05f,x=>S.shake=x,"%",true);
                    break;
                case 3:
                    Amount("Master volume",S.master,0,1,.01f,x=>S.master=x,"%",true);
                    Amount("Music volume",S.music,0,1,.01f,x=>S.music=x,"%",true);
                    Amount("Combat volume",S.combat,0,1,.01f,x=>S.combat=x,"%",true);
                    Amount("Environment volume",S.ambience,0,1,.01f,x=>S.ambience=x,"%",true);
                    break;
                case 4:
                    foreach(Button id in Enum.GetValues(typeof(Button)))
                        Add(id switch {Button.Attack=>"Attack / draw bow or crossbow",Button.Guard=>"Shield / aim / parry",Button.Target=>"Melee target lock",
                            Button.Arrow=>"Follow an arrow",Button.Dodge=>"Dodge / roll with sprint",Button.Jump=>"Jump",Button.CancelDraw=>"Cancel draw / feint",Button.Reset=>"Restart round",
                            Button.Bash=>"Shield bash / butt strike",Button.Switch=>"Switch ranged weapon",Button.Rise=>"Climb spectator camera",Button.Descend=>"Lower spectator camera",_=>id.ToString()},
                            capture==id?"Press a key":Key(id),()=>capture=id);
                    break;
            }
            return found;
        }
    }
}
