using System;
using UnityEngine;

namespace ClubClash
{
    public sealed partial class GameController
    {
        GameScreen collectionFrom;
        readonly int[] versusCaptain={-1,-1};
        int joinedSchool=-1,teamSide;
        string trainingClub, trainingReceipt;
        int trainingTab, charmPage;
        string levelUpClub;
        float levelUpStarted;
        int levelBefore, levelAfter;
        ClubStone selectedStone = ClubStone.White;
        int fusionCount = 1;

        string CaptainLabel(int school,string club)
        {
            if(!league.recruits.Contains(school) || School.CaptainClub(school)!=club)return null;
            return School.CaptainName(school)+"・"+Catalog.Get(club).Name;
        }
        string VersusName(int side)=>CaptainLabel(versusCaptain[side],side==0?PlayerOne:PlayerTwo);
        void SetVersusCaptain(int side,int school)
        {
            if(versusCaptain[side]==school)return;
            versusCaptain[side]=school;PlayerPrefs.SetInt("ccu.captain."+side,school);PlayerPrefs.Save();
        }
        void OpenTeam(){collectionFrom=ScreenState;teamSide=selecting;ChangePage(GameScreen.Team);}
        void PickCaptain(int school)
        {
            if(!league.recruits.Contains(school))return;
            string id=School.CaptainClub(school);
            if(collectionFrom==GameScreen.Selection)
            {
                if(teamSide==0)PlayerOne=id;else{PlayerTwo=id;OpponentRandom=false;}
                SetVersusCaptain(teamSide,school);
                PlayerPrefs.SetString(teamSide==0?"ccu.p1":"ccu.p2",id);PlayerPrefs.Save();
                selecting=1;ChangePage(GameScreen.Selection);
            }
            else
            {
                league.captain=school;league.club=id;SaveLeague();
                if(collectionFrom==GameScreen.Title)ShowTitle();else ChangePage(GameScreen.League);
            }
        }
        void DrawTeam()
        {
            bool versus=collectionFrom==GameScreen.Selection;
            Caption(new Rect(34,111,1212,49),(versus?(teamSide==0?"自分":"相手")+"の選手を選択":"大会に出場する選手を選択")+"　　加入 "+league.recruits.Count+" / "+School.Tour.Length+"     主将特性：ガード用スタミナ +10%",24,gold);
            for(int i=0;i<School.Tour.Length;i++)
            {
                int school=i;bool joined=league.recruits.Contains(i);string club=School.CaptainClub(i);
                Rect r=new Rect(33+i%4*307,177+i/4*230,292,208);
                Board(r,joined?gold:line);
                Portrait(new Rect(r.x+4,r.y+16,134,124),club);
                if(!joined)Fill(new Rect(r.x+5,r.y+8,132,138),new Color(.018f,.034f,.065f,.52f));
                Caption(new Rect(r.x+137,r.y+20,148,30),School.Tour[i].Name,16,joined?gold:cream);
                Caption(new Rect(r.x+136,r.y+53,147,44),School.CaptainName(i),28,cream);
                Caption(new Rect(r.x+136,r.y+98,147,36),Catalog.Get(club).Name,20,cyan);
                Rect choice=new Rect(r.x+12,r.y+148,r.width-24,48);
                bool selected=(versus?versusCaptain[teamSide]:league.captain)==i;
                Choice(choice,joined?(selected?"選択中":"この選手を起用"):"初回の学校制覇で加入",joined?cyan:line,joined?()=>PickCaptain(school):(Action)null);
            }
        }
        void DrawEnding()
        {
            bool final=league.lap==Tournament.MaxLap;
            var band=new Rect(34,122,1212,412);Board(band,gold);
            Caption(new Rect(54,135,1172,43),Tournament.Name(league.lap)+"   /   "+league.lap+"・全4大会",24,gold,true);
            Caption(new Rect(54,175,1172,88),final?"全国制覇":"大会制覇",58,cream,true);
            Caption(new Rect(54,265,1172,42),final?"地区から全国まで、4つの大会を制覇した。":
                "七校を制覇。次は"+Tournament.Name(league.lap+1)+"に挑む。",23,cyan,true);
            for(int i=0;i<School.Tour.Length;i++)
            {
                float x=86+i*160;Portrait(new Rect(x,320,142,134),School.CaptainClub(i));
                Caption(new Rect(x-4,463,150,43),School.CaptainName(i),22,cream,true);
            }
            Caption(new Rect(46,550,1188,43),final?"解放選手、育成、部活石と護石カードを引き継いで各校に再挑戦できます。":
                "解放選手、育成、部活石と護石カードを引き継ぎます。次の大会では相手のレベルとCPUが上がります。",20,cream,true);
            Choice(new Rect(205,619,396,74),"タイトルへ",line,ShowTitle);
            Choice(new Rect(676,619,400,74),final?"全国の学校に再挑戦":Tournament.Name(league.lap+1)+"へ",orange,()=>
            {
                if (final) OpenLeague();
                else if (league.NextLap()) { SaveLeague(); OpenLeague(); }
            });
        }
        void OpenTraining()
        {
            collectionFrom = ScreenState;
            trainingClub = league.club;
            trainingReceipt = "";
            trainingTab = charmPage = 0;
            levelUpClub = null;
            fusionCount = 1;
            ChangePage(GameScreen.Training);
        }

