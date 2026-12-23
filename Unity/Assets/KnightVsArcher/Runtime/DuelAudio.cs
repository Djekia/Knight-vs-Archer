
using System.Collections.Generic;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelAudio
    {
        private readonly Dictionary<string,AudioClip> sounds=new();
        private readonly AudioSource combat,music,battle,wind,step;
        private float blend,duck,musicGain,atmosphere;
        internal bool SongsLoaded=>music.clip&&battle.clip&&music.clip.length>120&&battle.clip.length>120;
        private readonly AudioSource[] impacts=new AudioSource[16];
        private readonly AudioClip swordImpact,pollaxeImpact;
        private readonly int swordStart,pollaxeStart;
        private int nextImpact,variation;
        private float impactVolume;
        private bool rain,menuPaused,battlePaused;
        internal string MusicStatus=>$"Menu {music.isPlaying} at {music.time:F2}s gain {music.volume:F3}, battle {battle.isPlaying} at {battle.time:F2}s gain {battle.volume:F3}";
        internal AudioClip LastMeleeClip {get;private set;}
        internal bool RecordedImpactsLoaded=>swordImpact&&pollaxeImpact;
        internal float PollaxeLeadIn=>pollaxeImpact?pollaxeStart/(float)pollaxeImpact.frequency:0;
        internal AudioClip Cue(string key)=>sounds[key];
        internal bool BardPlaying=true;
        private float bardLevel=1;
        internal static string ResultCue(Side role,Side? winner)
            =>!winner.HasValue?"finish":role==Side.Spectator||winner==role?"victory":"defeat";

        // Short brass calls, with a softer open fifth beneath the last note.
        private static AudioClip Cadence(bool win)
        {
            const int rate=24000;
            var samples=new float[rate*2];
            void Note(float at,float hz,float duration,float gain)
            {
                int offset=(int)(at*rate);
                double phase=0;
                for(int i=0;i<duration*rate;i++){
                    float t=i/(float)rate;
                    phase+=2*System.Math.PI*hz/rate*(1-.021*System.Math.Exp(-62*t)+.002*System.Math.Sin(31*t));
                    float env=Mathf.SmoothStep(0,1,t/.043f)*Mathf.SmoothStep(0,1,(duration-t)/.24f);
                    float p=(float)phase;
                    float body=.63f*Mathf.Sin(p)+.23f*Mathf.Sin(2*p)+.1f*Mathf.Sin(3*p)+.04f*Mathf.Sin(4*p);
                    samples[offset+i]+=body*env*gain*Mathf.Exp(-t*.87f);
                }
            }
            if(win){
                Note(.12f,293.66f,.30f,.49f);Note(.31f,440,.30f,.48f);
                Note(.51f,587.33f,.86f,.46f);Note(.52f,369.99f,.83f,.23f);Note(.53f,146.83f,.96f,.36f);
            }else{
                Note(.05f,196,.49f,.48f);Note(.33f,155.56f,.54f,.48f);
                Note(.67f,130.81f,1.05f,.50f);Note(.69f,65.41f,1.09f,.45f);
            }
            for(int i=2033;i<samples.Length;i++)samples[i]+=samples[i-2033]*.14f;
            return Make(win?"Victory":"Defeat",samples);
        }
        private static AudioClip FallSound()
        {
            var samples=new float[15840];
            var rnd=new System.Random(829);
            float low=0,phase=0;
            for(int i=0;i<samples.Length;i++){
                float t=i/24000f;
                low=Mathf.Lerp(low,(float)rnd.NextDouble()*2-1,.21f);
                phase+=(56+93*Mathf.Exp(-54*t))*Mathf.PI*2/24000;
                float thud=Mathf.Sin(phase)*.65f*Mathf.Exp(-16*t);
                float rustle=low*(1.25f*Mathf.Exp(-9*t)+.55f*Mathf.Exp(-29*Mathf.Abs(t-.17f)));
                samples[i]=(float)System.Math.Tanh(thud+rustle)*Mathf.Min(1,t*240);
            }
            return Make("Fall",samples);
        }
        public DuelAudio(Transform parent)
        {
            var root=DuelMeshes.Group("Arena mixer",parent);
            combat=root.gameObject.AddComponent<AudioSource>();
            step=root.gameObject.AddComponent<AudioSource>();
            music=root.gameObject.AddComponent<AudioSource>();
            battle=DuelMeshes.Group("Bard music",root).gameObject.AddComponent<AudioSource>();
            battle.dopplerLevel=0;
            battle.rolloffMode=AudioRolloffMode.Linear;
            battle.minDistance=3;
            battle.maxDistance=32;
            wind=root.gameObject.AddComponent<AudioSource>();
            for(int i=0;i<impacts.Length;i++){
                var source=DuelMeshes.Group("Impact voice "+(i+1),root).gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=.76f;
                source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Logarithmic;
                source.minDistance=3.2f;
                source.maxDistance=45;
                source.priority=88;source.reverbZoneMix=.28f;
                impacts[i]=source;
            }
            swordImpact=Resources.Load<AudioClip>("CombatAudio/SwordMetal");
            pollaxeImpact=Resources.Load<AudioClip>("CombatAudio/PollaxeHit");
            swordStart=LeadIn(swordImpact);pollaxeStart=LeadIn(pollaxeImpact);
            sounds["release"]=Clip("String release",.17f,270,126,.55f,.35f,.5f);
            sounds["swing"]=Clip("Weapon sweep",.22f,134,74,.07f,.69f,.64f);
            sounds["axe-swing"]=Clip("Pollaxe sweep",.25f,106,48,.18f,.65f,.39f);
            sounds["punch"]=Clip("Fist impact",.155f,176,48,.72f,.36f,.24f);
            sounds["haft"]=Clip("Haft impact",.19f,142,59,.54f,.42f,.21f);
            sounds["shield"]=Clip("Arrow on steel",.39f,1180,823,.48f,.46f,.52f);
            sounds["steel"]=Clip("Steel hit",.32f,740,421,.35f,.43f,.27f);
            sounds["wood"]=Clip("Arrow hits timber",.16f,151,66,.53f,.44f,.18f);
            sounds["step"]=Clip("Boot on ground",.15f,92,53,.13f,.43f,.77f);
            sounds["stone-step"]=Clip("Heel on stone",.126f,158,65,.21f,.39f,.66f);
            sounds["earth-step"]=Clip("Boot on soil",.19f,86,41,.08f,.53f,.82f);
            sounds["equip"]=Clip("Gear swap",.29f,216,176,.14f,.50f,.14f);
            sounds["whoosh"]=Clip("Close arrow",.18f,710,120,.04f,.61f,.75f);
            sounds["fall"]=FallSound();
            sounds["victory"]=Cadence(true);sounds["defeat"]=Cadence(false);
            sounds["finish"]=Clip("Round end",1.2f,146.83f,146.83f,.37f,0,.87f);
            sounds["supply"]=Clip("Provisions",.49f,523,784,.28f,.024f,.27f);
            sounds["snap"]=Clip("Guard snap",.26f,1156,1037,.23f,.15f,.81f);
            sounds["land"]=Clip("Landing",.25f,96,39,.39f,.46f,.45f);
            sounds["cloth"]=Clip("Cloth movement",.26f,168,82,.02f,.44f,.37f);
            sounds["wind"]=Bed("Wind",false);
            sounds["rain"]=Bed("Rain",true);
            music.clip=Resources.Load<AudioClip>("CombatAudio/MedievalDream");
            battle.clip=Resources.Load<AudioClip>("CombatAudio/MedievalStory");
            music.loop=battle.loop=true;
            music.volume=battle.volume=0;
            music.reverbZoneMix=battle.reverbZoneMix=wind.reverbZoneMix=0;
            if(music.clip)music.Play();
            wind.loop=true;wind.clip=sounds["wind"];wind.Play();
        }
        public void Apply(DuelSettings s,Weather? weather=null)
        {
            AudioListener.volume=s.master;
            musicGain=s.music;atmosphere=s.ambience;wind.volume=atmosphere*.53f;step.volume=s.ambience*.44f;
            combat.volume=s.combat*.70f;impactVolume=s.combat*.76f;
            if(rain!=((weather??s.weather)==Weather.Rain)){
                rain=!rain;wind.clip=sounds[rain?"rain":"wind"];wind.Play();
            }
        }
        internal float SongTime {get;private set;}
        private void FollowRecording(float dt)
        {
            if(!battle.clip||!battle.isPlaying)return;
            // Interpolate between audio buffer updates, snapping only on a seek or loop.
            float sample=battle.timeSamples/(float)battle.clip.frequency;
            float next=SongTime+dt;
            SongTime=Mathf.Abs(sample-next)>.14f?sample:Mathf.MoveTowards(next,sample,dt*.095f);
        }
        private float bardGain=1;
        internal static float BardGain(float distance)=>Mathf.SmoothStep(1.32f,1f,Mathf.InverseLerp(3.5f,10f,distance));
        internal void LocateBard(Vector3 source,Vector3 listener)
        {
            battle.transform.position=source;
            // Pull the existing stereo recording toward the stage as the listener approaches.
            float distance=Vector3.Distance(listener,source);
            bardGain=BardGain(distance);
            battle.spatialBlend=.68f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(15,3,distance));
        }
        public void Mix(float dt,bool menu,bool quiet)
        {
            FollowRecording(dt);
            blend=Mathf.MoveTowards(blend,menu?0:1,dt*.67f);
            duck=Mathf.MoveTowards(duck,quiet?.42f:0,dt*1.23f);
            float gain=musicGain*(1-duck);
            music.volume=gain*.56f*Mathf.Cos(blend*Mathf.PI*.5f);
            bardLevel=Mathf.MoveTowards(bardLevel,BardPlaying?1:0,dt*2.6f);
            battle.volume=gain*.64f*bardGain*bardLevel*Mathf.Sin(blend*Mathf.PI*.5f);
            wind.volume=atmosphere*(menu?.17f:rain?.57f:.46f);
            if(menu&&blend==0&&battle.isPlaying){battle.Pause();battlePaused=true;}
            if(!menu&&battle.clip&&!battle.isPlaying){
                if(battlePaused)battle.UnPause();else battle.Play();
                battlePaused=false;
            }
            if(!menu&&blend==1&&music.isPlaying){music.Pause();menuPaused=true;}
            if(menu&&menuPaused){music.UnPause();menuPaused=false;}
        }
        public void Play(string key,float volume=1)
        {
            if(!sounds.TryGetValue(key,out AudioClip clip))return;
            var track=key=="step"?step:combat;
            track.PlayOneShot(clip,Mathf.Clamp01(volume));
        }
        public void Footfall(Vector3 sole,float speed,Venue venue,bool left)
        {
            bool stone=venue==Venue.CastleCourtyard||venue==Venue.AshenRuins;
            float pace=Mathf.InverseLerp(1.45f,6,speed);
            PlayAt(sounds[stone?"stone-step":"earth-step"],sole,.19f+pace*.28f,
                pitch:(left?.93f:1.02f)+pace*.09f);
        }
        public void ClearImpacts()
        {
            foreach(var voice in impacts)voice.Stop();
            LastMeleeClip=null;
        }
        public void Swing(Side attacker,Technique move,Vector3 point)
        {
            if(attacker==Side.Elmin){PlayAt(sounds["swing"],point,.3f,pitch:1.5f);return;}
            bool polearm=attacker is Side.Mercenary or Side.Axeman;
            PlayAt(sounds[polearm?"axe-swing":"swing"],point,move==Technique.Heavy?.73f:.49f,
                pitch:move==Technique.Quick?1.17f:move==Technique.Heavy?.88f:1f);
        }
        public void MeleeImpact(Side attacker,Technique move,bool metal,Vector3 point)
        {
            if(attacker==Side.Elmin){
                LastMeleeClip=sounds["punch"];
                PlayAt(LastMeleeClip,point,move==Technique.Heavy?.95f:.76f,pitch:move==Technique.Quick?1.16f:.94f);
                if(metal)PlayAt(sounds["haft"],point,.32f);
                return;
            }
            bool haft=(attacker is Side.Mercenary or Side.Axeman)&&move==Technique.Bash;
            bool axe=(attacker is Side.Mercenary or Side.Axeman)&&!haft;
            AudioClip clip=haft?sounds["haft"]:axe?pollaxeImpact:swordImpact;
            int offset=haft?0:axe?pollaxeStart:swordStart;
            if(!clip){
                clip=sounds[metal?"steel":"wood"];
                offset=0;
            }
            float pitch=.95f+(variation++%7)*.017f;
            float gain=metal?.92f:axe?.83f:.72f;
            if(move==Technique.Heavy)gain+=.05f;
            duck=.55f;
            LastMeleeClip=clip;
            PlayAt(clip,point,gain,offset,pitch);
        }
        public void SurfaceImpact(string key,Vector3 point)
        {
            if(sounds.TryGetValue(key,out AudioClip clip)){
                duck=Mathf.Max(.35f,duck);
                PlayAt(clip,point,.72f,pitch:.94f+(variation++%7)*.02f);
            }
        }
        private void PlayAt(AudioClip clip,Vector3 point,float gain,int offset=0,float pitch=1)
        {
            AudioSource voice=impacts[nextImpact];
            for(int i=0;i<impacts.Length;i++){
                int slot=(nextImpact+i)%impacts.Length;
                if(impacts[slot].isPlaying)continue;
                nextImpact=slot;
                voice=impacts[slot];
                break;
            }
            nextImpact=(nextImpact+1)%impacts.Length;
            voice.Stop();
            voice.transform.position=point;
            voice.clip=clip;
            voice.volume=Mathf.Clamp01(gain)*impactVolume;
            voice.pitch=pitch;
            voice.timeSamples=offset;
            voice.Play();
        }
        private static int LeadIn(AudioClip clip)
        {
            if(!clip||clip.loadState!=AudioDataLoadState.Loaded)return 0;
            int frames=Mathf.Min(clip.samples,(int)(clip.frequency*.66f));
            if(frames<=0)return 0;
            float[] samples=new float[frames*clip.channels];
            if(!clip.GetData(samples,0))return 0;
            float peak=0;
            foreach(float sample in samples)peak=Mathf.Max(peak,Mathf.Abs(sample));
            float threshold=Mathf.Max(.012f,.034f*peak);
            for(int i=0;i<samples.Length;i++)
                if(Mathf.Abs(samples[i])>=threshold)
                    return Mathf.Max(0,i/clip.channels-(int)(clip.frequency*.012f));
            return 0;
        }
        private static AudioClip Clip(string name,float duration,float start,float end,float harmonics,float noise,float lowPass)
        {
            int n=Mathf.CeilToInt(duration*24000);
            var samples=new float[n];
            var random=new System.Random(name.Length*1973);
            float phase=0,filtered=0;
            for(int i=0;i<n;i++){
                float t=i/(float)n;
                phase+=2*Mathf.PI*Mathf.Lerp(start,end,t)/24000;
                filtered=Mathf.Lerp(filtered,(float)random.NextDouble()*2-1,lowPass);
                float ring=Mathf.Sin(phase)+.30f*Mathf.Sin(phase*2.77f)+.18f*Mathf.Sin(phase*4.17f);
                float envelope=Mathf.Min(1,i/160f)*Mathf.Exp(-5*t)*(1-t);
                samples[i]=(harmonics*ring+noise*filtered)*envelope*.67f;
            }
            return Make(name,samples);
        }
        private static AudioClip Bed(string name,bool rain)
        {
            var random=new System.Random(8227);
            var samples=new float[24000*13];float lp=0,low=0;
            for(int i=0;i<samples.Length;i++){
                float r=(float)random.NextDouble()*2-1;
                lp=Mathf.Lerp(lp,r,rain?.246f:.023f);
                float t=i/(float)samples.Length;
                low=Mathf.Lerp(low,lp,.006f);
                float seam=Mathf.Min(1,Mathf.Min(t,1-t)*280);
                float gust=.67f+.18f*Mathf.Sin(t*Mathf.PI*6)+.14f*Mathf.Sin(t*Mathf.PI*10+.45f);
                samples[i]=(rain?lp*.48f+low*.75f:low*1.31f+lp*.23f)*seam*gust;
            }
            return Make(name,samples);
        }
        private static AudioClip Make(string name,float[] samples)
        {
            var clip=AudioClip.Create(name,samples.Length,1,24000,false);clip.SetData(samples,0);return clip;
        }
    }
}
