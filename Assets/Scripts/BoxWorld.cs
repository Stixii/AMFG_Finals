using System.Collections.Generic;
using UnityEngine;

public enum BoxKind { Player, Ground, Wall, Obstacle }

// Only job: create and hold every box in the world (player, ground, walls, random boxes),
// keeping each one's render matrix and CollisionManager entry in sync.
public class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public int PlayerId { get; private set; } = -1;

    private readonly float width;
    private readonly float height;
    private readonly float depth;

    // Matrices[i] belongs to the collider id matrixIds[i]; indexById is the reverse lookup.
    // Together they let a box be removed without breaking the other boxes' indices.
    private readonly List<int> matrixIds = new List<int>();
    private readonly Dictionary<int, int> indexById = new Dictionary<int, int>();
    private readonly Dictionary<int, BoxKind> kinds = new Dictionary<int, BoxKind>();

    public BoxWorld(float width, float height, float depth)
    {
        this.width = width;
        this.height = height;
        this.depth = depth;
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(position, Quaternion.identity, Vector3.one, ScaledSize(Vector3.one), BoxKind.Player);
    }

    public void CreateGround(Vector3 position, float groundWidth, float groundDepth)
    {
        Vector3 scale = new Vector3(groundWidth, 1f, groundDepth);

        // Register the ground normally, so its collider remains centered.
        int id = AddBox(position, Quaternion.identity, scale, scale, BoxKind.Ground);

        // Correct the render position
        Vector3 renderOffset = new Vector3(
            -groundWidth * 0.5f,
            0,
            -groundDepth * 0.5f
        );

        Matrices[indexById[id]] = Matrix4x4.TRS(
            position + renderOffset,
            Quaternion.identity,
            scale
        );
    }

    public void SpawnRandomBoxes(int count, Vector2 xRange, Vector2 yRange, float z)
    {
        for (int i = 0; i < count; i++)
        {
            AddRandomBox(xRange, yRange, z);
        }
    }

    public void AddRandomBox(Vector2 xRange, Vector2 yRange, float z)
    {
        Vector3 position = new Vector3(Random.Range(xRange.x, xRange.y), Random.Range(yRange.x, yRange.y), z);
        Quaternion rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        Vector3 scale = new Vector3(Random.Range(0.5f, 3f), Random.Range(0.5f, 3f), Random.Range(0.5f, 3f));
        AddBox(position, rotation, scale, ScaledSize(scale), BoxKind.Obstacle);
    }

    // Called every frame by PlayerController to write the player's new position back.
    public void MovePlayer(Vector3 position)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
        Matrices[indexById[PlayerId]] = matrix;
        CollisionManager.Instance.UpdateCollider(PlayerId, position, ScaledSize(Vector3.one));
        CollisionManager.Instance.UpdateMatrix(PlayerId, matrix);
    }

    public void CreateWall(Vector3 position, float wallWidth, float wallHeight, float wallDepth)
    {
        Vector3 scale = new Vector3(wallWidth, wallHeight, wallDepth);

        // Register the walls collider and create its render matrix
        int id = AddBox(position, Quaternion.identity, scale, scale, BoxKind.Wall);

        // Correct the mesh's corner-origin to match the centered collider
        Vector3 renderOffset = new Vector3(
            -wallWidth * 0.5f,
            -wallHeight * 0.5f,
            -wallDepth * 0.5f
        );

        Matrices[indexById[id]] = Matrix4x4.TRS(
            position + renderOffset,
            Quaternion.identity,
            scale
        );
    }

    public void CreateWalls(Vector3 position, float wallWidth, float wallDepth)
    {
        float wallHeight = 2f;
        float wallThickness = 1f;

        // Wall 1
        CreateWall(
            position + new Vector3(-10f, wallHeight, 0f),
            wallWidth,
            wallHeight,
            wallThickness
        );
    }

    // ---- Queries used by powerups / enemies ----

    // Anything solid that isn't the player (ground, walls, obstacles).
    public bool IsSolid(int id) => kinds.TryGetValue(id, out BoxKind kind) && kind != BoxKind.Player;

    // What makes an enemy turn around. Not the ground, since enemies walk on it.
    public bool BlocksEnemies(int id) =>
        kinds.TryGetValue(id, out BoxKind kind) && (kind == BoxKind.Wall || kind == BoxKind.Obstacle);

    // Destroys the box if it's a random obstacle. Ground, walls and the player can't be destroyed.
    public bool TryDestroyObstacle(int id)
    {
        if (!kinds.TryGetValue(id, out BoxKind kind) || kind != BoxKind.Obstacle)
            return false;

        RemoveBox(id);
        return true;
    }

    // Size of a collider for a box of this scale (also the player size when scale = one).
    public Vector3 ScaledSize(Vector3 scale) => new Vector3(width * scale.x, height * scale.y, depth * scale.z);

    // Render matrix for enemies, pickups and fireballs. They are drawn the same way the player is
    // (mesh corner at the collider's center), shifted so smaller boxes stay centered on the same spot.
    // If you correct the player's render offset, change it here and they all follow.
    public Matrix4x4 DrawMatrix(Vector3 center, Vector3 scale)
    {
        Vector3 shift = (ScaledSize(Vector3.one) - ScaledSize(scale)) * 0.5f;
        return Matrix4x4.TRS(center + shift, Quaternion.identity, scale);
    }

    private int AddBox(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 colliderSize, BoxKind kind)
    {
        int id = CollisionManager.Instance.RegisterCollider(position, colliderSize, isPlayer: kind == BoxKind.Player);
        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);

        indexById[id] = Matrices.Count;
        matrixIds.Add(id);
        Matrices.Add(matrix);
        kinds[id] = kind;

        CollisionManager.Instance.UpdateMatrix(id, matrix);
        return id;
    }

    // Swap-remove: move the last box into the freed slot so nothing else shifts.
    private void RemoveBox(int id)
    {
        int index = indexById[id];
        int last = Matrices.Count - 1;

        if (index != last)
        {
            int movedId = matrixIds[last];
            Matrices[index] = Matrices[last];
            matrixIds[index] = movedId;
            indexById[movedId] = index;
        }

        Matrices.RemoveAt(last);
        matrixIds.RemoveAt(last);
        indexById.Remove(id);
        kinds.Remove(id);
        CollisionManager.Instance.RemoveCollider(id);
    }
}