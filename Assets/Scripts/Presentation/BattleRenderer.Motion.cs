using UnityEngine;

namespace ClubClash
{
    public sealed partial class BattleRenderer
    {
        readonly Sprite[] lightTrails = new Sprite[(int)LightPath.Drop + 1];

        static int IdleFrame(float age, ClubMotion motion) =>
            Mathf.FloorToInt(Mathf.Max(0, age) / motion.Beat) % 2;

        static void ApplyBodyMotion(Fighter f, FighterVisual visual, ClubMotion style, float scale)
        {
            float x = 0, y = 0, angle = 0, stretch = 0;
            if (f.Club.Id != "teacher")
            {
                AttackState a = f.Attack;
                if (a != null && a.Signature && f.State == "attack")
                    SignaturePose(a, ClubSignature.For(f.ClubId), out x, out y, out angle, out stretch);
                else if (a != null && a.Button == "a" && f.State == "attack")
                {
                    // Load the back foot, then snap into the painted contact frame on
                    // the simulation's active tick. Hitstop holds this exact silhouette.
                    float startup = Mathf.Max(.001f, a.Move.Startup);
                    float end = startup + a.Move.Active;
                    float windup = Mathf.Clamp01(a.Elapsed / startup);
                    float launch = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, 1, windup));
                    float release = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(end, a.Total, a.Elapsed));
                    float load = Mathf.Sin(Mathf.PI * windup);
                    float contact = launch * release;
                    float weight = a.Combo == 2 ? 1.20f : 1;
                    x = -4 * load;
                    stretch = -.024f * load;
                    angle = 2.5f * load;
                    switch (a.Move.Path)
                    {
                        case LightPath.Jab:
                            x += 6 * contact; angle -= 2 * contact; break;
                        case LightPath.Drive:
                            x += 12 * contact; angle -= 5 * contact; stretch -= .018f * contact; break;
                        case LightPath.Sweep:
                            x += 7 * contact; angle -= 4 * contact; stretch -= .055f * contact; break;
                        case LightPath.Rise:
                            x += 6 * contact; angle += 3 * contact; stretch += .035f * contact; break;
                        case LightPath.Drop:
                            x += 9 * contact; angle -= 6 * contact; stretch -= .035f * contact; break;
                    }
                    x *= weight; angle *= weight;
                    if (a.Air) angle -= 7 * contact;
                }
                else if (visual.State == "idle" || visual.State == "run" || visual.State == "guard")
                {
                    float phase = visual.StateAge * Mathf.PI / style.Beat;
                    if (visual.State == "run") phase *= 2;
                    float sway = Mathf.Sin(phase), pulse = .5f - .5f * Mathf.Cos(phase * 2);
                    switch (style.Steps)
                    {
                        case Footwork.Set:
                            angle = .65f * sway; stretch = -.009f * pulse; break;
                        case Footwork.Bounce:
                            x = 2.3f * sway; y = 2 * pulse;
                            stretch = -.023f * (1 - pulse); break;
                        case Footwork.Stride:
                            x = 1.4f * sway; angle = -1.3f * pulse; stretch = -.017f * pulse; break;
                        case Footwork.Sway:
                            x = 1.8f * sway; angle = 1.7f * sway; stretch = -.012f * pulse; break;
                    }
                    if (visual.State == "guard") { x *= .3f; y = 0; angle *= .4f; }
                }
            }

            Transform body = visual.Body.transform;
            body.localPosition = new Vector3(Mathf.Round(x) * f.Facing, Mathf.Round(y), 0);
            body.localRotation = Quaternion.Euler(0, 0, angle * f.Facing);
            body.localScale = new Vector3(scale * (1 - stretch * .55f), scale * (1 + stretch), 1);
        }

        void RenderLightTrail(Fighter f, SpriteRenderer trail, AttackState attack)
        {
            MoveDefinition move = attack.Move;
            float elapsed = attack.Elapsed - move.Startup;
            const float fadeTail = .075f;
            trail.enabled = elapsed >= 0 && elapsed < move.Active + fadeTail;
            if (!trail.enabled) return;

            float strike = Mathf.Clamp01(elapsed / Mathf.Max(.001f, move.Active));
            float fade = 1 - Mathf.InverseLerp(move.Active, move.Active + fadeTail, elapsed);
            float width = move.Reach * (.74f + strike * .18f);
            float height = (move.High - move.Low) * (attack.Combo == 2 ? .82f : .65f);
            float centerX = 12 + move.Reach * (.48f + strike * .13f);
            float centerY = (move.High + move.Low) * .5f;
            Color color = Hex(move.Color);
            color.a = (.84f - .17f * strike) * fade;
            trail.sprite = lightTrails[(int)move.Path];
            trail.color = color;
            trail.flipX = f.Facing < 0;
            trail.transform.localPosition = new Vector3(Mathf.Round(centerX) * f.Facing, Mathf.Round(centerY), 0);
            trail.transform.localRotation = Quaternion.identity;
            trail.transform.localScale = new Vector3(width / 64, height / 48, 1);
        }

        void CreateLightTrails()
        {
            for (int i = 0; i < lightTrails.Length; i++)
            {
                LightPath path = (LightPath)i;
                lightTrails[i] = PixelSprite(64, 48, (x, y) => LightTrailPixel(path, x, y));
            }
        }

        static Color LightTrailPixel(LightPath path, int x, int y)
        {
            float t = (x + .5f) / 64, arc = Mathf.Sin(t * Mathf.PI);
            float axis = 24, thickness = 1;
            switch (path)
            {
                case LightPath.Jab: axis = 21 + 5 * t; thickness = 2.1f; break;
                case LightPath.Drive: axis = 12 + 21 * t; thickness = 3.2f; break;
                case LightPath.Sweep: axis = 29 + 3 * t - 20 * arc; thickness = 4; break;
                case LightPath.Rise: axis = 5 + 36 * t * t; thickness = 4; break;
                case LightPath.Drop: axis = 43 - 38 * t * t; thickness = 4.6f; break;
            }
            float delta = y + .5f - axis;
            float taper = Mathf.Sqrt(t) * arc;
            if (Mathf.Abs(delta) < .45f + thickness * taper)
                return new Color(1, 1, 1, .35f + .65f * t);
            // A broken secondary edge keeps each stroke legible over bright gym floors.
            if (t > .16f && t < .80f && Mathf.Abs(delta + 4 + thickness * arc) < 1.15f * arc)
                return new Color(.9f, .94f, 1, .68f);
            return Color.clear;
        }
    }
}
