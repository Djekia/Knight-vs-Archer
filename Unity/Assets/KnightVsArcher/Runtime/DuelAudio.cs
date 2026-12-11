
using System.Collections.Generic;
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelAudio
    {
        private readonly Dictionary<string,AudioClip> sounds=new();
        private readonly AudioSource combat,music,wind,step;
        private readonly AudioSource[] impacts=new AudioSource[8];
        private readonly AudioClip swordImpact,pollaxeImpact;
        private readonly int swordStart,pollaxeStart;
        private int nextImpact,variation;
        private float impactVolume;
        private bool rain;
        internal AudioClip LastMeleeClip {get;private set;}
        internal bool RecordedImpactsLoaded=>swordImpact&&pollaxeImpact;
        internal float PollaxeLeadIn=>pollaxeImpact?pollaxeStart/(float)pollaxeImpact.frequency:0;
        public DuelAudio(Transform parent)
        {
            var root=DuelMeshes.Group("Arena mixer",parent);
            combat=root.gameObject.AddComponent<AudioSource>();
            step=root.gameObject.AddComponent<AudioSource>();
            music=root.gameObject.AddComponent<AudioSource>();
            wind=root.gameObject.AddComponent<AudioSource>();
            for(int i=0;i<impacts.Length;i++){
                var source=DuelMeshes.Group("Impact voice "+(i+1),root).gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=.76f;
                source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Logarithmic;
                source.minDistance=3.2f;
                source.maxDistance=45;
                source.priority=88;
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
            sounds["equip"]=Clip("Gear swap",.29f,216,176,.14f,.50f,.14f);
            sounds["whoosh"]=Clip("Close arrow",.18f,710,120,.04f,.61f,.75f);
            sounds["finish"]=Clip("Round end",1.2f,146.83f,146.83f,.37f,0,.87f);
            sounds["wind"]=Bed("Wind",false);
            sounds["rain"]=Bed("Rain",true);
            music.clip=Score();music.loop=true;music.Play();
            wind.loop=true;wind.clip=sounds["wind"];wind.Play();
        }
        public void Apply(DuelSettings s)
        {
            AudioListener.volume=s.master;
            music.volume=s.music*.63f;wind.volume=s.ambience*.53f;step.volume=s.ambience*.44f;
            combat.volume=s.combat*.70f;impactVolume=s.combat*.76f;
            if(rain!=(s.weather==Weather.Rain)){
                rain=!rain;wind.clip=sounds[rain?"rain":"wind"];wind.Play();
            }
        }
        public void Play(string key,float volume=1)
        {
            if(!sounds.TryGetValue(key,out AudioClip clip))return;
            var track=key=="step"?step:combat;
            track.PlayOneShot(clip,Mathf.Clamp01(volume));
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
            LastMeleeClip=clip;
            PlayAt(clip,point,gain,offset,pitch);
        }
        public void SurfaceImpact(string key,Vector3 point)
        {
            if(sounds.TryGetValue(key,out AudioClip clip))PlayAt(clip,point,.72f);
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
            var samples=new float[72000];float lp=0;
            for(int i=0;i<samples.Length;i++){
                float r=(float)random.NextDouble()*2-1;
                lp=Mathf.Lerp(lp,r,rain?.246f:.023f);
                float t=i/(float)samples.Length;
                float seam=Mathf.Min(1,Mathf.Min(t,1-t)*17);
                samples[i]=lp*(rain?.60f:.40f)*seam*(.81f+.16f*Mathf.Sin(t*Mathf.PI*4));
            }
            return Make(name,samples);
        }
        private static AudioClip Score()
        {
            const int rate=24000;
            var samples=new float[rate*16];
            float[] tones={55,82.5f,110,130.81f,164.81f,196};
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)rate,sum=0;
                for(int j=0;j<tones.Length;j++){
                    float gain=.062f/(1+j*.65f)*(0.48f+0.51f*Mathf.Sin(t*Mathf.PI*.25f+j));
                    sum+=Mathf.Sin(t*tones[j]*Mathf.PI*2f)*gain;
                }
                samples[i]=sum*Mathf.Min(1,Mathf.Min(t,16-t)*2.5f);
            }
            return Make("Stone and string",samples);
        }
        private static AudioClip Make(string name,float[] samples)
        {
            var clip=AudioClip.Create(name,samples.Length,1,24000,false);clip.SetData(samples,0);return clip;
        }
    }
}