        void FuseStones()
        {
            int before = league.LevelOf(trainingClub);
            int used = league.Fuse(trainingClub, selectedStone, fusionCount);
            if (used == 0) return;
            int after = league.LevelOf(trainingClub);
            trainingReceipt = ClubStones.Name(selectedStone) + "の部活石 ×" + used + " を合成";
            if (after > before)
            {
                trainingReceipt += "   Lv." + before + " → " + after;
                levelBefore=before;
                levelAfter=after;
                levelUpClub=trainingClub;
                levelUpStarted=Time.unscaledTime;
                Visuals.AudioDiagnostics.PlayLevelUp();
            }
            else Visuals.AudioDiagnostics.PlayReward((int)selectedStone, true);
            fusionCount = 1;
            SaveLeague();
        }

        void DrawTraining()
        {
            Caption(new Rect(35,110,760,52),"育てる選手を選択",27,cream);
            for (int i = 0; i < Catalog.Clubs.Count; i++)
            {
                var club = Catalog.Clubs[i];
                bool selected = trainingClub == club.Id;
                bool unlocked = league.IsUnlocked(club.Id);
                Rect card = new Rect(35 + i % 7 * 108, 168 + i / 7 * 164, 101, 152);
                Board(card, selected ? gold : line);
                if (selected) Border(card, gold, 2);
                Portrait(new Rect(card.x + 6, card.y + 6, 89, 87), club.Id);
                if (!unlocked) Fill(new Rect(card.x+4,card.y+7,93,86),Opacity(ink,.7f));
                Caption(new Rect(card.x + 6, card.y + 93, 89, 26),club.Name,18,cream,true);
                Caption(new Rect(card.x + 6, card.y + 119, 89, 27),unlocked?"Lv."+league.LevelOf(club.Id):"未解放",16,selected?gold:unlocked?cyan:line,true);
                if (unlocked) Target(card, () => { trainingClub = club.Id; trainingReceipt = ""; fusionCount = 1; });
            }

            Board(new Rect(801,118,444,568),cyan);
            string[] tabs={"レベルアップ","護石を装備","属性を装備"};
            for (int i=0;i<tabs.Length;i++)
            {
                int tab=i;
                Choice(new Rect(815+i*139,128,135,48),tabs[i],trainingTab==i?cyan:line,()=>
                {
                    trainingTab=tab;
                    trainingReceipt="";
                });
            }
            if (trainingTab==0) DrawStoneFusion();
            else if (trainingTab==1) DrawCharms();
            else DrawAttributeCards();
        }

