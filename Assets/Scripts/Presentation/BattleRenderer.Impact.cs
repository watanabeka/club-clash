using UnityEngine;

namespace ClubClash
{
    public sealed partial class BattleRenderer
    {
        Sprite contactStamp, brokenHalo, rushLines, guardPlate, guardUpper, guardLower;
        static readonly Color ImpactInk = new Color(.94f, .52f, .22f);
        static readonly Color FinishGold = new Color(1, .75f, .23f);
        static readonly Color GuardBlue = new Color(.45f, .94f, 1);

        // An asymmetric, hand-cut impact silhouette. Three nested impressions give
        // it an ink edge, club-color body and bright core on the varied stage art.
        static readonly Vector2[] ContactOutline = {
            new Vector2(-46, 2), new Vector2(-17, 7), new Vector2(-28, 23), new Vector2(-9, 13),
            new Vector2(-12, 38), new Vector2(0, 16), new Vector2(10, 29), new Vector2(7, 10),
            new Vector2(43, 24), new Vector2(18, 4), new Vector2(45, 1), new Vector2(13, -6),
            new Vector2(24, -19), new Vector2(5, -11), new Vector2(8, -36), new Vector2(-4, -13),
            new Vector2(-17, -23), new Vector2(-11, -7), new Vector2(-32, -10), new Vector2(-20, -3)
        };

