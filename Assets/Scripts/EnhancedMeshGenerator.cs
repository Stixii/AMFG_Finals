using UnityEngine;

// Only job: read Inspector settings, build the pieces (mesh, world, player, renderer),
// and drive them from Start()/Update(). See GameplaySystems_README.md for how they fit together.
public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material worldMaterial;
    public Material playerMaterial;
    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public float movementSpeed = 5f;
    public float gravity = 9.8f;
    public float jumpHeight = 5f;
    public int startingLives = 3;

    [Header("Powerup / Enemy Materials (GPU Instancing on; empty = world material)")]
    public Material fireballPickupMaterial;
    public Material lifePickupMaterial;
    public Material invinciblePickupMaterial;
    public Material fireballMaterial;
    public Material enemyMaterial;

    [Header("Game Rules")]
    [Tooltip("Time in seconds before the player loses.")]
    public float timeLimit = 120f; // 2 minutes

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    [Tooltip("Player, ground, and random boxes all share this Z so the scene stays on one plane.")]
    public float constantZPosition = 0f;
    public float minX = -50f;
    public float maxX = 50f;
    public float minY = -50f;
    public float maxY = 50f;

    [Header("Ground")]
    public float groundY = -20f;
    public float groundWidth = 200f;
    public float groundDepth = 200f;

    [Header("Walls")]
    public float wallY = 2f;
    public float wallWidth = 1f;
    public float wallDepth = 1f;

    private BoxWorld world;
    private PlayerController player;
    private PlayerStats stats;
    private PowerupSystem powerups;
    private EnemySystem enemies;

    private enum GameState { Playing, Won, Lost }
    private GameState state = GameState.Playing;
    private float timeLeft;

    private InstancedBoxRenderer boxRenderer;
    private InstancedBoxRenderer fireballPickupRenderer;
    private InstancedBoxRenderer lifePickupRenderer;
    private InstancedBoxRenderer invinciblePickupRenderer;
    private InstancedBoxRenderer fireballRenderer;
    private InstancedBoxRenderer enemyRenderer;

    void Start()
    {
        SetupCamera();
        timeLeft = timeLimit;
        state = GameState.Playing;

        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        boxRenderer = new InstancedBoxRenderer(mesh, worldMaterial);
        fireballPickupRenderer = MakeRenderer(mesh, fireballPickupMaterial);
        lifePickupRenderer = MakeRenderer(mesh, lifePickupMaterial);
        invinciblePickupRenderer = MakeRenderer(mesh, invinciblePickupMaterial);
        fireballRenderer = MakeRenderer(mesh, fireballMaterial);
        enemyRenderer = MakeRenderer(mesh, enemyMaterial);

        world = new BoxWorld(width, height, depth);

        Vector3 playerStart = new Vector3(0, 10, constantZPosition);
        world.CreatePlayer(playerStart);

        //World creation
        world.CreateGround(new Vector3(0, groundY, constantZPosition), groundWidth, groundDepth);
        world.CreateWalls(new Vector3(0, wallY, constantZPosition), 10f, 10f);

        world.SpawnRandomBoxes(instanceCount - 2, new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);

        stats = new PlayerStats(startingLives);
        enemies = new EnemySystem(world, stats);
        powerups = new PowerupSystem(world, stats, enemies);
        SpawnStartingPickupsAndEnemies();

        player = new PlayerController(world, cameraFollow, playerStart, movementSpeed, gravity, jumpHeight, stats, powerups);
    }

    void Update()
    {
        if (state == GameState.Playing)
        {
            player.Tick(Time.deltaTime);
            powerups.Tick(Time.deltaTime, player.Position);
            enemies.Tick(Time.deltaTime, player.Position);
            UpdateGameState();
        }

        boxRenderer.Render(world.Matrices);
        fireballPickupRenderer.Render(powerups.FireballPickups);
        lifePickupRenderer.Render(powerups.LifePickups);
        invinciblePickupRenderer.Render(powerups.InvinciblePickups);
        fireballRenderer.Render(powerups.Fireballs);
        enemyRenderer.Render(enemies.Matrices);
    }


    // Checked after everything has moved this frame. Win is checked first so killing the
    // last enemy on the same frame the timer hits zero still counts as a win.
    private void UpdateGameState()
    {
        timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);

        if (enemies.AliveCount == 0)
        {
            state = GameState.Won;
        }
        else if (stats.IsDead || timeLeft <= 0f)
        {
            state = GameState.Lost;
        }
    }

    void OnGUI()
    {
        if (stats == null) return;

        GUI.Label(new Rect(10, 10, 400, 25), $"Lives: {stats.Lives}   Fireballs: {stats.FireballCharges} (press F)");
        if (stats.IsInvincible)
        {
            GUI.Label(new Rect(10, 35, 400, 25), $"INVINCIBLE  {stats.InvincibleTimeLeft:0.0}s");
        }

        int minutes = Mathf.FloorToInt(timeLeft / 60f);
        int seconds = Mathf.CeilToInt(timeLeft % 60f);
        if (seconds == 60) { minutes++; seconds = 0; }
        GUI.Label(new Rect(10, 60, 400, 25), $"Time: {minutes}:{seconds:00}   Enemies left: {enemies.AliveCount}");

        if (state == GameState.Won)
        {
            GUI.Label(new Rect(10, 85, 400, 25), "YOU WIN!");
        }
        else if (state == GameState.Lost)
        {
            GUI.Label(new Rect(10, 85, 400, 25), stats.IsDead ? "GAME OVER - out of lives" : "GAME OVER - time ran out");
        }
    }

    //One of each powerup and a few patrolling enemies, in a row on the ground.
    private void SpawnStartingPickupsAndEnemies()
    {
        float y = groundY + 1f; // standing height on the ground
        powerups.SpawnPickup(PowerupType.Fireball, new Vector3(6f, y, constantZPosition));
        powerups.SpawnPickup(PowerupType.ExtraLife, new Vector3(12f, y, constantZPosition));
        powerups.SpawnPickup(PowerupType.Invincibility, new Vector3(18f, y, constantZPosition));

        enemies.Spawn(new Vector3(30f, y, constantZPosition), 6f);
        enemies.Spawn(new Vector3(-30f, y, constantZPosition), 8f);
    }

    private InstancedBoxRenderer MakeRenderer(Mesh mesh, Material material)
    {
        return new InstancedBoxRenderer(mesh, material != null ? material : worldMaterial);
    }

    private void SetupCamera()
    {
        if (cameraFollow != null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }
        else
        {

            GameObject cameraObj = new GameObject("PlayerCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cameraFollow = cameraObj.AddComponent<PlayerCameraFollow>();
            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 0, -15);
        cameraFollow.smoothSpeed = 0.1f;
    }


    public void AddRandomBox()
    {
        world.AddRandomBox(new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);
    }
}