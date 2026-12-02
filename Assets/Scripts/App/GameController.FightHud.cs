using UnityEngine;

namespace ClubClash
{
    public sealed partial class GameController
    {
        static readonly Color gold = new Color(1f,.80f,.30f);
        static readonly Color guardBlue = new Color(.52f,.98f,1f);
        Texture2D faces, inputSymbols, fightPanel;
        GUIStyle healthName, hudSmall, inputLabel, headline, kicker;
        Battle noticeBattle;
        Fighter noticePlayer;
        int noticeRound, noticeOwner;
        long lastNoticeEvent;
        string noticeTitle, noticeKicker;
        Color noticeAccent;
        float noticeAge, noticeLength;

        void PrepareFightHud()
        {
            if (headline != null) return;
            faces = Resources.Load<Texture2D>("Branding/ClubCutIns");
            inputSymbols = Resources.Load<Texture2D>("Branding/CombatInputs");
            fightPanel = Resources.Load<Texture2D>("Branding/FightPanel");
            healthName = new GUIStyle(fighterName) { fontSize = 25 };
            hudSmall = new GUIStyle(cardName) { fontSize = 16 };
            inputLabel = new GUIStyle(button) { fontSize = 20 };
            headline = new GUIStyle(fighterName) { fontSize = 43 };
            kicker = new GUIStyle(text) { fontSize = 18, fontStyle = FontStyle.Bold };
        }

        // Process the simulation's event list once even if several GUI passes render the same frame.
        internal void TickBattleCallouts(Battle battle, float dt)
        {
            if (battle != noticeBattle || noticeRound != battle.Round || noticePlayer != battle.Fighters[0])
            {
                noticeBattle = battle;
                noticeRound = battle.Round;
                noticePlayer = battle.Fighters[0];
                lastNoticeEvent = 0;
                noticeTitle = null;
            }
            if (battle.Paused) return;
            noticeAge += dt;
            foreach (var e in battle.Events)
            {
                if (e.Id <= lastNoticeEvent) continue;
                lastNoticeEvent = e.Id;
                if (e.Type != "clubtrait" && e.Type != "signature" && e.Type != "justguard" && e.Type != "attackcard" && e.Type != "resist" && e.Type != "charm") continue;
                bool noticeGuard = e.Type == "justguard";
                noticeOwner = e.Owner;
                noticeTitle = noticeGuard ? "ジャストガード" : e.MoveName;
                var fighter = battle.Fighters[e.Owner];
                noticeKicker = fighter.Club.Name + (noticeGuard ? "  /  反撃のチャンス" : "  /  決め技");
                Color club;
                if (!ColorUtility.TryParseHtmlString(fighter.Club.Color,out club)) club = gold;
                noticeAccent = noticeGuard ? guardBlue : Color.Lerp(club,Color.white,.22f);
                if (e.Type == "clubtrait") noticeKicker = fighter.Ability.Description;
                else if (e.Type == "attackcard")
                    noticeKicker = "属性カード   /   "+AttributeCards.Description(fighter.Cards.attack);
                else if (e.Type == "charm")
                {
                    noticeKicker = fighter.Cards.charm.Summary;
                    noticeAccent = new Color(1,.8f,.44f);
                }
                else if (e.Type == "resist")
                {
                    noticeKicker = "耐性 発動";
                    noticeAccent = guardBlue;
                }
                noticeAge = 0;
                noticeLength = noticeGuard ? .76f : 1.12f;
            }
        }

        static Color Opacity(Color c, float alpha) { c.a *= alpha; return c; }

        void DrawFace(Rect target, string id, bool flip, float alpha, bool closeCrop)
        {
            if (faces == null) return;
            int index = ClubSignature.For(id).Emblem;
            float row = 4 - index / 4;
            // Normalized within a painted 192×100 cell. The eyes are registered at (94,40).
            Rect uv = closeCrop
                ? new Rect((index%4+.235f)/4f,(row+.075f)/5f,.54f/4f,.91f/5f)
                : new Rect(index%4/4f,row/5f,.25f,.2f);
            if (flip) { uv.x += uv.width; uv.width = -uv.width; }
            Color previous = GUI.color;
            GUI.color = Opacity(Color.white,alpha);
            GUI.DrawTextureWithTexCoords(target,faces,uv);
            GUI.color = previous;
        }

        void DrawInputGlyph(Rect target,int icon,Color tint)
        {
            if (inputSymbols == null) return;
            Color previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(target,inputSymbols,new Rect(icon/5f,0,.2f,1));
            GUI.color = previous;
        }

