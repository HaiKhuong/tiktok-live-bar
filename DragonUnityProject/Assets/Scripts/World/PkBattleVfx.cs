using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TikTokLiveGame
{
    /// <summary>
    /// Procedural combat VFX for the PK arena: element skills, sky lightning, explosions,
    /// claw slashes, screen flash and camera shake. Everything is built from runtime sprites
    /// so it needs no imported assets.
    /// </summary>
    public sealed class PkBattleVfx : MonoBehaviour
    {
        private static PkBattleVfx instance;

        public static PkBattleVfx Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new("PkBattleVfx");
                    instance = go.AddComponent<PkBattleVfx>();
                }
                return instance;
            }
        }

        private const int OrderBack = 108;
        private const int OrderFront = 128;
        private const int OrderTop = 140;
        private const int OrderFlash = 170;

        private DragonCameraController cachedCamCtrl;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        // =====================================================================
        // Public high level moves
        // =====================================================================

        /// <summary>Opening clash: twin lightning strikes + shockwave.</summary>
        public void PlayIntro(Vector3 center)
        {
            Color bolt = new(0.55f, 0.85f, 1f);
            SkyLightning(center + new Vector3(-0.9f, 0.2f, 0f), bolt, 0.9f, 0.35f);
            StartCoroutine(DelayRoutine(0.18f, () =>
            {
                SkyLightning(center + new Vector3(0.9f, 0.2f, 0f), bolt, 0.9f, 0.35f);
                Shockwave(center, new Color(1f, 0.85f, 0.4f, 0.9f), 0.5f, 7.5f, 0.6f, OrderFront);
                Sparks(center, new Color(1f, 0.9f, 0.5f), 18, 7f, 0.6f, 0.16f);
            }));
        }

        /// <summary>Electric-blue and gold spark burst when the two PK blades clash.</summary>
        public void PlayBladeClashBurst(Vector3 center, float intensity = 1f)
        {
            float s = Mathf.Max(0.4f, intensity);
            Color electricBlue = new(0.22f, 0.74f, 1f, 0.95f);
            Color goldSpark = new(1f, 0.84f, 0.28f, 0.95f);

            Glow(center, electricBlue, 0.35f * s, 2.2f * s, 0.26f, OrderTop);
            Shockwave(center, electricBlue, 0.25f * s, 3.2f * s, 0.32f, OrderTop);
            if (s >= 1f)
                Shockwave(center, goldSpark, 0.18f * s, 2.1f * s, 0.24f, OrderTop);

            int sparkCount = Mathf.RoundToInt(10 * s);
            Sparks(center, electricBlue, sparkCount, 5.2f * s, 0.38f, 0.11f * s);
            Sparks(center, goldSpark, Mathf.Max(4, sparkCount / 2), 4.0f * s, 0.32f, 0.09f * s);
        }

        /// <summary>Spawns wispy ice-blue mist and tiny electric embers rising from both blade edges.</summary>
        public void EmitBladeSmoke(Transform leftBlade, Transform rightBlade)
        {
            EmitSingleBladeSmoke(leftBlade, -1f);
            EmitSingleBladeSmoke(rightBlade, 1f);
        }

        private void EmitSingleBladeSmoke(Transform blade, float sideSign)
        {
            if (blade == null) return;

            // Sample along the glowing blue blade section (from guard to tip)
            float t = Random.Range(0.05f, 0.88f);
            Vector3 localEdge = new(
                -sideSign * t * 0.34f + Random.Range(-0.03f, 0.03f),
                -t * 0.34f + Random.Range(-0.03f, 0.03f),
                0f);
            Vector3 worldPos = blade.TransformPoint(localEdge);

            bool frontWisp = Random.value < 0.35f;
            Color mistCol = Random.value < 0.6f
                ? new Color(0.28f, 0.78f, 1f, frontWisp ? 0.24f : 0.36f)
                : new Color(0.75f, 0.93f, 1f, frontWisp ? 0.20f : 0.30f);

            float startScale = Random.Range(0.15f, 0.24f);
            float endScale = startScale * Random.Range(2.1f, 2.9f);
            float life = Random.Range(0.55f, 0.85f);
            int order = frontWisp ? 137 : 134;

            SpriteRenderer sr = Spawn("BladeSmoke", DragonSpriteLibrary.GetSoftGlow(), worldPos, mistCol, startScale, order);
            PkVfxFader f = AddFader(sr, life, Vector3.one * startScale, Vector3.one * endScale);
            f.Velocity = new Vector3(
                -sideSign * Random.Range(0.08f, 0.28f) + Random.Range(-0.12f, 0.12f),
                Random.Range(0.55f, 1.05f),
                0f);
            f.Drag = 1.6f;
            f.FadePower = 1.3f;

            // Occasional tiny electric vapor spark rising with the smoke
            if (Random.value < 0.3f)
            {
                Color sparkCol = Random.value < 0.5f
                    ? new Color(0.45f, 0.9f, 1f, 0.9f)
                    : new Color(1f, 0.95f, 0.75f, 0.85f);
                float spSz = Random.Range(0.035f, 0.06f);
                SpriteRenderer sp = Spawn("BladeVaporSpark", DragonSpriteLibrary.GetBubbleSprite(), worldPos, sparkCol, spSz, 137);
                PkVfxFader sf = AddFader(sp, Random.Range(0.32f, 0.52f), Vector3.one * spSz, Vector3.one * (spSz * 0.15f));
                sf.Velocity = new Vector3(
                    Random.Range(-0.35f, 0.35f),
                    Random.Range(0.95f, 1.65f),
                    0f);
                sf.Drag = 2.2f;
            }
        }

        /// <summary>Casts an element skill from attacker to target. Returns seconds until impact.</summary>
        public float CastElementSkill(DragonElement el, DragonActor atk, DragonActor tgt, bool heavy)
        {
            return CastElementSkill(el, atk, tgt, heavy, out _);
        }

        public float CastElementSkill(DragonElement el, DragonActor atk, DragonActor tgt, bool heavy, out Vector3 impactPoint)
        {
            if (atk == null || tgt == null)
            {
                impactPoint = Vector3.zero;
                return 0.1f;
            }
            DragonActor.GetElementVfxColors(el, out Color prim, out Color sec);
            Vector3 from = atk.VisualCenter;
            Vector3 to = tgt.GetRandomHitPoint();
            impactPoint = to;
            float s = heavy ? 1.3f : 1f;
            float subSpread = tgt.IsWorldBoss ? 0.85f : 0f;

            // Short charge glow on caster
            Glow(from, prim.WithAlpha(0.85f), 0.3f * atk.VisualScale, 1.4f * atk.VisualScale * s, 0.28f, OrderBack);
            Shockwave(from, sec.WithAlpha(0.8f), 0.3f, 2.2f * s, 0.3f, OrderFront);

            float delay;
            switch (el)
            {
                case DragonElement.Hoa:
                    delay = 0.32f;
                    StartCoroutine(FireCometProjectile(from, to, delay, prim, sec, 1.15f * s));
                    StartCoroutine(DelayRoutine(delay, () => FireInfernoExplosion(to, prim, sec, 1.25f * s)));
                    break;

                case DragonElement.Thuy:
                    delay = 0.34f;
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 shardTo = subSpread > 0f ? to + (Vector3)(Random.insideUnitCircle * subSpread) : to;
                        StartCoroutine(ShardProjectile(from, shardTo, 0.26f, i * 0.03f, (i - 2) * 0.28f, sec, prim, s));
                    }
                    StartCoroutine(DelayRoutine(delay, () => FrostTidalNova(to, prim, sec, 1.15f * s)));
                    break;

                case DragonElement.Phong:
                    delay = 0.3f;
                    Vector3 slash2To = subSpread > 0f ? to + (Vector3)(Random.insideUnitCircle * subSpread) : to;
                    StartCoroutine(WindSlash(from, to, delay, prim, sec, s * 1.15f));
                    StartCoroutine(DelayRoutine(0.08f, () => StartCoroutine(WindSlash(from, slash2To, delay - 0.08f, sec, prim, s * 0.95f))));
                    StartCoroutine(DelayRoutine(delay, () => CycloneImpactBurst(to, prim, sec, 1.15f * s)));
                    break;

                case DragonElement.Dia:
                    delay = 0.42f;
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 rockTo = subSpread > 0f ? to + (Vector3)(Random.insideUnitCircle * subSpread) : to;
                        StartCoroutine(FallingRock(rockTo, 0.34f, i * 0.045f, prim, sec, s * 1.25f));
                    }
                    StartCoroutine(DelayRoutine(delay, () =>
                    {
                        Shockwave(to + new Vector3(0f, -0.4f, 0f), new Color(1f, 0.72f, 0.28f, 0.95f), 0.5f, 4.8f * s, 0.48f, OrderFront);
                        Glow(to, new Color(1f, 0.55f, 0.15f, 0.85f), 0.6f, 3.0f * s, 0.35f, OrderFront);
                        MeteorDebrisBurst(to, s * 1.1f, OrderTop);
                        ShakeCamera(0.26f * s, 0.28f);
                    }));
                    break;

                case DragonElement.Quang:
                    delay = 0.24f;
                    Shockwave(to, sec.WithAlpha(0.85f), 2.8f * s, 0.5f, delay, OrderFront);
                    StartCoroutine(DelayRoutine(delay - 0.08f, () => LightPillar(to, sec, prim, s * 1.15f)));
                    StartCoroutine(DelayRoutine(delay, () =>
                    {
                        StarFlareBurst(to, prim, sec, 2.8f * s, OrderTop);
                        Shockwave(to, prim.WithAlpha(0.95f), 0.4f, 4.2f * s, 0.42f, OrderFront);
                    }));
                    break;

                case DragonElement.Loi:
                    delay = 0.12f;
                    StartCoroutine(DelayRoutine(delay - 0.04f, () => SkyLightning(to, sec, 0.85f * s, heavy ? 0.4f : 0.22f)));
                    break;

                case DragonElement.Am:
                default:
                    delay = 0.36f;
                    StartCoroutine(VoidVortexProjectile(from, to, delay, prim, sec, 1.1f * s));
                    StartCoroutine(DelayRoutine(delay, () =>
                    {
                        AbyssalImplosion(to, prim, sec, 1.15f * s);
                        StartCoroutine(DelayRoutine(0.16f, () => Explosion(to, prim, sec, 1.0f * s)));
                    }));
                    delay += 0.16f;
                    break;
            }

            if (heavy)
                StartCoroutine(DelayRoutine(delay, () => ScreenFlash(sec, 0.16f, 0.28f)));
            return delay;
        }

        /// <summary>Ultimate finishing move: charge-up then a huge sky lightning strike.</summary>
        public float CastFinisher(DragonElement el, DragonActor atk, DragonActor tgt)
        {
            if (atk == null || tgt == null) return 0.1f;
            DragonActor.GetElementVfxColors(el, out Color prim, out Color sec);
            Vector3 from = atk.VisualCenter;
            float scale = atk.VisualScale;
            const float charge = 0.5f;

            // Converging particles + pulsing rings on caster
            for (int i = 0; i < 18; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                float r = Random.Range(2.2f, 3.4f) * Mathf.Max(1f, scale * 0.7f);
                Vector3 start = from + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * r;
                float life = Random.Range(0.32f, charge);
                SpriteRenderer p = Spawn("ChargeDot", DragonSpriteLibrary.GetBubbleSprite(), start, (i % 2 == 0 ? prim : sec), 0.18f, OrderFront);
                PkVfxFader f = AddFader(p, life, Vector3.one * 0.22f, Vector3.one * 0.06f);
                f.Velocity = (from - start) / life;
                f.FadeInFraction = 0.3f;
            }
            Shockwave(from, sec.WithAlpha(0.9f), 4.2f, 0.4f, charge, OrderFront);
            Glow(from, prim.WithAlpha(0.9f), 0.5f, 2.4f * scale, charge + 0.1f, OrderBack);

            StartCoroutine(DelayRoutine(charge, () =>
            {
                Vector3 to = tgt != null ? tgt.VisualCenter : from;
                SkyLightning(to, new Color(0.7f, 0.9f, 1f), 1.25f, 0.6f);
                StartCoroutine(DelayRoutine(0.06f, () => SkyLightning(to + new Vector3(Random.Range(-0.6f, 0.6f), 0f, 0f), sec, 0.8f, 0f)));
                Explosion(to, prim, sec, 1.6f);
                ShakeCamera(0.5f, 0.45f);
            }));
            return charge + 0.02f;
        }

        /// <summary>Fast claw-slash impact used for melee dashes and quick hits.</summary>
        public void ClawSlash(Vector3 pos, bool attackerFacesRight, Color color, float scale = 1f)
        {
            float baseAngle = attackerFacesRight ? -38f : 38f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 offset = new((i - 1) * 0.26f * scale, (i - 1) * 0.1f * scale, 0f);
                SpriteRenderer sr = Spawn("ClawStreak", DragonSpriteLibrary.GetWhiteSquare(), pos + offset, Color.white, 1f, OrderTop);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, baseAngle + Random.Range(-6f, 6f));
                PkVfxFader f = AddFader(sr, 0.22f, new Vector3(0.2f, 0.09f, 1f) * scale, new Vector3(1.9f, 0.02f, 1f) * scale);
                f.Delay = i * 0.025f;
                f.FadePower = 1.6f;

                SpriteRenderer glow = Spawn("ClawGlow", DragonSpriteLibrary.GetWhiteSquare(), pos + offset, color.WithAlpha(0.55f), 1f, OrderTop - 1);
                glow.transform.rotation = sr.transform.rotation;
                PkVfxFader g = AddFader(glow, 0.26f, new Vector3(0.3f, 0.26f, 1f) * scale, new Vector3(2.1f, 0.05f, 1f) * scale);
                g.Delay = i * 0.025f;
            }
        }

        /// <summary>Generic hit spark at the target (always played on damage).</summary>
        public void HitImpact(Vector3 pos, Color color, float strength)
        {
            Glow(pos, Color.white.WithAlpha(0.95f), 0.3f, 1.2f * strength, 0.16f, OrderTop);
            Glow(pos, color.WithAlpha(0.7f), 0.4f, 1.8f * strength, 0.28f, OrderFront);
            Sparks(pos, Color.Lerp(color, Color.white, 0.4f), Mathf.RoundToInt(8 * strength), 6f * strength, 0.35f, 0.1f);
            ShakeCamera(0.1f * strength, 0.18f);
        }

        public void Explosion(Vector3 pos, Color prim, Color sec, float size)
        {
            Glow(pos, Color.white, 0.4f, 2.2f * size, 0.22f, OrderTop);
            Glow(pos, prim.WithAlpha(0.9f), 0.6f, 3.4f * size, 0.45f, OrderFront);
            Glow(pos, sec.WithAlpha(0.8f), 0.4f, 2.4f * size, 0.35f, OrderFront + 1);
            Shockwave(pos, sec.WithAlpha(0.95f), 0.4f, 4.0f * size, 0.42f, OrderFront + 2);
            StartCoroutine(DelayRoutine(0.06f, () => Shockwave(pos, prim.WithAlpha(0.7f), 0.3f, 5.2f * size, 0.5f, OrderFront)));
            Sparks(pos, sec, Mathf.RoundToInt(16 * size), 7.5f * size, 0.55f, 0.16f);
            Sparks(pos, prim, Mathf.RoundToInt(8 * size), 4.5f * size, 0.7f, 0.24f);
            ShakeCamera(0.2f * size, 0.28f);
        }

        /// <summary>Loser knock-out burst before the dragon disappears.</summary>
        public void KnockOut(Vector3 pos, Color prim, Color sec)
        {
            Explosion(pos, prim, sec, 1.5f);
            ScreenFlash(Color.white, 0.22f, 0.45f);
            for (int i = 0; i < 10; i++)
            {
                SpriteRenderer smoke = Spawn("KoSmoke", DragonSpriteLibrary.GetSoftGlow(), pos + (Vector3)(Random.insideUnitCircle * 0.6f), new Color(0.25f, 0.25f, 0.3f, 0.7f), 1f, OrderFront - 1);
                PkVfxFader f = AddFader(smoke, Random.Range(0.8f, 1.2f), Vector3.one * 0.8f, Vector3.one * Random.Range(2.2f, 3.2f));
                f.Velocity = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(0.8f, 2.2f), 0f);
                f.Drag = 1.5f;
                f.FadeInFraction = 0.1f;
            }
        }

        /// <summary>Winner celebration: golden rising sparks + rings.</summary>
        public void VictoryBurst(Vector3 pos, Color color)
        {
            Color gold = new(1f, 0.86f, 0.3f);
            Shockwave(pos, gold.WithAlpha(0.95f), 0.5f, 6.5f, 0.7f, OrderFront);
            StartCoroutine(DelayRoutine(0.15f, () => Shockwave(pos, color.WithAlpha(0.8f), 0.4f, 5.0f, 0.65f, OrderFront)));
            Glow(pos, gold.WithAlpha(0.85f), 0.6f, 4.0f, 0.8f, OrderBack);
            for (int i = 0; i < 26; i++)
            {
                Vector3 start = pos + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(-0.8f, 0.4f), 0f);
                SpriteRenderer p = Spawn("VictorySpark", DragonSpriteLibrary.GetBubbleSprite(), start, i % 3 == 0 ? Color.white : gold, 0.15f, OrderTop);
                PkVfxFader f = AddFader(p, Random.Range(0.9f, 1.5f), Vector3.one * Random.Range(0.1f, 0.2f), Vector3.one * 0.03f);
                f.Velocity = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(2.2f, 4.5f), 0f);
                f.Drag = 0.8f;
                f.Delay = Random.Range(0f, 0.5f);
            }
        }

        /// <summary>Lightning bolt from above the camera view down to the target.</summary>
        public void SkyLightning(Vector3 target, Color glowColor, float size, float screenFlashAlpha)
        {
            Camera cam = Camera.main;
            float topY = cam != null ? cam.transform.position.y + cam.orthographicSize + 1f : target.y + 10f;
            Vector3 from = new(target.x + Random.Range(-1.2f, 1.2f), topY, target.z);
            StartCoroutine(LightningRoutine(from, target, glowColor, size, 3));

            StartCoroutine(DelayRoutine(0.03f, () =>
            {
                Glow(target, Color.white, 0.5f, 2.6f * size, 0.25f, OrderTop);
                Glow(target, glowColor.WithAlpha(0.85f), 0.6f, 3.6f * size, 0.4f, OrderFront);
                Shockwave(target + new Vector3(0f, -0.3f, 0f), glowColor.WithAlpha(0.95f), 0.4f, 4.4f * size, 0.45f, OrderFront);
                Sparks(target, Color.Lerp(glowColor, Color.white, 0.5f), Mathf.RoundToInt(14 * size), 8f * size, 0.45f, 0.12f);
                ShakeCamera(0.28f * size, 0.3f);
                if (screenFlashAlpha > 0f) ScreenFlash(Color.Lerp(glowColor, Color.white, 0.6f), 0.2f, screenFlashAlpha);
            }));
        }

        public void ScreenFlash(Color color, float duration, float alpha)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            float h = cam.orthographicSize * 2f * 1.4f;
            float w = h * cam.aspect;
            Vector3 pos = new(cam.transform.position.x, cam.transform.position.y, 0f);
            SpriteRenderer sr = Spawn("ScreenFlash", DragonSpriteLibrary.GetWhiteSquare(), pos, color.WithAlpha(alpha), 1f, OrderFlash);
            PkVfxFader f = AddFader(sr, duration, new Vector3(w, h, 1f), new Vector3(w, h, 1f));
            f.FadePower = 1.5f;
        }

        public void ShakeCamera(float amplitude, float duration)
        {
            if (cachedCamCtrl == null)
            {
                Camera cam = Camera.main;
                if (cam != null) cachedCamCtrl = cam.GetComponent<DragonCameraController>();
            }
            cachedCamCtrl?.Shake(amplitude, duration);
        }

        // =====================================================================
        // World Boss Map-Wide Rage Ultimate ("Xả skill size lớn toàn bản đồ")
        // =====================================================================

        public void PlayBossMapWideRageSkill(DragonElement el, Vector3 center)
        {
            DragonActor.GetElementVfxColors(el, out Color prim, out Color sec);

            // Phase 1 (0 -> 0.42s): Map-wide imploding rage charge into Boss
            Shockwave(center, prim.WithAlpha(0.92f), 32f, 1.8f, 0.42f, OrderFront + 2);
            Shockwave(center, sec.WithAlpha(0.85f), 22f, 1.2f, 0.38f, OrderTop);
            Glow(center, prim.WithAlpha(0.9f), 2.5f, 14f, 0.45f, OrderBack);
            ShakeCamera(0.32f, 0.42f);

            // Phase 2 (0.42s): Cataclysmic map-wide eruption across [-21..+21, -12..+12]
            StartCoroutine(DelayRoutine(0.42f, () =>
            {
                ScreenFlash(Color.Lerp(sec, Color.white, 0.45f), 0.38f, 0.42f);
                ShakeCamera(0.78f, 0.9f);
                Glow(center, Color.white.WithAlpha(0.95f), 2.5f, 20f, 0.36f, OrderTop + 2);
                Glow(center, prim.WithAlpha(0.85f), 4.0f, 28f, 0.68f, OrderFront);
                Shockwave(center, Color.white.WithAlpha(0.95f), 1.5f, 38f, 0.68f, OrderTop + 1);
                StartCoroutine(DelayRoutine(0.10f, () => Shockwave(center, sec.WithAlpha(0.92f), 1.5f, 44f, 0.78f, OrderFront + 2)));
                StartCoroutine(DelayRoutine(0.22f, () => Shockwave(center, prim.WithAlpha(0.82f), 1.5f, 50f, 0.88f, OrderFront + 1)));

                SpawnBossCataclysmByElement(el, center, prim, sec);
            }));
        }

        private void SpawnBossCataclysmByElement(DragonElement el, Vector3 center, Color prim, Color sec)
        {
            const int zoneCount = 16;
            for (int i = 0; i < zoneCount; i++)
            {
                float ringRatio = i < 8 ? 0.55f : 1.0f;
                float ang = (i % 8) / 8f * Mathf.PI * 2f + (i >= 8 ? 0.39f : 0f) + Random.Range(-0.18f, 0.18f);
                float rx = Random.Range(16.5f, 21.5f) * ringRatio;
                float ry = Random.Range(9.5f, 12.8f) * ringRatio;
                Vector3 tgt = center + new Vector3(Mathf.Cos(ang) * rx, Mathf.Sin(ang) * ry, 0f);
                float d = (i % 8) * 0.055f + (i >= 8 ? 0.18f : 0f);

                switch (el)
                {
                    case DragonElement.Hoa:
                    {
                        Vector3 skyFrom = tgt + new Vector3(Random.Range(-3.5f, 3.5f), 14f, 0f);
                        StartCoroutine(DelayRoutine(d, () =>
                        {
                            StartCoroutine(FireCometProjectile(skyFrom, tgt, 0.34f, prim, sec, 2.5f));
                            StartCoroutine(DelayRoutine(0.34f, () => FireInfernoExplosion(tgt, prim, sec, 2.35f)));
                        }));
                        break;
                    }

                    case DragonElement.Thuy:
                    {
                        Vector3 dir = (tgt - center).sqrMagnitude > 0.01f ? (tgt - center).normalized : Vector3.right;
                        float dist = Vector3.Distance(center, tgt);
                        StartCoroutine(AmbientShardBurstRoutine(center, dir, dist, 0.42f, d, prim, sec, OrderTop, 2.8f));
                        StartCoroutine(DelayRoutine(d + 0.38f, () => FrostTidalNova(tgt, prim, sec, 2.35f)));
                        break;
                    }

                    case DragonElement.Phong:
                    {
                        StartCoroutine(DelayRoutine(d, () =>
                        {
                            StartCoroutine(WindSlash(center, tgt, 0.38f, prim, sec, 2.85f));
                            StartCoroutine(DelayRoutine(0.36f, () => CycloneImpactBurst(tgt, prim, sec, 2.5f)));
                        }));
                        break;
                    }

                    case DragonElement.Dia:
                    {
                        StartCoroutine(FallingRock(tgt, 0.38f, d, prim, sec, 2.65f));
                        StartCoroutine(DelayRoutine(d + 0.38f, () =>
                        {
                            Shockwave(tgt, new Color(1f, 0.72f, 0.28f, 0.95f), 0.8f, 8.8f, 0.52f, OrderFront + 1);
                            MeteorDebrisBurst(tgt, 2.2f, OrderTop + 1);
                        }));
                        break;
                    }

                    case DragonElement.Quang:
                    {
                        StartCoroutine(DelayRoutine(d, () =>
                        {
                            LightPillar(tgt, sec, prim, 2.8f);
                            StarFlareBurst(tgt, prim, sec, 5.8f, OrderTop + 1);
                            Shockwave(tgt, prim.WithAlpha(0.92f), 0.6f, 7.6f, 0.46f, OrderFront + 1);
                        }));
                        break;
                    }

                    case DragonElement.Loi:
                    {
                        StartCoroutine(DelayRoutine(d, () => SkyLightning(tgt, sec, 2.15f, i == 0 ? 0.25f : 0f)));
                        break;
                    }

                    case DragonElement.Am:
                    default:
                    {
                        if (i == 0)
                        {
                            SpriteRenderer giantVortex = Spawn("BossAbyssMaelstrom", DragonSpriteLibrary.GetVortexSwirlSprite(), center, sec.WithAlpha(0.92f), 2.5f, OrderFront + 1);
                            PkVfxFader vf = AddFader(giantVortex, 0.95f, Vector3.one * 2.5f, Vector3.one * 18f);
                            vf.Spin = 680f;
                        }
                        Vector3 dir = (tgt - center).sqrMagnitude > 0.01f ? (tgt - center).normalized : Vector3.right;
                        float dist = Vector3.Distance(center, tgt);
                        StartCoroutine(AmbientShadowOrbRoutine(center, dir, dist, 0.42f, d, prim, sec, OrderTop, 2.65f, i % 2 == 0));
                        StartCoroutine(DelayRoutine(d + 0.40f, () => AbyssalImplosion(tgt, prim, sec, 2.3f)));
                        break;
                    }
                }
            }
        }

        // =====================================================================
        // Ambient Roam VFX for Champion Dragons (3 Waves)
        // =====================================================================

        /// <summary>
        /// Spawns 3 consecutive waves of elemental effects around a champion dragon.
        /// Each wave preserves the full projectile count (9-13 or 12-16).
        /// </summary>
        public void PlayAmbientElementVfx(DragonElement el, Vector3 center, float dragonScale, int order, Func<Vector3> liveCenter = null)
        {
            const int totalWaves = 3;
            const float waveInterval = 1.25f;
            for (int wave = 0; wave < totalWaves; wave++)
            {
                float waveDelay = wave * waveInterval;
                StartCoroutine(DelayRoutine(waveDelay, () =>
                {
                    Vector3 pos = liveCenter != null ? liveCenter() : center;
                    SpawnAmbientElementWave(el, pos, dragonScale, order);
                }));
            }
        }

        private void SpawnAmbientElementWave(DragonElement el, Vector3 center, float dragonScale, int order)
        {
            DragonActor.GetElementVfxColors(el, out Color prim, out Color sec);
            float s = Mathf.Clamp(dragonScale * 0.65f, 1.0f, 2.2f);
            float radius = Mathf.Clamp(dragonScale * 1.25f, 2.2f, 4.8f);

            switch (el)
            {
                case DragonElement.Loi:
                {
                    int count = Random.Range(9, 14);
                    for (int i = 0; i < count; i++)
                    {
                        float delay = i * 0.1f;
                        Vector3 tgt = center + new Vector3(Random.Range(-radius, radius), Random.Range(-radius * 0.5f, radius * 0.4f), 0f);
                        Vector3 from = tgt + new Vector3(Random.Range(-1.0f, 1.0f), 5.5f + Random.Range(0f, 1.4f), 0f);
                        StartCoroutine(DelayRoutine(delay, () =>
                        {
                            List<Vector3> pts = BuildBoltPath(from, tgt, 0.85f * s, 4);
                            DrawBoltAtOrder(pts, 0.28f * s, sec.WithAlpha(0.55f), 0.22f, order);
                            DrawBoltAtOrder(pts, 0.08f * s, Color.white.WithAlpha(0.95f), 0.18f, order + 1);
                            AmbientRing(tgt, sec.WithAlpha(0.85f), 0.25f * s, 1.8f * s, 0.38f, order);
                            AmbientSparks(tgt, sec, 7, 4.5f * s, 0.38f, 0.11f * s, order + 1);
                        }));
                    }
                    break;
                }

                case DragonElement.Hoa:
                {
                    // Roaring fireballs / flame comets that erupt into multi-tongue fire explosions
                    int count = Random.Range(9, 14);
                    for (int i = 0; i < count; i++)
                    {
                        float delay = i * 0.1f;
                        Vector3 land = center + new Vector3(Random.Range(-radius, radius), Random.Range(-radius * 0.5f, radius * 0.38f), 0f);
                        Vector3 start = land + new Vector3(Random.Range(-2.2f, 2.2f), 5.4f + Random.Range(0f, 1.4f), 0f);
                        StartCoroutine(AmbientFireBlastRoutine(start, land, 0.34f, delay, prim, sec, order, s));
                    }
                    break;
                }

                case DragonElement.Dia:
                {
                    // Giant craggy molten meteorite boulders crashing down and shattering into rock debris
                    int count = Random.Range(9, 14);
                    for (int i = 0; i < count; i++)
                    {
                        float delay = i * 0.11f;
                        Vector3 land = center + new Vector3(Random.Range(-radius, radius), Random.Range(-radius * 0.5f, radius * 0.32f), 0f);
                        Vector3 start = land + new Vector3(Random.Range(-1.8f, 1.8f), 6.2f + Random.Range(0f, 1.2f), 0f);
                        StartCoroutine(AmbientBoulderMeteorRoutine(start, land, 0.42f, delay, prim, sec, order, s));
                    }
                    break;
                }

                case DragonElement.Phong:
                {
                    // Spinning spiral vortex cyclones + razor crescent wind blades
                    int count = Random.Range(12, 17);
                    float baseAng = Random.value * Mathf.PI * 2f;
                    for (int i = 0; i < count; i++)
                    {
                        float ang = baseAng + (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
                        Vector3 dir = new(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                        StartCoroutine(AmbientTornadoRoutine(center + dir * 0.35f, dir, radius * 1.35f, 0.68f, i * 0.05f, prim, sec, order, s, i % 2 == 0));
                    }
                    break;
                }

                case DragonElement.Thuy:
                {
                    // Render behind the dragon body (order..order+2 < dragonRenderer.sortingOrder)
                    int backOrder = order;
                    int count = Random.Range(12, 17);
                    float baseAng = Random.value * Mathf.PI * 2f;
                    AmbientRing(center, sec.WithAlpha(0.75f), 0.4f * s, radius * 1.15f, 0.55f, backOrder);
                    for (int i = 0; i < count; i++)
                    {
                        float ang = baseAng + (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.18f, 0.18f);
                        Vector3 dir = new(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                        StartCoroutine(AmbientShardBurstRoutine(center + dir * 0.3f, dir, radius * 1.3f, 0.5f, i * 0.045f, prim, sec, backOrder, s));
                    }
                    break;
                }

                case DragonElement.Quang:
                {
                    // Heaven judgement pillars + 4-point celestial star flares + halo runes
                    int count = Random.Range(9, 14);
                    for (int i = 0; i < count; i++)
                    {
                        float delay = i * 0.1f;
                        Vector3 tgt = center + new Vector3(Random.Range(-radius, radius), Random.Range(-radius * 0.48f, radius * 0.38f), 0f);
                        StartCoroutine(DelayRoutine(delay, () =>
                        {
                            Sprite sq = DragonSpriteLibrary.GetWhiteSquare();
                            SpriteRenderer outerBeam = Spawn("HolyBeamOuter", sq, tgt + new Vector3(0f, 3.2f, 0f), prim.WithAlpha(0.55f), 1f, order);
                            AddFader(outerBeam, 0.46f, new Vector3(0.48f * s, 6.6f, 1f), new Vector3(1.15f * s, 6.6f, 1f));
                            SpriteRenderer coreBeam = Spawn("HolyBeamCore", sq, tgt + new Vector3(0f, 3.2f, 0f), Color.white.WithAlpha(0.95f), 1f, order + 1);
                            AddFader(coreBeam, 0.36f, new Vector3(0.18f * s, 6.6f, 1f), new Vector3(0.04f * s, 6.6f, 1f));

                            SpriteRenderer star = Spawn("HolyStar", DragonSpriteLibrary.GetStarFlareSprite(), tgt, Color.white, 0.4f * s, order + 2);
                            PkVfxFader sf = AddFader(star, 0.48f, Vector3.one * (0.45f * s), Vector3.one * (2.1f * s));
                            sf.Spin = 95f;

                            AmbientRing(tgt, prim.WithAlpha(0.9f), 0.3f * s, 1.95f * s, 0.44f, order + 1);
                            AmbientSparks(tgt, sec, 7, 3.8f * s, 0.46f, 0.11f * s, order + 1);
                        }));
                    }
                    break;
                }

                case DragonElement.Am:
                default:
                {
                    // Abyssal black-hole vortexes + purple shadow crescent scythes & dark lightning
                    int count = Random.Range(12, 17);
                    float baseAng = Random.value * Mathf.PI * 2f;
                    AmbientRing(center, prim.WithAlpha(0.8f), radius * 1.1f, 0.25f * s, 0.48f, order);
                    for (int i = 0; i < count; i++)
                    {
                        float ang = baseAng + (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                        Vector3 dir = new(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                        StartCoroutine(AmbientShadowOrbRoutine(center + dir * 0.3f, dir, radius * 1.3f, 0.6f, i * 0.05f, prim, sec, order, s, i % 2 == 1));
                    }
                    break;
                }
            }
        }

        private void DrawBoltAtOrder(List<Vector3> pts, float width, Color color, float life, int order)
        {
            Sprite sq = DragonSpriteLibrary.GetWhiteSquare();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p = pts[i];
                Vector3 q = pts[i + 1];
                Vector3 d = q - p;
                float len = new Vector2(d.x, d.y).magnitude;
                if (len < 0.001f) continue;
                SpriteRenderer sr = Spawn("AmbientBolt", sq, (p + q) * 0.5f, color, 1f, order);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                PkVfxFader f = AddFader(sr, life, new Vector3(len + width * 0.4f, width, 1f), new Vector3(len + width * 0.4f, width * 0.3f, 1f));
                f.FadePower = 1.3f;
            }
        }

        private void AmbientRing(Vector3 pos, Color color, float fromScale, float toScale, float life, int order)
        {
            SpriteRenderer sr = Spawn("AmbientRing", DragonSpriteLibrary.GetRingSprite(), pos, color, fromScale, order);
            PkVfxFader f = AddFader(sr, life, Vector3.one * fromScale, Vector3.one * toScale);
            f.FadePower = 1.4f;
        }

        private void AmbientSparks(Vector3 pos, Color color, int count, float speed, float life, float size, int order)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                Vector3 dir = new(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                SpriteRenderer sr = Spawn("AmbientSpark", DragonSpriteLibrary.GetBubbleSprite(), pos, i % 3 == 0 ? Color.white : color, size, order);
                PkVfxFader f = AddFader(sr, life * Random.Range(0.75f, 1.15f), Vector3.one * size, Vector3.one * (size * 0.2f));
                f.Velocity = dir * speed * Random.Range(0.45f, 1.05f);
                f.Drag = 3.5f;
            }
        }

        private IEnumerator AmbientFireBlastRoutine(Vector3 start, Vector3 land, float duration, float delay, Color prim, Color sec, int order, float s)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 moveDir = (land - start).normalized;
            float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;

            Sprite flameSpr = DragonSpriteLibrary.GetFlameSprite();
            SpriteRenderer flame = Spawn("FireComet", flameSpr, start, Color.white, 0.95f * s, order + 1);
            flame.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            SpriteRenderer glow = Spawn("FireCometGlow", DragonSpriteLibrary.GetSoftGlow(), start, prim.WithAlpha(0.85f), 1.35f * s, order);

            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = Vector3.Lerp(start, land, t * t);
                if (flame != null)
                {
                    flame.transform.position = new Vector3(p.x, p.y, -0.16f);
                    float flick = 1f + Mathf.Sin(elapsed * 55f) * 0.16f;
                    flame.transform.localScale = new Vector3(1.1f * flick, 0.85f / flick, 1f) * s;
                }
                if (glow != null) glow.transform.position = new Vector3(p.x, p.y, -0.15f);
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.024f;
                    SpriteRenderer tr = Spawn("FireTongueTrail", flameSpr, p + (Vector3)(Random.insideUnitCircle * 0.12f * s), Color.Lerp(prim, sec, Random.value).WithAlpha(0.85f), 1f, order);
                    tr.transform.rotation = Quaternion.Euler(0f, 0f, angle + Random.Range(-18f, 18f));
                    AddFader(tr, 0.26f, new Vector3(0.75f, 0.55f, 1f) * s, new Vector3(0.15f, 0.12f, 1f) * s);
                }
                yield return null;
            }
            if (flame != null) Destroy(flame.gameObject);
            if (glow != null) Destroy(glow.gameObject);

            // Explosive multi-tongue flame burst on impact
            SpriteRenderer flash = Spawn("FireCoreFlash", DragonSpriteLibrary.GetSoftGlow(), land, new Color(1f, 0.96f, 0.72f, 0.95f), 0.5f * s, order + 2);
            AddFader(flash, 0.24f, Vector3.one * (0.5f * s), Vector3.one * (2.5f * s));
            SpriteRenderer fireBall = Spawn("FireBallBloom", DragonSpriteLibrary.GetSoftGlow(), land, prim.WithAlpha(0.9f), 0.7f * s, order + 1);
            AddFader(fireBall, 0.42f, Vector3.one * (0.7f * s), Vector3.one * (3.1f * s));

            int tongues = 6;
            for (int i = 0; i < tongues; i++)
            {
                float tAng = (i / (float)tongues) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                Vector3 dir = new(Mathf.Cos(tAng), Mathf.Sin(tAng) * 0.75f + 0.35f, 0f);
                dir.Normalize();
                SpriteRenderer ft = Spawn("FlameBurstTongue", flameSpr, land, Color.white, 1f, order + 2);
                ft.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                PkVfxFader f = AddFader(ft, Random.Range(0.32f, 0.48f), new Vector3(0.45f, 0.4f, 1f) * s, new Vector3(1.35f, 0.75f, 1f) * s);
                f.Velocity = dir * (Random.Range(2.4f, 4.2f) * s);
                f.Drag = 4.5f;
                f.FadePower = 1.3f;
            }
            AmbientRing(land, sec.WithAlpha(0.92f), 0.3f * s, 2.35f * s, 0.38f, order + 1);
            AmbientSparks(land, sec, 9, 5.5f * s, 0.44f, 0.13f * s, order + 2);
        }

        private IEnumerator AmbientBoulderMeteorRoutine(Vector3 start, Vector3 land, float duration, float delay, Color prim, Color sec, int order, float s)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 moveDir = (land - start).normalized;
            float moveAng = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
            float boulderSize = Random.Range(1.05f, 1.45f) * s;
            float spinSpeed = Random.Range(220f, 380f) * (Random.value < 0.5f ? -1f : 1f);

            // Warning crater shadow on target ground
            SpriteRenderer shadow = Spawn("MeteorShadow", DragonSpriteLibrary.GetSoftGlow(), land + new Vector3(0f, -0.15f, 0f), new Color(0.1f, 0.05f, 0.02f, 0.5f), 0.3f * s, order - 1);
            AddFader(shadow, duration, new Vector3(0.5f, 0.22f, 1f) * boulderSize, new Vector3(2.1f, 0.85f, 1f) * boulderSize);

            Sprite rockSpr = DragonSpriteLibrary.GetMeteorRockSprite();
            Sprite flameSpr = DragonSpriteLibrary.GetFlameSprite();
            SpriteRenderer bowFlame = Spawn("MeteorBowFlame", flameSpr, start, new Color(1f, 0.65f, 0.18f, 0.9f), 1f, order);
            bowFlame.transform.rotation = Quaternion.Euler(0f, 0f, moveAng);
            bowFlame.transform.localScale = new Vector3(1.85f, 1.35f, 1f) * boulderSize;
            SpriteRenderer boulder = Spawn("MeteorBoulder", rockSpr, start, Color.white, boulderSize, order + 2);
            SpriteRenderer heatHalo = Spawn("MeteorHeat", DragonSpriteLibrary.GetSoftGlow(), start, new Color(1f, 0.45f, 0.1f, 0.75f), boulderSize * 1.9f, order + 1);

            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = Vector3.Lerp(start, land, t * t);
                if (boulder != null)
                {
                    boulder.transform.position = new Vector3(p.x, p.y, -0.17f);
                    boulder.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
                }
                if (bowFlame != null) bowFlame.transform.position = new Vector3(p.x, p.y, -0.15f);
                if (heatHalo != null) heatHalo.transform.position = new Vector3(p.x, p.y, -0.16f);

                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.028f;
                    SpriteRenderer smoke = Spawn("MeteorSmokeTrail", DragonSpriteLibrary.GetSoftGlow(), p + (Vector3)(Random.insideUnitCircle * 0.18f * s), new Color(0.32f, 0.22f, 0.16f, 0.55f), boulderSize * 1.1f, order);
                    AddFader(smoke, 0.34f, Vector3.one * (boulderSize * 1.0f), Vector3.one * (boulderSize * 1.6f));
                }
                yield return null;
            }
            if (boulder != null) Destroy(boulder.gameObject);
            if (bowFlame != null) Destroy(bowFlame.gameObject);
            if (heatHalo != null) Destroy(heatHalo.gameObject);

            // Heavy seismic impact + flying shattered rock chunks
            SpriteRenderer craterGlow = Spawn("CraterGlow", DragonSpriteLibrary.GetSoftGlow(), land, new Color(1f, 0.68f, 0.2f, 0.92f), 0.6f * boulderSize, order + 1);
            AddFader(craterGlow, 0.4f, Vector3.one * (0.6f * boulderSize), Vector3.one * (2.6f * boulderSize));
            SpriteRenderer quakeRing = Spawn("QuakeRing", DragonSpriteLibrary.GetRingSprite(), land, sec.WithAlpha(0.92f), 0.3f * boulderSize, order + 1);
            AddFader(quakeRing, 0.44f, new Vector3(0.4f, 0.2f, 1f) * boulderSize, new Vector3(2.8f, 1.25f, 1f) * boulderSize);

            for (int i = 0; i < 5; i++)
            {
                SpriteRenderer chunk = Spawn("RockChunk", rockSpr, land, Color.white, boulderSize * Random.Range(0.28f, 0.44f), order + 2);
                float cSz = boulderSize * Random.Range(0.28f, 0.44f);
                PkVfxFader cf = AddFader(chunk, Random.Range(0.42f, 0.62f), Vector3.one * cSz, Vector3.one * (cSz * 0.35f));
                cf.Velocity = new Vector3(Random.Range(-4.2f, 4.2f) * s, Random.Range(2.8f, 5.8f) * s, 0f);
                cf.Gravity = new Vector3(0f, -15f * s, 0f);
                cf.Spin = Random.Range(-520f, 520f);
            }
            AmbientSparks(land, prim, 6, 4.2f * s, 0.38f, 0.12f * s, order + 2);
        }

        private IEnumerator AmbientTornadoRoutine(Vector3 start, Vector3 dir, float dist, float duration, float delay, Color prim, Color sec, int order, float s, bool crescentMode)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 perp = new(-dir.y, dir.x, 0f);
            Sprite spr = crescentMode ? DragonSpriteLibrary.GetCrescentSlashSprite() : DragonSpriteLibrary.GetVortexSwirlSprite();
            SpriteRenderer main = Spawn(crescentMode ? "WindBlade" : "WindVortex", spr, start, Color.Lerp(sec, Color.white, 0.35f).WithAlpha(0.95f), 0.9f * s, order + 2);
            SpriteRenderer aura = Spawn("WindAura", DragonSpriteLibrary.GetVortexSwirlSprite(), start, prim.WithAlpha(0.65f), 1.25f * s, order + 1);

            float elapsed = 0f;
            float nextTrail = 0f;
            float curveSign = Random.value < 0.5f ? 1f : -1f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - (1f - t) * (1f - t);
                Vector3 p = start + dir * (dist * ease) + perp * (Mathf.Sin(t * Mathf.PI) * 0.55f * s * curveSign);
                float alpha = (1f - t * t) * 0.95f;
                if (main != null)
                {
                    main.transform.position = new Vector3(p.x, p.y, -0.16f);
                    if (crescentMode)
                    {
                        float travelAng = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + Mathf.Cos(t * Mathf.PI) * 24f * curveSign;
                        main.transform.rotation = Quaternion.Euler(0f, 0f, travelAng);
                        main.transform.localScale = new Vector3(0.95f, 1.35f, 1f) * (Mathf.Lerp(0.7f, 1.3f, t) * s);
                    }
                    else
                    {
                        main.transform.rotation = Quaternion.Euler(0f, 0f, -elapsed * 860f);
                        main.transform.localScale = Vector3.one * (Mathf.Lerp(0.75f, 1.45f, t) * s);
                    }
                    main.color = Color.Lerp(sec, Color.white, 0.35f).WithAlpha(alpha);
                }
                if (aura != null)
                {
                    aura.transform.position = new Vector3(p.x, p.y, -0.15f);
                    aura.transform.rotation = Quaternion.Euler(0f, 0f, elapsed * 620f);
                    aura.transform.localScale = Vector3.one * (Mathf.Lerp(0.95f, 1.75f, t) * s);
                    aura.color = prim.WithAlpha(alpha * 0.65f);
                }
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.032f;
                    SpriteRenderer tr = Spawn("WindRibbon", DragonSpriteLibrary.GetCrescentSlashSprite(), p, sec.WithAlpha(0.55f), 0.55f * s, order);
                    tr.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                    PkVfxFader tf = AddFader(tr, 0.22f, Vector3.one * (0.55f * s), Vector3.one * (0.95f * s));
                    tf.Spin = 420f * curveSign;
                }
                yield return null;
            }
            if (main != null) Destroy(main.gameObject);
            if (aura != null) Destroy(aura.gameObject);
        }

        private IEnumerator AmbientShardBurstRoutine(Vector3 start, Vector3 dir, float dist, float duration, float delay, Color prim, Color sec, int order, float s)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpriteRenderer spear = Spawn("GlacialLance", DragonSpriteLibrary.GetCrystalSpearSprite(), start, Color.white, 1f, order + 2);
            spear.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            spear.transform.localScale = new Vector3(1.15f * s, 0.95f * s, 1f);

            SpriteRenderer halo = Spawn("GlacialGlow", DragonSpriteLibrary.GetSoftGlow(), start, prim.WithAlpha(0.75f), 0.95f * s, order + 1);
            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = start + dir * (dist * (1f - (1f - t) * (1f - t)));
                float a = 1f - t * t;
                if (spear != null)
                {
                    spear.transform.position = new Vector3(p.x, p.y, 0.03f);
                    spear.color = Color.Lerp(sec, Color.white, 0.45f).WithAlpha(a);
                }
                if (halo != null)
                {
                    halo.transform.position = new Vector3(p.x, p.y, 0.04f);
                    halo.color = prim.WithAlpha(a * 0.7f);
                }
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.035f;
                    SpriteRenderer glint = Spawn("FrostGlint", DragonSpriteLibrary.GetStarFlareSprite(), p + (Vector3)(Random.insideUnitCircle * 0.15f * s), Color.white.WithAlpha(0.85f), 0.35f * s, order + 1);
                    PkVfxFader gf = AddFader(glint, 0.24f, Vector3.one * (0.38f * s), Vector3.one * (0.06f * s));
                    gf.Spin = 180f;
                }
                yield return null;
            }
            if (spear != null) Destroy(spear.gameObject);
            if (halo != null) Destroy(halo.gameObject);

            Vector3 endPos = start + dir * dist;
            SpriteRenderer burstStar = Spawn("FrostBurstStar", DragonSpriteLibrary.GetStarFlareSprite(), endPos, sec.WithAlpha(0.95f), 0.35f * s, order + 2);
            AddFader(burstStar, 0.3f, Vector3.one * (0.35f * s), Vector3.one * (1.25f * s));
            AmbientSparks(endPos, sec, 5, 3.6f * s, 0.32f, 0.1f * s, order + 1);
        }

        private IEnumerator AmbientShadowOrbRoutine(Vector3 start, Vector3 dir, float dist, float duration, float delay, Color prim, Color sec, int order, float s, bool scytheMode)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector3 perp = new(-dir.y, dir.x, 0f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            Sprite outerSpr = scytheMode ? DragonSpriteLibrary.GetCrescentSlashSprite() : DragonSpriteLibrary.GetVortexSwirlSprite();
            SpriteRenderer outer = Spawn("AbyssOuter", outerSpr, start, sec.WithAlpha(0.92f), 1.05f * s, order + 1);
            outer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            SpriteRenderer voidCore = Spawn("AbyssCore", DragonSpriteLibrary.GetBubbleSprite(), start, new Color(0.05f, 0.0f, 0.1f, 0.98f), 0.42f * s, order + 2);
            SpriteRenderer rimRing = Spawn("AbyssRim", DragonSpriteLibrary.GetRingSprite(), start, prim.WithAlpha(0.9f), 0.62f * s, order + 2);

            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = start + dir * (dist * t) + perp * (Mathf.Sin(t * Mathf.PI * 2f) * 0.28f * s);
                float a = (1f - t * t);
                if (outer != null)
                {
                    outer.transform.position = new Vector3(p.x, p.y, -0.15f);
                    if (!scytheMode) outer.transform.rotation = Quaternion.Euler(0f, 0f, elapsed * 720f);
                    outer.transform.localScale = Vector3.one * (Mathf.Lerp(0.85f, 1.35f, t) * s);
                    outer.color = sec.WithAlpha(a * 0.92f);
                }
                if (voidCore != null)
                {
                    voidCore.transform.position = new Vector3(p.x, p.y, -0.17f);
                    voidCore.color = new Color(0.05f, 0.0f, 0.1f, a * 0.98f);
                }
                if (rimRing != null)
                {
                    rimRing.transform.position = new Vector3(p.x, p.y, -0.16f);
                    rimRing.color = prim.WithAlpha(a * 0.9f);
                }
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.032f;
                    SpriteRenderer tr = Spawn("AbyssGhost", DragonSpriteLibrary.GetSoftGlow(), p, prim.WithAlpha(0.65f), 0.7f * s, order);
                    AddFader(tr, 0.26f, Vector3.one * (0.7f * s), Vector3.one * (0.14f * s));
                }
                yield return null;
            }
            if (outer != null) Destroy(outer.gameObject);
            if (voidCore != null) Destroy(voidCore.gameObject);
            if (rimRing != null) Destroy(rimRing.gameObject);

            Vector3 endPos = start + dir * dist;
            AmbientRing(endPos, sec.WithAlpha(0.9f), 1.35f * s, 0.18f * s, 0.28f, order + 2);
        }

        // =====================================================================
        // Primitives
        // =====================================================================

        private SpriteRenderer Spawn(string name, Sprite sprite, Vector3 pos, Color color, float scale, int order)
        {
            GameObject go = new(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, -0.2f);
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private static PkVfxFader AddFader(SpriteRenderer sr, float life, Vector3 startScale, Vector3 endScale)
        {
            PkVfxFader f = sr.gameObject.AddComponent<PkVfxFader>();
            f.Sr = sr;
            f.Life = life;
            f.StartColor = sr.color;
            f.StartScale = startScale;
            f.EndScale = endScale;
            f.Apply();
            return f;
        }

        private void Glow(Vector3 pos, Color color, float fromScale, float toScale, float life, int order)
        {
            SpriteRenderer sr = Spawn("Glow", DragonSpriteLibrary.GetSoftGlow(), pos, color, fromScale, order);
            AddFader(sr, life, Vector3.one * fromScale, Vector3.one * toScale);
        }

        private void Shockwave(Vector3 pos, Color color, float fromScale, float toScale, float life, int order)
        {
            SpriteRenderer sr = Spawn("Shockwave", DragonSpriteLibrary.GetRingSprite(), pos, color, fromScale, order);
            PkVfxFader f = AddFader(sr, life, Vector3.one * fromScale, Vector3.one * toScale);
            f.FadePower = 1.4f;
        }

        private void Sparks(Vector3 pos, Color color, int count, float speed, float life, float size, Vector3 gravity = default)
        {
            for (int i = 0; i < count; i++)
            {
                float ang = Random.value * Mathf.PI * 2f;
                Vector3 dir = new(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                SpriteRenderer sr = Spawn("Spark", DragonSpriteLibrary.GetBubbleSprite(), pos, i % 3 == 0 ? Color.white : color, size, OrderTop);
                float sz = size * Random.Range(0.7f, 1.4f);
                PkVfxFader f = AddFader(sr, life * Random.Range(0.7f, 1.2f), Vector3.one * sz, Vector3.one * (sz * 0.2f));
                f.Velocity = dir * speed * Random.Range(0.45f, 1.1f);
                f.Drag = 3.5f;
                f.Gravity = gravity;
            }
        }

        private void LightPillar(Vector3 target, Color glow, Color core, float s)
        {
            const float height = 22f;
            Vector3 center = target + new Vector3(0f, height * 0.5f - 0.6f, 0f);
            SpriteRenderer outer = Spawn("PillarGlow", DragonSpriteLibrary.GetWhiteSquare(), center, glow.WithAlpha(0.6f), 1f, OrderFront);
            AddFader(outer, 0.5f, new Vector3(0.3f * s, height, 1f), new Vector3(2.2f * s, height, 1f));
            SpriteRenderer inner = Spawn("PillarCore", DragonSpriteLibrary.GetWhiteSquare(), center, Color.white.WithAlpha(0.95f), 1f, OrderTop);
            AddFader(inner, 0.4f, new Vector3(0.12f * s, height, 1f), new Vector3(0.7f * s, height, 1f));
            Sparks(target, core, 12, 3f, 0.7f, 0.14f, new Vector3(0f, 7f, 0f));
        }

        // =====================================================================
        // Coroutines
        // =====================================================================

        private static IEnumerator DelayRoutine(float delay, Action action)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            action?.Invoke();
        }

        private IEnumerator FireCometProjectile(Vector3 from, Vector3 to, float duration, Color prim, Color sec, float size)
        {
            Sprite flameSpr = DragonSpriteLibrary.GetFlameSprite();
            SpriteRenderer head = Spawn("FireCometHead", flameSpr, from, Color.white, size * 1.35f, OrderTop + 1);
            SpriteRenderer halo = Spawn("FireCometHalo", DragonSpriteLibrary.GetSoftGlow(), from, prim.WithAlpha(0.9f), size * 2.1f, OrderTop);
            float elapsed = 0f;
            float nextTrail = 0f;
            Vector3 prev = from;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.85f);
                Vector3 vel = p - prev;
                prev = p;
                float ang = vel.sqrMagnitude > 0.00001f ? Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg : 0f;
                if (head != null)
                {
                    head.transform.position = new Vector3(p.x, p.y, -0.21f);
                    head.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    float flick = 1f + Mathf.Sin(elapsed * 60f) * 0.15f;
                    head.transform.localScale = new Vector3(1.45f * flick, 1.05f / flick, 1f) * size;
                }
                if (halo != null) halo.transform.position = new Vector3(p.x, p.y, -0.2f);
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.016f;
                    SpriteRenderer tr = Spawn("FireTrailTongue", flameSpr, p + (Vector3)(Random.insideUnitCircle * 0.12f * size), Color.Lerp(prim, sec, Random.value).WithAlpha(0.85f), 1f, OrderFront + 1);
                    tr.transform.rotation = Quaternion.Euler(0f, 0f, ang + Random.Range(-22f, 22f));
                    AddFader(tr, 0.28f, new Vector3(1.0f, 0.72f, 1f) * size, new Vector3(0.2f, 0.14f, 1f) * size);
                }
                yield return null;
            }
            if (head != null) Destroy(head.gameObject);
            if (halo != null) Destroy(halo.gameObject);
        }

        private void FireInfernoExplosion(Vector3 pos, Color prim, Color sec, float size)
        {
            Explosion(pos, prim, sec, size);
            Sprite flameSpr = DragonSpriteLibrary.GetFlameSprite();
            // Crown of roaring flames bursting outward & upward
            const int count = 9;
            for (int i = 0; i < count; i++)
            {
                float ang = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.8f + 0.4f, 0f).normalized;
                SpriteRenderer ft = Spawn("InfernoTongue", flameSpr, pos, Color.white, 1f, OrderTop + 1);
                ft.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                PkVfxFader f = AddFader(ft, Random.Range(0.36f, 0.54f), new Vector3(0.6f, 0.5f, 1f) * size, new Vector3(1.85f, 1.05f, 1f) * size);
                f.Velocity = dir * (Random.Range(3.2f, 5.8f) * size);
                f.Drag = 4.2f;
            }
            // Rising fire pillar tongue
            SpriteRenderer pillar = Spawn("InfernoPillar", flameSpr, pos + new Vector3(0f, 0.4f * size, 0f), Color.white, 1f, OrderTop + 2);
            pillar.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            AddFader(pillar, 0.46f, new Vector3(0.9f, 0.8f, 1f) * size, new Vector3(2.8f, 1.45f, 1f) * size);
        }

        private void FrostTidalNova(Vector3 pos, Color prim, Color sec, float s)
        {
            Shockwave(pos, sec.WithAlpha(0.95f), 0.4f, 3.8f * s, 0.42f, OrderFront + 1);
            StarFlareBurst(pos, prim, sec, 2.5f * s, OrderTop + 1);
            Sprite spearSpr = DragonSpriteLibrary.GetCrystalSpearSprite();
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                Vector3 dir = new(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                SpriteRenderer sp = Spawn("NovaCrystal", spearSpr, pos + dir * 0.2f, Color.white, 1f, OrderTop);
                sp.transform.rotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
                PkVfxFader f = AddFader(sp, 0.36f, new Vector3(0.55f, 0.5f, 1f) * s, new Vector3(1.25f, 0.35f, 1f) * s);
                f.Velocity = dir * (4.6f * s);
                f.Drag = 5f;
            }
            Sparks(pos, sec, 16, 6.5f * s, 0.52f, 0.14f, new Vector3(0f, -11f, 0f));
        }

        private void CycloneImpactBurst(Vector3 pos, Color prim, Color sec, float s)
        {
            SpriteRenderer vortex = Spawn("ImpactCyclone", DragonSpriteLibrary.GetVortexSwirlSprite(), pos, sec.WithAlpha(0.95f), 0.7f * s, OrderTop);
            PkVfxFader vf = AddFader(vortex, 0.48f, Vector3.one * (0.7f * s), Vector3.one * (3.2f * s));
            vf.Spin = -920f;
            Shockwave(pos, prim.WithAlpha(0.9f), 0.4f, 3.4f * s, 0.38f, OrderFront);
            Sparks(pos, sec, 16, 7.5f * s, 0.42f, 0.13f);
        }

        private void MeteorDebrisBurst(Vector3 pos, float s, int order)
        {
            Sprite rockSpr = DragonSpriteLibrary.GetMeteorRockSprite();
            for (int i = 0; i < 7; i++)
            {
                float sz = Random.Range(0.32f, 0.56f) * s;
                SpriteRenderer chunk = Spawn("PkRockChunk", rockSpr, pos, Color.white, sz, order);
                PkVfxFader f = AddFader(chunk, Random.Range(0.45f, 0.68f), Vector3.one * sz, Vector3.one * (sz * 0.3f));
                f.Velocity = new Vector3(Random.Range(-5.2f, 5.2f) * s, Random.Range(3.2f, 7.0f) * s, 0f);
                f.Gravity = new Vector3(0f, -16f * s, 0f);
                f.Spin = Random.Range(-540f, 540f);
            }
        }

        private void StarFlareBurst(Vector3 pos, Color prim, Color sec, float maxScale, int order)
        {
            Glow(pos, Color.white, 0.5f, maxScale * 1.1f, 0.3f, order);
            SpriteRenderer star = Spawn("DivineStarFlare", DragonSpriteLibrary.GetStarFlareSprite(), pos, Color.white, 0.5f, order + 1);
            PkVfxFader sf = AddFader(star, 0.45f, Vector3.one * 0.5f, Vector3.one * maxScale);
            sf.Spin = 85f;
            SpriteRenderer halo = Spawn("DivineStarHalo", DragonSpriteLibrary.GetStarFlareSprite(), pos, sec.WithAlpha(0.85f), 0.6f, order);
            PkVfxFader hf = AddFader(halo, 0.5f, Vector3.one * 0.6f, Vector3.one * (maxScale * 1.25f));
            hf.Spin = -55f;
            Sparks(pos, prim, 12, 4.5f, 0.45f, 0.13f);
        }

        private IEnumerator VoidVortexProjectile(Vector3 from, Vector3 to, float duration, Color prim, Color sec, float size)
        {
            SpriteRenderer swirl = Spawn("VoidSwirl", DragonSpriteLibrary.GetVortexSwirlSprite(), from, sec.WithAlpha(0.95f), size * 1.45f, OrderTop);
            SpriteRenderer darkCore = Spawn("VoidCore", DragonSpriteLibrary.GetBubbleSprite(), from, new Color(0.04f, 0f, 0.08f, 0.98f), size * 0.62f, OrderTop + 1);
            SpriteRenderer rim = Spawn("VoidRim", DragonSpriteLibrary.GetRingSprite(), from, prim.WithAlpha(0.95f), size * 0.82f, OrderTop + 2);
            float elapsed = 0f;
            float nextTrail = 0f;
            Vector3 perp = new Vector3(-(to - from).y, (to - from).x, 0f).normalized;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = Vector3.Lerp(from, to, t) + perp * (Mathf.Sin(t * Mathf.PI) * 0.38f);
                if (swirl != null)
                {
                    swirl.transform.position = new Vector3(p.x, p.y, -0.2f);
                    swirl.transform.rotation = Quaternion.Euler(0f, 0f, elapsed * 840f);
                }
                if (darkCore != null) darkCore.transform.position = new Vector3(p.x, p.y, -0.21f);
                if (rim != null) rim.transform.position = new Vector3(p.x, p.y, -0.22f);
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.02f;
                    SpriteRenderer slash = Spawn("VoidTrailSlash", DragonSpriteLibrary.GetCrescentSlashSprite(), p, prim.WithAlpha(0.75f), 0.7f * size, OrderFront + 1);
                    slash.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                    AddFader(slash, 0.24f, Vector3.one * (0.75f * size), Vector3.one * (0.15f * size));
                }
                yield return null;
            }
            if (swirl != null) Destroy(swirl.gameObject);
            if (darkCore != null) Destroy(darkCore.gameObject);
            if (rim != null) Destroy(rim.gameObject);
        }

        private void AbyssalImplosion(Vector3 pos, Color prim, Color sec, float s)
        {
            Shockwave(pos, prim.WithAlpha(0.92f), 4.2f * s, 0.25f, 0.28f, OrderFront + 1);
            SpriteRenderer hole = Spawn("BlackHole", DragonSpriteLibrary.GetBubbleSprite(), pos, new Color(0.03f, 0f, 0.07f, 0.98f), 0.3f, OrderTop + 1);
            AddFader(hole, 0.32f, Vector3.one * (1.5f * s), Vector3.one * 0.1f);
            for (int i = 0; i < 4; i++)
            {
                float ang = i * 90f + Random.Range(-20f, 20f);
                SpriteRenderer sc = Spawn("AbyssSlash", DragonSpriteLibrary.GetCrescentSlashSprite(), pos, sec.WithAlpha(0.95f), 1.4f * s, OrderTop + 2);
                sc.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                PkVfxFader sf = AddFader(sc, 0.28f, Vector3.one * (1.8f * s), Vector3.one * (0.35f * s));
                sf.Spin = 360f;
            }
        }

        private IEnumerator ShardProjectile(Vector3 from, Vector3 to, float duration, float startDelay, float lateral, Color color, Color glow, float s = 1f)
        {
            if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
            Vector3 dir = (to - from);
            dir.z = 0f;
            Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
            Vector3 start = from + perp * lateral;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            SpriteRenderer shard = Spawn("CrystalLance", DragonSpriteLibrary.GetCrystalSpearSprite(), start, Color.white, 1f, OrderTop + 1);
            shard.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            shard.transform.localScale = new Vector3(1.25f * s, 1.0f * s, 1f);
            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t;
                Vector3 p = Vector3.Lerp(start, to + perp * (lateral * 0.2f), eased);
                if (shard != null) shard.transform.position = new Vector3(p.x, p.y, -0.2f);
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.022f;
                    SpriteRenderer tr = Spawn("LanceTrail", DragonSpriteLibrary.GetSoftGlow(), p, glow.WithAlpha(0.65f), 0.6f * s, OrderFront);
                    AddFader(tr, 0.22f, Vector3.one * (0.65f * s), Vector3.one * 0.1f);
                }
                yield return null;
            }
            if (shard != null) Destroy(shard.gameObject);
        }

        private IEnumerator WindSlash(Vector3 from, Vector3 to, float duration, Color prim, Color sec, float s)
        {
            Vector3 dir = (to - from);
            dir.z = 0f;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            SpriteRenderer crescent = Spawn("WindCrescent", DragonSpriteLibrary.GetCrescentSlashSprite(), from, Color.Lerp(sec, Color.white, 0.4f).WithAlpha(0.98f), 1f, OrderTop + 1);
            crescent.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            crescent.transform.localScale = new Vector3(1.1f, 1.85f, 1f) * s;
            SpriteRenderer swirl = Spawn("WindCoreSwirl", DragonSpriteLibrary.GetVortexSwirlSprite(), from, prim.WithAlpha(0.8f), 1.3f * s, OrderTop);

            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = Vector3.Lerp(from, to, t);
                if (crescent != null)
                {
                    crescent.transform.position = new Vector3(p.x, p.y, -0.21f);
                    crescent.transform.localScale = new Vector3(1.15f, Mathf.Lerp(1.35f, 2.35f, t), 1f) * s;
                }
                if (swirl != null)
                {
                    swirl.transform.position = new Vector3(p.x, p.y, -0.2f);
                    swirl.transform.rotation = Quaternion.Euler(0f, 0f, -elapsed * 920f);
                }
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.02f;
                    SpriteRenderer streak = Spawn("WindStreak", DragonSpriteLibrary.GetCrescentSlashSprite(), p + (Vector3)(Random.insideUnitCircle * 0.35f * s), sec.WithAlpha(0.65f), 0.75f * s, OrderFront);
                    streak.transform.rotation = Quaternion.Euler(0f, 0f, angle + Random.Range(-20f, 20f));
                    AddFader(streak, 0.2f, Vector3.one * (0.85f * s), Vector3.one * (0.25f * s));
                }
                yield return null;
            }
            if (crescent != null) Destroy(crescent.gameObject);
            if (swirl != null) Destroy(swirl.gameObject);
        }

        private IEnumerator FallingRock(Vector3 target, float duration, float startDelay, Color prim, Color sec, float s)
        {
            if (startDelay > 0f) yield return new WaitForSeconds(startDelay);
            Vector3 land = target + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.25f, 0.25f), 0f);
            Vector3 start = land + new Vector3(Random.Range(-2.0f, 2.0f), 7.5f, 0f);
            Vector3 moveDir = (land - start).normalized;
            float moveAng = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg;
            float size = Random.Range(1.15f, 1.55f) * s;
            float spinSpeed = Random.Range(240f, 400f) * (Random.value < 0.5f ? -1f : 1f);

            SpriteRenderer bowFlame = Spawn("MeteorBow", DragonSpriteLibrary.GetFlameSprite(), start, new Color(1f, 0.68f, 0.2f, 0.9f), 1f, OrderFront + 1);
            bowFlame.transform.rotation = Quaternion.Euler(0f, 0f, moveAng);
            bowFlame.transform.localScale = new Vector3(1.9f, 1.4f, 1f) * size;
            SpriteRenderer rock = Spawn("MeteorBoulder", DragonSpriteLibrary.GetMeteorRockSprite(), start, Color.white, size, OrderTop + 1);
            SpriteRenderer heat = Spawn("MeteorGlow", DragonSpriteLibrary.GetSoftGlow(), start, new Color(1f, 0.45f, 0.1f, 0.8f), size * 2.0f, OrderTop);

            float elapsed = 0f;
            float nextTrail = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 p = Vector3.Lerp(start, land, t * t);
                if (rock != null)
                {
                    rock.transform.position = new Vector3(p.x, p.y, -0.22f);
                    rock.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
                }
                if (bowFlame != null) bowFlame.transform.position = new Vector3(p.x, p.y, -0.2f);
                if (heat != null) heat.transform.position = new Vector3(p.x, p.y, -0.21f);
                if (elapsed >= nextTrail)
                {
                    nextTrail = elapsed + 0.022f;
                    SpriteRenderer tr = Spawn("MeteorSmoke", DragonSpriteLibrary.GetSoftGlow(), p, new Color(0.35f, 0.24f, 0.18f, 0.6f), size, OrderFront);
                    AddFader(tr, 0.32f, Vector3.one * (size * 1.05f), Vector3.one * (size * 1.55f));
                }
                yield return null;
            }
            if (rock != null) Destroy(rock.gameObject);
            if (bowFlame != null) Destroy(bowFlame.gameObject);
            if (heat != null) Destroy(heat.gameObject);
            Glow(land, sec.WithAlpha(0.95f), 0.5f, 2.4f * s, 0.28f, OrderTop);
        }

        private IEnumerator LightningRoutine(Vector3 from, Vector3 to, Color glowColor, float size, int flickers)
        {
            for (int i = 0; i < flickers; i++)
            {
                List<Vector3> pts = BuildBoltPath(from, to, 1.6f * size, 5);
                float life = 0.12f + (flickers - i) * 0.04f;
                DrawBolt(pts, 0.42f * size, glowColor.WithAlpha(0.45f), life + 0.05f, OrderTop - 1);
                DrawBolt(pts, 0.11f * size, Color.white, life, OrderTop);

                int branches = Random.Range(1, 3);
                for (int b = 0; b < branches; b++)
                {
                    int k = Random.Range(pts.Count / 4, pts.Count * 3 / 4);
                    Vector3 bStart = pts[k];
                    Vector3 bEnd = bStart + new Vector3(Random.Range(-2.2f, 2.2f), -Random.Range(1.2f, 2.8f), 0f) * size;
                    List<Vector3> bp = BuildBoltPath(bStart, bEnd, 0.6f * size, 3);
                    DrawBolt(bp, 0.2f * size, glowColor.WithAlpha(0.35f), life, OrderTop - 1);
                    DrawBolt(bp, 0.05f * size, Color.white.WithAlpha(0.9f), life, OrderTop);
                }
                yield return new WaitForSeconds(0.055f);
            }
        }

        private static List<Vector3> BuildBoltPath(Vector3 a, Vector3 b, float jag, int depth)
        {
            List<Vector3> pts = new() { a, b };
            float offset = jag;
            for (int d = 0; d < depth; d++)
            {
                List<Vector3> next = new(pts.Count * 2);
                for (int i = 0; i < pts.Count - 1; i++)
                {
                    Vector3 p = pts[i];
                    Vector3 q = pts[i + 1];
                    Vector3 dir = q - p;
                    Vector3 perp = new Vector3(-dir.y, dir.x, 0f).normalized;
                    Vector3 mid = (p + q) * 0.5f + perp * Random.Range(-offset, offset);
                    next.Add(p);
                    next.Add(mid);
                }
                next.Add(pts[pts.Count - 1]);
                pts = next;
                offset *= 0.5f;
            }
            return pts;
        }

        private void DrawBolt(List<Vector3> pts, float width, Color color, float life, int order)
        {
            Sprite sq = DragonSpriteLibrary.GetWhiteSquare();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p = pts[i];
                Vector3 q = pts[i + 1];
                Vector3 d = q - p;
                float len = new Vector2(d.x, d.y).magnitude;
                if (len < 0.001f) continue;
                SpriteRenderer sr = Spawn("BoltSeg", sq, (p + q) * 0.5f, color, 1f, order);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                PkVfxFader f = AddFader(sr, life, new Vector3(len + width * 0.5f, width, 1f), new Vector3(len + width * 0.5f, width * 0.35f, 1f));
                f.FadePower = 1.3f;
            }
        }
    }

    internal static class PkColorExtensions
    {
        public static Color WithAlpha(this Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
