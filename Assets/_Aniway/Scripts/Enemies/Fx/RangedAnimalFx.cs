using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    public sealed class RangedAnimalFx : AnimalFxPart
    {
        readonly Dictionary<PlayerBasicProjectile, FrameFx> _flights = new Dictionary<PlayerBasicProjectile, FrameFx>();

        protected override void OnWatch(GameObject player)
        {
            PlayerBasicProjectile.Launched += OnLaunched;
            PlayerBasicProjectile.FlightEnded += OnFlightEnded;
            PlayerBasicProjectile.Impacted += OnImpact;
            PlayerBasicProjectile.Splashed += OnSplash;
        }

        protected override void OnUnwatch()
        {
            PlayerBasicProjectile.Launched -= OnLaunched;
            PlayerBasicProjectile.FlightEnded -= OnFlightEnded;
            PlayerBasicProjectile.Impacted -= OnImpact;
            PlayerBasicProjectile.Splashed -= OnSplash;
            foreach (var flight in _flights)
                if (flight.Key != null) StopIfFollowing(flight.Value, flight.Key.transform);
            _flights.Clear();
        }

        void OnLaunched(PlayerBasicProjectile projectile)
        {
            FxSlot slot = projectile.VisualElement switch
            {
                Element.Water => Fx.TurtleBasicAttack,
                Element.Electric => Fx.PlatypusFlight,
                _ => null,
            };
            var flight = FrameFx.Spawn(slot, projectile.transform.position, AngleOf(projectile.Direction), projectile.transform);
            if (flight == null) return;
            _flights[projectile] = flight;
            projectile.HideBaseVisual();
        }

        void OnFlightEnded(PlayerBasicProjectile projectile)
        {
            if (_flights.TryGetValue(projectile, out FrameFx flight))
            {
                StopIfFollowing(flight, projectile.transform);
                _flights.Remove(projectile);
            }
        }

        // 물방울이 터진 자리에서 판정 반경까지 물결이 퍼진다
        void OnSplash(Element element, Vector2 center, float radius)
        {
            if (element == Element.Water) SpawnReach(Element.None, Fx.TurtleSplashRing, center, radius);
        }

        void OnImpact(Element element, Vector2 center, Vector2 direction, bool hitEnemy)
        {
            if (element == Element.Water && hitEnemy)
                FrameFx.Spawn(Fx.TurtleEnemyHit, center);
            else if (element == Element.Electric)
                FrameFx.Spawn(Fx.PlatypusImpact, center, AngleOf(direction));
        }
    }
}
