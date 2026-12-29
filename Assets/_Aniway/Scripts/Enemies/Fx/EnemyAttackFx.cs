using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>잡몹 공격이 나간 순간의 종류(소리가 듣는다): 휘두름 · 돌진 · 뿜기 · 던지기 · 범위가 터짐.</summary>
    internal enum EnemyStrike { Swing, Charge, Spit, Throw, Burst }

    /// <summary>잡몹 공격 이펙트. 플레이어 동물 그림을 같이 쓰거나 적 전용 그림을 쓰고, 전용 재질로 오염 색만 바꾼다.
    /// 그림은 공격 크기에 맞춰 게임 픽셀 크기로 그려 두었다 → 늘리지 않는다(FxSlot.ScaleTo).</summary>
    internal static class EnemyAttackFx
    {
        static AnimalFxData _fx;
        static Material _material;

        internal static Material CorruptionMaterial => _material != null
            ? _material : _material = Resources.Load<Material>("EnemyAttackFx");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { _fx = null; _material = null; AnyStruck = null; }

        /// <summary>공격 그림이 나오는 바로 그 순간(던진 것은 던질 때와 떨어질 때). 소리는 이 알림만 듣는다.</summary>
        internal static event System.Action<EnemyStrike, Element, Vector2> AnyStruck;

        internal static bool CanShow(EnemyBrain owner) =>
            owner != null && owner.Data != null && !owner.Data.IsBoss;

        static bool Ready()
        {
            if (_fx == null) _fx = AnimalFxData.Load();
            return _fx != null && CorruptionMaterial != null;
        }

        internal static FxSlot PreviewSlot(EnemyData enemy, EnemyAttackData attack)
        {
            if (attack == null || !Ready()) return null;
            return attack switch
            {
                MeleeArcAttackData melee => MeleeSlot(enemy.Element, melee.Radius),
                ChargeAttackData => ChargeSlot(enemy.Element),
                LineAttackData => LineSlot,
                ProjectileAttackData projectile => projectile.FlightArt?.Prefab != null
                    ? projectile.FlightArt : FlightSlot(projectile.Element),
                LobAttackData => FlightSlot(enemy.Element),
                LeapAttackData leap => AreaSlot(enemy.Element, leap.LandRadius),
                ShellAttackData shell => AreaSlot(enemy.Element, shell.WaveRadius),
                BurstAttackData burst => AreaSlot(enemy.Element, burst.Radius),
                _ => null,
            };
        }

        static FrameFx Spawn(FxSlot slot, Vector2 at, Vector2 direction, Transform follow = null,
            float scale = 1f, bool hold = false, float duration = 0f)
        {
            return FrameFx.Spawn(slot, at, MathUtil.AngleOf(direction), follow,
                scaleMultiplier: scale, holdLastFrame: hold, duration: duration, materialOverride: _material);
        }

        internal static void Melee(EnemyBrain owner, Vector2 direction, float range)
        {
            if (!CanShow(owner)) return;
            AnyStruck?.Invoke(EnemyStrike.Swing, owner.Data.Element, owner.Position);
            Slash(owner, direction, range);
        }

        static void Slash(EnemyBrain owner, Vector2 direction, float range)
        {
            if (!Ready()) return;
            FxSlot slot = MeleeSlot(owner.Data.Element, range);
            Vector2 at = owner.Position + direction * (range * _fx.SlashReach);
            Spawn(slot, at, direction);
        }

        internal static void Line(EnemyBrain owner, Vector2 direction, float length)
        {
            if (!CanShow(owner)) return;
            AnyStruck?.Invoke(EnemyStrike.Spit, owner.Data.Element, owner.Position);
            if (!Ready()) return;
            FxSlot slot = LineSlot;
            if (slot.Prefab == null) return;
            Spawn(slot, owner.Position + direction * (length * 0.5f), direction, scale: slot.ScaleTo(length));
        }

        internal static void Area(EnemyBrain owner, Vector2 at, float radius)
        {
            if (CanShow(owner)) Area(owner.Data.Element, at, radius);
        }

        static void Area(Element element, Vector2 at, float radius)
        {
            AnyStruck?.Invoke(EnemyStrike.Burst, element, at);
            if (!Ready()) return;
            FxSlot slot = AreaSlot(element, radius);
            if (slot.Prefab == null) return;
            Spawn(slot, at, Vector2.right, scale: slot.ScaleTo(radius * 2f));
        }

        internal static void Charge(EnemyBrain owner, Vector2 direction, float duration)
        {
            if (!CanShow(owner)) return;
            AnyStruck?.Invoke(EnemyStrike.Charge, owner.Data.Element, owner.Position);
            if (!Ready()) return;
            Slash(owner, direction, owner.Data.BodyRadius * 2f);
            owner.StartCoroutine(ChargeTrail(owner, direction, duration));
        }

        static IEnumerator ChargeTrail(EnemyBrain owner, Vector2 direction, float duration)
        {
            FxSlot slot = ChargeSlot(owner.Data.Element);
            float until = Time.time + duration;
            Vector2 last = owner.Position;
            Spawn(slot, last, direction);
            while (owner != null && owner.isActiveAndEnabled && owner.Current == EnemyBrain.State.Attack && Time.time < until)
            {
                Vector2 here = owner.Position;
                if ((here - last).sqrMagnitude >= _fx.TrailSpacing * _fx.TrailSpacing)
                {
                    Spawn(slot, here, direction);
                    last = here;
                }
                yield return null;
            }
        }

        internal static FrameFx Projectile(EnemyProjectile projectile, GameObject source, Element element, Vector2 direction)
        {
            var owner = source != null ? source.GetComponent<EnemyBrain>() : null;
            if (!CanShow(owner) || !Ready()) return null;
            FxSlot slot = FlightSlot(element);
            return Spawn(slot, projectile.transform.position, direction, projectile.transform, hold: true);
        }

        // 찌르는 바람은 두 크기가 있다: 돌진을 시작할 때의 짧은 것과 쪼기의 긴 것
        static FxSlot MeleeSlot(Element element, float range) => element switch
        {
            Element.Fire => _fx.FoxSlash,
            Element.Earth => _fx.RhinoSlash,
            _ => range > 1.2f ? _fx.EnemyGust : _fx.WindThrust,
        };

        static FxSlot LineSlot => _fx.EnemyVenomSpray;

        static FxSlot ChargeSlot(Element element) => element == Element.Wind ? _fx.WindTrail : _fx.RhinoChargeTrail;

        static FxSlot AreaSlot(Element element, float radius) => element switch
        {
            Element.Fire => _fx.FoxLanding,
            Element.Earth => _fx.RhinoSlam,
            Element.Water => radius > 1.6f ? _fx.SwapTurtle : _fx.EnemyWaterBurst,   // 껍질 파동(2m)과 물 던지기(1.2m)
            Element.Electric => _fx.EnemyDischarge,
            Element.Poison => _fx.SwapCobra,
            _ => _fx.SwapRoadrunner,
        };

        static FxSlot FlightSlot(Element element) => element switch
        {
            Element.Water => _fx.TurtleBasicAttack,
            Element.Electric => _fx.PlatypusFlight,
            Element.Poison => _fx.CobraBasicFlight,
            Element.Fire => _fx.FoxFireFlight,
            _ => _fx.CobraFangFlight,
        };

        internal static void ProjectileEnded(FrameFx flight, Transform projectile, Element element, Vector2 at)
        {
            if (flight == null || !flight.IsFollowing(projectile)) return;
            flight.Stop();
            if (!Ready()) return;
            FxSlot hit = HitSlot(element);
            if (hit.Prefab != null) Spawn(hit, at, Vector2.right);
        }

        // 탄이 부딪힌 자리의 작은 터짐: 그린 크기 그대로
        static FxSlot HitSlot(Element element) => element switch
        {
            Element.Fire => _fx.FoxFireHit,
            Element.Water => _fx.TurtleEnemyHit,
            Element.Electric => _fx.PlatypusImpact,
            Element.Poison => _fx.CobraFangImpact,
            _ => _fx.WindHit,
        };

        internal static void Lob(LobProjectile lob, EnemyBrain owner, float radius)
        {
            if (!CanShow(owner) || !Ready() || lob.Drop == null) return;
            Element element = owner.Data.Element;
            AnyStruck?.Invoke(EnemyStrike.Throw, element, owner.Position);
            FrameFx flight = Spawn(FlightSlot(element), lob.Drop.position, Vector2.right, lob.Drop, hold: true);
            if (flight == null) return;
            var placeholder = lob.Drop.GetComponent<SpriteRenderer>();
            if (placeholder != null) placeholder.enabled = false;
            lob.Landed += at =>
            {
                if (flight != null && flight.IsFollowing(lob.Drop)) flight.Stop();
                Area(element, at, radius);
            };
        }
    }
}
