using UnityEngine;

public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float gravity;
    private readonly float jumpHeight;

    private const float AirSpeedMultiplier = 0.5f;
    private const float GroundCheckDistance = 0.05f;

    private Vector3 position;
    private Vector3 velocity;
    private bool isGrounded;

    public PlayerController(BoxWorld world, PlayerCameraFollow cameraFollow, Vector3 startPosition,
                            float speed, float gravity, float jumpHeight)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.gravity = gravity;
        this.jumpHeight = jumpHeight;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        UpdateGrounded();
        HandleJumpInput();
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
        isGrounded = velocity.y <= 0 && IsBlocked(below);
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

    float currentSpeed = isGrounded ? speed : speed * AirSpeedMultiplier;

    Vector3 target = position;
    target.x += input * currentSpeed * deltaTime;

    if (!IsBlocked(target))
    {
        position.x = target.x;
    }
}

    private void MoveVertical(float deltaTime)
    {
        Vector3 target = position;
        target.y += velocity.y * deltaTime;

        if (IsBlocked(target))
        {
            velocity.y = 0; 
        }
        else
        {
            position.y = target.y;
        }
    }

    private bool IsBlocked(Vector3 proposedPosition)
    {
        return CollisionManager.Instance.CheckCollision(world.PlayerId, proposedPosition, out _);
    }
}