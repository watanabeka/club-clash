using UnityEngine;

namespace ClubClash
{
    public sealed partial class BattleRenderer
    {
        void SetupCaptain(Fighter fighter, FighterVisual visual)
        {
            if (fighter.Captain && visual.CaptainCrest == null)
                visual.CaptainCrest = CreateSprite("Captain crest", visual.Root, null, 15);
            if (visual.CaptainCrest == null) return;
            visual.CaptainCrest.enabled = fighter.Captain;
            visual.CaptainCrest.sprite = clubCrests[ClubSignature.For(fighter.ClubId).Emblem];
            visual.CaptainCrest.color = FinishGold;
            visual.CaptainCrest.transform.localScale = Vector3.one * .58f;
        }

        void VictoryPose(Fighter f,FighterVisual v,float dt)
        {
            var style=ClubFinale.For(f.ClubId);float age=v.StateAge;
            float pose=Mathf.SmoothStep(0,1,age/.28f);
            float release=1-.72f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.84f,age));
            float leap=Mathf.Sin(Mathf.Clamp01(age/.56f)*Mathf.PI);
            var body=v.Body.transform;
            body.localPosition+=new Vector3(f.Facing*style.Travel*pose,style.Hop*leap,0);
            body.localRotation=Quaternion.Euler(0,0,style.Lean*pose*release*f.Facing);
            if(!battle.SignatureKO)return;
            var mark=ClubSignature.For(f.ClubId);Color club=Hex(f.Club.Color);
            // Draw the entire club-specific trajectory progressively across the stage.
            int reached=Mathf.Min(25,1+Mathf.FloorToInt(age*45));
            while(v.FinaleStep<reached)
            {
                int n=v.FinaleStep++;float q=n/24f;
                Vector2 a=style.At(q),b=style.At(Mathf.Min(1,q+1f/24));
                var defeated=battle.Fighters[1-f.Index];
                float center=Mathf.Clamp(defeated.X,165,World.Width-165);
                float x=center+a.x*f.Facing,y=Floor+defeated.Y+107+a.y;
                float angle=Mathf.Atan2(b.y-a.y,(b.x-a.x)*f.Facing)*Mathf.Rad2Deg;
                EmitFx(streakSprite,x,y,Color.Lerp(club,Color.white,.5f),.43f,new Vector2(Mathf.Max(.30f,(b-a).magnitude/36),.44f),Vector2.zero,0,-.25f,angle,0,8);
                if(n%6==0)EmitFx(clubCrests[mark.Emblem],x,y,Color.white,.57f,Vector2.one*(n==24?1.55f:.64f),new Vector2(f.Facing*14,20),0,.15f,0,n==24?0:35,9);
            }
            if(age>.70f && v.FinaleStep==25)
            {
                v.FinaleStep++;
                EmitFx(clubCrests[mark.Emblem],Mathf.Clamp(f.X-f.Facing*67,42,World.Width-42),Floor+f.Y+168,Color.white,1.15f,Vector2.one*1.8f,new Vector2(0,13),0,.05f,0,0,8);
                GroundDust(f.X,8,f.Facing);
            }
        }
    }
}
