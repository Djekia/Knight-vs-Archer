
using System;
using UnityEngine;

namespace KnightVsArcher
{
    public enum Side { Knight, Archer, Spectator, Mercenary, Axeman, Swordsman, Crossbowman, Elmin, Lion, Huscarl }
    public enum OpponentChoice { Default, Knight, Archer, Mercenary, Axeman, Swordsman, Crossbowman, Elmin, Lion, Huscarl }
    public enum Venue { CastleCourtyard, PinewoodClearing, TournamentGrounds, AshenRuins }
    public enum Difficulty { Easy, Normal, Hard, Expert }
    public enum ViewMode { ThirdPerson, FirstPerson, Cinematic, Free, Arrow }
    public enum Technique { Horizontal, Vertical, Diagonal, Thrust, Heavy, Quick, Running, Counter, Bash, Reverse, Rising }
    public enum Line { Left, Up, Right, Down }
    public enum Region { Head, Torso, Arm, Leg, Shield }
    public enum Weather { Sunny, Cloudy, Rain, Fog }
    public enum Daylight { Day, Dusk, Night }
    public enum Button { Forward, Back, Left, Right, Sprint, Dodge, Attack, Guard, Vertical, Diagonal, Thrust, Heavy, Quick, Bash, Switch, Camera, Slow, Pause, Reset, Target, Arrow, Rise, Descend, Jump, CancelDraw, LineLeft, LineUp, LineRight, LineDown, Walk }

