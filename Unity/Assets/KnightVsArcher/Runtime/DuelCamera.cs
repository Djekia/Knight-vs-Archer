
using UnityEngine;

namespace KnightVsArcher
{
    public sealed class DuelCamera
    {
        public Camera Camera {get;}
        public ViewMode Mode {get;private set;}
        public bool Lock {get;set;}
        public bool Aiming {get;set;}
        public float Yaw,Pitch;
        private Vector3 free,follow,look;
        private float cuts,kick,boom;
        private int shot;
        private bool snap;
        private readonly DuelGame game;
        public DuelCamera(DuelGame game,Camera camera){this.game=game;Camera=camera;}
        public void Reset(Side side)
        {
            Mode=side==Side.Spectator?ViewMode.Cinematic:game.Settings.firstPerson?ViewMode.FirstPerson:ViewMode.ThirdPerson;
            bool right=game.Right?.Side==side,ranged=DuelRules.Ranged(side);
            Yaw=right?180+(ranged&&Mode==ViewMode.ThirdPerson?Mathf.Asin(.78f/game.Rules.distance)*Mathf.Rad2Deg:0):0;
            Pitch=ranged?-.24f:.27f;
            Lock=!ranged&&side!=Side.Spectator;Aiming=false;kick=cuts=0;shot=0;snap=true;
            boom=game.Settings.cameraDistance;free=Camera.transform.position;
        }
        public void Flip()
        {
            if(game.Role==Side.Spectator) {
                Mode=Mode==ViewMode.Free?ViewMode.Cinematic:ViewMode.Free;
                free=Camera.transform.position;Yaw=Camera.transform.eulerAngles.y;
                Pitch=Camera.transform.eulerAngles.x>180?Camera.transform.eulerAngles.x-360:Camera.transform.eulerAngles.x;
            } else Mode=Mode==ViewMode.FirstPerson?ViewMode.ThirdPerson:ViewMode.FirstPerson;
            snap=true;
        }
        public void Arrow()
        {
            Mode=Mode==ViewMode.Arrow?game.Role==Side.Spectator?ViewMode.Cinematic:game.Settings.firstPerson?ViewMode.FirstPerson:ViewMode.ThirdPerson:ViewMode.Arrow;
            snap=true;
        }
        public void Cinema(){Mode=ViewMode.Cinematic;snap=true;cuts=0;}
        public void Impact(float amount)=>kick=Mathf.Max(kick,amount);
        public void Mouse(float dx,float dy)
        {
            float rate=2.1f*game.Settings.sensitivity*(Aiming?game.Settings.aimSensitivity:1);
            Yaw+=dx*rate;
            Pitch=Mathf.Clamp(Pitch-dy*rate,-64,64);
        }
        private Vector3 Direction()=>Quaternion.Euler(Pitch,Yaw,0)*Vector3.forward;
        public Vector3 Aim(Fighter u,Fighter e)
        {
            var axis=Direction();
            var p=u.Position+Vector3.up*(Mode==ViewMode.FirstPerson?1.84f:1.59f);
            if(Mode!=ViewMode.FirstPerson)p=p-axis*game.Settings.cameraDistance*(Aiming?.66f:1)+(Quaternion.Euler(0,Yaw,0)*Vector3.right)*.78f;
            if(!snap&&Mode==ViewMode.ThirdPerson)p=Camera.transform.position;
            float depth=Mathf.Max(1,Vector3.Dot(e.Position-p,axis));
            // Use the seated target's actual depth for the offset third-person camera.
            var bard=game.Arena?.Bard;
            if(bard!=null&&!bard.Dead&&bard.Body.Raycast(new Ray(p,axis),out var seat,90))
                depth=seat.distance;
            return (p+depth*axis-u.BowOrigin).normalized;
        }
        public void Step(float dt,Vector3 fly)
        {
            if(game.Left==null||game.Right==null)return;
            var a=game.Left;var b=game.Right;var u=game.Controlled??a;var other=u==a?b:a;
            Vector3 eye,target;
            float range=Vector3.Distance(a.Position,b.Position), limit=game.Arena.Limit-.37f;
            bool wholeMatch=game.Ended||game.Replaying;
            bool playerView=!wholeMatch&&(Mode==ViewMode.ThirdPerson||Mode==ViewMode.FirstPerson);
            if(Mode==ViewMode.Free&&!wholeMatch) {
                free+=fly*dt*8;
                free.y=Mathf.Clamp(free.y,.7f,20);free.x=Mathf.Clamp(free.x,-limit,limit);free.z=Mathf.Clamp(free.z,-limit,limit);
                eye=free;target=eye+Direction();
            } else if(Mode==ViewMode.Arrow&&!wholeMatch&&game.FlyingArrow() is DuelGame.Projectile missile) {
                eye=missile.Position-missile.Velocity.normalized*2.78f+Vector3.up*.63f;
                target=missile.Position+missile.Velocity.normalized*4.8f;
            } else if(Mode==ViewMode.Cinematic||Mode==ViewMode.Arrow||wholeMatch) {
                cuts+=dt;
                if(cuts>6.45f){cuts=0;shot=(shot+1)%4;}
                float degrees=shot switch {0=>68,1=>-48,2=>126,_=>-67};
                float height=shot switch {0=>2.48f,1=>3.92f,2=>2.36f,_=>6.2f};
                target=Vector3.Lerp(a.Position,b.Position,.5f)+Vector3.up*1.13f;
                if(game.LastImpactUntil>game.Clock&&!wholeMatch)target=Vector3.Lerp(target,game.LastImpact,.25f);
                if(game.Ended&&!game.Replaying&&game.Winner.HasValue){
                    Fighter down=game.Winner==a.Side?b:a;
                    if(down.Dead&&down.Model.RigBones>0){
                        Vector3 focus=Vector3.Lerp(down.Model.Hip,down.Model.Crown,.48f);
                        target=Vector3.Lerp(target,focus,.68f);
                    }
                }
                float yaw=DuelRules.Yaw(b.Position-a.Position)+degrees+Mathf.Sin(cuts*.21f)*8;
                eye=target+DuelRules.Axis(yaw)*Mathf.Max(4.42f,range*(game.Ended?.61f:.77f)+1.75f);
                eye.y=height+range*.064f;
            } else {
                if(Lock){
                    Yaw=Mathf.LerpAngle(Yaw,DuelRules.Yaw(other.transform.position-u.transform.position),snap?1:1-Mathf.Exp(-dt*24));
                    Pitch=Mathf.Lerp(Pitch,Mode==ViewMode.FirstPerson?4:Mathf.Lerp(25,6,Mathf.InverseLerp(1,6,range)),snap?1:1-Mathf.Exp(-dt*12));
                }
                Vector3 axis=Direction();
                Vector3 anchor=u.transform.position+Vector3.up*(Mode==ViewMode.FirstPerson?1.84f:1.59f);
                eye=anchor;
                if(Mode==ViewMode.ThirdPerson){
                    float distance=game.Settings.cameraDistance*(Aiming?.66f:Lock?Mathf.Lerp(.78f,1,Mathf.InverseLerp(1,8,range)):1);
                    Vector3 offset=-axis*distance+Quaternion.Euler(0,Yaw,0)*Vector3.right*(Lock?Mathf.Lerp(2.12f,1.13f,Mathf.InverseLerp(1,5,range)):.78f);
                    float allowed=offset.magnitude;
                    if(game.WorldCast(anchor,offset,.24f,out float blocked))allowed=Mathf.Max(.19f,blocked-.08f);
                    // Retract immediately against cover, ease back out after it clears.
                    boom=snap||allowed<boom?allowed:Mathf.Lerp(boom,allowed,1-Mathf.Exp(-dt*10));
                    eye+=offset.normalized*boom;
                }
                target=eye+axis*9;
            }
            var bounded=new Vector3(Mathf.Clamp(eye.x,-limit,limit),Mathf.Max(.37f,eye.y),Mathf.Clamp(eye.z,-limit,limit));
            if(game.Role!=Side.Spectator&&!wholeMatch&&Mode!=ViewMode.Arrow)target+=bounded-eye;
            if(playerView&&Lock){
                Vector3 focus=other.transform.position+Vector3.up*1.27f;
                target=focus;
                if(Mode==ViewMode.ThirdPerson)target+=Vector3.up*.12f;
            }
            float smoothing=playerView||snap?1:1-Mathf.Exp(-dt*(game.Role==Side.Spectator?6.5f:17));
            follow=Vector3.Lerp(follow,bounded,smoothing);look=Vector3.Lerp(look,target,playerView||snap?1:1-Mathf.Exp(-dt*26));snap=false;
            kick*=Mathf.Exp(-dt*11);
            Camera.fieldOfView=Mathf.Lerp(Camera.fieldOfView,game.Settings.fov*(Aiming&&!wholeMatch?.75f:1.0f),1-Mathf.Exp(-dt*15));
            var bump=Vector3.up*(kick*game.Settings.shake*.34f);
            Camera.transform.SetPositionAndRotation(follow+bump,Quaternion.LookRotation(look-follow));
        }
    }
}
