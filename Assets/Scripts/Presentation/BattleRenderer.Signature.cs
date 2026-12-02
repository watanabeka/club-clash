using UnityEngine;

namespace ClubClash
{
    public sealed partial class BattleRenderer
    {
        readonly Sprite[] clubCrests = new Sprite[19], clubRibbons = new Sprite[19];

        public Sprite CaptainMark(string clubId) => clubCrests[ClubSignature.For(clubId).Emblem];

        void LoadSignatureArt()
        {
            Texture2D art = Resources.Load<Texture2D>("SignatureMarks");
            if (art == null) { Debug.LogError("Missing signature art"); return; }
            for (int i = 0; i < clubCrests.Length; i++)
            {
                int x = i % 5 * 144, y = art.height - (i / 5 + 1) * 64;
                clubCrests[i] = SliceSignature(art, new Rect(x, y + 8, 48, 48));
                clubRibbons[i] = SliceSignature(art, new Rect(x + 48, y, 96, 64));
            }
        }

        Sprite SliceSignature(Texture2D atlas, Rect rect)
        {
            Sprite sprite = Sprite.Create(atlas, rect, new Vector2(.5f, .5f), 1, 0, SpriteMeshType.FullRect);
            generatedSprites.Add(sprite);
            return sprite;
        }