    [Serializable]
    public class DuelSettings
    {
        public int distance=15, seconds=150, arrows=16, shield=100, rounds=1, graphics=2, bolts=10;
        public static readonly FullScreenMode[] DisplayModes={FullScreenMode.Windowed,FullScreenMode.ExclusiveFullScreen,FullScreenMode.FullScreenWindow};
        public static readonly int[] FrameCaps={15,30,60,120,-1};
        public FullScreenMode displayMode=FullScreenMode.Windowed;
        public bool vSync=true;
        public int fpsCap=60,windowWidth=1280,windowHeight=800;
        public int shadowQuality=2, textureQuality=2;
        public int knightHealth=150, archerHealth=100, knightStamina=100, archerStamina=120;
        [SerializeField] private int healthVersion=1;
        public int huscarlHealth=115, huscarlStamina=115;
        public int lionHealth=135, lionStamina=112;
        public int elminHealth=180, elminStamina=115;
        public int mercenaryHealth=125, mercenaryStamina=115;
        public int axemanHealth=130, axemanStamina=110, swordsmanHealth=105, swordsmanStamina=125, crossbowmanHealth=95, crossbowmanStamina=105;
        public float recovery=1, damage=1, slow=.3f, sensitivity=1, cameraDistance=4.4f, fov=66, shake=.5f;
        public float master=.7f, music=.22f, combat=.8f, ambience=.32f, resolution=1, particles=.8f;
        public float aimSensitivity=.58f;
        public bool friendly=true, fps, fog=true, contact=true, blur, firstPerson, shadows=true, antialias=true;
        public Side role=Side.Knight;
        public OpponentChoice opponent=OpponentChoice.Default;
        public Venue venue=Venue.CastleCourtyard;
        public Difficulty difficulty=Difficulty.Normal;
        public Weather weather=Weather.Cloudy;
        public Daylight daylight=Daylight.Day;
        public KeyCode[] bindings=StandardKeys();
        public static KeyCode[] StandardKeys() => new[] { KeyCode.W,KeyCode.S,KeyCode.A,KeyCode.D,KeyCode.LeftShift,KeyCode.LeftControl,KeyCode.Mouse0,KeyCode.Mouse1,
            KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4,KeyCode.Alpha5,KeyCode.F,KeyCode.Q,KeyCode.C,KeyCode.V,KeyCode.Escape,KeyCode.R,KeyCode.T,KeyCode.X,KeyCode.E,KeyCode.Z,
            KeyCode.Space,KeyCode.G,KeyCode.LeftArrow,KeyCode.UpArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.LeftAlt };
        public static KeyCode[] MigrateKeys(KeyCode[] saved)
        {
            var defaults=StandardKeys();
            if(saved==null||saved.Length>=defaults.Length)return saved?.Length==defaults.Length?saved:defaults;
            Array.Copy(saved,defaults,saved.Length);
            if(saved.Length<=(int)Button.Jump&&defaults[(int)Button.Dodge]==KeyCode.Space)defaults[(int)Button.Dodge]=KeyCode.LeftControl;
            for(int i=saved.Length;i<defaults.Length;i++)
                if(Array.IndexOf(defaults,defaults[i],0,i)>=0)
                    defaults[i]=Array.Find(new[]{KeyCode.LeftAlt,KeyCode.RightControl,KeyCode.H,KeyCode.J,KeyCode.K,KeyCode.L},k=>Array.IndexOf(defaults,k)<0);
            return defaults;
        }
        public static DuelSettings Read()=>FromSaved(PlayerPrefs.GetString("KVA-settings-v1","{}"));
        internal static DuelSettings FromSaved(string json)
        {
            var value=new DuelSettings{healthVersion=0};
            try { JsonUtility.FromJsonOverwrite(json,value); }
            catch (ArgumentException) { value=new DuelSettings(); }
            // Pre-1.9.1 saves wrote the old default alongside custom values.
            if(value.healthVersion==0&&value.elminHealth==150)value.elminHealth=180;
            value.healthVersion=1;
            if(Array.IndexOf(DisplayModes,value.displayMode)<0)value.displayMode=FullScreenMode.Windowed;
            if(Array.IndexOf(FrameCaps,value.fpsCap)<0)value.fpsCap=60;
            value.bindings=MigrateKeys(value.bindings);
            if(value.distance!=5&&value.distance!=15&&value.distance!=20) value.distance=15;
            return value;
        }
        public void RestoreDefaults()
        {
            // The armory holds a reference to this instance. Keep it and replace all saved fields.
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new DuelSettings()),this);
        }
        public void Save() { PlayerPrefs.SetString("KVA-settings-v1",JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public DuelSettings Snapshot() => JsonUtility.FromJson<DuelSettings>(JsonUtility.ToJson(this));
        public KeyCode Key(Button button) => bindings[(int)button];
    }

    public readonly struct Strike
    {
        public readonly string Name;
        public readonly float Damage, Cost, Wind, Active, Recovery, Reach, StartAngle, EndAngle, StartY, EndY;
        public readonly bool Poke;
        public Strike(string name,float dmg,float cost,float wind,float active,float recovery,float reach,float a,float b,float y,float z,bool poke=false)
        {Name=name;Damage=dmg;Cost=cost;Wind=wind;Active=active;Recovery=recovery;Reach=reach;StartAngle=a;EndAngle=b;StartY=y;EndY=z;Poke=poke;}
        public float Duration=>Wind+Active+Recovery;
    }

    public static class DuelRules
    {
        public static Line Direction(Technique t)=>t switch {
            Technique.Vertical or Technique.Heavy=>Line.Up,
            Technique.Reverse or Technique.Quick=>Line.Right,
            Technique.Rising or Technique.Thrust or Technique.Counter or Technique.Bash=>Line.Down,
            _=>Line.Left
        };
        public static Technique Cut(Line line)=>line switch {
            Line.Up=>Technique.Vertical,Line.Right=>Technique.Reverse,Line.Down=>Technique.Rising,_=>Technique.Horizontal
        };
        // Wind-up telegraph: before the active swing the weapon is held toward the
        // guard line (right, left, up or down) so the defender can read the cut.
        public readonly struct Cue
        {
            public readonly float Angle,Height;
            public Cue(float angle,float height){Angle=angle;Height=height;}
        }
        public static Cue Windup(Line line)=>line switch {
            Line.Up=>new Cue(0,2.50f),Line.Down=>new Cue(0,.38f),Line.Left=>new Cue(-95,1.50f),_=>new Cue(95,1.50f),
        };
        // Ready stance: while a cut direction is selected the weapon rests canted toward it.
        public static Cue Stance(Line line)=>line switch {
            Line.Up=>new Cue(0,2.10f),Line.Down=>new Cue(0,.52f),Line.Left=>new Cue(-74,1.44f),_=>new Cue(74,1.44f),
        };
        public static readonly Strike[] Moves={
            new("Horizontal slash",30,14,.25f,.19f,.32f,1.79f,-86,81,1.40f,1.34f),
            new("Vertical slash",40,16,.32f,.18f,.37f,1.79f,-8,7,2.42f,.55f),
            new("Diagonal slash",35,14,.26f,.18f,.33f,1.81f,-63,51,2.12f,.73f),
            new("Thrust",28,11,.22f,.18f,.28f,2.13f,0,0,1.49f,1.48f,true),
            new("Heavy cut",48,29,.46f,.24f,.51f,1.88f,93,-67,2.16f,.74f),
            new("Quick cut",19,10,.13f,.16f,.22f,1.57f,63,-37,1.25f,1.41f),
            new("Running cut",39,24,.24f,.20f,.43f,2.0f,-74,63,1.69f,1.24f),
            new("Riposte",36,11,.12f,.18f,.27f,2.01f,-8,9,1.50f,1.62f,true),
            new("Shield bash",16,20,.18f,.17f,.37f,1.34f,-10,10,1.27f,1.32f),
            new("Right cut",30,14,.24f,.19f,.32f,1.79f,86,-81,1.40f,1.34f),
            new("Rising cut",27,13,.23f,.18f,.34f,1.70f,15,-12,.46f,1.65f),
        };
        private static readonly Strike[] PollaxeMoves={
            new("Pollaxe sweep",37,16,.285f,.22f,.40f,2.0f,-82,79,1.48f,1.26f),
            new("Overhead chop",46,22,.385f,.22f,.49f,1.99f,-12,10,2.52f,.44f),
            new("Diagonal hew",40,19,.32f,.205f,.43f,2.01f,-65,62,2.17f,.72f),
            new("Spike thrust",36,13,.225f,.18f,.33f,2.44f,-3,4,1.49f,1.38f,true),
            new("Heavy pollaxe blow",52,32,.50f,.23f,.57f,2.03f,65,-62,2.28f,.56f),
            new("Short chop",28,11,.14f,.16f,.245f,1.72f,48,-46,1.40f,1.24f),
            new("Charging hew",43,27,.30f,.22f,.47f,2.10f,-66,42,1.67f,1.22f),
            new("Pollaxe riposte",39,13,.14f,.185f,.36f,2.36f,-13,7,1.48f,1.52f,true),
            new("Butt strike",23,15,.185f,.15f,.28f,1.33f,-12,15,1.30f,1.20f,true),
            new("Right sweep",37,16,.285f,.22f,.40f,2.0f,82,-79,1.48f,1.26f),
            new("Rising hew",31,16,.275f,.21f,.38f,1.88f,15,-12,.48f,1.74f),
        };
        private static readonly Strike[] AxeMoves={
            new("Axe sweep",32,13,.24f,.19f,.31f,1.62f,-84,80,1.42f,1.32f),
            new("Overhead chop",42,17,.31f,.18f,.36f,1.62f,-8,7,2.36f,.62f),
            new("Diagonal hew",36,14,.26f,.18f,.33f,1.64f,-62,52,2.06f,.78f),
            new("Axe thrust",26,10,.21f,.17f,.27f,1.86f,0,0,1.47f,1.46f,true),
            new("Heavy axe blow",50,28,.45f,.23f,.50f,1.70f,90,-66,2.12f,.78f),
            new("Quick chop",20,9,.13f,.15f,.21f,1.46f,60,-38,1.30f,1.40f),
            new("Charging chop",38,23,.24f,.20f,.42f,1.80f,-72,62,1.66f,1.26f),
            new("Axe riposte",34,11,.12f,.18f,.27f,1.78f,-8,9,1.50f,1.60f,true),
            new("Shield bash",16,19,.18f,.17f,.36f,1.30f,-10,10,1.27f,1.32f),
            new("Right sweep",32,13,.24f,.19f,.31f,1.62f,84,-80,1.42f,1.32f),
            new("Rising cut",28,12,.23f,.18f,.33f,1.56f,15,-12,.50f,1.62f),
        };
        private static readonly Strike[] FalchionMoves={
            new("Falchion slash",27,11,.20f,.17f,.26f,1.72f,-86,81,1.40f,1.34f),
            new("Falling cut",35,13,.25f,.17f,.30f,1.72f,-8,7,2.38f,.60f),
            new("Diagonal slash",31,11,.21f,.17f,.27f,1.74f,-63,51,2.10f,.76f),
            new("Lunge",25,9,.19f,.17f,.24f,2.02f,0,0,1.49f,1.48f,true),
            new("Heavy falchion cut",44,24,.38f,.21f,.42f,1.80f,93,-67,2.14f,.78f),
            new("Snap cut",18,8,.11f,.14f,.19f,1.52f,63,-37,1.27f,1.41f),
            new("Running slash",35,20,.21f,.19f,.36f,1.92f,-74,63,1.69f,1.24f),
            new("Riposte",33,10,.11f,.17f,.24f,1.94f,-8,9,1.50f,1.62f,true),
            new("Pommel strike",14,16,.16f,.16f,.30f,1.22f,-10,10,1.30f,1.34f,true),
            new("Right slash",27,11,.20f,.17f,.26f,1.72f,86,-81,1.40f,1.34f),
            new("Rising slash",25,10,.20f,.17f,.28f,1.64f,15,-12,.48f,1.64f),
        };
        private static readonly Strike[] Fists={
            new("Left hook",24,10,.16f,.16f,.25f,1.01f,-52,22,1.46f,1.55f),
            new("Overhand",34,16,.27f,.18f,.34f,1.04f,22,-6,1.89f,1.38f),
            new("Liver shot",26,13,.19f,.16f,.28f,.98f,-38,8,1.32f,1.17f),
            new("Cross",25,12,.16f,.16f,.27f,1.09f,10,0,1.52f,1.55f,true),
            new("Haymaker",42,25,.37f,.21f,.47f,1.06f,64,-31,1.60f,1.52f),
            new("Jab",14,7,.09f,.13f,.20f,1.02f,-12,0,1.55f,1.58f,true),
            new("Rush",32,24,.22f,.19f,.41f,1.11f,18,-5,1.38f,1.58f),
            new("Check hook",33,9,.10f,.16f,.24f,1.06f,-42,12,1.41f,1.64f),
            new("Two-hand shove",12,19,.17f,.16f,.36f,.98f,0,0,1.28f,1.35f,true),
            new("Right hook",25,11,.17f,.16f,.25f,1.01f,52,-22,1.46f,1.55f),
            new("Uppercut",30,14,.21f,.17f,.30f,.98f,13,-4,1.06f,1.78f)
        };
        public static Strike Move(Side side,Technique technique)=>(side switch {
            Side.Elmin=>Fists,Side.Mercenary=>PollaxeMoves,Side.Axeman=>AxeMoves,Side.Swordsman or Side.Huscarl=>FalchionMoves,_=>Moves})[(int)technique];
        public static bool Ranged(Side side)=>side is Side.Archer or Side.Crossbowman;
        public static bool Shielded(Side side)=>side is Side.Lion or Side.Knight or Side.Axeman;
        public static bool CanBash(Side side)=>side is Side.Huscarl or Side.Lion or Side.Elmin or Side.Mercenary or Side.Swordsman or Side.Axeman or Side.Knight;
        public static Side GetRival(Side role,OpponentChoice option)
        {
            Side fallback=role switch {
                Side.Knight or Side.Axeman or Side.Crossbowman or Side.Spectator=>Side.Archer,
                _=>Side.Knight,
            };
            if(option==OpponentChoice.Default)return fallback;
            Side selected=option switch {
                OpponentChoice.Huscarl=>Side.Huscarl,OpponentChoice.Lion=>Side.Lion,OpponentChoice.Elmin=>Side.Elmin,OpponentChoice.Knight=>Side.Knight,OpponentChoice.Archer=>Side.Archer,OpponentChoice.Mercenary=>Side.Mercenary,
                OpponentChoice.Axeman=>Side.Axeman,OpponentChoice.Swordsman=>Side.Swordsman,OpponentChoice.Crossbowman=>Side.Crossbowman,
                _=>fallback
            };
            return selected==role||role==Side.Spectator&&selected==Side.Knight?fallback:selected;
        }
        public static readonly float[] Reaction={.34f,.22f,.145f,.105f};
        public static readonly float[] Error={.095f,.054f,.031f,.017f};
        public static readonly float[] Mistake={.33f,.19f,.10f,.065f};
        public static readonly string[] Venues={"Castle Courtyard","Pinewood Clearing","Tournament Grounds","Ashen Ruins"};
        public static Vector3 Flat(Vector3 v)=>new(v.x,0,v.z);
        public static float Yaw(Vector3 v)=>Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
        public static Vector3 Axis(float yaw)=>Quaternion.Euler(0,yaw,0)*Vector3.forward;
        public static float Speed(float draw)=>Mathf.Lerp(17,57,Mathf.Pow(Mathf.Clamp01(draw),.82f));
        // The crossbow trades a long reload for a flat, armour-piercing bolt.
        public static float BoltSpeed(float draw)=>Mathf.Lerp(24,48,Mathf.Pow(Mathf.Clamp01(draw),1.15f));
        public static float GravityScale(Side side)=>side==Side.Crossbowman?.55f:1;
        public static float Drag(Side side)=>side==Side.Crossbowman?.030f:.063f;
        public static float Armor(Side side,Region location)=>side switch {
            Side.Elmin=>0,
            Side.Lion=>location switch {Region.Head=>.48f,Region.Torso=>.37f,Region.Arm=>.26f,_=>.30f},
            Side.Knight=>location switch {Region.Head=>.51f,Region.Torso=>.48f,Region.Arm=>.29f,_=>.33f},
            Side.Mercenary=>location switch {Region.Head=>.44f,Region.Torso=>.36f,Region.Arm=>.24f,_=>.29f},
            Side.Axeman=>location switch {Region.Head=>.40f,Region.Torso=>.33f,Region.Arm=>.22f,_=>.27f},
            Side.Huscarl=>location switch {Region.Head=>.39f,Region.Torso=>.20f,Region.Arm=>.16f,_=>.12f},
            Side.Swordsman=>location switch {Region.Head=>.12f,Region.Torso=>.22f,Region.Arm=>.12f,_=>.14f},
            Side.Crossbowman=>location switch {Region.Head=>.10f,Region.Torso=>.20f,Region.Arm=>.11f,_=>.13f},
            _=>location switch {Region.Head=>.09f,Region.Torso=>.19f,Region.Arm=>.10f,_=>.12f},
        };
        public static float ArrowDamage(float speed,float angle,Region location,Side side,float pierce=0)
        {
            float locationMultiplier=location switch {Region.Head=>1.95f,Region.Arm=>.48f,Region.Leg=>.56f,_=>1};
            return (7+speed*.64f)*locationMultiplier*(1-Armor(side,location)*(1-pierce))*Mathf.Lerp(.53f,1,angle);
        }
        public static string Clock(float seconds)
        {
            int s=Mathf.Max(0,Mathf.FloorToInt(seconds));
            return $"{s/60}:{s%60:00}";
        }
    }
    public sealed class Gauntlet
    {
        public const int Length=4;
        public readonly Side Hero;
        public int Stage {get;private set;}
        public int Cleared {get;private set;}
        public int StaminaBonus {get;private set;}
        public float Health {get;private set;}=1;
        public float Elapsed {get;private set;}
        public int Score {get;private set;}
        public bool Finished=>Cleared==Length;
        public bool AtCamp=>Cleared>Stage&&!Finished;
        public string Title=>Stage switch {0=>"The lists",1=>"The forest road",2=>"The broken watch",_=>"The last gate"};
        public Gauntlet(Side hero){Hero=hero;}
        public void Configure(DuelSettings s)
        {
            s.venue=Stage switch {0=>Venue.TournamentGrounds,1=>Venue.PinewoodClearing,2=>Venue.AshenRuins,_=>Venue.CastleCourtyard};
            s.weather=Stage switch {0=>Weather.Sunny,1=>Weather.Fog,2=>Weather.Rain,_=>Weather.Cloudy};
            s.daylight=Stage>=2?Daylight.Dusk:Daylight.Day;
            s.distance=Stage switch {0=>10,1=>20,2=>15,_=>13};
            s.rounds=1;s.seconds=120;
            s.difficulty=(Difficulty)Mathf.Clamp((int)s.difficulty+(Stage==0?-1:Stage==3?1:0),0,3);
            s.opponent=Hero switch {
                Side.Huscarl=>Stage switch {0=>OpponentChoice.Swordsman,1=>OpponentChoice.Crossbowman,2=>OpponentChoice.Mercenary,_=>OpponentChoice.Lion},
                Side.Lion=>Stage switch {0=>OpponentChoice.Axeman,1=>OpponentChoice.Archer,2=>OpponentChoice.Mercenary,_=>OpponentChoice.Knight},
                Side.Knight=>Stage%2==0?OpponentChoice.Mercenary:OpponentChoice.Archer,
                Side.Archer=>Stage%2==0?OpponentChoice.Mercenary:OpponentChoice.Knight,
                Side.Mercenary=>Stage%2==0?OpponentChoice.Knight:OpponentChoice.Archer,
                Side.Axeman=>Stage%2==0?OpponentChoice.Swordsman:OpponentChoice.Archer,
                Side.Swordsman=>Stage%2==0?OpponentChoice.Axeman:OpponentChoice.Crossbowman,
                _=>Stage%2==0?OpponentChoice.Knight:OpponentChoice.Swordsman
            };
        }
        public void Enter(Fighter player,Fighter enemy)
        {
            player.Health=Mathf.Max(1,Mathf.Round(player.MaxHealth*Health));
            player.MaxEnergy+=StaminaBonus;player.Energy=player.MaxEnergy;
            enemy.MaxHealth=enemy.Health=Mathf.Round(enemy.MaxHealth*(.76f+Stage*.12f));
        }
        public void Resolve(bool won,float seconds,Fighter player)
        {
            Elapsed+=seconds;
            if(!won)return;
            Cleared++;
            Health=player.Health/player.MaxHealth;
            Score+=1000+Mathf.RoundToInt(Health*300+Mathf.Max(0,120-seconds)*3);
        }
        public void Advance(bool rest)
        {
            if(!AtCamp)return;
            Health=Mathf.Min(1,Health+(rest?.50f:.18f));
            if(!rest)StaminaBonus+=15;
            Stage++;
        }
    }

    public struct Intent
    {
        public Vector3 Move, Aim;
        public float Yaw;
        public bool Walk, Orbit, Sprint, Guard, Dodge, Draw, Release, Swap, Jump, AimHeld, CancelDraw;
        public Technique? Strike;
        public Line GuardLine;
    }
    public struct RoundStats
    {
        public int HeadHits,ArmHits,LegHits,Damage, Fired, Landed, Blocked, Dodged, Hits;
        public readonly string Accuracy => Fired==0 ? "—" : $"{Mathf.RoundToInt(100f*Landed/Fired)}%";
    }
}