        void DrawCharms()
        {
            int equipped=league.CharmFor(trainingClub);
            const int pageSize=4;
            int maxPage=Math.Max(0,(league.charms.Count-1)/pageSize);
            charmPage=Mathf.Clamp(charmPage,0,maxPage);
            Caption(new Rect(820,180,406,33),Catalog.Get(trainingClub).Name+"   /   護石カード 1枚",22,gold);
            var active=league.FindCharm(equipped);
            Caption(new Rect(820,211,406,33),active==null?"装着中の護石なし":"装着中   "+active.roll.Summary,18,cyan);
            for (int i=0;i<pageSize;i++)
            {
                int index=league.charms.Count-1-charmPage*pageSize-i;
                if (index<0) break;
                var charm=league.charms[index];
                bool chosen=charm.id==equipped;
                Rect r=new Rect(820,253+i*71,401,65);
                Board(r,chosen?gold:line);
                Caption(new Rect(r.x+12,r.y+2,261,28),"護石カード   #"+charm.id,18,chosen?gold:cream);
                Caption(new Rect(r.x+12,r.y+30,261,28),charm.roll.Summary,16,cream);
                Choice(new Rect(r.x+281,r.y+7,111,50),chosen?"外す":"装着",chosen?gold:cyan,()=>
                {
                    if (league.SetCharm(trainingClub,chosen?0:charm.id)) SaveLeague();
                });
            }
            if (league.charms.Count==0)
                Caption(new Rect(820,315,401,75),"主将に勝つと護石カードを獲得",21,cream,true);
            Choice(new Rect(820,554,89,42),"前へ",line,charmPage>0?()=>charmPage--:(Action)null);
            Caption(new Rect(921,554,200,42),(charmPage+1)+" / "+(maxPage+1),18,cream,true);
            Choice(new Rect(1130,554,89,42),"次へ",line,charmPage<maxPage?()=>charmPage++:(Action)null);
            Caption(new Rect(820,608,401,28),"効果ごとに最大 +10   /   1枚に最大3効果",17,gold,true);
            Caption(new Rect(820,637,401,31),"付与は強攻撃で発動、耐性は対応効果を軽減",16,cream,true);
        }

        void DrawLevelUp()
        {
            leagueTargets.Clear();
            float age=Time.unscaledTime-levelUpStarted;
            float reveal=Mathf.SmoothStep(0,1,age/.85f);
            Fill(FullScreenDesignRect(),new Color(.018f,.029f,.062f,.87f));
            Board(new Rect(126,42,1028,630),gold);
            Border(new Rect(137,53,1006,608),Opacity(gold,.32f),2);
            Caption(new Rect(311,59,658,66),"レベルアップ！",55,gold,true);
            Vector2 center=new Vector2(640,287);
            for (int i=0;i<18;i++)
            {
                Vector2 direction=Radial(i*Mathf.PI/9+age*.22f);
                float ray=110+i%3*18;
                ArcadeSkin.Line(center+direction*ray,center+direction*(ray+36+reveal*27),Opacity(gold,i%2==0?.48f:.22f),i%2==0?4:2);
            }
            // A second burst lands with the last chord, as the final level settles.
            float burst=Mathf.Clamp01((age-.85f)/1.0f);
            if (burst>0 && burst<1)
            {
                for (int i=0;i<28;i++)
                {
                    Vector2 direction=Radial(i*2.39996f);
                    Vector2 pos=center+Vector2.Scale(direction,new Vector2(128,82))*(.55f+burst*1.23f);
                    float size=(i%4+2)*(1-burst);
                    Fill(new Rect(pos.x,pos.y,size*2,size),Opacity(i%3==0?cyan:gold,1-burst));
                }
            }
            float jump=Mathf.Sin(reveal*Mathf.PI)*23;
            Portrait(new Rect(463,137-jump,354,277),levelUpClub,false,true);
            Caption(new Rect(372,409,536,36),Catalog.Get(levelUpClub).Name,25,cyan,true);
            int visibleLevel=Mathf.RoundToInt(Mathf.Lerp(levelBefore,levelAfter,reveal));
            Caption(new Rect(364,446,552,73),"Lv."+levelBefore+"  →  Lv."+visibleLevel,59,cream,true);

            int a=levelBefore,b=levelAfter;
            DrawLevelStat(new Rect(158,174,266,90),age-.32f,"攻撃",ClubTraining.AttackRating(a,levelUpClub)+"  →  "+ClubTraining.AttackRating(b,levelUpClub));
            DrawLevelStat(new Rect(158,279,266,90),age-.52f,"防御  /  被ダメージ軽減",
                ((1-ClubTraining.DamageScale(a, levelUpClub))*100).ToString("0.0")+"%  →  "+((1-ClubTraining.DamageScale(b, levelUpClub))*100).ToString("0.0")+"%");
            DrawLevelStat(new Rect(855,174,266,90),age-.72f,"体力",
                (120*ClubTraining.HealthScale(a, levelUpClub)).ToString("0.0")+"  →  "+(120*ClubTraining.HealthScale(b, levelUpClub)).ToString("0.0"));
            DrawLevelStat(new Rect(855,279,266,90),age-.92f,"ガード最大値",
                (100*ClubTraining.GuardStaminaScale(a, levelUpClub)).ToString("0.0")+"  →  "+(100*ClubTraining.GuardStaminaScale(b, levelUpClub)).ToString("0.0"));
            if (age>=.92f) Caption(new Rect(855,371,266,32),"ガード崩れ復帰   "+ClubTraining.GuardRecovery(a, levelUpClub).ToString("0.000")+"秒 → "+
                ClubTraining.GuardRecovery(b, levelUpClub).ToString("0.000")+"秒",16,cyan,true);
            if (a<ClubTraining.AbilityLevel && b>=ClubTraining.AbilityLevel)
                Caption(new Rect(238,527,804,40),"特殊能力「"+ClubAbility.For(levelUpClub).Name+"」解放",24,gold,true);
            Choice(new Rect(470,580,340,59),"決定",orange,age>.48f?()=>levelUpClub=null:(Action)null);
        }

