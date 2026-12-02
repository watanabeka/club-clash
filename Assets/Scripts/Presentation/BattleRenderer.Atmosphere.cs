using UnityEngine;

namespace ClubClash
{
    public sealed partial class BattleRenderer
    {
        readonly SpriteRenderer[] arenaDetails = new SpriteRenderer[13];
        readonly SpriteRenderer[] windowLight = new SpriteRenderer[2];
        Sprite petal, chalkMote, floorGlint;
        float arenaTime, arenaEnergy;
        StageId atmosphereStage = (StageId)(-1);

        void CreateArenaAtmosphere()
        {
            petal = PixelSprite(12, 9, (x, y) =>
            {
                // A notched sakura petal with a shaded fold and warm tip.
                float dx = (x - 5.5f) / 5.5f, dy = (y - 3.5f - dx * 1.8f) / 3.3f;
                if (dx * dx + dy * dy > 1 || (x > 8 && y > 4 && y < 7)) return Color.clear;
                if (dy < -.22f) return new Color(.88f, .43f, .60f);
                return dy > .45f ? new Color(1, .96f, .91f) : new Color(1, .75f, .80f);
            });
            chalkMote = PixelSprite(5, 5, (x, y) =>
            {
                if (Mathf.Abs(x - 2) + Mathf.Abs(y - 2) > 2) return Color.clear;
                return x == 2 || y == 2 ? Color.white : new Color(1, 1, 1, .38f);
            });
            floorGlint = PixelSprite(52, 9, (x, y) =>
            {
                float dx = Mathf.Abs(x - 25.5f) / 25, dy = Mathf.Abs(y - 4f);
                if (dy + dx * 5 > 5 || (dy > 1 && dx > .11f)) return Color.clear;
                return new Color(1, 1, 1, (1 - dx) * (1 - dy / 5f));
            });
            Sprite shafts = PixelSprite(96, 96, (x, y) =>
            {
                float v = y / 95f;
                float u = x / 95f + v * .62f - .83f;
                float width = .045f + (1 - v) * .15f;
                float strength = Mathf.Clamp01(1 - Mathf.Abs(u) / width);
                float edge = Mathf.Clamp01(v * 7) * Mathf.Clamp01((1 - v) * 7);
                float strip = Mathf.Abs(u + .06f) < .012f ? .25f : 1;
                return new Color(1, 1, 1, strength * edge * strip);
            });
            for (int i = 0; i < windowLight.Length; i++)
                windowLight[i] = CreateSprite("Window light", worldRoot.transform, shafts, -77);
            for (int i = 0; i < arenaDetails.Length; i++)
                arenaDetails[i] = CreateSprite("Stage detail", worldRoot.transform, null, -69);
        }

        void RenderArenaAtmosphere(float dt)
        {
            arenaEnergy = Mathf.MoveTowards(arenaEnergy, 0, dt * 1.7f);
            arenaTime += dt * (1 + arenaEnergy * 1.6f);
            bool indoors = renderedStage != StageId.Ground;
            if (atmosphereStage != renderedStage)
            {
                atmosphereStage = renderedStage;
                Sprite detail = renderedStage == StageId.Ground ? petal : renderedStage == StageId.Classroom ? chalkMote : floorGlint;
                foreach (SpriteRenderer r in arenaDetails) r.sprite = detail;
                foreach (SpriteRenderer light in windowLight) light.enabled = indoors;
            }
            for (int i = 0; i < windowLight.Length; i++)
            {
                SpriteRenderer light = windowLight[i];
                if (!indoors) continue;
                bool classroom = renderedStage == StageId.Classroom;
                float x = classroom ? 150 + i * 137 : 250 + i * 760;
                light.transform.position = new Vector3(x + Mathf.Sin(arenaTime * .24f + i) * 5, 438 - i * 21, 0);
                light.transform.localScale = new Vector3(classroom ? 3.4f : 3.8f, classroom ? 4.8f : 5.3f, 1);
                light.color = new Color(1, .89f, .67f, (classroom ? .14f : .11f) + .12f * arenaEnergy);
            }
            for (int i = 0; i < arenaDetails.Length; i++)
            {
                SpriteRenderer detail = arenaDetails[i];
                float phase = i * 2.39996f, depth = (i % 4) * .14f;
                float t = arenaTime;
                if (renderedStage == StageId.Ground)
                {
                    float x = Mathf.Repeat(i * 121 + t * (24 + depth * 26), 1510) - 115;
                    float y = 270 + Mathf.Repeat(i * 149 - t * (11 + depth * 12), 330) + 10 * Mathf.Sin(t * 1.35f + phase);
                    float flutter = Mathf.Cos(t * 2.1f + phase);
                    detail.color = new Color(1, 1, 1, .65f + depth * .4f);
                    detail.transform.SetPositionAndRotation(new Vector3(x, y, 0), Quaternion.Euler(0, 0, 45 * flutter + phase * 22));
                    detail.transform.localScale = new Vector3((.54f + depth) * (.3f + Mathf.Abs(flutter)), .65f + depth, 1);
                }
                else if (renderedStage == StageId.Classroom)
                {
                    float x = 38 + Mathf.Repeat(i * 73 + t * (4 + depth * 13), 480);
                    float y = 258 + Mathf.Repeat(i * 53 + t * (5 + depth * 9), 305);
                    float pulse = Mathf.Pow(.5f + .5f * Mathf.Sin(t * 1.4f + phase), 2);
                    detail.color = new Color(1, .96f, .77f, (.15f + .43f * pulse) * (.85f + arenaEnergy));
                    detail.transform.SetPositionAndRotation(new Vector3(x + Mathf.Sin(t * .8f + phase) * 8, y, 0), Quaternion.identity);
                    detail.transform.localScale = Vector3.one * (.47f + depth);
                }
                else
                {
                    float pulse = Mathf.Pow(Mathf.Max(0, Mathf.Cos(t * 1.15f - i * 1.55f)), 9);
                    float x = 65 + i * 97 + 12 * Mathf.Sin(t * .55f + phase);
                    float y = 155 + (i * 51 % 166);
                    detail.color = new Color(1, .94f, .76f, pulse * (.50f + arenaEnergy * .43f));
                    detail.transform.SetPositionAndRotation(new Vector3(x, y, 0), Quaternion.identity);
                    detail.transform.localScale = new Vector3(.48f + pulse * .48f, .65f, 1);
                }
            }
        }
    }
}