        void DrawFightHealth(int owner,Rect panelRect)
        {
            PrepareFightHud();
            bool cpuSide = owner == 1;
            Fighter f = CurrentBattle.Fighters[owner];
            Color accent = cpuSide ? orange : cyan;
            ArcadeSkin.Texture(panelRect,fightPanel,Color.white);
            float portraitX = cpuSide ? panelRect.xMax-98 : panelRect.x+12;
            var portrait = new Rect(portraitX,panelRect.y+12,84,72);
            Fill(new Rect(portrait.x-2,portrait.y-2,portrait.width+4,portrait.height+4),accent);
            if(f.ClubId=="teacher")Portrait(portrait,f.ClubId,true);else DrawFace(portrait,f.ClubId,cpuSide,1,true);
            float left = cpuSide ? panelRect.x+20 : portrait.xMax+12;
            float right = cpuSide ? portrait.x-11 : panelRect.xMax-20;
            Rect side = new Rect(left,panelRect.y+12,45,24);
            Fill(side,accent);
            Label(side,cpuSide ? "CPU" : "自分",hudSmall,ink);
            float reserve = f.HomeAdvantage ? 62 : 0;
            Rect name = new Rect(side.xMax+8,panelRect.y+4,right-side.xMax-8-reserve,40);
            if(string.IsNullOrEmpty(f.AthleteName))Label(name,f.Club.Name,healthName,cream);
            else Caption(name,f.AthleteName,25,gold);
            if (f.HomeAdvantage) Label(new Rect(right-62,panelRect.y+8,62,31),"×1.3",hudSmall,gold);

            Rect hp = new Rect(left,panelRect.y+46,right-left,20);
            float ratio = Mathf.Clamp01(f.Hp/f.MaxHp), trail = Mathf.Clamp01(hpTrail[owner]);
            Fill(hp,new Color(.16f,.21f,.29f));
            if (trail > 0) Fill(HudBar(hp,trail,cpuSide),new Color(.95f,.78f,.37f));
            if (ratio > 0)
            {
                Rect live = HudBar(hp,ratio,cpuSide);
                GUI.DrawTexture(live,skin.Gauge,ScaleMode.StretchToFill,true,0,accent,0,0);
                Fill(new Rect(live.x,live.y,live.width,2),Color.Lerp(accent,Color.white,.62f));
            }
            for(int i=1;i<4;i++) Fill(new Rect(hp.x+hp.width*i/4f,hp.y+2,2,hp.height-4),new Color(0,0,0,.32f));

            var shield = new Rect(left,panelRect.y+70,18,18);
            DrawInputGlyph(shield,1,f.GuardBroken>0?orange:cream);
            Rect guard = new Rect(left+23,panelRect.y+76,hp.width*.42f,6);
            Fill(guard,line);
            if (f.Stamina>0) Fill(HudBar(guard,Mathf.Clamp01(f.Stamina/f.MaxStamina),false),f.GuardBroken>0?orange:cream);
            if (f.IsPoisoned) Label(new Rect(right-105,panelRect.y+66,58,25),"毒 "+Mathf.CeilToInt(f.PoisonRemaining),hudSmall,new Color(.88f,.69f,1));
            for(int i=0;i<2;i++)
            {
                Vector2 center = new Vector2(right-29+i*18,panelRect.y+79);
                Matrix4x4 old = GUI.matrix;
                GUIUtility.RotateAroundPivot(45,center);
                Fill(new Rect(center.x-5,center.y-5,10,10),i<CurrentBattle.Wins[owner]?gold:line);
                GUI.matrix = old;
            }
        }

        static Rect HudBar(Rect track,float ratio,bool fromRight)
        {
            float w = track.width*ratio;
            return new Rect(fromRight?track.xMax-w:track.x,track.y,w,track.height);
        }

        bool FightCalloutVisible => noticeTitle != null && noticeAge < noticeLength && noticeBattle == CurrentBattle &&
            noticePlayer == CurrentBattle.Fighters[0] && noticeRound == CurrentBattle.Round;

