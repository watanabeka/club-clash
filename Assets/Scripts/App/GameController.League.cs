using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClubClash
{
    public sealed partial class GameController
    {
        const string LeagueKey = "ccu.nation.v5";
        const string ChapterLeagueKey = "ccu.nation.v4";
        const string StoneLeagueKey = "ccu.nation.v3";
        const string TrainingLeagueKey = "ccu.nation.v2";
        const string LegacyLeagueKey = "ccu.nation.v1";
        LeagueSave league;
        readonly System.Random rewards=new System.Random();
        bool leagueActive, resultClaimed;
        int schoolIndex, activeMatch, activeLesson;
        LeagueReward resultReward;
        string resultUnlockedClub, chapterPick, continueMessage;
        bool continuePending;
        IRewardedContinueAds continueAds;
        static readonly Rect ChapterContinueRect = new Rect(388,493,504,63);
        ClubStone drawnStone;
        float drawAt;
        readonly List<KeyValuePair<Rect,Action>> leagueTargets=new List<KeyValuePair<Rect,Action>>();
        GameScreen paintedPage;
        static readonly string[] lessons={"移動操作","防御操作","弱攻撃","強攻撃","先生を倒してみよう"};
        static readonly string[] instructions={"スティックを左右に倒して移動","「守る」を少し長押し","先生に近づいて「小攻撃」を当てる","「強攻撃」を先生に当てる","習った操作で先生の体力をゼロにしよう"};
        static readonly string[] keys={"A / D","S","J","K","J / K"};
        static readonly Rect StoryTitleRect=new Rect(371,178,538,106);
        static readonly Rect TrainingTitleRect=new Rect(371,419,538,83);
        bool IsLeaguePage=>ScreenState==GameScreen.League || ScreenState==GameScreen.Draw || ScreenState==GameScreen.ChapterEntry || ScreenState==GameScreen.Team || ScreenState==GameScreen.Training || ScreenState==GameScreen.Ending || ScreenState==GameScreen.StoneShop;
        float ResultDelay=>CurrentBattle!=null && CurrentBattle.SignatureKO ? 2.85f : CurrentBattle!=null && CurrentBattle.IsLesson && CurrentBattle.Lesson<4 ? .42f : 1.7f;

        static T ReadSave<T>(string key) where T:class,new()
        {
            string raw=PlayerPrefs.GetString(key,"");
            if(!string.IsNullOrEmpty(raw))try{return JsonUtility.FromJson<T>(raw)??new T();}catch(ArgumentException){}
            return new T();
        }
        void LoadLeague()
        {
            if (PlayerPrefs.HasKey(LeagueKey)) league = ReadSave<LeagueSave>(LeagueKey);
            else if (PlayerPrefs.HasKey(ChapterLeagueKey)) league = ReadSave<LeagueSave>(ChapterLeagueKey);
            else if (PlayerPrefs.HasKey(StoneLeagueKey)) league = ReadSave<LeagueSave>(StoneLeagueKey);
            else if (PlayerPrefs.HasKey(TrainingLeagueKey)) league = ReadSave<LeagueSave>(TrainingLeagueKey);
            else if (PlayerPrefs.HasKey(LegacyLeagueKey)) league = LeagueSave.Migrate(ReadSave<LegacyLeagueSave>(LegacyLeagueKey));
            else league = new LeagueSave();
            league.Normalize();
            if (!league.IsUnlocked(PlayerOne)) PlayerOne = "home";
            for (int i = 0; i < 2; i++) versusCaptain[i] = PlayerPrefs.GetInt("ccu.captain."+i, -1);
        }
        internal void AllowSmokeRoster()
        {
            if (!LaunchArguments.Has("-club-clash-smoke")) return;
            foreach (var character in Catalog.Clubs)
                if (!league.IsUnlocked(character.Id)) league.unlockedClubs.Add(character.Id);
        }

        void SaveLeague(){PlayerPrefs.SetString(LeagueKey,JsonUtility.ToJson(league));PlayerPrefs.Save();}
        void ChangePage(GameScreen page){leagueTargets.Clear();ScreenState=page;}
        void OpenLeague()
        {
            LeaveBattle();leagueActive=false;activeLesson=-1;
            schoolIndex = league.chapterSchool >= 0 ? league.chapterSchool : Math.Min(league.cleared/3, School.Tour.Length-1);
            ChangePage(GameScreen.League);
        }
        void LeagueBack()
        {
            if (ScreenState==GameScreen.StoneShop) { CloseStoneShop(); return; }
            if (ScreenState==GameScreen.Training && levelUpClub!=null) { levelUpClub=null; return; }
            if(ScreenState==GameScreen.Team || ScreenState==GameScreen.Training){if(collectionFrom==GameScreen.Title)ShowTitle();else ChangePage(collectionFrom);return;}
            if(ScreenState==GameScreen.Ending){OpenLeague();return;}
            if(ScreenState==GameScreen.League){ShowTitle();return;}
            ChangePage(GameScreen.League);
        }
        void OpenChapterEntry()
        {
            if (!league.ChapterOpen(schoolIndex)) return;
            chapterPick = league.club;
            ChangePage(GameScreen.ChapterEntry);
        }

        void BeginSelectedChapter()
        {
            if (!league.BeginChapter(schoolIndex, chapterPick)) return;
            SaveLeague();
            StartLeagueMatch();
        }

        void StartLeagueMatch()
        {
            activeLesson = league.lesson < 5 ? league.lesson : -1;
            bool drill = activeLesson >= 0;
            activeMatch = drill ? 0 : league.ChapterMatch;
            if (!drill && !league.CanFight(activeMatch)) { OpenLeague(); return; }
            leagueActive = true;
            resultClaimed = false;
            resultReward = default;
            resultUnlockedClub = null;
            continueMessage = null;
            Mode = BattleMode.Cpu;
            var school = School.Tour[activeMatch/3];
            int slot = activeMatch%3;
            string selected = drill ? "home" : league.chapterClub;
            string playerName = drill ? null : CaptainLabel(league.captain, selected);
            joinedSchool = -1;
            EnterFight(new BattleOptions
            {
                LeagueMatch=true, Lesson=activeLesson, IntroTour=league.lap==1 && activeMatch<3,
                StoryCpu=drill?default:School.Profile(activeMatch,league.lap),
                P1=selected, LeftLevel=league.LevelOf(selected), LeftCards=league.CardsFor(selected),
                LeftName=playerName, LeftCaptain=playerName!=null,
                P2=drill?"teacher":school.Team[slot], P2Definition=drill?null:school.Enemy(slot),
                RightName=drill?null:school.Students[slot]+"・"+Catalog.Get(school.Team[slot]).Name,
                RightCaptain=!drill && slot==2, RightLevel=drill?1:School.OpponentLevel(activeMatch,league.lap),
                RightCards=drill?default:School.OpponentCards(activeMatch,league.lap),
                Stage=drill?StageId.Gym:school.Stage, Boss=!drill && slot==2,
                BossStatBonus=!drill && School.HasBossBonus(activeMatch,league.lap),
                Difficulty=(CpuDifficulty)(drill?1:School.CpuLevel(activeMatch,league.lap))
            });
        }

        void ResolveLeagueResult()
        {
            if (!leagueActive || resultClaimed || CurrentBattle.Phase!=BattlePhase.MatchOver) return;
            resultClaimed=true;
            if (CurrentBattle.Winner!=0)
            {
                if (activeLesson<0 && league.Lose(activeMatch)) SaveLeague();
                return;
            }
            if (activeLesson>=0) league.CompleteLesson(activeLesson);
            else
            {
                int previous=league.recruits.Count;
                string defeated=School.Tour[activeMatch/3].Team[activeMatch%3];
                bool alreadyUnlocked=league.IsUnlocked(defeated);
                resultReward=league.Win(activeMatch,rewards);
                if (!alreadyUnlocked && league.IsUnlocked(defeated)) resultUnlockedClub=defeated;
                if(league.recruits.Count>previous)joinedSchool=activeMatch/3;
            }
            SaveLeague();
        }

        void LeaveLeagueResult(bool advance)
        {
            if (continuePending) return;
            if (activeLesson>=0)
            {
                if (advance && activeLesson<4) StartLeagueMatch();
                else OpenLeague();
                return;
            }
            if (CurrentBattle.Winner!=0)
            {
                int school=activeMatch/3;
                league.EndAttempt();
                SaveLeague();
                OpenLeague();
                schoolIndex=school;
                if (advance) OpenChapterEntry();
                else OpenTraining();
                return;
            }
            if (!advance) { OpenLeague(); return; }
            if (activeMatch==School.Total-1) { LeaveBattle(); leagueActive=false; ChangePage(GameScreen.Ending); }
            else if (activeMatch%3==2) OpenLeague();
            else StartLeagueMatch();
        }

        void WatchChapterContinue()
        {
            if (continuePending || ResultTransitionPending || !leagueActive || activeLesson>=0 || !league.chapterLost ||
                CurrentBattle==null || CurrentBattle.Phase!=BattlePhase.MatchOver || CurrentBattle.Winner==0) return;
            if (continueAds==null || !continueAds.ContinueReady) return;
            continuePending=true;
            var defeatedBattle=CurrentBattle;
            int match=activeMatch;
            ResolveLeagueResult();
            continueAds.ShowContinue(earned =>
            {
                if (this==null || !continuePending) return;
                continuePending=false;
                if (CurrentBattle!=defeatedBattle || !leagueActive) return;
                if (!league.ContinueChapter(match,earned)) { continueMessage="視聴が完了すると、敗れた試合から再開できます"; return; }
                SaveLeague();
                StartLeagueMatch();
            });
        }

        bool matchPreview;
        float previewStarted;
        bool ShowingMatchPreview => matchPreview && InBattle && CurrentBattle?.Phase == BattlePhase.Countdown;
        static readonly Rect MatchStartRect = new Rect(840,604,350,72);
        void DrawMatchPreview()
        {
            var opponent = CurrentBattle.Fighters[1];
            bool boss = leagueActive && activeMatch % 3 == 2;
            Color accent = boss ? gold : orange;
            Fill(FullScreenDesignRect(), Opacity(ink,.88f));
            string eventName = leagueActive ? Tournament.Name(league.lap)+"   /   "+School.Tour[activeMatch/3].Name+"　第"+(activeMatch%3+1)+"戦" : "CPU対戦";
            Caption(new Rect(90,24,1080,34),eventName,24,cream);
            float sweep = Mathf.SmoothStep(0,1,(Time.unscaledTime-previewStarted)/.45f);
            Fill(new Rect(90,138,1100*sweep,5),accent);
            Caption(new Rect(90+(boss?48*(1-sweep):0),62,1090,70),boss?"主将登場　"+opponent.AthleteName:"対戦前の能力比較",47,accent);
            DrawOpponentPanel(CurrentBattle.Fighters[0],90,cyan,false);
            DrawOpponentPanel(opponent,654,accent,boss);
            if(leagueActive)
            {
                var ai=School.Profile(activeMatch,league.lap);
                Caption(new Rect(90,607,700,32),"相手の判断　"+ai.Judgment+" / 10",22,cream);
                Caption(new Rect(90,642,705,32),"攻撃速度　"+ai.Attack+" / 30　　 操作速度　"+ai.Control+" / 30",21,cream);
            }
            Button(MatchStartRect,"",accent);
            Caption(MatchStartRect,"試合開始",28,ink,true);
        }

        void DrawOpponentPanel(Fighter f,float x,Color accent,bool boss)
        {
            Board(new Rect(x,166,536,414),accent);
            Portrait(new Rect(x+18,180,124,130),f.ClubId,f.Index==1,true);
            Caption(new Rect(x+158,183,350,32),f.Index==0?"自分":"対戦相手",21,accent);
            Caption(new Rect(x+158,218,355,48),f.Club.Name+"　Lv."+f.Level,33,cream);
            Caption(new Rect(x+158,271,357,34),f.HomeAdvantage?"得意フィールド　能力 ×1.3":"フィールド補正　×1.0",22,gold);
            Fill(new Rect(x+18,317,500,2),line);
            Caption(new Rect(x+20,327,497,36),"体力 "+Mathf.RoundToInt(f.MaxHp)+"　　 小攻撃 "+Mathf.RoundToInt(f.Club.LightMoves[0].Damage)+"　　 スタミナ "+Mathf.RoundToInt(f.MaxStamina),23,cream);
            Caption(new Rect(x+20,365,497,24),"ガード時の被ダメージ　通常の "+Mathf.RoundToInt(100*f.Club.Stats.GuardScale)+"％",20,cream);
            int attackUp=Mathf.RoundToInt(100*(ClubTraining.AttackScale(f.Level,f.ClubId)-1));
            int healthUp=Mathf.RoundToInt(100*(ClubTraining.HealthScale(f.Level,f.ClubId)-1));
            Caption(new Rect(x+20,389,497,23),"Lv補正　攻撃 ＋"+attackUp+"％　体力 ＋"+healthUp+"％",18,cream);
            if (f.Captain)
            {
                Sprite mark=Visuals.CaptainMark(f.ClubId);
                if(mark!=null)
                {
                    Rect uv=mark.textureRect;
                    GUI.DrawTextureWithTexCoords(new Rect(x+20,406,48,48),mark.texture,new Rect(uv.x/mark.texture.width,uv.y/mark.texture.height,uv.width/mark.texture.width,uv.height/mark.texture.height));
                }
                Caption(new Rect(x+78,412,437,36),"主将の紋章　ガード用スタミナ ＋10％",20,gold);
            }
            if(boss) Caption(new Rect(x+20,456,497,32),School.HasBossBonus(activeMatch,league.lap)?"ボス補正　基礎能力 ×1.2":"入門校の主将　体格 ×1.2",22,accent);
            if(f.Ability!=null) Caption(new Rect(x+20,490,498,25),f.Ability.Name+"　"+f.Ability.Description,18,cream);
            if(f.Cards.attack!=AttributeCard.None) Caption(new Rect(x+20,515,498,22),AttributeCards.Description(f.Cards.attack),17,cyan);
            if(f.Cards.defense!=AttributeCard.None) Caption(new Rect(x+20,536,498,22),AttributeCards.Description(f.Cards.defense),17,cyan);
            if(f.Cards.charm.first.Valid) Caption(new Rect(x+20,556,498,22),"護石　"+f.Cards.charm.Summary,17,cyan);
        }

        void DrawStoryEntry()
        {
            Button(StoryTitleRect,"",orange);
            Caption(new Rect(382,190,516,27),"全国制覇への道   /   "+Tournament.Name(league.lap),20,ink,true);
            Caption(new Rect(378,217,524,55),"ストーリーモード",40,ink,true);
            Button(TrainingTitleRect,"",panel);
            Caption(new Rect(379,424,522,40),"選手育成",30,cream,true);
            Caption(new Rect(379,464,522,28),"部活石でレベルアップ ・ カードを装備",19,cyan,true);
        }
        void Caption(Rect r,string value,int size,Color color,bool middle=false)
        {
            var style=new GUIStyle(middle?centered:text){fontSize=size,fontStyle=FontStyle.Bold};
            Vector2 want=style.CalcSize(new GUIContent(value));
            if(want.x>r.width || want.y>r.height)style.fontSize=Mathf.Max(10,Mathf.FloorToInt(size*Mathf.Min(r.width/Mathf.Max(1,want.x),r.height/Mathf.Max(1,want.y))));
            Label(r,value,style,color);
        }
        void Target(Rect r,Action action){if(action!=null)leagueTargets.Add(new KeyValuePair<Rect,Action>(r,action));}
        void Choice(Rect r,string value,Color color,Action action)
        {Button(r,"",color,null,action==null);Caption(r,value,24,action==null?new Color(.50f,.57f,.63f):color==cyan||color==orange||color==gold?ink:cream,true);Target(r,action);}
        void RouteLeaguePage(Vector2 p)
        {
            if(paintedPage!=ScreenState)return;
            for(int i=leagueTargets.Count-1;i>=0;i--)if(leagueTargets[i].Key.Contains(p))
            {var action=leagueTargets[i].Value;leagueTargets.Clear();action();return;}
        }
        void Board(Rect r,Color accent)
        {ArcadeSkin.RoundRect(r,panel,12);Fill(new Rect(r.x+2,r.y+8,4,r.height-16),accent);}
        void DrawLeaguePage()
        {
            leagueTargets.Clear();paintedPage=ScreenState;MenuBackground(false);
            Fill(new Rect(0,0,1280,720),new Color(.018f,.032f,.063f,.82f));
            Choice(new Rect(26,20,128,64),"‹ 戻る",line,
                ScreenState==GameScreen.StoneShop && stonePurchaseInProgress ? (Action)null : LeagueBack);
            string page = ScreenState==GameScreen.StoneShop?"部活石ストア":ScreenState==GameScreen.Training?"キャラ育成":ScreenState==GameScreen.Team?"加入選手":
                ScreenState==GameScreen.Ending?"大会記録":ScreenState==GameScreen.League?"全国制覇への道":
                ScreenState==GameScreen.Draw?"育成ガチャ":"出場選手を選ぶ";
            Caption(new Rect(180,10,ScreenState==GameScreen.Training?355:610,83),page,41,cream);
            if (ScreenState==GameScreen.Training && levelUpClub==null)
                Choice(new Rect(548,20,254,64),"部活石ストア",line,OpenStoneShop);
            string balance = "勝利チケット   " + league.tickets + " 枚";
            Caption(new Rect(850,23,400,55),balance,24,gold,true);
            Fill(new Rect(28,98,1224,2),line);
            if(ScreenState==GameScreen.StoneShop)DrawStoneShop();
            else if(ScreenState==GameScreen.Training)
            {
                DrawTraining();
                if (levelUpClub!=null) DrawLevelUp();
            }
            else if(ScreenState==GameScreen.Team)DrawTeam();
            else if(ScreenState==GameScreen.Ending)DrawEnding();
            else if(ScreenState==GameScreen.League)DrawTour();
            else if(ScreenState==GameScreen.Draw)DrawGacha();
            else if(ScreenState==GameScreen.ChapterEntry)DrawChapterEntry();
        }

        void DrawTour()
        {
            bool drill=league.lesson<5;
            int completed=league.cleared/3;
            var school=School.Tour[schoolIndex];
            bool running=league.chapterSchool==schoolIndex && !league.chapterLost;
            int nextSlot=running?league.chapterNext:0;
            Caption(new Rect(34,110,1030,44),drill?"入部試験  /  体育の授業":
                Tournament.Name(league.lap)+"   "+league.lap+"/4   /   "+completed+"校制覇   ·   全"+School.Tour.Length+"校",24,gold);
            if(!drill)
            {
                for(int i=0;i<School.Tour.Length;i++)
                {
                    int index=i;
                    Choice(new Rect(32+i*174,160,159,54),School.Tour[i].Region,
                        schoolIndex==i?cyan:line,league.ChapterOpen(i)?()=>schoolIndex=index:(Action)null);
                }
            }
            Board(new Rect(32,drill?164:233,775,drill?365:296),drill?cyan:gold);
            float y=drill?180:244;
            Caption(new Rect(58,y,720,48),drill?"体育教師の基礎レッスン":school.Name+"  /  "+school.ChapterName,33,cream);
            Caption(new Rect(58,y+54,720,40),drill?"帰宅部で基本操作を練習。時間は無制限。":school.Motto,21,cyan);
            if(drill)
            {
                for(int i=0;i<5;i++)
                {
                    Rect r=new Rect(58+i*143,326,132,144);
                    Fill(r,i==league.lesson?new Color(.12f,.29f,.32f):ink);
                    Caption(new Rect(r.x,r.y+12,r.width,52),i<league.lesson?"済":(i+1).ToString("00"),32,i<=league.lesson?gold:line,true);
                    Caption(new Rect(r.x+4,r.y+70,r.width-8,46),i==4?"先生と勝負":lessons[i],20,cream,true);
                }
            }
            else for(int i=0;i<3;i++)
            {
                Rect r=new Rect(58+i*246,348,232,154);
                bool next=i==nextSlot;
                Color edge=next?gold:line;
                Fill(r,ink);Border(r,edge,next?3:1);
                Portrait(new Rect(r.x+4,r.y+15,100,111),school.Team[i]);
                Caption(new Rect(r.x+97,r.y+12,125,32),i==2?"第3戦  主将":(i==0?"第1戦  先鋒":"第2戦  中堅"),16,i==2?gold:cyan);
                Caption(new Rect(r.x+97,r.y+44,125,42),school.Students[i],27,cream);
                Caption(new Rect(r.x+97,r.y+89,125,30),Catalog.Get(school.Team[i]).Name,16,cream);
                Caption(new Rect(r.x+5,r.y+122,222,26),i<nextSlot?"勝利済み":next?"次の対戦":"順番に対戦",14,next?gold:line,true);
            }
            Board(new Rect(832,drill?164:233,415,drill?365:296),cyan);
            float ry=drill?186:248;
            Caption(new Rect(856,ry,361,36),drill?"次の課題":"章のホームステージ",20,cyan);
            Caption(new Rect(856,ry+38,361,52),drill?lessons[league.lesson]:StageName(school.Stage),32,cream);
            if(drill) Caption(new Rect(856,ry+104,361,45),instructions[league.lesson],20,cream);
            else
            {
                int match=schoolIndex*3+nextSlot;
                Caption(new Rect(856,ry+92,367,33),"第"+(nextSlot+1)+"戦  /  敵 Lv."+School.OpponentLevel(match,league.lap)+
                    "  /  判断 "+School.Profile(match,league.lap).Judgment+"/10"+(School.HasBossBonus(match,league.lap)?"  /  能力 ×1.2":""),19,gold);
                Caption(new Rect(856,ry+131,367,30),running?
                   "出場中   "+Catalog.Get(league.chapterClub).Name+" Lv."+league.LevelOf(league.chapterClub):
                   "解放済みの部活から1人選んで挑戦",18,cream);
                if (running)
                    Choice(new Rect(856,ry+163,367,30),"新しく出場選手を選ぶ（第1戦から）",line,OpenChapterEntry);
            }
            Choice(new Rect(854,444,370,64),
                drill?"授業を始める":running?"第"+(nextSlot+1)+"戦から再開":"出場選手を選ぶ",
                orange,drill || running?StartLeagueMatch:(Action)OpenChapterEntry);
            Choice(new Rect(32,554,358,74),"解放  "+league.unlockedClubs.Count+" / "+Catalog.Clubs.Count+"  ·  加入選手",line,OpenTeam);
            Choice(new Rect(408,554,396,74),"育成・カード",line,OpenTraining);
            Choice(new Rect(832,554,415,74),"育成ガチャ",cyan,()=>{drawnStone=ClubStone.None;ChangePage(GameScreen.Draw);});
            if(!drill && league.cleared==School.Total)
            {
                Choice(new Rect(840,643,400,60),league.lap<Tournament.MaxLap?"次の大会へ":"全国制覇の記録",orange,()=>ChangePage(GameScreen.Ending));
                Caption(new Rect(36,643,775,60),Tournament.Name(league.lap)+" 制覇　解放選手と育成を引き継ぎます",20,gold,true);
                return;
            }
            if(!drill) Caption(new Rect(36,637,1206,36),school.Students[2]+"「"+School.Challenges[schoolIndex]+"」",22,gold,true);
            Caption(new Rect(35,drill?650:675,1210,drill?42:31),drill?
                "全5課題を修了すると地区予選が解放されます。":
                (league.lap==1?"勝って部活を解放  /  ":"勝利報酬  /  ")+"部活石・護石カード・チケット",19,cream,true);
        }

        void DrawChapterEntry()
        {
            var school=School.Tour[schoolIndex];
            Caption(new Rect(35,108,770,55),school.Name+"   /   "+school.ChapterName,30,cream);
            for (int i=0;i<Catalog.Clubs.Count;i++)
            {
                var club=Catalog.Clubs[i];
                bool open=league.IsUnlocked(club.Id);
                bool selected=chapterPick==club.Id;
                Rect card=new Rect(35+i%7*108,168+i/7*164,101,152);
                Board(card,selected?gold:open?cyan:line);
                if (selected) Border(card,gold,2);
                Portrait(new Rect(card.x+6,card.y+6,89,87),club.Id);
                if (!open) Fill(new Rect(card.x+4,card.y+7,93,86),Opacity(ink,.7f));
                Caption(new Rect(card.x+6,card.y+93,89,26),club.Name,17,cream,true);
                Caption(new Rect(card.x+6,card.y+119,89,27),open?"Lv."+league.LevelOf(club.Id):"未解放",16,selected?gold:open?cyan:line,true);
                if (open) Target(card,()=>chapterPick=club.Id);
            }
            Board(new Rect(801,118,444,568),cyan);
            Caption(new Rect(829,140,385,38),StageName(school.Stage)+"   /   全3戦",25,gold,true);
            Portrait(new Rect(863,180,320,244),chapterPick);
            Caption(new Rect(829,416,385,46),Catalog.Get(chapterPick).Name+" Lv."+league.LevelOf(chapterPick),32,cream,true);
            Caption(new Rect(829,467,385,37),"この選手で第1戦から主将戦まで",21,cyan,true);
            Caption(new Rect(829,507,385,33),league.lap==1?"勝利で対戦相手の部活が解放される":
                "第1戦  相手 Lv."+School.OpponentLevel(schoolIndex*3,league.lap)+"  /  判断 "+School.Profile(schoolIndex*3,league.lap).Judgment+"/10",17,cream,true);
            Choice(new Rect(829,567,385,75),"第1戦へ",orange,BeginSelectedChapter);
        }

        void DrawGacha()
        {
            var r=new Rect(32,129,718,545);Board(r,drawnStone==ClubStone.None?gold:stoneColors[(int)drawnStone]);
            Vector2 center=new Vector2(394,355);float age=Time.unscaledTime-drawAt;
            bool sealedPack=drawnStone==ClubStone.None || age<.78f;
            Color accent=sealedPack?gold:stoneColors[(int)drawnStone];
            for(int i=0;i<18;i++)
            {
                float a=i*Mathf.PI/9+Time.unscaledTime*.09f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                ArcadeSkin.Line(center+d*110,center+d*(i%2==0?183:145),Opacity(accent,.28f),i%2==0?3:1);
            }
            Rect card=new Rect(291,222,206,258);Fill(card,ink);Border(card,accent,4);
            if(sealedPack)
            {
                Caption(card,"部",84,gold,true);
                Caption(new Rect(309,419,170,40),"CLUB CLASH",18,cyan,true);
            }
            else
            {
                DrawStone(new Vector2(394,327),84,drawnStone);
                Caption(new Rect(296,410,196,50),ClubStones.Experience(drawnStone) + " XP",25,accent,true);
            }
            Caption(new Rect(57,510,670,58),sealedPack?"育成パック":ClubStones.Name(drawnStone) + "の部活石 ×1",38,cream,true);
            Caption(new Rect(57,573,670,52),sealedPack?"好きな部活の育成に使えます":"キャラ育成画面で使えます",22,accent,true);
            if(drawnStone!=ClubStone.None && age<3.1f) DrawRewardStage(drawnStone, age);
            Board(new Rect(781,129,466,545),cyan);
            Caption(new Rect(809,158,409,57),"部活石抽選",33,cream);
            Caption(new Rect(809,229,409,45),"1回  /  勝利チケット1枚",23,gold);
            string[] odds={"48%","30%","15%","6%","1%"};
            for(int i=1;i<=5;i++)
            {
                Caption(new Rect(817,286+(i-1)*44,230,38),ClubStones.Name((ClubStone)i)+"の部活石   "+ClubStones.Experience((ClubStone)i)+" XP",22,stoneColors[i]);
                Caption(new Rect(1090,286+(i-1)*44,110,38),odds[i-1],20,cream,true);
            }
            bool canPull = league.tickets > 0;
            Choice(new Rect(808,520,412,62),canPull?"1回引く":"抽選できません",canPull?orange:line,
                canPull && (drawnStone==ClubStone.None || age>2.45f) ? () =>
                {
                    drawnStone = league.Pull(rewards);
                    if (drawnStone == ClubStone.None) return;
                    drawAt = Time.unscaledTime;
                    SaveLeague();
                    StartCoroutine(RewardChime((int)drawnStone));
                } : (Action)null);
            Choice(new Rect(808,596,412,54),"キャラ育成へ",line,OpenTraining);
        }

        string VictoryReward() => ClubStones.Name(resultReward.Color)+"の部活石 ×"+resultReward.Count+
            "　　勝利チケット +"+league.RewardTickets;

        void DrawVictoryUnlocks(Rect r)
        {
            string unlock = resultUnlockedClub == null ? "" : Catalog.Get(resultUnlockedClub).Name+" 解放";
            string card = resultReward.Card == AttributeCard.None ? "" : "属性カード「"+AttributeCards.Name(resultReward.Card)+"」獲得";
            string charm = resultReward.Charm==null ? "" : "護石カード獲得";
            string receipt=string.Join("   ",new[]{unlock,card,charm}).Trim();
            if (receipt.Length>0) Caption(r,receipt,23,cyan,true);
        }

        void DrawChapterLoss()
        {
            Fill(FullScreenDesignRect(),new Color(0,0,0,.68f));
            Board(new Rect(333,148,614,447),orange);
            Caption(new Rect(355,168,570,82),"章 第"+(activeMatch%3+1)+"戦で敗退",47,cream,true);
            Caption(new Rect(355,265,570,48),"獲得済みの部活石・カード・解放選手は保持",23,gold,true);
            Caption(new Rect(355,319,570,38),"選手を強化して第1戦から挑戦できます",20,cream,true);
            Button(ResultRetryRect,"第1戦から",orange,null,continuePending || ResultTransitionPending);
            Button(ResultTitleRect,"育成へ",line,null,continuePending || ResultTransitionPending);
            bool ready=!continuePending && continueAds!=null && continueAds.ContinueReady;
            Button(ChapterContinueRect,continuePending?"動画広告を視聴中":ready?"動画広告で第"+(activeMatch%3+1)+"戦を再開":"動画広告は現在利用できません",cyan,null,!ready);
            if(continueMessage!=null) Caption(new Rect(350,558,580,32),continueMessage,17,cream,true);
        }

        void DrawMissionStrip()
        {
            if(CurrentBattle.Phase!=BattlePhase.Fight || CurrentBattle.Paused || FightCalloutVisible)return;
            bool drill=activeLesson>=0;Rect r=new Rect(328,117,624,drill?61:39);ArcadeSkin.RoundRect(r,Opacity(ink,.9f),9);
            string lineText=drill?(activeLesson+1)+"/5   "+instructions[activeLesson]+"   ["+keys[activeLesson]+"]":
                School.Tour[activeMatch/3].Name+"　"+(activeMatch%3==2?"主将":"部員")+" "+School.Tour[activeMatch/3].Students[activeMatch%3]+"　Lv."+School.OpponentLevel(activeMatch,league.lap)+"　判断 "+School.Profile(activeMatch,league.lap).Judgment+"/10"
                +(School.HasBossBonus(activeMatch,league.lap)?"　能力 ×1.2":"");
            Caption(r,lineText,drill?21:17,drill?cream:gold,true);
        }
        void DrawLeagueResult()
        {
            bool win=CurrentBattle.Winner==0;bool drill=activeLesson>=0;
            if (!win && !drill) { DrawChapterLoss(); return; }
            if(win && !drill && activeMatch%3==2)
            {
                Fill(FullScreenDesignRect(),new Color(.015f,.027f,.052f,.84f));
                bool champion=activeMatch==School.Total-1;
                Color metal=champion?gold:cyan;
                Caption(new Rect(200,68,880,55),champion?Tournament.Name(league.lap):"学校制覇",32,metal,true);
                Caption(new Rect(130,134,1020,100),champion?Tournament.Name(league.lap)+" 制覇":
                    School.Tour[activeMatch/3].Name+" 制覇",67,cream,true);
                Caption(new Rect(86,250,1108,53),School.Farewells[activeMatch/3],26,metal,true);
                if(resultReward.Color!=ClubStone.None)Caption(new Rect(165,310,950,41),VictoryReward(),22,cream,true);
                DrawVictoryUnlocks(new Rect(165,353,950,32));
                for(int i=0;i<School.Tour.Length;i++)
                {
                    Rect flag=new Rect(291+i*101,548,89,76);
                    Fill(flag,i<=activeMatch/3?metal:line);
                    Caption(flag,School.Tour[i].Region,15,i<=activeMatch/3?ink:cream,true);
                }
                if(joinedSchool>=0)Caption(new Rect(178,480,924,56),School.CaptainName(joinedSchool)+"（"+Catalog.Get(School.CaptainClub(joinedSchool)).Name+"）が仲間になった！",29,gold,true);
                Button(ResultRetryRect,champion?"大会記録":"次の学校へ",orange,null,continuePending || ResultTransitionPending);Button(ResultTitleRect,"大会マップ",line,null,continuePending || ResultTransitionPending);return;
            }
            Fill(FullScreenDesignRect(),new Color(0,0,0,.60f));Board(new Rect(340,150,600,365),win?gold:orange);
            string heading=!win?"敗退":drill?(activeLesson==4?"入部試験 合格":"課題クリア"):activeMatch==School.Total-1?"全国制覇！":activeMatch%3==2?"学校制覇！":"勝利！";
            Caption(new Rect(366,166,548,80),heading,53,win?gold:cream,true);
            string sub=!win?"キャラを育てて再挑戦できます":drill?(activeLesson==4?"白の部活石 ×2　勝利チケット ×1":"達成  /  "+lessons[activeLesson]):School.Tour[activeMatch/3].Name+"   "+School.Tour[activeMatch/3].Students[activeMatch%3]+" に勝利";
            Caption(new Rect(365,249,550,44),sub,23,cream,true);
            if(resultReward.Color!=ClubStone.None)Caption(new Rect(366,296,548,40),VictoryReward(),22,gold,true);
            DrawVictoryUnlocks(new Rect(366,341,548,40));
            Button(ResultRetryRect,win?(drill && activeLesson<4?"次の課題":!drill && activeMatch%3<2?"次の試合":"大会へ"):"再挑戦",orange,null,continuePending || ResultTransitionPending);
            Button(ResultTitleRect,"大会マップ",line,null,continuePending || ResultTransitionPending);
        }

        Texture2D finaleSheet;
        void DrawFinaleStamp(Fighter winner,ClubSignature sig,Color club)
        {
            if(finaleSheet==null)finaleSheet=Resources.Load<Texture2D>("Branding/FinaleStamps");
            if(finaleSheet==null)return;
            float age=roundAge, fade=Mathf.SmoothStep(0,1,age/.10f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.80f,2.42f,age)));
            if(fade<=0)return;
            float winnerX=DesignPoint(Visuals.SceneCamera.WorldToScreenPoint(new Vector3(winner.X,0,0))).x;
            float side=winnerX>640?-1:1;
            float width=460+115*(1-Mathf.Clamp01(age/.18f)), x=640+side*322;
            float y=276-10*Mathf.Sin(Mathf.Clamp01(age/.36f)*Mathf.PI);
            var prev=GUI.color;GUI.color=new Color(1,1,1,fade);
            GUI.DrawTextureWithTexCoords(new Rect(x-width/2,y-width*.28125f,width,width*.5625f),finaleSheet,
                new Rect(sig.Emblem%4/4f,(4-sig.Emblem/4)/5f,.25f,.2f));GUI.color=prev;
            float pulse=(1-Mathf.Clamp01(age/.62f))*fade;
            if(pulse<=0)return;
            Rect full=FullScreenDesignRect();
            for(int i=0;i<7;i++)
            {
                float ry=134+i*53;
                float reach=108+(i%3)*45;
                ArcadeSkin.Line(new Vector2(full.xMin,ry),new Vector2(full.xMin+reach,Mathf.Lerp(ry,330,.30f)),Opacity(club,pulse*.68f),2+i%3);
                ArcadeSkin.Line(new Vector2(full.xMax,ry),new Vector2(full.xMax-reach,Mathf.Lerp(ry,330,.30f)),Opacity(gold,pulse*.68f),2+i%3);
            }
        }
        void DrawFinale()
        {
            Fighter f=CurrentBattle.Fighters[CurrentBattle.RoundWinner];
            var sig=ClubSignature.For(f.ClubId);var pose=ClubFinale.For(f.ClubId);
            Color club=ColorUtility.TryParseHtmlString(f.Club.Color,out var tint)?tint:gold;
            DrawFinaleStamp(f,sig,club);
            float open=Mathf.SmoothStep(0,1,roundAge/.24f);
            float y=Mathf.Lerp(726,515,open);
            Fill(new Rect(0,0,1280,10*open),ink);Fill(new Rect(0,y,1280,720-y),new Color(.033f,.043f,.09f,.97f));
            Fill(new Rect(0,y,1280,5),club);Fill(new Rect(0,y+6,1280*open,2),gold);
            PrepareFightHud();DrawFace(new Rect(27,y+14,305,172),f.ClubId,false,1,false);
            Caption(new Rect(350,y+16,560,39),f.Club.Name+"    /    決め技決着",20,gold);
            Caption(new Rect(346,y+55,600,88),sig.Name,61,cream);
            Caption(new Rect(354,y+144,562,41),roundAge>.64f?pose.Pose:"",23,Color.Lerp(club,cream,.65f));
            Caption(new Rect(971,y+26,263,112),"K.O.",83,gold,true);
            Caption(new Rect(952,y+132,292,42),"SIGNATURE FINISH",21,cream,true);
        }
    }
}