        void DrawLevelStat(Rect r,float age,string label,string value)
        {
            if (age<0) return;
            float progress=Mathf.SmoothStep(0,1,age/.25f);
            r.y+=(1-progress)*12;
            Board(r,Color.Lerp(gold,cyan,progress));
            Fill(new Rect(r.x+5,r.yMax-5,(r.width-10)*progress,3),Opacity(gold,.8f));
            Caption(new Rect(r.x+13,r.y+7,r.width-26,32),label,19,cyan);
            Caption(new Rect(r.x+13,r.y+40,r.width-26,42),value,23,cream);
        }

        void DrawStoneFusion()
        {
            int xp = league.Experience(trainingClub), level = league.LevelOf(trainingClub);
            bool maxed = level == ClubTraining.MaxLevel;
            int cost = ClubTraining.Cost(level, trainingClub);
            int progress = xp - ClubTraining.TotalXpForLevel(level, trainingClub);
            int need = cost - progress;
            int value = ClubStones.Experience(selectedStone);
            int limit = league.FusionLimit(trainingClub, selectedStone);
            int count = Math.Min(fusionCount, limit);
            int next = (need + value - 1) / value;
            var ability = ClubAbility.For(trainingClub);

            Caption(new Rect(820,181,402,46),Catalog.Get(trainingClub).Name+"    Lv."+(maxed?"99  MAX":level.ToString()),31,gold);
            Fill(new Rect(822,231,398,7),line);
            Fill(new Rect(822,231,398*(maxed?1:(float)progress/cost),7),gold);
            Caption(new Rect(820,240,403,31),maxed?"最大レベル":"次のLvまで "+need+" XP   /   "+ClubStones.Name(selectedStone)+"の部活石 "+next+"個",19,cream);
            Caption(new Rect(820,271,403,29),"成長 "+ClubTraining.GrowthName(trainingClub)+"   攻 +"+ClubTraining.AttackRating(level,trainingClub)+
                "　防 +"+ClubTraining.DefenseRating(level,trainingClub)+"　体 +"+ClubTraining.HealthRating(level,trainingClub),18,cyan);
            Caption(new Rect(820,300,403,29),level>=ClubTraining.AbilityLevel?ability.Name+"   "+ability.Description:"Lv.20で「"+ability.Name+"」を解放",18,level>=ClubTraining.AbilityLevel?gold:cream);
            Caption(new Rect(820,329,403,27),"Lv.10  強攻撃に軌跡   /   Lv.50  発動演出強化",16,cream);

            for (int i = 1; i <= ClubStones.ColorCount; i++)
            {
                var color = (ClubStone)i;
                Rect r = new Rect(820+(i-1)*81,363,77,108);
                Color tint = stoneColors[i];
                Board(r,tint);
                if (color == selectedStone) Border(r,gold,2);
                DrawStone(new Vector2(r.center.x,r.y+25),23,color);
                Caption(new Rect(r.x+2,r.y+48,r.width-4,27),ClubStones.Name(color)+" ×"+league.StoneCount(color),18,cream,true);
                Caption(new Rect(r.x+2,r.y+76,r.width-4,25),ClubStones.Experience(color)+" XP",14,tint,true);
                Target(r,()=>{selectedStone=color;fusionCount=1;trainingReceipt="";});
            }
            Choice(new Rect(820,484,55,49),"−",line,count>1?()=>fusionCount=count-1:(Action)null);
            Caption(new Rect(878,484,61,49),count+"個",20,cream,true);
            Choice(new Rect(943,484,55,49),"＋",line,count<limit?()=>fusionCount=count+1:(Action)null);
            Choice(new Rect(1005,484,115,49),"次のLv分",line,next>0 && next<=limit?()=>fusionCount=next:(Action)null);
            Choice(new Rect(1126,484,94,49),"最大数",line,count<limit?()=>fusionCount=limit:(Action)null);
            int accepted = Math.Min(ClubTraining.MaxXp(trainingClub) - xp, count * value);
            int preview = ClubTraining.Level(xp + accepted, trainingClub);
            string prediction = maxed?"":count==0?"ストーリーの勝利やガチャで部活石を獲得":
                "獲得 +"+accepted+" XP"+(preview>level?"   Lv."+level+" → "+preview:"")+
                (accepted<count*value?"   上限を超えるXPは加算されません":"");
            Caption(new Rect(820,538,401,29),prediction,17,cream,true);
            Choice(new Rect(820,573,401,58),count>0?count+"個使って強化":"部活石を選択",count>0?orange:line,count>0?FuseStones:(Action)null);
            Caption(new Rect(820,638,401,37),trainingReceipt,17,gold,true);
        }