        void CreateImpactSprites()
        {
            contactStamp = PixelSprite(96, 80, (x, y) =>
            {
                float px = x - 47.5f, py = y - 39.5f;
                bool inside = false;
                for (int i = 0, j = ContactOutline.Length - 1; i < ContactOutline.Length; j = i++)
                {
                    Vector2 a = ContactOutline[i], b = ContactOutline[j];
                    if ((a.y > py) != (b.y > py) && px < a.x + (b.x - a.x) * (py - a.y) / (b.y - a.y))
                        inside = !inside;
                }
                return inside ? Color.white : Color.clear;
            });
            brokenHalo = PixelSprite(104, 104, (x, y) =>
            {
                float dx = x - 51.5f, dy = y - 51.5f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float sector = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2) * 3 + .23f, 1);
                bool rim = radius > 45 && radius < 50 && sector < .74f;
                bool keyline = radius > 40 && radius < 42 && sector > .52f && sector < .94f;
                return rim || keyline ? Color.white : Color.clear;
            });
            rushLines = PixelSprite(192, 132, (x, y) =>
            {
                float dx = (x - 95.5f) / 95, dy = (y - 65.5f) / 65;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float sectors = (Mathf.Atan2(dy, dx) / (Mathf.PI * 2) + .5f) * 29;
                int ray = Mathf.FloorToInt(sectors);
                float start = .32f + (ray * 7 % 11) * .034f;
                float end = .8f + (ray * 3 % 7) * .032f;
                if (radius < start || radius > end) return Color.clear;
                float t = (radius - start) / (end - start);
                float centre = .4f + (ray * 5 % 7) * .035f;
                float width = (ray % 4 == 0 ? .21f : .105f) * Mathf.Min(t * 4, (1 - t) * 2);
                return Mathf.Abs(sectors - ray - centre) < width ? Color.white : Color.clear;
            });
            guardPlate = PixelSprite(58, 84, (x, y) => GuardPixel(x, y, 0));
            guardUpper = PixelSprite(58, 84, (x, y) => GuardPixel(x, y, 1));
            guardLower = PixelSprite(58, 84, (x, y) => GuardPixel(x, y, -1));
        }

        static Color GuardPixel(int x, int y, int half)
        {
            float dx = Mathf.Abs(x - 28.5f), dy = Mathf.Abs(y - 41.5f);
            float edge = Mathf.Max(dx / 26, (dy + dx * .53f) / 39);
            float crack = 38 + Mathf.Floor(x / 8f) * 3 - (x % 16 < 8 ? 0 : 5);
            if (edge > 1 || (half < 0 && y >= crack) || (half > 0 && y < crack)) return Color.clear;
            if (edge > .9f || (half != 0 && Mathf.Abs(y - crack) < 2)) return Color.white;
            if (edge > .74f && edge < .79f) return new Color(1, 1, 1, .75f);
            return new Color(1, 1, 1, (x + y) % 9 < 2 ? .32f : .15f);
        }

        float FacingAtImpact(BattleEvent e)
        {
            Fighter attacker = battle.Fighters[e.Owner];
            float distance = e.X - attacker.X;
            return Mathf.Abs(distance) > 1 ? Mathf.Sign(distance) : attacker.Facing;
        }

        void DrawContact(BattleEvent e, float x, float y, Color club, bool knockout)
        {
            float facing = FacingAtImpact(e);
            bool heavy = e.Button == "b";
            int tier = e.HitCount >= 5 ? 3 : heavy || e.HitCount >= 3 ? 2 : e.HitCount == 2 ? 1 : 0;
            float size = .75f + tier * .27f;
            float tilt = e.Air ? -32 : e.Combo == 2 ? 36 : e.Combo == 1 ? -19 : 8;
            float rotation = facing > 0 ? tilt : 180 - tilt;
            Vector2 stamp = new Vector2(size * (heavy ? 1.25f : 1.12f), size);
            Color accent = tier >= 3 ? FinishGold : club;
            EmitFx(contactStamp, x, y, ImpactInk, .10f, stamp * 1.12f, Vector2.zero, 0, .12f, rotation, 0, 22);
            EmitFx(contactStamp, x, y, accent, .20f, stamp, Vector2.zero, 0, .21f, rotation, 0, 23);
            EmitFx(contactStamp, x, y, new Color(1, 1, .92f), .14f, stamp * .70f, Vector2.zero, 0, -.29f, rotation, 0, 24);
            // The round-end event supplies the larger halo and outward debris.
            if (knockout) return;
            Fragments(x, y, facing, accent, tier);
            if (tier > 0)
            {
                Vector2 oval = new Vector2(.78f, .56f) * size;
                EmitFx(brokenHalo, x, y, accent, .24f, oval, Vector2.zero, 0, .72f, rotation, 60 * facing, 18);
            }
            if (tier >= 2)
            {
                EmitFx(rushLines, x, y, Color.Lerp(club, Color.white, .52f), .24f,
                    new Vector2(1.38f, 1.32f) * size, Vector2.zero, 0, .23f, tilt * facing * .30f, 0, 4);
                shade = Mathf.Max(shade, .15f + (tier - 2) * .13f);
                impactZoom = Mathf.Max(impactZoom, .032f + (tier - 2) * .02f);
            }
            shake = Mathf.Max(shake, 2.2f + tier * 1.4f);
        }

        void Fragments(float x, float y, float facing, Color accent, int tier)
        {
            // Alternate long cut-paper slivers with small hot chips. Start away
            // from the core so the silhouettes read even on the first frozen frame.
            int count = 7 + tier * 2;
            for (int i = 0; i < count; i++)
            {
                float angle = (i + .15f + (i % 3) * .10f) * 2 * Mathf.PI / count;
                Vector2 dir = new Vector2(Mathf.Cos(angle) * facing, Mathf.Sin(angle));
                Vector2 at = new Vector2(x, y) + dir * (19 + tier * 6 + i % 3 * 5);
                float speed = 135 + (i * 5 % 7) * 20 + tier * 28;
                Color color = i % 3 == 1 ? Color.white : accent;
                bool sliver = i % 2 == 0;
                EmitFx(sliver ? sparkSprite : shardSprite, at.x, at.y, color, .20f + i % 4 * .045f,
                    sliver ? new Vector2(1.12f + tier * .24f, .48f) : Vector2.one * .65f,
                    dir * speed, 145, -.55f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, sliver ? 0 : 95, 24);
            }
        }

        void ShieldImpact(BattleEvent e, bool broken)
        {
            float facing = FacingAtImpact(e);
            float x = e.X - facing * 33, y = Floor + e.Y;
            Vector2 plate = new Vector2(.9f, 1.1f);
            float tilt = facing * 9;
            if (broken)
            {
                EmitFx(guardUpper, x, y + 6, FinishGold, .38f, plate, new Vector2(-55 * facing, 145), 360, .18f, tilt, 92 * facing, 26);
                EmitFx(guardLower, x, y - 6, FinishGold, .35f, plate, new Vector2(70 * facing, -75), 360, .15f, tilt, -70 * facing, 26);
                EmitFx(brokenHalo, x, y, FinishGold, .24f, Vector2.one * .8f, Vector2.zero, 0, 1.4f, 15, 80, 20);
                shade = Mathf.Max(shade, .22f);
                shake = Mathf.Max(shake, 6);
            }
            else
            {
                EmitFx(guardPlate, x, y, GuardBlue, .22f, plate, Vector2.zero, 0, .16f, tilt, 0, 24);
                EmitFx(brokenHalo, x, y, GuardBlue, .23f, new Vector2(.48f, .7f), Vector2.zero, 0, .72f, tilt, -60 * facing, 22);
                shake = Mathf.Max(shake, 1.8f);
            }
        }

        void KnockoutImpact(Fighter loser, Fighter winner, Vector2 contact)
        {
            float x = contact.x, y = contact.y;
            float facing = winner.Facing;
            EmitFx(rushLines, x, y, FinishGold, .44f, new Vector2(2.6f, 2.45f), Vector2.zero, 0, .48f, 5 * facing, 0, 4);
            EmitFx(brokenHalo, x, y, new Color(1, .95f, .67f), .35f, new Vector2(1.6f, 1.37f), Vector2.zero, 0, 1.12f, 18 * facing, 86 * facing, 19);
            EmitFx(brokenHalo, loser.X, Floor + 5, FinishGold, .42f, new Vector2(2.0f, .27f), Vector2.zero, 0, 1.6f, 0, 0, 4);
            Fragments(x, y, facing, FinishGold, 3);
            GroundDust(loser.X, 8, loser.Facing);
            impactZoom = Mathf.Max(impactZoom, .063f);
            shade = Mathf.Max(shade, .37f);
            shake = Mathf.Max(shake, 7.5f);
        }
    }
}
