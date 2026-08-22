using Core.Health;
using UnityEngine;

namespace Core.Projectile
{
    public interface IProjectile
    {
        void Launch(Team team, Vector2 direction);
    }
}
