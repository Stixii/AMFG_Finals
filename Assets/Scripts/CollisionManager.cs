using System.Collections.Generic;
using UnityEngine;

// A box with no rotation, described by a center and a size.
public class AABBBounds
{
    public Vector3 Center { get; private set; }
    public Vector3 Size { get; private set; }
    public Vector3 Extents { get; private set; }
    public Vector3 Min { get; private set; }
    public Vector3 Max { get; private set; }
    public int ID { get; private set; }
    public bool IsPlayer { get; private set; }
    // Triggers detect overlaps but never block movement (powerups, fireballs, enemies).
    public bool IsTrigger { get; private set; }
    public Matrix4x4 Matrix { get; set; }

    public AABBBounds(Vector3 center, Vector3 size, int id, bool isPlayer = false, bool isTrigger = false)
    {
        ID = id;
        IsPlayer = isPlayer;
        IsTrigger = isTrigger;
        UpdateBounds(center, size);
    }

    public void UpdateBounds(Vector3 center, Vector3 size)
    {
        Center = center;
        Size = size;
        Extents = size * 0.5f;
        Min = center - Extents;
        Max = center + Extents;
    }

    // Two boxes overlap unless one is fully to one side of the other on some axis.
    public bool Intersects(AABBBounds other)
    {
        return !(Max.x < other.Min.x || Min.x > other.Max.x ||
                 Max.y < other.Min.y || Min.y > other.Max.y ||
                 Max.z < other.Min.z || Min.z > other.Max.z);
    }
}

// Keeps every box's collider in one place so scripts can ask
// "would I overlap anything at this position?" instead of using Unity physics.
public class CollisionManager : MonoBehaviour
{
    private static CollisionManager _instance;

    public static CollisionManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("CollisionManager");
                _instance = go.AddComponent<CollisionManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private readonly Dictionary<int, AABBBounds> _colliders = new Dictionary<int, AABBBounds>();
    private int nextID = 0;

    public int RegisterCollider(Vector3 center, Vector3 size, bool isPlayer = false, bool isTrigger = false)
    {
        int id = nextID++;
        _colliders[id] = new AABBBounds(center, size, id, isPlayer, isTrigger);
        return id;
    }

    public void UpdateCollider(int id, Vector3 center, Vector3 size)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            bounds.UpdateBounds(center, size);
        }
    }

    public void RemoveCollider(int id)
    {
        _colliders.Remove(id);
    }

    public void UpdateMatrix(int id, Matrix4x4 matrix)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            bounds.Matrix = matrix;
        }
    }

    // Checks box "id" against every other SOLID box as if it were at newCenter.
    // Triggers are skipped, so they never block movement.
    public bool CheckCollision(int id, Vector3 newCenter, out List<int> collidingIds)
    {
        collidingIds = new List<int>();
        if (!_colliders.TryGetValue(id, out AABBBounds current))
            return false;

        AABBBounds temp = new AABBBounds(newCenter, current.Size, -1);

        foreach (var kvp in _colliders)
        {
            if (kvp.Key == id) continue;
            if (kvp.Value.IsTrigger) continue;

            if (temp.Intersects(kvp.Value))
            {
                collidingIds.Add(kvp.Key);
            }
        }
        return collidingIds.Count > 0;
    }

    // Like CheckCollision, but triggers count too, and the caller's list is reused (no allocation).
    public void GetOverlaps(int id, Vector3 center, List<int> results)
    {
        results.Clear();
        if (!_colliders.TryGetValue(id, out AABBBounds current))
            return;

        AABBBounds temp = new AABBBounds(center, current.Size, -1);

        foreach (var kvp in _colliders)
        {
            if (kvp.Key == id) continue;

            if (temp.Intersects(kvp.Value))
            {
                results.Add(kvp.Key);
            }
        }
    }

    public Matrix4x4 GetMatrix(int id)
    {
        if (_colliders.TryGetValue(id, out AABBBounds bounds))
        {
            return bounds.Matrix;
        }
        return Matrix4x4.identity;
    }
}