using System.Collections;
using UnityEngine;

namespace ClubClash
{
    public sealed partial class GameController
    {
        IEnumerator RewardChime(int stars)
        {
            var page=ScreenState;
            for(int i=0;i<3;i++)
            {
                Visuals.PlaySelectionTick(i,false);
                yield return new WaitForSecondsRealtime(.26f);
                if(ScreenState!=page)yield break;
            }
            Visuals.AudioDiagnostics.PlayReward(stars,false);
        }

        static Vector2 Radial(float angle) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));

        static readonly Color[] stoneColors = {
            Color.white, new Color(.85f,.95f,1), new Color(1,.65f,.43f), new Color(.69f,.83f,1),
            new Color(1,.82f,.30f), new Color(.94f,.65f,1)
        };

        void DrawStone(Vector2 c, float size, ClubStone color)
        {
            Color tint = stoneColors[(int)color];
            int steps = Mathf.Max(8, Mathf.RoundToInt(size));
            for (int i = 0; i < steps; i++)
            {
                float y = (i + .5f) / steps * 2 - 1;
                float extent = (1-Mathf.Abs(y))*size*.74f;
                Color stripe = color == ClubStone.Rainbow ? Color.HSVToRGB((i/(float)steps)*.78f,.50f,.95f) : tint;
                float light = Mathf.Lerp(1.18f,.44f,(y + 1)*.5f);
                ArcadeSkin.Line(c+new Vector2(-extent,y*size),c+new Vector2(0,y*size),stripe*light,Mathf.Max(1,2*size/steps));
                ArcadeSkin.Line(c+new Vector2(0,y*size),c+new Vector2(extent,y*size),stripe*(light*.68f),Mathf.Max(1,2*size/steps));
            }
            ArcadeSkin.Line(c+Vector2.down*size,c+Vector2.left*size*.74f,Opacity(Color.white,.62f),2);
            ArcadeSkin.Line(c+Vector2.down*size,c+Vector2.up*size,Opacity(Color.white,.44f),1.5f);
        }

        void DrawRewardStage(ClubStone color, float age)
        {
            Rect field=new Rect(38,131,707,540);
            var previous=GUI.matrix;
            GUI.matrix=previous*Matrix4x4.Translate(new Vector3(field.x,field.y,0));
            Vector2 c=new Vector2(field.width*.5f,219);
            int tier=(int)color;
            Color glow=stoneColors[tier];
            Fill(new Rect(0,0,field.width,field.height),new Color(.035f,.051f,.105f));
            float release=Mathf.Clamp01((age-.78f)/.54f);
            float wind=Mathf.Clamp01(age/.78f);
            // Radial foil and stamped double border stay within the pack window.
            Border(new Rect(6,6,field.width-12,field.height-12),Opacity(glow,.52f),2);
            Border(new Rect(12,12,field.width-24,field.height-24),Opacity(glow,.18f),1);
            for(int i=0;i<24;i++)
            {
                Vector2 d=Radial(i*Mathf.PI/12+age*.08f);
                float horizontal=(field.width*.5f-14)/Mathf.Max(.001f,Mathf.Abs(d.x));
                float vertical=(d.y<0?c.y-14:field.height-c.y-14)/Mathf.Max(.001f,Mathf.Abs(d.y));
                float outer=Mathf.Min(horizontal,vertical);
                ArcadeSkin.Line(c+d*(84+release*50),c+d*outer,Opacity(glow,i%3==0?.16f:.055f),i%3==0?14:4);
            }
            for(int j=0;j<2;j++)
            {
                int sides=j==0?6:12;
                float radius=126+j*22+12*Mathf.Sin(wind*Mathf.PI)+release*12;
                for(int i=0;i<sides;i++)
                {
                    float a=i*Mathf.PI*2/sides+age*(j==0?.35f:-.23f);
                    ArcadeSkin.Line(c+Radial(a)*radius,c+Radial(a+Mathf.PI*2/sides)*radius,Opacity(glow,j==0?.83f:.4f),j==0?3:2);
                }
            }
            if(age<.78f)
            {
                Rect seal=new Rect(c.x-59,c.y-75,118,150);
                Fill(seal,ink);Border(seal,gold,4);Caption(seal,"部",58,gold,true);
            }
            else
            {
                float size=148+Mathf.Sin(release*Mathf.PI)*34;
                DrawStone(c,size*.47f,color);
                int count=10+tier*4;
                for(int i=0;i<count;i++)
                {
                    float phase=Mathf.Repeat((age-.78f)*.56f+i*.618f,1);
                    var orbit=Radial(i*2.4f+phase*.11f);orbit.y*=.66f;
                    var pos=c+orbit*(90+phase*176);
                    float arm=(1-phase)*(i%4==0?11:5);
                    var light=Opacity(i%3==0?cream:glow,1-phase);
                    ArcadeSkin.Line(pos-Vector2.up*arm,pos+Vector2.up*arm,light,2);
                    ArcadeSkin.Line(pos-Vector2.right*arm*.68f,pos+Vector2.right*arm*.68f,light,2);
                }
            }
            Caption(new Rect(14,18,field.width-28,52),age<.78f?"封 印 解 除":tier==5?"虹色の部活石 獲得":"部活石パック開封",30,glow,true);
            if(age>=.78f)
            {
                int lit=Mathf.Min(tier,1+Mathf.FloorToInt((age-.78f)*9));
                Caption(new Rect(12,350,field.width-24,55),new string('★',lit),42,gold,true);
                Caption(new Rect(12,408,field.width-24,59),ClubStones.Name(color)+"の部活石 ×1   "+ClubStones.Experience(color)+" XP",43,cream,true);
                Caption(new Rect(18,472,field.width-36,45),"部活石合成で好きな部活の経験値にできます",24,glow,true);
            }
            GUI.matrix=previous;
        }
    }
}
