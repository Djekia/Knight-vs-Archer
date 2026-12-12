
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
        public DuelAudio(Transform parent)
        {
            var root=DuelMeshes.Group("Arena mixer",parent);
            combat=root.gameObject.AddComponent<AudioSource>();
            step=root.gameObject.AddComponent<AudioSource>();
            music=root.gameObject.AddComponent<AudioSource>();
            battle=root.gameObject.AddComponent<AudioSource>();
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
            sounds["haft"]=Clip("Haft impact",.19f,142,59,.54f,.42f,.21f);
            sounds["shield"]=Clip("Arrow on steel",.39f,1180,823,.48f,.46f,.52f);
            sounds["steel"]=Clip("Steel hit",.32f,740,421,.35f,.43f,.27f);
            sounds["wood"]=Clip("Arrow hits timber",.16f,151,66,.53f,.44f,.18f);
            sounds["step"]=Clip("Boot on ground",.15f,92,53,.13f,.43f,.77f);
            sounds["stone-step"]=Clip("Heel on stone",.126f,158,65,.21f,.39f,.66f);
            sounds["earth-step"]=Clip("Boot on soil",.19f,86,41,.08f,.53f,.82f);
            sounds["equip"]=Clip("Gear swap",.29f,216,176,.14f,.50f,.14f);
            sounds["whoosh"]=Clip("Close arrow",.18f,710,120,.04f,.61f,.75f);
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
        public void Mix(float dt,bool menu,bool quiet)
        {
            blend=Mathf.MoveTowards(blend,menu?0:1,dt*.67f);
            duck=Mathf.MoveTowards(duck,quiet?.42f:0,dt*1.23f);
            float gain=musicGain*(1-duck);
            music.volume=gain*.56f*Mathf.Cos(blend*Mathf.PI*.5f);
            battle.volume=gain*.64f*Mathf.Sin(blend*Mathf.PI*.5f);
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
            bool polearm=attacker==Side.Mercenary;
            PlayAt(sounds[polearm?"axe-swing":"swing"],point,move==Technique.Heavy?.73f:.49f,
                pitch:move==Technique.Quick?1.17f:move==Technique.Heavy?.88f:1f);
        }
        public void MeleeImpact(Side attacker,Technique move,bool metal,Vector3 point)
        {
            bool haft=attacker==Side.Mercenary&&move==Technique.Bash;
            bool axe=attacker==Side.Mercenary&&!haft;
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
