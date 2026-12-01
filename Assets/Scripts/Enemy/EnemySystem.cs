using System.Collections.Generic;
using UnityEngine;

// Only job: own the enemies. Each one patrols left/right, turns around at the ends of its
// patrol range or when it runs into a wall/obstacle, and damages the player on contact.
// Enemies are "trigger" colliders: the player walks into them (and gets hurt) instead of bumping off them.
public class EnemySystem
{
    private const float PatrolSpeed = 3f;

    private class Enemy
    {
        public int Id;
        public Vector3 Position;
        public float Direction = 1f; // +1 = right, -1 = left
        public float MinX;
        public float MaxX;
    }

    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();

    private readonly BoxWorld world;
    private readonly PlayerStats stats;
    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<int> overlaps = new List<int>(); // reused so we don't allocate every frame

    public EnemySystem(BoxWorld world, PlayerStats stats)
    {
        this.world = world;
        this.stats = stats;
    }

    // Patrols from (position.x - patrolRange) to (position.x + patrolRange), starting to the right.
    public void Spawn(Vector3 position, float patrolRange)
    {
        int id = CollisionManager.Instance.RegisterCollider(position, world.ScaledSize(Vector3.one), isPlayer: false, isTrigger: true);
        enemies.Add(new Enemy
        {
            Id = id,
            Position = position,
            MinX = position.x - patrolRange,
            MaxX = position.x + patrolRange
        });
    }

    // Used by fireballs. Returns true if "id" was an enemy (which is now dead).
    public bool TryKill(int id)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i].Id != id) continue;

            Kill(i);
            return true;
        }
        return false;
    }

    // Call after the player has moved this frame.
    public void Tick(float deltaTime, Vector3 playerPosition)
    {
        MoveEnemies(deltaTime);
        HandlePlayerContact(playerPosition);
        RebuildMatrices();
    }

    private void MoveEnemies(float deltaTime)
    {
        Vector3 size = world.ScaledSize(Vector3.one);

        foreach (Enemy enemy in enemies)
        {
            Vector3 next = enemy.Position + new Vector3(enemy.Direction * PatrolSpeed * deltaTime, 0f, 0f);

            if (next.x < enemy.MinX || next.x > enemy.MaxX || TouchesBlocker(enemy.Id, next))
            {
                enemy.Direction = -enemy.Direction; // turn around and stay put this frame
                continue;
            }

            enemy.Position = next;
            CollisionManager.Instance.UpdateCollider(enemy.Id, next, size);
        }
    }

    // The ground is ignored on purpose: enemies walk along it, so they always touch it.
    private bool TouchesBlocker(int enemyId, Vector3 position)
    {
        CollisionManager.Instance.GetOverlaps(enemyId, position, overlaps);
        foreach (int otherId in overlaps)
        {
            if (world.BlocksEnemies(otherId)) return true;
        }
        return false;
    }

    private void HandlePlayerContact(Vector3 playerPosition)
    {
        CollisionManager.Instance.GetOverlaps(world.PlayerId, playerPosition, overlaps);

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (!overlaps.Contains(enemies[i].Id)) continue;

            if (stats.IsInvincible)
            {
                Kill(i); // invincible player kills whatever it touches
            }
            else
            {
                stats.TakeDamage();
            }
        }
    }

    private void Kill(int index)
    {
        CollisionManager.Instance.RemoveCollider(enemies[index].Id);
        enemies.RemoveAt(index);
    }

    private void RebuildMatrices()
    {
        Matrices.Clear();
        foreach (Enemy enemy in enemies)
        {
            Matrices.Add(world.DrawMatrix(enemy.Position, Vector3.one));
        }
    }
}