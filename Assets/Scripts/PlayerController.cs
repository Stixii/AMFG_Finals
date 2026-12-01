using System.Collections.Generic;
using UnityEngine;

public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly PlayerStats stats;
    private readonly PowerupSystem powerups;
    private readonly float speed;
    private readonly float gravity;
    private readonly float jumpHeight;

    private const float AirSpeedMultiplier = 0.5f;
    private const float GroundCheckDistance = 0.05f;

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;
    private float facing = 1f; // +1 = right, -1 = left. Fireballs fly this way.

    public Vector3 Position => position;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition,
                            float speed, float gravity, float jumpHeight,
                            PlayerStats stats, PowerupSystem powerups)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        this.jumpHeight = jumpHeight;
        this.stats = stats;
        this.powerups = powerups;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        stats.Tick(deltaTime);
        if (stats.IsDead) return; // out of lives: the player freezes

        UpdateGrounded();
        HandleJumpInput();
        HandleFireballInput();
        ApplyGravity(deltaTime);
        MoveHorizontal(deltaTime);
        MoveVertical(deltaTime);

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }

    // Probe just below the player to see if there's something to stand on.
    private void UpdateGrounded()
    {
        Vector3 below = position;
        below.y -= GroundCheckDistance;
        isGrounded = velocity.y <= 0 && IsBlocked(below, smash: false);
    }

    private void HandleJumpInput()
    {
        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            Jump();
        }
    }

    private void Jump()
    {
        // v = sqrt(2 * g * h) gives exactly jumpHeight units of rise.
        velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight);
        isGrounded = false;
    }

    private void HandleFireballInput()
    {
        if (!Input.GetKeyDown(KeyCode.F)) return;
        if (!stats.TryUseFireball()) return;

        powerups.SpawnFireball(position, facing);
    }

    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            velocity.y = 0;
        }
        else
        {
            velocity.y -= gravity * deltaTime;
        }
    }

    private void MoveHorizontal(float deltaTime)
    {
        float input = 0;
        if (Input.GetKey(KeyCode.A)) input -= 1;
        if (Input.GetKey(KeyCode.D)) input += 1;

        if (input != 0) facing = Mathf.Sign(input);

        float currentSpeed = isGrounded ? speed : speed * AirSpeedMultiplier;

        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!IsBlocked(target, smash: true))
        {
            position.x = target.x;
        }
    }

    private void MoveVertical(float deltaTime)
    {
        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (IsBlocked(target, smash: true))
        {
            velocity.y = 0;
        }
        else
        {
            position.y = target.y;
        }
    }

    // smash = true is for real movement: while invincible, every random obstacle we touch is destroyed
    // and only things that can't be destroyed (ground, walls) still block us.
    // smash = false is for look-ahead probes like the ground check, which must not destroy anything.
    private bool IsBlocked(Vector3 proposedPosition, bool smash)
    {
        if (!CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out List<int> hits))
            return false;

        if (!smash || !stats.IsInvincible)
            return true;

        bool stillBlocked = false;
        foreach (int id in hits)
        {
            if (!world.TryDestroyObstacle(id))
            {
                stillBlocked = true;
            }
        }
        return stillBlocked;
    }
}