        void DrawFightCallout()
        {
            if (!FightCalloutVisible) return;
            PrepareFightHud();
            var f = CurrentBattle.Fighters[noticeOwner];
            Color accent = noticeAccent;
            float enter = Mathf.Clamp01(noticeAge/.13f);
            float fade = Mathf.Clamp01((noticeLength-noticeAge)/.18f);
            float slide = (1-enter)*(1-enter)*64;
            Matrix4x4 before = GUI.matrix;
            GUI.matrix = before * Matrix4x4.Translate(new Vector3(337-slide,122-(1-fade)*12,0));
            Rect board = new Rect(0,0,606,111);
            ArcadeSkin.Texture(new Rect(4,5,606,111),fightPanel,Opacity(new Color(.06f,.07f,.12f),fade*.7f));
            ArcadeSkin.Texture(board,fightPanel,Opacity(Color.white,fade));
            DrawFace(new Rect(6,4,201,101),f.ClubId,false,fade,false);
            ArcadeSkin.Line(new Vector2(204,4),new Vector2(186,106),Opacity(accent,fade),4);
            Fill(new Rect(210,10,68,3),Opacity(accent,fade));
            Caption(new Rect(211,14,355,29),noticeKicker,19,Opacity(accent,fade));
            Rect name = new Rect(208,36,365,64);
            headline.fontSize = 45;
            moveContent.text = noticeTitle;
            Vector2 measured = headline.CalcSize(moveContent);
            float fit = Mathf.Min(name.width/measured.x,name.height/measured.y);
            if (fit < 1) headline.fontSize = Mathf.FloorToInt(headline.fontSize*fit);
            Label(new Rect(name.x+2,name.y+3,name.width,name.height),noticeTitle,headline,Opacity(ink,fade));
            Label(name,noticeTitle,headline,Opacity(cream,fade));
            float sweep = Mathf.SmoothStep(0,1,Mathf.Clamp01(noticeAge/.28f));
            Fill(new Rect(205,101,335*sweep,2),Opacity(accent,fade));
            GUI.matrix = before;
        }

        void FightControl(Rect r,string caption,int icon,bool active,Color accent,bool recharging=false)
        {
            PrepareFightHud();
            ArcadeSkin.Texture(new Rect(r.x,r.y+4,r.width,r.height),skin.Disc,new Color(0,0,0,.33f));
            bool powered = icon == 4;
            Color face = active ? Color.Lerp(accent,Color.white,.25f) :
                powered ? new Color(1,.66f,.25f) : new Color(.60f,.72f,.81f,.96f);
            ArcadeSkin.Texture(r,active?skin.PressedDisc:skin.Disc,face);
            ArcadeSkin.Texture(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),skin.ControlRim,accent);
            if (!recharging)
            {
                var glyph = new Rect(r.center.x-17,r.y+15+(active?2:0),34,31);
                DrawInputGlyph(new Rect(glyph.x+1,glyph.y+2,glyph.width,glyph.height),icon,ink);
                DrawInputGlyph(glyph,icon,powered?cream:accent);
            }
            Label(new Rect(r.x+2,r.y+46+(active?2:0),r.width-4,31),caption,inputLabel,Color.white);
        }

        void DrawStrongControl()
        {
            var f = CurrentBattle.Fighters[0];
            bool ready = f.FinisherReady && f.Grounded && CurrentBattle.Phase==BattlePhase.Fight;
            if (ready)
            {
                var glow = new Rect(strongRect.x-6,strongRect.y-6,strongRect.width+12,strongRect.height+12);
                ArcadeSkin.Texture(glow,skin.ControlRim,Opacity(gold,.85f));
                float y = f.HitCount>0 ? 232 : 129;
                Rect prompt = new Rect(46,y,177,39);
                ArcadeSkin.Texture(prompt,skin.ComboPlate,Color.white);
                DrawInputGlyph(new Rect(prompt.x+17,y+6,25,24),4,gold);
                Label(new Rect(prompt.x+39,y+2,120,28),"強で決め技",hudSmall,gold);
                Fill(new Rect(prompt.x+21,y+33,131*Mathf.Clamp01(f.FinisherRemaining/Fighter.FinisherDuration),2),gold);
            }
            FightControl(strongRect,ready?"決め技":"強攻撃",ready?4:3,touchB,ready?gold:orange,f.BCooldown>0);
            if (f.BCooldown > 0)
            {
                float ratio = Mathf.Clamp01(f.BCooldown/Mathf.Max(.1f,f.Club.StrongMove.Cooldown));
                ArcadeSkin.Arc(strongRect.center,strongRect.width*.48f,ratio,orange,4);
                Label(new Rect(strongRect.x+4,strongRect.y+13,strongRect.width-8,34),f.BCooldown.ToString("F1"),inputLabel,cream);
            }
        }
    }
}