        void DrawAttributeCards()
        {
            var equipped = league.CardsFor(trainingClub);
            Caption(new Rect(820,180,403,38),Catalog.Get(trainingClub).Name+" Lv."+league.LevelOf(trainingClub)+"   付与・耐性 各1枚",22,gold);
            for (int i = 0; i < 6; i++)
            {
                var card = (AttributeCard)(i + 1);
                bool defense = AttributeCards.IsDefense(card);
                bool owned = league.unlockedCards.Contains(card);
                bool active = card == (defense ? equipped.defense : equipped.attack);
                var r = new Rect(820,223+i*62,401,56);
                Board(r,active?gold:owned?cyan:line);
                Caption(new Rect(r.x+12,r.y+1,250,26),(defense?"耐性  ":"付与  ")+AttributeCards.Name(card),18,active?gold:cream);
                Caption(new Rect(r.x+12,r.y+27,250,27),AttributeCards.Description(card),15,cream);
                Choice(new Rect(r.x+268,r.y+4,124,48),active?"外す":owned?"装着": "未入手",active?gold:owned?cyan:line,
                    owned?()=>{if(league.SetCard(trainingClub,defense,active?AttributeCard.None:card))SaveLeague();}:(Action)null);
            }
            Caption(new Rect(820,602,402,31),"学校の主将に勝つと、その学校のカードを獲得",17,cream,true);
            Caption(new Rect(820,636,402,31),"耐性は相手とのレベル差・攻撃とガードの差でも変化",16,cyan,true);
        }
    }
}
