using System.Collections.Generic;
using UnityEngine;

public enum PowerupType { Fireball, ExtraLife, Invincibility }

// Only job: own the pickups lying in the world and the fireballs flying through it.
// Pickups and fireballs are "trigger" colliders, so they never block the player.
public class PowerupSystem
{
    private const int FireballsPerPickup = 5;
    private const float InvincibilitySeconds = 8f;
    private const float FireballSpeed = 15f;
    private const float FireballLifetime = 3f;
    private const float FireballScale = 0.4f;

    private class Pickup
    {
        public int Id;
        public PowerupType Type;
        public Vector3 Position;
    }

    private class Projectile
    {
        public int Id;
        public Vector3 Position;
        public Vector3 Direction;
        public float TimeLeft;
    }

    // One matrix list per look, so each can be drawn with its own material.
    public List<Matrix4x4> FireballPickups { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> LifePickups { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> InvinciblePickups { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> Fireballs { get; } = new List<Matrix4x4>();

    private readonly BoxWorld world;
    private readonly PlayerStats stats;
    private readonly EnemySystem enemies;
    private readonly List<Pickup> pickups = new List<Pickup>();
    private readonly List<Projectile> projectiles = new List<Projectile>();
    private readonly List<int> overlaps = new List<int>(); // reused so we don't allocate every frame

    public PowerupSystem(BoxWorld world, PlayerStats stats, EnemySystem enemies)
    {
        this.world = world;
        this.stats = stats;
        this.enemies = enemies;
    }

    public void SpawnPickup(PowerupType type, Vector3 position)
    {
        int id = CollisionManager.Instance.RegisterCollider(position, world.ScaledSize(Vector3.one), isPlayer: false, isTrigger: true);
        pickups.Add(new Pickup { Id = id, Type = type, Position = position });
    }

    // direction: +1 = right, -1 = left. The fireball flies in a straight horizontal line.
    public void SpawnFireball(Vector3 playerPosition, float direction)
    {
        Vector3 size = world.ScaledSize(Vector3.one * FireballScale);
        float gap = world.ScaledSize(Vector3.one).x * 0.5f + size.x * 0.5f + 0.05f; // start just outside the player

        Vector3 origin = playerPosition + new Vector3(direction * gap, 0f, 0f);
        int id = CollisionManager.Instance.RegisterCollider(origin, size, isPlayer: false, isTrigger: true);

        projectiles.Add(new Projectile
        {
            Id = id,
            Position = origin,
            Direction = new Vector3(direction, 0f, 0f),
            TimeLeft = FireballLifetime
        });
    }

    // Call after the player has moved this frame.
    public void Tick(float deltaTime, Vector3 playerPosition)
    {
        CollectPickups(playerPosition);
        MoveFireballs(deltaTime);
        RebuildMatrices();
    }

    private void CollectPickups(Vector3 playerPosition)
    {
        CollisionManager.Instance.GetOverlaps(world.PlayerId, playerPosition, overlaps);

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            Pickup pickup = pickups[i];
            if (!overlaps.Contains(pickup.Id)) continue;

            Apply(pickup.Type);
            CollisionManager.Instance.RemoveCollider(pickup.Id);
            pickups.RemoveAt(i);
        }
    }

    private void Apply(PowerupType type)
    {
        switch (type)
        {
            case PowerupType.Fireball:
                stats.AddFireballs(FireballsPerPickup);
                break;
            case PowerupType.ExtraLife:
                stats.AddLife();
                break;
            case PowerupType.Invincibility:
                stats.GrantInvincibility(InvincibilitySeconds);
                break;
        }
    }

    private void MoveFireballs(float deltaTime)
    {
        Vector3 size = world.ScaledSize(Vector3.one * FireballScale);

        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            Projectile fireball = projectiles[i];

            fireball.TimeLeft -= deltaTime;
            fireball.Position += fireball.Direction * FireballSpeed * deltaTime;
            CollisionManager.Instance.UpdateCollider(fireball.Id, fireball.Position, size);

            // Kills enemies, destroys obstacles, and stops against walls and the ground.
            bool hit = false;
            CollisionManager.Instance.GetOverlaps(fireball.Id, fireball.Position, overlaps);
            foreach (int otherId in overlaps)
            {
                if (enemies.TryKill(otherId) || world.TryDestroyObstacle(otherId) || world.IsSolid(otherId))
                {
                    hit = true;
                }
            }

            if (hit || fireball.TimeLeft <= 0f)
            {
                CollisionManager.Instance.RemoveCollider(fireball.Id);
                projectiles.RemoveAt(i);
            }
        }
    }

    private void RebuildMatrices()
    {
        FireballPickups.Clear();
        LifePickups.Clear();
        InvinciblePickups.Clear();
        Fireballs.Clear();

        foreach (Pickup pickup in pickups)
        {
            Matrix4x4 matrix = world.DrawMatrix(pickup.Position, Vector3.one);
            switch (pickup.Type)
            {
                case PowerupType.Fireball: FireballPickups.Add(matrix); break;
                case PowerupType.ExtraLife: LifePickups.Add(matrix); break;
                case PowerupType.Invincibility: InvinciblePickups.Add(matrix); break;
            }
        }

        foreach (Projectile fireball in projectiles)
        {
            Fireballs.Add(world.DrawMatrix(fireball.Position, Vector3.one * FireballScale));
        }
    }
}