        static void SignaturePose(AttackState attack, ClubSignature style,
            out float x, out float y, out float angle, out float stretch)
        {
            float release = attack.Move.Startup;
            float prepare = Mathf.Clamp01(attack.Elapsed / Mathf.Max(.001f, release));
            float coil = Mathf.Sin(prepare * Mathf.PI);
            float follow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.70f, 1, prepare))
                * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(release + attack.Move.Active, attack.Total, attack.Elapsed)));
            float forward = style.Stroke == LightPath.Drive ? 16 : style.Stroke == LightPath.Jab ? 12 : 8;
            x = forward * follow - 6 * coil;
            y = style.Lift * follow;
            angle = style.Lean * (follow - coil * .60f);
            stretch = -.055f * coil + (style.Stroke == LightPath.Rise || style.Lift > 7 ? .044f : -.024f) * follow;
        }

        void RenderSignatureStroke(Fighter fighter, SpriteRenderer trail, AttackState attack)
        {
            float elapsed = attack.Elapsed - attack.Move.Startup;
            float active = attack.Move.Kind == "bike" ? attack.Move.Active : Mathf.Min(.12f, attack.Move.Active);
            trail.enabled = elapsed >= -.035f && elapsed < active + .12f && !attack.BikeEnded;
            if (!trail.enabled) return;
            var style = ClubSignature.For(fighter.ClubId);
            float open = Mathf.Lerp(.50f, 1, Mathf.InverseLerp(-.035f, .045f, elapsed));
            float fade = 1 - Mathf.InverseLerp(active, active + .12f, elapsed);
            bool bike = attack.Move.Kind == "bike";
            float reach = bike ? 144 : attack.Move.Projectile == null ? attack.Move.Reach : 95;
            float height = bike ? 36 : attack.Move.Projectile != null ? attack.Move.Projectile.Height
                : (attack.Move.Low + attack.Move.High) * .5f;
            trail.sprite = clubRibbons[style.Emblem];
            trail.flipX = fighter.Facing < 0;
            trail.color = new Color(1, 1, 1, fade * .94f);
            trail.transform.localPosition = new Vector3(fighter.Facing * (bike ? -38 : 12 + reach * .38f), height, 0);
            trail.transform.localRotation = Quaternion.identity;
            trail.transform.localScale = new Vector3(reach * open / 96, style.Stroke == LightPath.Jab ? .8f : 1.18f, 1);
        }

        void RenderSignatureWake(ProjectileVisual visual, Projectile shot, Vector2 direction, float angle)
        {
            ClubSignature style = ClubSignature.For(battle.Fighters[shot.Owner].ClubId);
            float length = Mathf.Clamp(shot.Radius * 5.5f, 72, 128);
            visual.Trail.sprite = clubRibbons[style.Emblem];
            visual.Trail.color = new Color(1, 1, 1, .91f);
            visual.Trail.transform.localPosition = -direction * (length * .48f);
            visual.Trail.transform.localRotation = Quaternion.Euler(0, 0, angle);
            visual.Trail.transform.localScale = new Vector3(length / 96, .70f, 1);
        }

        void SignatureWindup(BattleEvent action)
        {
            Fighter fighter = battle.Fighters[action.Owner];
            ClubSignature style = ClubSignature.For(fighter.ClubId);
            Color club = Hex(fighter.Club.Color);
            float facing = fighter.Facing, x = Mathf.Clamp(fighter.X - facing * 59, 40, World.Width - 40);
            float y = Floor + fighter.Y + 132;
            // Behind the cocked shoulder; the emblem reads as a crest, distinct
            // from the equipment in the painted hand or the eventual projectile.
            EmitFx(brokenHalo, x, y, club, .39f, Vector2.one * .69f, Vector2.zero, 0, .45f, -18 * facing, 85 * facing, 7);
            EmitFx(clubCrests[style.Emblem], x, y, Color.white, .36f, Vector2.one * 1.45f, new Vector2(-facing * 16, 12), 0, -.12f, 0, 0, 8);
            for (int i = 0; i < 4; i++)
            {
                float theta = (i * 90 + 23) * Mathf.Deg2Rad;
                Vector2 outward = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                EmitFx(streakSprite, x + outward.x * 52, y + outward.y * 52, Color.Lerp(club, Color.white, .65f),
                    .21f, new Vector2(.42f, .22f), -outward * 145, 0, -.45f, theta * Mathf.Rad2Deg, 0, 7);
            }
            impactZoom = Mathf.Max(impactZoom, .042f);
            shade = Mathf.Max(shade, .21f);
        }

        void SignatureContact(BattleEvent action, Vector2 contact, Color club)
        {
            Fighter fighter = battle.Fighters[action.Owner];
            ClubSignature style = ClubSignature.For(fighter.ClubId);
            float facing = FacingAtImpact(action);
            float angle = style.Stroke == LightPath.Rise ? 38 : style.Stroke == LightPath.Drop ? -37 :
                style.Stroke == LightPath.Sweep ? -9 : 6;
            // Keep the largest ribbons behind the bodies. The foreground point
            // stays small, at the simulated contact, even at the camera's closest zoom.
            for (int i = -1; i <= 1; i++)
            {
                float spread = style.Stroke == LightPath.Jab ? 10 : style.Stroke == LightPath.Sweep ? 31 : 22;
                float degrees = angle + spread * i;
                Vector2 ray = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad) * facing, Mathf.Sin(degrees * Mathf.Deg2Rad));
                Vector2 position = contact + ray * (46 + (i == 0 ? 14 : 0));
                EmitFx(clubRibbons[style.Emblem], position.x, position.y, Color.white, .32f + (i == 0 ? .10f : 0),
                    new Vector2(facing * (i == 0 ? 1.65f : 1.14f), .85f), ray * (90 - Mathf.Abs(i) * 12),
                    0, .38f, facing * degrees, 0, 8);
            }
            EmitFx(brokenHalo, contact.x, contact.y, club, .33f, Vector2.one * 1.12f, Vector2.zero,
                0, .72f, -19 * facing, 76 * facing, 7);
            EmitFx(contactStamp, contact.x, contact.y, ImpactInk, .15f, Vector2.one * 1.12f, Vector2.zero, 0, .12f, angle * facing, 0, 21);
            EmitFx(contactStamp, contact.x, contact.y, club, .18f, Vector2.one, Vector2.zero, 0, .20f, angle * facing, 0, 22);
            EmitFx(contactStamp, contact.x, contact.y, Color.white, .105f, Vector2.one * .68f, Vector2.zero, 0, -.24f, angle * facing, 0, 23);
            Fragments(contact.x, contact.y, facing, club, 2);
            impactZoom = Mathf.Max(impactZoom, .062f); shade = Mathf.Max(shade, .31f); shake = Mathf.Max(shake, 6.6f);
        }

        static readonly Vector2[][][] TalentGlyphs={
            // 下校ダッシュ
            new[]{new[]{new Vector2(-85,-22),new Vector2(-40,-22),new Vector2(0,-4)},
                new[]{new Vector2(-85,-2),new Vector2(-40,-2),new Vector2(0,16)},
                new[]{new Vector2(-85,18),new Vector2(-40,18),new Vector2(0,36)},
                new[]{new Vector2(0,-30),new Vector2(36,4),new Vector2(0,40)}},
            // 雷鳴
            new[]{new[]{new Vector2(-28,62),new Vector2(6,22),new Vector2(-6,19),new Vector2(27,-28),new Vector2(10,5),new Vector2(26,8)}},
            // ドライブシュート
            new[]{new[]{new Vector2(-26,-47),new Vector2(-6,-43),new Vector2(12,-38),new Vector2(27,-31),new Vector2(38,-23),new Vector2(46,-13),new Vector2(50,-3),new Vector2(49,7),new Vector2(44,16)},
                new[]{new Vector2(-10,-54),new Vector2(5,-50),new Vector2(18,-45),new Vector2(29,-38),new Vector2(37,-31),new Vector2(43,-23),new Vector2(47,-15),new Vector2(47,-6),new Vector2(44,2)}},
            // 広角打法
            new[]{new[]{new Vector2(-55,-22),new Vector2(64,40)},
                new[]{new Vector2(-55,-22),new Vector2(78,9)},
                new[]{new Vector2(-55,-22),new Vector2(73,-20)},
                new[]{new Vector2(48,-22),new Vector2(48,-16),new Vector2(46,-10),new Vector2(44,-5),new Vector2(41,1),new Vector2(38,6),new Vector2(34,11),new Vector2(28,16),new Vector2(23,21)}},
            // 床打ちスパイク
            new[]{new[]{new Vector2(-28,55),new Vector2(0,-28),new Vector2(20,43)},
                new[]{new Vector2(-40,-32),new Vector2(0,-23),new Vector2(45,-34)}},
            // 高速ラリー
            new[]{new[]{new Vector2(57,14),new Vector2(45,23),new Vector2(27,30),new Vector2(5,34),new Vector2(-18,33),new Vector2(-40,29),new Vector2(-56,21),new Vector2(-67,11),new Vector2(-69,0)},
                new[]{new Vector2(-67,1),new Vector2(-52,18),new Vector2(-78,20)},
                new[]{new Vector2(-52,-12),new Vector2(-43,-20),new Vector2(-28,-27),new Vector2(-10,-30),new Vector2(10,-31),new Vector2(29,-28),new Vector2(45,-22),new Vector2(56,-14),new Vector2(62,-5)}},
            // バックスピン
            new[]{new[]{new Vector2(58,2),new Vector2(43,20),new Vector2(9,30),new Vector2(-29,26),new Vector2(-54,11),new Vector2(-56,-9),new Vector2(-33,-25),new Vector2(4,-30),new Vector2(39,-22)},
                new[]{new Vector2(36,-23),new Vector2(49,-8),new Vector2(53,-31)}},
            // ウィービング
            new[]{new[]{new Vector2(6,46),new Vector2(-15,49),new Vector2(-36,43),new Vector2(-53,31),new Vector2(-63,13),new Vector2(-64,-7),new Vector2(-57,-26),new Vector2(-41,-41),new Vector2(-21,-48)},
                new[]{new Vector2(-4,-47),new Vector2(17,-49),new Vector2(38,-43),new Vector2(54,-30),new Vector2(64,-11),new Vector2(64,9),new Vector2(56,27),new Vector2(41,41),new Vector2(20,48)}},
            // 火矢
            new[]{new[]{new Vector2(-41,-25),new Vector2(-19,-2),new Vector2(-22,15),new Vector2(-7,8),new Vector2(4,47),new Vector2(16,13),new Vector2(30,22),new Vector2(24,-3),new Vector2(39,7),new Vector2(30,-25),new Vector2(0,-38),new Vector2(-41,-25)}},
            // アップテンポ
            new[]{new[]{new Vector2(-29,-14),new Vector2(-29,35),new Vector2(27,45),new Vector2(27,-7)},
                new[]{new Vector2(-28,-15),new Vector2(-31,-11),new Vector2(-37,-10),new Vector2(-43,-11),new Vector2(-46,-15),new Vector2(-43,-19),new Vector2(-37,-20),new Vector2(-31,-19),new Vector2(-28,-15)},
                new[]{new Vector2(27,-7),new Vector2(24,-3),new Vector2(18,-2),new Vector2(12,-3),new Vector2(9,-7),new Vector2(12,-11),new Vector2(18,-12),new Vector2(24,-11),new Vector2(27,-7)}},
            // 絵の具だまり
            new[]{new[]{new Vector2(66,-24),new Vector2(47,-14),new Vector2(0,-10),new Vector2(-47,-14),new Vector2(-66,-24),new Vector2(-47,-34),new Vector2(0,-38),new Vector2(47,-34),new Vector2(66,-24)},
                new[]{new Vector2(-43,-18),new Vector2(-25,16),new Vector2(-16,-7),new Vector2(10,39),new Vector2(22,9),new Vector2(47,21),new Vector2(36,-15)}},
            // 触媒反応
            new[]{new[]{new Vector2(-12,6),new Vector2(-20,21),new Vector2(-38,21),new Vector2(-46,6),new Vector2(-38,-9),new Vector2(-20,-9),new Vector2(-12,6)},
                new[]{new Vector2(22,7),new Vector2(14,22),new Vector2(-3,22),new Vector2(-12,7),new Vector2(-4,-8),new Vector2(14,-8),new Vector2(22,7)},
                new[]{new Vector2(21,7),new Vector2(37,18)},
                new[]{new Vector2(56,20),new Vector2(51,29),new Vector2(41,29),new Vector2(36,20),new Vector2(41,11),new Vector2(51,11),new Vector2(56,20)}},
            // 王手封じ
            new[]{new[]{new Vector2(-48,-30),new Vector2(48,-30)},
                new[]{new Vector2(-48,0),new Vector2(48,0)},
                new[]{new Vector2(-48,30),new Vector2(48,30)},
                new[]{new Vector2(-32,-34),new Vector2(-32,34)},
                new[]{new Vector2(0,-34),new Vector2(0,34)},
                new[]{new Vector2(32,-34),new Vector2(32,34)}},
            // パスカット
            new[]{new[]{new Vector2(-58,-28),new Vector2(-24,1),new Vector2(-8,19),new Vector2(49,29)},
                new[]{new Vector2(28,39),new Vector2(50,29),new Vector2(33,14)},
                new[]{new Vector2(-56,-4),new Vector2(-17,18)}},
            // 息継ぎ
            new[]{new[]{new Vector2(-22,0),new Vector2(-24,7),new Vector2(-28,12),new Vector2(-36,16),new Vector2(-44,17),new Vector2(-52,16),new Vector2(-60,12),new Vector2(-64,7),new Vector2(-66,0)},
                new[]{new Vector2(22,0),new Vector2(20,7),new Vector2(16,12),new Vector2(8,16),new Vector2(0,17),new Vector2(-8,16),new Vector2(-16,12),new Vector2(-20,7),new Vector2(-22,0)},
                new[]{new Vector2(66,0),new Vector2(64,7),new Vector2(60,12),new Vector2(52,16),new Vector2(44,17),new Vector2(36,16),new Vector2(28,12),new Vector2(24,7),new Vector2(22,0)},
                new[]{new Vector2(8,20),new Vector2(6,26),new Vector2(0,28),new Vector2(-6,26),new Vector2(-8,20),new Vector2(-6,14),new Vector2(0,12),new Vector2(6,14),new Vector2(8,20)}},
            // ハイリバウンド
            new[]{new[]{new Vector2(37,6),new Vector2(31,24),new Vector2(21,40),new Vector2(7,50),new Vector2(-8,53),new Vector2(-24,49),new Vector2(-38,39),new Vector2(-48,24),new Vector2(-53,5)},
                new[]{new Vector2(-47,-21),new Vector2(30,-21),new Vector2(18,-42),new Vector2(-32,-42),new Vector2(-47,-21)}},
            // 速攻プッシュ
            new[]{new[]{new Vector2(-48,26),new Vector2(8,6),new Vector2(46,-22),new Vector2(0,-7),new Vector2(-48,26)},
                new[]{new Vector2(-38,39),new Vector2(7,12)},
                new[]{new Vector2(-47,5),new Vector2(0,-8)}},
            // 一本背負い
            new[]{new[]{new Vector2(9,-37),new Vector2(38,-27),new Vector2(53,-6),new Vector2(49,17),new Vector2(26,33),new Vector2(-7,38),new Vector2(-37,28),new Vector2(-55,9),new Vector2(-52,-14)},
                new[]{new Vector2(-53,-12),new Vector2(-39,5),new Vector2(-64,0)},
                new[]{new Vector2(-34,-36),new Vector2(34,-36)}},
            // 墨封じ
            new[]{new[]{new Vector2(-42,27),new Vector2(33,23)},
                new[]{new Vector2(-35,9),new Vector2(23,8)},
                new[]{new Vector2(-10,39),new Vector2(-14,-10),new Vector2(-37,-34)},
                new[]{new Vector2(2,-7),new Vector2(35,-32)},
                new[]{new Vector2(-48,-45),new Vector2(50,-42)}},
        };

        void TrainingTrail(BattleEvent action)
        {
            var fighter = battle.Fighters[action.Owner];
            float facing = fighter.Facing;
            int emblem = ClubSignature.For(fighter.ClubId).Emblem;
            var tint = Hex(fighter.Club.Color);
            bool mastery = fighter.Level >= ClubTraining.MasteryLevel;
            float x = Mathf.Clamp(action.X + facing * 30, 45, World.Width - 45);
            float y = Floor + action.Y;
            EmitFx(clubRibbons[emblem], x, y, new Color(tint.r, tint.g, tint.b, mastery ? .9f : .65f),
                .28f, new Vector2(facing * (mastery ? 1.15f : .8f), .5f), new Vector2(facing * 58, 0), 0, .12f, 0, 0, 8);
            if (mastery)
                EmitFx(clubCrests[emblem], x, y - 30, new Color(1, 1, 1, .70f),
                    .42f, Vector2.one * .68f, new Vector2(0, 20), 0, .25f, 0, 0, 8);
        }

        void AbilityFlourish(BattleEvent action)
        {
            var fighter = battle.Fighters[action.Owner];
            int emblem = ClubSignature.For(fighter.ClubId).Emblem;
            var tint = Hex(fighter.Club.Color);
            float facing = fighter.Facing;
            bool mastery = fighter.Level >= ClubTraining.MasteryLevel;
            var origin=new Vector2(action.X,Floor+action.Y+23);
            if (mastery)
                EmitFx(brokenHalo, origin.x, origin.y, tint, .46f, Vector2.one * 1.45f,
                    Vector2.zero, 0, .8f, 22, 90 * facing, 8);
            foreach(var stroke in TalentGlyphs[emblem])
            {
                for(int j=1;j<stroke.Length;j++)
                {
                    var a=stroke[j-1];var b=stroke[j];
                    a.x*=facing;b.x*=facing;
                    var mid=(a+b)*.5f;var delta=b-a;
                    float angle=Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg;
                    EmitFx(whitePixel,origin.x+mid.x,origin.y+mid.y,Color.Lerp(tint,Color.white,.28f),
                        .65f,new Vector2(delta.magnitude+2,4),mid*.32f+Vector2.up*10,0,0,angle,0,23);
                }
            }
            EmitFx(clubCrests[emblem],origin.x-54*facing,origin.y+35,Color.white,.75f,
                Vector2.one*1.18f,new Vector2(-12*facing,30),0,.12f,0,0,25);
            EmitFx(clubRibbons[emblem],origin.x-20*facing,origin.y-19,Color.white,.37f,
                new Vector2(facing*1.35f,.8f),new Vector2(80*facing,0),0,.2f,0,0,8);
        }

        void CardImpact(BattleEvent action)
        {
            float x = action.X, y = Floor + action.Y;
            if (action.Kind == nameof(AttributeCard.Stun))
            {
                Color spark = new Color(1,.79f,.25f);
                Burst(x,y,spark,11,.9f);
                EmitFx(starSprite,x,y+42,spark,.38f,Vector2.one,new Vector2(0,42),0,.2f,0,105,24);
            }
            else if (action.Kind == nameof(AttributeCard.Wide))
            {
                EmitFx(brokenHalo,x,y,new Color(.43f,.89f,1),.38f,new Vector2(1.45f,.75f),
                    Vector2.zero,0,.8f,0,-22,10);
            }
            else
            {
                EmitFx(brokenHalo,x,Floor+9,new Color(.69f,.48f,1),.53f,new Vector2(1.16f,.32f),
                    Vector2.zero,0,.5f,0,80,8);
            }
        }

        void CharmImpact(BattleEvent action)
        {
            float x=action.X,y=Floor+action.Y;
            Color tint=action.Kind==nameof(CharmSkill.Shock)?new Color(.72f,.57f,1):
                action.Kind==nameof(CharmSkill.Stun)?new Color(1,.86f,.38f):new Color(1,.37f,.14f);
            Burst(x,y,tint,12,1f);
            EmitFx(brokenHalo,x,y,tint,.36f,Vector2.one*.96f,Vector2.up*17,0,.65f,0,80,11);
        }

        void CardResistance(BattleEvent action)
        {
            float x = action.X, y = Floor + action.Y;
            EmitFx(guardPlate,x,y,GuardBlue,.36f,Vector2.one*.84f,Vector2.up*18,0,.15f,0,0,20);
            Burst(x,y,GuardBlue,7,.64f);
        }

        void JustGuardBurst(BattleEvent action)
        {
            Fighter defender = battle.Fighters[action.Owner];
            float facing = defender.Facing, x = action.X + facing * 28, y = Floor + action.Y;
            EmitFx(guardPlate, x, y, new Color(.83f, 1, 1), .21f, new Vector2(1, 1.22f), Vector2.zero, 0, .10f, -6 * facing, 0, 18);
            EmitFx(brokenHalo, x, y, GuardBlue, .32f, Vector2.one * .78f, Vector2.zero, 0, .92f, 22, -110 * facing, 8);
            // Four outward ticks snap into a diamond around the shield. Symmetry
            // and almost no camera shake distinguish a timed block from a broken guard.
            for (int i = 0; i < 4; i++)
            {
                float theta = (i * 90 + 45) * Mathf.Deg2Rad;
                Vector2 ray = new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
                EmitFx(streakSprite, x + ray.x * 44, y + ray.y * 44, i % 2 == 0 ? FinishGold : GuardBlue,
                    .29f, new Vector2(.66f, .34f), ray * 104, 0, -.45f, theta * Mathf.Rad2Deg, 0, 23);
            }
            shade = Mathf.Max(shade, .17f); impactZoom = Mathf.Max(impactZoom, .025f);
        }
    }
}
