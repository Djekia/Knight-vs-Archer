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
        private readonly Texture2D vellum,vignette;
        private GUIStyle title,display,body,muted,button,solid,center,bigCenter,small,tags,hudName,scribe,inkSmall,inkLabel;
        private Texture2D dark,hover,gold,bright;
        private Font serif,normal;
        private float height,width,scale;
        private int tab;
        private Vector2 scroll;
        private Button? capture;
        public bool BindingActive=>capture.HasValue;
        private readonly Color ink=Hex(0xf1e6d3),goldText=Hex(0xe1c18a),subtle=Hex(0xb9b0a1),rule=new(.73f,.60f,.36f,.44f);
        private readonly Color panel=new(.065f,.078f,.076f,.98f),overlay=new(.025f,.039f,.036f,.87f);
        private readonly struct Setting
        {
            public readonly string Label,Value;
            public readonly Action Move;
            public Setting(string label,string value,Action move){Label=label;Value=value;Move=move;}
        }

        public DuelInterface(DuelGame game)
        {
            this.game=game;
            vellum=new Texture2D(256,384,TextureFormat.RGB24,false){wrapMode=TextureWrapMode.Clamp};
            vignette=new Texture2D(64,64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var random=new System.Random(641);
            for(int y=0;y<384;y++)for(int x=0;x<256;x++){
                float u=x/255f,v=y/383f;
                float edge=Mathf.Min(u,v,1-u,1-v);
                float spots=Mathf.PerlinNoise(u*5.77f,v*8.31f)*.11f+Mathf.PerlinNoise(u*17.1f,v*23.4f)*.04f;
                float grain=((float)random.NextDouble()-.5f)*.036f;
                float dye=Mathf.Exp(-edge*23)*.15f+spots+grain;
                vellum.SetPixel(x,y,new Color(.969f-dye*.55f,.905f-dye*.70f,.758f-dye*.80f));
            }
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){
                float r=Vector2.Distance(new Vector2(x/63f,y/63f),Vector2.one*.5f);
                vignette.SetPixel(x,y,new Color(.51f,.12f,.077f,Mathf.SmoothStep(0,1,Mathf.Clamp01((r-.28f)*2.2f))*.52f));
            }
            vellum.Apply();vignette.Apply();
        }
        public void ResetSettingsScroll(){scroll=Vector2.zero;capture=null;}
        private void Setup()
        {
            if(body!=null)return;
            serif=Font.CreateDynamicFontFromOSFont(new[]{"Palatino Linotype","Georgia","Times New Roman"},34);
            normal=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},18);
            title=Label(serif,77,Hex(0x2a1c18),FontStyle.Bold);
            scribe=Label(serif,25,Hex(0x33211d),FontStyle.Bold);
            inkSmall=Label(serif,16,Hex(0x514032));
            inkLabel=Label(normal,12,Hex(0x672d2d),FontStyle.Bold);
            display=Label(serif,39,ink,FontStyle.Bold);
            body=Label(normal,17,ink);
            muted=Label(normal,15,subtle);
            small=Label(normal,13,Hex(0xe1d8c0));
            tags=Label(normal,11,goldText,FontStyle.Bold);
            center=Label(normal,17,ink);center.alignment=TextAnchor.MiddleCenter;
            bigCenter=Label(serif,56,goldText,FontStyle.Bold);bigCenter.alignment=TextAnchor.MiddleCenter;
            hudName=Label(serif,23,ink,FontStyle.Bold);
            dark=Pixel(new Color(.103f,.118f,.103f,.96f));hover=Pixel(new Color(.19f,.20f,.148f,1));
            gold=Pixel(Hex(0xd3b279));bright=Pixel(Hex(0xe8c78e));
            button=ButtonStyle(dark,hover,ink,FontStyle.Normal);
            solid=ButtonStyle(gold,bright,Hex(0x281e12),FontStyle.Bold);
        }
        private static GUIStyle Label(Font font,int size,Color color,FontStyle style=FontStyle.Normal)
        {
            return new GUIStyle(GUI.skin.label){font=font,fontSize=size,fontStyle=style,alignment=TextAnchor.MiddleLeft,
                normal={textColor=color},padding=new RectOffset(0,0,0,0),wordWrap=false,clipping=TextClipping.Clip};
        }
        private GUIStyle ButtonStyle(Texture2D bg,Texture2D over,Color text,FontStyle weight)
        {
            var skin=new GUIStyle(GUI.skin.button){font=normal,fontSize=17,fontStyle=weight,alignment=TextAnchor.MiddleCenter,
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
        private void Edge(Rect rect,Color color)
        {
            Fill(new Rect(rect.x,rect.y,rect.width,1),color);Fill(new Rect(rect.x,rect.yMax-1,rect.width,1),color);
            Fill(new Rect(rect.x,rect.y,1,rect.height),color);Fill(new Rect(rect.xMax-1,rect.y,1,rect.height),color);
        }
        private bool Press(Rect r,string text,bool primary=false)
        {
            bool hit=GUI.Button(r,text,primary?solid:button);
            Edge(r,primary?new Color(1,.87f,.61f,.76f):rule);
            return hit;
        }
        private static void Text(Rect r,string text,GUIStyle st)=>GUI.Label(r,text,st);
        private void CenterTitle(float y,string text,int font=42)
        {
            int old=bigCenter.fontSize;bigCenter.fontSize=font;
            Text(new Rect(0,y,width,80),text,bigCenter);bigCenter.fontSize=old;
        }
        private void CenterAt(Rect r,string text,GUIStyle source)
        {
            var old=source.alignment;source.alignment=TextAnchor.MiddleCenter;Text(r,text,source);source.alignment=old;
        }
        private void RightAt(Rect r,string text,GUIStyle source)
        {
            var old=source.alignment;source.alignment=TextAnchor.MiddleRight;Text(r,text,source);source.alignment=old;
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
            if(state==DuelGame.ScreenState.Menu||state==DuelGame.ScreenState.Settings&&game.SettingsFromMenu)Menu(state==DuelGame.ScreenState.Menu);
            else if(game.Left!=null){
                if(game.ScaledFrame)GUI.DrawTexture(new Rect(0,0,width,height),game.ScaledFrame,ScaleMode.StretchToFill,false);
                Hud();
            }
            if(state==DuelGame.ScreenState.Pause)PausePanel();
            if(state==DuelGame.ScreenState.Results)Results();
            if(state==DuelGame.ScreenState.Settings)Settings();
            GUI.matrix=matrix;
        }

        private void Menu(bool interactive)
        {
            var canClick=GUI.enabled;GUI.enabled=interactive;
            float w=Mathf.Clamp(width*.425f,516,645);
            float x=38;
            var sheet=new Rect(x,31,w-44,height-62);
            Fill(new Rect(sheet.x+10,sheet.y+9,sheet.width,sheet.height),new Color(.04f,.028f,.017f,.75f));
            GUI.DrawTexture(sheet,vellum,ScaleMode.StretchToFill);
            var darker=new Color(.29f,.13f,.075f,.62f);
            Edge(new Rect(sheet.x+9,sheet.y+9,sheet.width-18,sheet.height-18),darker);
            Edge(new Rect(sheet.x+13,sheet.y+13,sheet.width-26,sheet.height-26),new Color(.42f,.23f,.14f,.32f));
            ForCorners(sheet,new Color(.44f,.16f,.12f,.8f));
            float inset=sheet.x+33;
            float lineWidth=sheet.width-66;
            float marginTop=sheet.y+39;
            PrinterRule(inset,marginTop+10,lineWidth);
            CenterAt(new Rect(inset,marginTop-5,lineWidth,29),"THE LISTS",inkLabel);
            CenterAt(new Rect(inset,sheet.y+69,lineWidth,81),"Knight",title);
            Text(new Rect(inset+29,sheet.y+167,43,34),"vs.",inkSmall);
            CenterAt(new Rect(inset+40,sheet.y+142,lineWidth-38,78),"Archer",title);
            PrinterRule(inset,sheet.y+230,lineWidth);

            float list=sheet.y+246;
            if(MenuEntry(new Rect(inset,list,lineWidth,65),"Play as Knight","Longsword and heater shield",true))game.StartDuel(Side.Knight);
            if(MenuEntry(new Rect(inset,list+65,lineWidth,65),"Play as Archer","Longbow and short sword",true))game.StartDuel(Side.Archer);
            if(MenuEntry(new Rect(inset,list+130,lineWidth,65),"Play as Mercenary","Two-handed pollaxe",true))game.StartDuel(Side.Mercenary);
            if(MenuEntry(new Rect(inset,list+195,lineWidth,52),"Watch AI Battle",null,false))game.StartDuel(Side.Spectator);
            if(MenuEntry(new Rect(inset,list+247,lineWidth,52),"Training",null,false))game.StartDuel(S.role==Side.Spectator?Side.Knight:S.role,true);
            float y=sheet.yMax-126;
            PrinterRule(inset,y,lineWidth);
            var setup=new Rect(inset,y+9,lineWidth,31);
            if(GUI.Button(setup,GUIContent.none,GUIStyle.none)){tab=0;game.MenuSettings();}
            Text(setup,$"{DuelRules.Venues[(int)S.venue]} · {S.distance} m · {S.difficulty}",inkSmall);

            float bottom=sheet.yMax-66;
            if(UtilityLink(new Rect(inset,bottom,104,36),"Settings")){tab=0;game.MenuSettings();}
            if(UtilityLink(new Rect(inset+105,bottom,103,36),"Controls")){tab=4;game.MenuSettings();}
            if(UtilityLink(new Rect(inset+lineWidth-61,bottom,61,36),"Quit"))Application.Quit();
            GUI.enabled=canClick;
        }
        private bool MenuEntry(Rect rect,string heading,string detail,bool duel)
        {
            bool over=GUI.enabled&&rect.Contains(Event.current.mousePosition);
            if(over)Fill(new Rect(rect.x-8,rect.y+4,rect.width+16,rect.height-8),new Color(.43f,.21f,.15f,.13f));
            bool chosen=GUI.Button(rect,GUIContent.none,GUIStyle.none);
            var previous=scribe.normal.textColor;
            if(over)scribe.normal.textColor=Hex(0x762e28);
            ScribeMark(new Vector2(rect.x+13,rect.center.y),duel?7:4,Hex(0x76362c));
            Text(new Rect(rect.x+34,rect.y+(detail!=null?5:7),rect.width-38,36),heading,scribe);
            scribe.normal.textColor=previous;
            if(detail!=null)Text(new Rect(rect.x+35,rect.y+37,rect.width-40,21),detail,inkSmall);
            Fill(new Rect(rect.x,rect.yMax-1,rect.width,1),new Color(.41f,.22f,.13f,.26f));
            return chosen;
        }
        private bool UtilityLink(Rect rect,string name)
        {
            if(GUI.enabled&&rect.Contains(Event.current.mousePosition))
                Fill(new Rect(rect.x,rect.yMax-6,inkLabel.CalcSize(new GUIContent(name)).x,1),Hex(0x692d24));
            Text(rect,name,inkLabel);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }
        private void PrinterRule(float x,float y,float w)
        {
            var pigment=new Color(.43f,.22f,.15f,.64f);
            Fill(new Rect(x,y,w*.37f,1),pigment);
            Fill(new Rect(x+w*.63f,y,w*.37f,1),pigment);
            ScribeMark(new Vector2(x+w*.37f,y+.5f),3,pigment);
            ScribeMark(new Vector2(x+w*.63f,y+.5f),3,pigment);
        }
        private void ForCorners(Rect r,Color pigment)
        {
            foreach(var p in new[]{new Vector2(r.x+17,r.y+17),new Vector2(r.xMax-17,r.y+17),
                new Vector2(r.x+17,r.yMax-17),new Vector2(r.xMax-17,r.yMax-17)})
                ScribeMark(p,4,pigment);
        }
        private static void ScribeMark(Vector2 center,float size,Color pigment)
        {
            Matrix4x4 previous=GUI.matrix;
            GUIUtility.RotateAroundPivot(45,center);
            Fill(new Rect(center.x-size*.5f,center.y-size*.5f,size,size),pigment);
            GUI.matrix=previous;
        }
        private void Hud()
        {
            bool replay=game.Replaying;
            if(game.Flash>0){
                var last=GUI.color;GUI.color=new Color(1,1,1,game.Flash);GUI.DrawTexture(new Rect(0,0,width,height),vignette);GUI.color=last;
            }
            const float boxWidth=329;
            UnitHud(new Rect(43,21,boxWidth,83),game.Left,FighterColor(game.Left.Side));
            UnitHud(new Rect(width-boxWidth-85,21,boxWidth,83),game.Right,FighterColor(game.Right.Side));
            var clockArea=new Rect(width*.5f-101,21,202,80);
            Fill(clockArea,new Color(.07f,.081f,.078f,.91f));Edge(clockArea,rule);
            string round=replay?"REPLAY":game.Training?"TRAINING":game.Rules.rounds>1?$"ROUND {game.RoundNumber}  /  {game.LeftScore}–{game.RightScore}":"DUEL";
            CenterAt(new Rect(clockArea.x,clockArea.y+7,clockArea.width,14),round,tags);
            CenterAt(new Rect(clockArea.x,clockArea.y+23,clockArea.width,31),DuelRules.Clock(replay?game.ReplaySeconds:game.Training?game.Clock:game.Rules.seconds-game.Clock),hudName);
            CenterAt(new Rect(clockArea.x,clockArea.y+54,clockArea.width,18),$"{game.Range:0.0} m",small);
            if(game.State==DuelGame.ScreenState.Match&&game.Role==Side.Spectator&&game.View.Mode!=ViewMode.Free&&Press(new Rect(width-69,21,43,42),"Ⅱ"))game.Pause();
            var player=game.Controlled;
            bool bow=player?.Bow==true&&!game.Ended;
            if(bow&&game.State==DuelGame.ScreenState.Match)Crosshair(player.Draw);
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
            var bar=new Rect(27,height-65,200,46);
            Fill(bar,new Color(.07f,.082f,.079f,.94f));Edge(bar,rule);
            Text(new Rect(bar.x+12,bar.y+5,175,12),game.Role==Side.Spectator||replay?"CAMERA":"EQUIPPED",tags);
            string weapon=replay?"Final exchange":player==null?ViewLabel(game.View.Mode):player.Side switch {
                Side.Knight=>"Longsword & shield",Side.Mercenary=>"Pollaxe",
                _=>player.Bow?player.Nocking?"Nocking":player.Drawing?$"Draw {Mathf.RoundToInt(player.Draw*100)}%":"Longbow":"Short sword",
            };
            Text(new Rect(bar.x+12,bar.y+18,180,22),weapon,body);
            string instructions=replay?$"{Key(Button.Pause)}  End replay":game.Role==Side.Spectator?
                $"{Key(Button.Camera)}  Camera     {Key(Button.Slow)}  Slow motion     {Key(Button.Arrow)}  Arrow view     {Key(Button.Pause)}  Pause":
                bow?$"{Key(Button.Attack)}  Draw / release    {Key(Button.Guard)}  Aim    {Key(Button.CancelDraw)}  Cancel    {Key(Button.Switch)}  Sword    {Key(Button.Jump)}  Jump    {Key(Button.Dodge)}  Dodge":
                game.Role==Side.Knight?$"{Key(Button.Attack)}  Slash    {Key(Button.Guard)}  Shield    {Key(Button.Bash)}  Bash    {Key(Button.Jump)}  Jump    {Key(Button.Dodge)}  Dodge    {Key(Button.Target)}  {(game.View.Lock?"Unlock":"Lock target")}":
                game.Role==Side.Mercenary?$"{Key(Button.Attack)}  Sweep    {Key(Button.Vertical)}  Chop    {Key(Button.Thrust)}  Thrust    {Key(Button.Guard)}  Parry    {Key(Button.Bash)}  Butt strike    {Key(Button.Jump)}  Jump":
                $"{Key(Button.Attack)}  Slash    {Key(Button.Guard)}  Parry    {Key(Button.Switch)}  Bow    {Key(Button.Jump)}  Jump    {Key(Button.Dodge)}  Dodge";
            CenterAt(new Rect(227,height-58,width-454,41),instructions,small);
            string effect=game.Slow?$"Slow motion · {S.slow:0.00}×":ViewLabel(game.View.Mode);
            if(S.fps)effect+=$"  /  {Mathf.RoundToInt(game.FPS)} FPS";
            RightAt(new Rect(width-223,height-57,194,42),effect,small);
        }
        private string Key(Button id)=>S.Key(id) switch{
            KeyCode.Mouse0=>"LMB",KeyCode.Mouse1=>"RMB",KeyCode.Mouse2=>"MMB",KeyCode.LeftShift=>"Shift",KeyCode.LeftControl=>"Ctrl",KeyCode.Escape=>"Esc",
            var k=>k.ToString().Replace("Alpha",""),
        };
        private static string ViewLabel(ViewMode mode)=>mode switch{
            ViewMode.ThirdPerson=>"Third-person",ViewMode.FirstPerson=>"First-person",ViewMode.Free=>"Free camera",ViewMode.Arrow=>"Arrow camera",_=>"Cinematic",
        };
        private static Color FighterColor(Side side)=>side switch {
            Side.Knight=>Hex(0xa94e40),Side.Mercenary=>Hex(0xbb975a),_=>Hex(0x859359),
        };
        private void UnitHud(Rect r,Fighter f,Color hp)
        {
            Fill(r,new Color(.058f,.070f,.069f,.94f));Edge(r,rule);
            Text(new Rect(r.x+13,r.y+7,190,26),f.Side.ToString(),hudName);
            RightAt(new Rect(r.x+205,r.y+6,109,23),$"{Mathf.CeilToInt(f.Health)} / {f.MaxHealth:0}",small);
            Meter(new Rect(r.x+13,r.y+36,r.width-26,10),f.Health/f.MaxHealth,hp);
            Meter(new Rect(r.x+13,r.y+51,r.width-26,5),f.Energy/f.MaxEnergy,Hex(0xc5a568));
            string resource=f.Side switch {
                Side.Knight=>f.Shield>0?$"Shield  {Mathf.CeilToInt(f.Shield)}":"Shield broken",
                Side.Mercenary=>f.Riposte>0?"Riposte ready":"Pollaxe",_=>$"{f.Ammo} arrows",
            };
            Text(new Rect(r.x+13,r.y+61,140,15),resource,small);
            string state=f.Dead?"Fallen":f.Attack is Technique strike?DuelRules.Move(f.Side,strike).Name:f.Drawing?"Drawing":f.Guard?"Guarding":game.Role==f.Side?$"{Mathf.CeilToInt(f.Energy)} stamina":f.TacticalState;
            RightAt(new Rect(r.x+138,r.y+60,r.width-151,16),state,small);
        }
        private static void Meter(Rect r,float amount,Color bar)
        {
            Fill(r,new Color(.24f,.24f,.20f,1));r.width*=Mathf.Clamp01(amount);Fill(r,bar);
            Fill(new Rect(r.x,r.y,r.width,1),new Color(1,1,1,.22f));
        }
        private void Crosshair(float draw)
        {
            float r=Mathf.Lerp(14,8,draw),x=width*.5f,y=height*.5f;
            Color c=new(.96f,.88f,.72f,Mathf.Lerp(.55f,.96f,draw));
            Fill(new Rect(x-r,y,8,1),c);Fill(new Rect(x+r-8,y,8,1),c);
            Fill(new Rect(x,y-r,1,8),c);Fill(new Rect(x,y+r-8,1,8),c);
            Fill(new Rect(x-1,y-1,2,2),c);
        }
        private Rect Modal(float w,float h)
        {
            Fill(new Rect(0,0,width,height),overlay);
            Rect box=new((width-w)*.5f,(height-h)*.5f,w,h);
            Fill(new Rect(box.x+6,box.y+8,w,h),new Color(0,0,0,.36f));Fill(box,panel);Edge(box,rule);
            Fill(new Rect(box.x+19,box.y+14,w-38,1),new Color(1,.83f,.52f,.19f));
            return box;
        }
        private void PausePanel()
        {
            float h=game.Training?438:340;
            Rect p=Modal(420,h);
            CenterAt(new Rect(p.x,p.y+32,p.width,53),"Battle paused",display);
            float x=p.x+38,w=p.width-76,y=p.y+106;
            if(Press(new Rect(x,y,w,44),"Resume battle",true))game.Resume();
            if(Press(new Rect(x,y+52,w,40),"Restart round"))game.Restart();
            if(Press(new Rect(x,y+100,w,40),"Settings")){tab=0;game.MenuSettings();}
            if(Press(new Rect(x,y+148,w,40),"Main menu"))game.MainMenu();
            if(game.Training){
                if(Press(new Rect(x,y+196,w,40),game.Stationary?"Enable sparring AI":"Use practice target"))game.ToggleSpar();
                if(Press(new Rect(x,y+244,w,40),"Train as "+DuelRules.NextTrainingFighter(game.Role)))game.SwitchTraining();
            }
        }
        private void Results()
        {
            Rect p=Modal(573,548);
            CenterAt(new Rect(p.x,p.y+26,p.width,52),game.Winner.HasValue?game.Winner+" wins":"Draw",display);
            string series=game.Rules.rounds>1?$"   /   Series {game.LeftScore}–{game.RightScore}":"";
            CenterAt(new Rect(p.x,p.y+83,p.width,27),DuelRules.Clock(game.Clock)+" battle duration"+series,muted);
            var a=game.Left.Stats;var b=game.Right.Stats;
            Detail(p,122,"ROUND STATISTICS",game.Left.Side.ToString(),game.Right.Side.ToString());
            Detail(p,158,"Damage dealt",a.Damage.ToString(),b.Damage.ToString());
            Detail(p,191,"Arrows fired",a.Fired.ToString(),b.Fired.ToString());
            Detail(p,224,"Arrows blocked",a.Blocked.ToString(),b.Blocked.ToString());
            Detail(p,257,"Successful dodges",a.Dodged.ToString(),b.Dodged.ToString());
            Detail(p,290,"Melee hits",a.Hits.ToString(),b.Hits.ToString());
            Detail(p,323,"Arrow accuracy",a.Accuracy,b.Accuracy);
            CenterAt(new Rect(p.x+4,p.y+369,p.width-8,25),$"{game.HistoryCount} battles  ·  {game.HistoryKnight} Knight wins  ·  {game.HistoryArcher} Archer wins  ·  {game.HistoryMercenary} Mercenary wins",small);
            if(Press(new Rect(p.x+35,p.y+409,p.width-70,42),game.NextRound?"Next round":"Play again",true)){
                if(game.NextRound)game.Advance();else game.NewSeries();
            }
            if(game.ReplayAvailable&&Press(new Rect(p.x+35,p.y+462,246,42),"Watch final 10 seconds"))game.Replay();
            if(Press(new Rect(p.x+292,p.y+462,246,42),"Main menu"))game.MainMenu();
        }
        private void Detail(Rect p,float y,string label,string a,string b)
        {
            Fill(new Rect(p.x+36,p.y+y+31,p.width-72,1),new Color(.71f,.62f,.43f,.29f));
            Text(new Rect(p.x+40,p.y+y,217,28),label,muted);
            CenterAt(new Rect(p.x+270,p.y+y,110,28),a,body);
            CenterAt(new Rect(p.x+418,p.y+y,110,28),b,body);
        }
        private void Settings()
        {
            Rect p=Modal(815,Mathf.Min(height-40,716));
            Text(new Rect(p.x+28,p.y+23,310,54),"Settings",display);
            Text(new Rect(p.x+30,p.y+70,620,29),"Configure the match, graphics, camera, and controls.",muted);
            if(Press(new Rect(p.xMax-66,p.y+25,40,39),"×")){capture=null;game.CloseSettings();return;}
            string[] tabs={"Battle","Graphics","Camera","Audio","Controls"};
            for(int i=0;i<tabs.Length;i++) {
                if(Press(new Rect(p.x+28+i*151,p.y+108,146,40),tabs[i],tab==i)){tab=i;scroll=Vector2.zero;capture=null;}
            }
            if(capture.HasValue)CaptureBinding();
            Rect viewport=new(p.x+25,p.y+163,p.width-50,p.height-245);
            List<Setting> entries=Fields(tab);
            int rows=Mathf.CeilToInt(entries.Count/2f);
            scroll=GUI.BeginScrollView(viewport,scroll,new Rect(0,0,viewport.width-21,Mathf.Max(viewport.height-5,rows*62f+6)));
            const float blockW=355;
            for(int i=0;i<entries.Count;i++){
                Setting data=entries[i];float x=5+i%2*368,y=4+i/2*62;
                Text(new Rect(x,y,blockW,23),data.Label,small);
                if(Press(new Rect(x,y+23,blockW,31),data.Value,data.Value=="Press a key")){data.Move();game.SettingsChanged();}
            }
            GUI.EndScrollView();
            Fill(new Rect(p.x+25,p.yMax-72,p.width-50,1),rule);
            Text(new Rect(p.x+28,p.yMax-61,450,44),game.SettingsFromMenu?"Changes save on this device.":"Round rules and graphics apply on restart.",small);
            if(game.SettingsFromMenu){
                if(Press(new Rect(p.xMax-271,p.yMax-59,243,40),"Start configured duel",true)){
                    S.Save();game.StartDuel(S.role);
                }
            } else if(Press(new Rect(p.xMax-153,p.yMax-59,125,40),"Done",true))game.CloseSettings();
            if(tab==4&&Press(new Rect(p.x+29,p.yMax-59,176,40),"Reset keybindings")){S.bindings=DuelSettings.StandardKeys();capture=null;}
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
        private List<Setting> Fields(int page)
        {
            var found=new List<Setting>();
            void Add(string label,string val,Action pressed)=>found.Add(new Setting(label,val,pressed));
            void Choice<T>(string label,T now,T[] choices,Action<T> setter,Func<T,string> displayValue=null)
                =>Add(label,(displayValue==null?now.ToString():displayValue(now))+"  ›",()=>setter(choices[(Array.IndexOf(choices,now)+1+choices.Length)%choices.Length]));
            void Amount(string label,float value,float min,float max,float amount,Action<float> setter,string unit="",bool percentage=false)
                =>Add(label,(percentage?Mathf.RoundToInt(value*100).ToString():value.ToString("0.##"))+unit+"  ›",
                    ()=>setter(value>=max-.0001f?min:Mathf.Clamp(value+amount,min,max)));
            void Toggle(string label,bool value,Action<bool> setter)=>Add(label,value?"On  ✓":"Off",()=>setter(!value));
            switch(page)
            {
                case 0:
                    Choice("Arena",S.venue,(Venue[])Enum.GetValues(typeof(Venue)),x=>S.venue=x,x=>DuelRules.Venues[(int)x]);
                    Choice("Starting distance",S.distance,new[]{5,15,20},x=>S.distance=x,x=>x+" meters");
                    Choice("AI difficulty",S.difficulty,(Difficulty[])Enum.GetValues(typeof(Difficulty)),x=>S.difficulty=x);
                    Choice("Player character",S.role,new[]{Side.Knight,Side.Archer,Side.Mercenary,Side.Spectator},x=>S.role=x);
                    Choice("Opponent",S.opponent,(OpponentChoice[])Enum.GetValues(typeof(OpponentChoice)),x=>S.opponent=x);
                    Choice("Match format",S.rounds,new[]{1,3,5,7},x=>S.rounds=x,x=>x==1?"Single round":"Best of "+x);
                    Amount("Round duration",S.seconds,30,300,15,x=>S.seconds=(int)x," s");
                    Choice("Weather",S.weather,(Weather[])Enum.GetValues(typeof(Weather)),x=>S.weather=x);
                    Choice("Time of day",S.daylight,(Daylight[])Enum.GetValues(typeof(Daylight)),x=>S.daylight=x);
                    Amount("Archer starting arrows",S.arrows,4,36,2,x=>S.arrows=(int)x);
                    Amount("Shield durability",S.shield,20,180,5,x=>S.shield=(int)x);
                    Amount("Knight health",S.knightHealth,50,300,10,x=>S.knightHealth=(int)x);
                    Amount("Archer health",S.archerHealth,50,280,10,x=>S.archerHealth=(int)x);
                    Amount("Mercenary health",S.mercenaryHealth,55,295,10,x=>S.mercenaryHealth=(int)x);
                    Amount("Knight stamina",S.knightStamina,40,200,10,x=>S.knightStamina=(int)x);
                    Amount("Archer stamina",S.archerStamina,40,200,10,x=>S.archerStamina=(int)x);
                    Amount("Mercenary stamina",S.mercenaryStamina,45,205,10,x=>S.mercenaryStamina=(int)x);
                    Amount("Recovery rate",S.recovery,.25f,2.5f,.25f,x=>S.recovery=x,"×");
                    Amount("Damage multiplier",S.damage,.25f,2.5f,.25f,x=>S.damage=x,"×");
                    Amount("Slow-motion speed",S.slow,.15f,.75f,.05f,x=>S.slow=x,"×");
                    Toggle("Friendly training",S.friendly,x=>S.friendly=x);
                    break;
                case 1:
                    Choice("Graphics preset",S.graphics,new[]{0,1,2,3},x=>{
                        S.graphics=x;S.shadowQuality=x;S.textureQuality=x;S.contact=x>0;
                        S.shadows=x>0;S.antialias=x>0;S.particles=new[]{.35f,.6f,.8f,1f}[x];S.resolution=x<2?.85f:1;
                    },x=>new[]{"Low","Medium","High","Ultra"}[x]);
                    Toggle("Dynamic shadows",S.shadows,x=>S.shadows=x);
                    Choice("Shadow quality",S.shadowQuality,new[]{0,1,2,3},x=>S.shadowQuality=x,x=>new[]{"Low","Medium","High","Ultra"}[x]);
                    Choice("Texture quality",S.textureQuality,new[]{0,1,2,3},x=>S.textureQuality=x,x=>new[]{"Low","Medium","High","Ultra"}[x]);
                    Toggle("MSAA",S.antialias,x=>S.antialias=x);
                    Amount("Render scale",S.resolution,.55f,1f,.05f,x=>S.resolution=x,"%",true);
                    Amount("Particle density",S.particles,0,1f,.10f,x=>S.particles=x,"%",true);
                    Toggle("Atmospheric fog",S.fog,x=>S.fog=x);
                    Toggle("Camera motion blur",S.blur,x=>S.blur=x);
                    Toggle("Depth-based ambient occlusion",S.contact,x=>S.contact=x);
                    Toggle("Frame rate counter",S.fps,x=>S.fps=x);
                    break;
                case 2:
                    Add("Starting camera",S.firstPerson?"First-person  ›":"Third-person  ›",()=>S.firstPerson=!S.firstPerson);
                    Amount("Mouse sensitivity",S.sensitivity,.2f,3,.1f,x=>S.sensitivity=x,"×");
                    Amount("Archer aim sensitivity",S.aimSensitivity,.2f,1.25f,.05f,x=>S.aimSensitivity=x,"×");
                    Amount("Camera distance",S.cameraDistance,2.2f,8,.2f,x=>S.cameraDistance=x," m");
                    Amount("Field of view",S.fov,48,100,2,x=>S.fov=x,"°");
                    Amount("Camera shake",S.shake,0,1,.05f,x=>S.shake=x,"%",true);
                    break;
                case 3:
                    Amount("Master volume",S.master,0,1,.05f,x=>S.master=x,"%",true);
                    Amount("Music volume",S.music,0,1,.05f,x=>S.music=x,"%",true);
                    Amount("Combat volume",S.combat,0,1,.05f,x=>S.combat=x,"%",true);
                    Amount("Environment volume",S.ambience,0,1,.05f,x=>S.ambience=x,"%",true);
                    break;
                case 4:
                    foreach(Button id in Enum.GetValues(typeof(Button)))
                        Add(id switch {Button.Attack=>"Attack / draw bow",Button.Guard=>"Shield / aim / parry",Button.Target=>"Knight target lock",
                            Button.Arrow=>"Follow an arrow",Button.Dodge=>"Dodge / roll with sprint",Button.Jump=>"Jump",Button.CancelDraw=>"Cancel bow draw",Button.Reset=>"Restart round",
                            Button.Bash=>"Shield bash / butt strike",Button.Switch=>"Switch Archer weapon",Button.Rise=>"Climb spectator camera",Button.Descend=>"Lower spectator camera",_=>id.ToString()},
                            capture==id?"Press a key":Key(id),()=>capture=id);
                    break;
            }
            return found;
        }
    }
}
