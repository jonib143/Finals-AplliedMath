using System;
using System.Collections.Generic;
using UnityEngine;

// Only job: read Inspector settings, build the pieces (mesh, world, player, renderer),
// and drive them from Start()/Update(). See GameplaySystems_README.md for how they fit together.
public class EnhancedMeshGenerator : MonoBehaviour
{
    [Serializable]
    public struct PresetPlacement
    {
        public Vector2 position;
        public Vector3 scale;
    }

    [Serializable]
    public struct PresetEnemy
    {
        public Vector2 position;
        public Vector3 scale;
        public float minX;
        public float maxX;
        public float speed;
    }

    [Serializable]
    public struct PresetPowerup
    {
        public Vector2 position;
        public float size;
        public PowerupType type;
    }

    [Header("Rendering")]
    public Material material;
    public Material playerMaterial;
    public Material invinciblePlayerMaterial;
    public Material groundMaterial;
    public Material obstacleMaterial;
    public Material instakillMaterial;
    public Material enemyMaterial;
    public Material fireballMaterial;
    public Material fireballPowerupMaterial;
    public Material extraLifePowerupMaterial;
    public Material invincibilityPowerupMaterial;
    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;
    public int sphereSegments = 12;

    [Header("Player")]
    public float movementSpeed = 5f;
    public float airSpeedMultiplier = 0.5f;
    public float jumpSpeed = 16f;
    public float riseGravity = 40f;
    public float fallGravity = 6f;
    public float maxFallSpeed = 4f;
    public int maxLives = 3;
    public float damageCooldown = 1.5f;

    [Header("powerups")]
    public float invincibilityDuration = 6f;
    public float fireballDuration = 8f;
    public float fireballInterval = 1.2f;
    public float fireballSpeed = 12f;
    public float fireballLifetime = 3f;
    public float fireballSize = 0.5f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("camera culling")]
    [Range(-1f, 1f)] public float cullDotThreshold = 0.65f;
    public float cullMaxRange = 45f;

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

    [Header("preset level")]
    public List<PresetPlacement> presetObstacles = new List<PresetPlacement>();
    public List<PresetPlacement> presetInstakillPyramids = new List<PresetPlacement>();
    public List<PresetEnemy> presetEnemies = new List<PresetEnemy>();
    public List<PresetPowerup> presetPowerups = new List<PresetPowerup>();

    private BoxWorld world;
    private PlayerController player;

    private Mesh cubeMesh;
    private Mesh pyramidMesh;
    private Mesh sphereMesh;

    private InstancedBoxRenderer playerRenderer;
    private InstancedBoxRenderer invinciblePlayerRenderer;
    private InstancedBoxRenderer groundRenderer;
    private InstancedBoxRenderer obstacleRenderer;
    private InstancedBoxRenderer instakillRenderer;
    private InstancedBoxRenderer enemyRenderer;
    private InstancedBoxRenderer fireballRenderer;
    private InstancedBoxRenderer fireballPowerupRenderer;
    private InstancedBoxRenderer extraLifePowerupRenderer;
    private InstancedBoxRenderer invincibilityPowerupRenderer;

    private readonly List<Material> runtimeMaterials = new List<Material>();

    public int PlayerLives => player != null ? player.Lives : maxLives;
    public int MaxLives => maxLives;
    public Vector3 PlayerStartPosition => new Vector3(1f, groundY + 4f, constantZPosition);
    public Vector3 GroundCenter => new Vector3(width * groundWidth * 0.5f, groundY, constantZPosition);

    void Reset()
    {
        PopulateDefaultCourse();
    }

    void Start()
    {
        CollisionManager.Instance.Clear();
        SetupCamera();

        if (presetObstacles.Count == 0 && presetInstakillPyramids.Count == 0 && presetEnemies.Count == 0 && presetPowerups.Count == 0)
        {
            PopulateDefaultCourse();
        }

        cubeMesh = CubeMeshBuilder.Build(width, height, depth);
        pyramidMesh = PyramidMeshBuilder.Build(width, height, depth);
        sphereMesh = SphereMeshBuilder.Build(0.5f, sphereSegments);

        playerRenderer = new InstancedBoxRenderer(cubeMesh, ResolveMaterial(playerMaterial, new Color(0.2f, 0.6f, 1f)));
        invinciblePlayerRenderer = new InstancedBoxRenderer(cubeMesh, ResolveMaterial(invinciblePlayerMaterial, new Color(1f, 0.9f, 0.2f)));
        groundRenderer = new InstancedBoxRenderer(cubeMesh, ResolveMaterial(groundMaterial, new Color(0.35f, 0.35f, 0.38f)));
        obstacleRenderer = new InstancedBoxRenderer(cubeMesh, ResolveMaterial(obstacleMaterial, new Color(0.55f, 0.55f, 0.6f)));
        instakillRenderer = new InstancedBoxRenderer(pyramidMesh, ResolveMaterial(instakillMaterial, new Color(0.95f, 0.15f, 0.15f)));
        enemyRenderer = new InstancedBoxRenderer(cubeMesh, ResolveMaterial(enemyMaterial, new Color(0.65f, 0.2f, 0.85f)));
        fireballRenderer = new InstancedBoxRenderer(sphereMesh, ResolveMaterial(fireballMaterial, new Color(1f, 0.4f, 0.05f)));
        fireballPowerupRenderer = new InstancedBoxRenderer(sphereMesh, ResolveMaterial(fireballPowerupMaterial, new Color(1f, 0.45f, 0.1f)));
        extraLifePowerupRenderer = new InstancedBoxRenderer(sphereMesh, ResolveMaterial(extraLifePowerupMaterial, new Color(0.2f, 0.9f, 0.35f)));
        invincibilityPowerupRenderer = new InstancedBoxRenderer(sphereMesh, ResolveMaterial(invincibilityPowerupMaterial, new Color(1f, 0.85f, 0.15f)));

        world = new BoxWorld(width, height, depth);

        Vector3 playerStart = PlayerStartPosition;
        world.CreatePlayer(playerStart);
        world.CreateGround(GroundCenter, groundWidth, groundDepth);

        BuildPresetLevel();

        player = new PlayerController(
            world,
            cameraFollow,
            playerStart,
            movementSpeed,
            airSpeedMultiplier,
            jumpSpeed,
            riseGravity,
            fallGravity,
            maxFallSpeed,
            maxLives,
            damageCooldown,
            invincibilityDuration,
            fireballDuration,
            fireballInterval,
            fireballSpeed,
            fireballLifetime,
            fireballSize);

        cameraFollow?.SetPlayerPosition(playerStart);
    }

    void Update()
    {
        float dt = Time.deltaTime;

        player.Tick(dt);
        world.TickEnemies(dt);
        world.TickFireballs(dt);

        Vector3 camPos = cameraFollow != null ? cameraFollow.transform.position : Vector3.zero;
        Vector3 camForward = cameraFollow != null ? cameraFollow.transform.forward : Vector3.forward;

        groundRenderer.Render(world.GroundMatrices, camPos, camForward, cullDotThreshold, cullMaxRange, skipCulling: true);
        obstacleRenderer.Render(world.ObstacleMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);
        instakillRenderer.Render(world.InstakillMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);
        enemyRenderer.Render(world.EnemyMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);
        fireballPowerupRenderer.Render(world.FireballPowerupMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);
        extraLifePowerupRenderer.Render(world.ExtraLifePowerupMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);
        invincibilityPowerupRenderer.Render(world.InvincibilityPowerupMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);
        fireballRenderer.Render(world.FireballMatrices, camPos, camForward, cullDotThreshold, cullMaxRange);

        if (player.IsInvincible)
        {
            invinciblePlayerRenderer.Render(world.PlayerMatrices, camPos, camForward, cullDotThreshold, cullMaxRange, skipCulling: true);
        }
        else
        {
            playerRenderer.Render(world.PlayerMatrices, camPos, camForward, cullDotThreshold, cullMaxRange, skipCulling: true);
        }
    }

    void OnDestroy()
    {
        if (cubeMesh != null) Destroy(cubeMesh);
        if (pyramidMesh != null) Destroy(pyramidMesh);
        if (sphereMesh != null) Destroy(sphereMesh);

        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null) Destroy(runtimeMaterials[i]);
        }
        runtimeMaterials.Clear();
    }

    private void BuildPresetLevel()
    {
        for (int i = 0; i < presetObstacles.Count; i++)
        {
            PresetPlacement o = presetObstacles[i];
            world.CreateObstacle(new Vector3(o.position.x, o.position.y, constantZPosition), o.scale);
        }

        for (int i = 0; i < presetInstakillPyramids.Count; i++)
        {
            PresetPlacement p = presetInstakillPyramids[i];
            world.CreateInstakillObstacle(new Vector3(p.position.x, p.position.y, constantZPosition), p.scale);
        }

        for (int i = 0; i < presetEnemies.Count; i++)
        {
            PresetEnemy e = presetEnemies[i];
            world.CreateEnemy(new Vector3(e.position.x, e.position.y, constantZPosition), e.scale, e.minX, e.maxX, e.speed);
        }

        for (int i = 0; i < presetPowerups.Count; i++)
        {
            PresetPowerup pu = presetPowerups[i];
            world.CreatePowerup(new Vector3(pu.position.x, pu.position.y, constantZPosition), pu.size, pu.type);
        }
    }

    [ContextMenu("Populate Default Course")]
    private void PopulateDefaultCourse()
    {
        presetObstacles = new List<PresetPlacement>
        {
            new PresetPlacement { position = new Vector2(6f, -18.75f), scale = new Vector3(1.5f, 1.5f, 1f) },
            new PresetPlacement { position = new Vector2(12f, -17.5f), scale = new Vector3(4f, 1f, 1f) },
            new PresetPlacement { position = new Vector2(20f, -18.5f), scale = new Vector3(2f, 2f, 1f) },
            new PresetPlacement { position = new Vector2(26f, -16.5f), scale = new Vector3(5f, 1f, 1f) },
            new PresetPlacement { position = new Vector2(36f, -18.5f), scale = new Vector3(2f, 2f, 1f) },
            new PresetPlacement { position = new Vector2(44f, -17.5f), scale = new Vector3(4f, 1f, 1f) }
        };

        presetInstakillPyramids = new List<PresetPlacement>
        {
            new PresetPlacement { position = new Vector2(12f, -19.0f), scale = new Vector3(1.2f, 1f, 1.2f) },
            new PresetPlacement { position = new Vector2(24f, -19.0f), scale = new Vector3(1.2f, 1f, 1.2f) },
            new PresetPlacement { position = new Vector2(32f, -18.9f), scale = new Vector3(1.5f, 1.2f, 1.5f) },
            new PresetPlacement { position = new Vector2(50f, -19.0f), scale = new Vector3(1.2f, 1f, 1.2f) }
        };

        presetEnemies = new List<PresetEnemy>
        {
            new PresetEnemy { position = new Vector2(16f, -19.0f), scale = Vector3.one, minX = 14f, maxX = 18.5f, speed = 2.5f },
            new PresetEnemy { position = new Vector2(28f, -19.0f), scale = Vector3.one, minX = 25.5f, maxX = 30.5f, speed = 3f },
            new PresetEnemy { position = new Vector2(42f, -19.0f), scale = Vector3.one, minX = 39f, maxX = 47f, speed = 2.5f }
        };

        presetPowerups = new List<PresetPowerup>
        {
            new PresetPowerup { position = new Vector2(3.5f, -18.8f), size = 0.9f, type = PowerupType.Fireball },
            new PresetPowerup { position = new Vector2(12f, -16.3f), size = 0.9f, type = PowerupType.Invincibility },
            new PresetPowerup { position = new Vector2(44f, -16.3f), size = 0.9f, type = PowerupType.ExtraLife },
            new PresetPowerup { position = new Vector2(26f, -15.3f), size = 0.9f, type = PowerupType.Fireball }
        };
    }

    private Material ResolveMaterial(Material assigned, Color fallbackColor)
    {
        if (assigned != null)
        {
            assigned.enableInstancing = true;
            return assigned;
        }

        if (material == null) return null;

        Material mat = new Material(material);
        mat.enableInstancing = true;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", fallbackColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", fallbackColor);
        runtimeMaterials.Add(mat);
        return mat;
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
            // No camera in the scene yet — create one so the sample still runs.
            GameObject cameraObj = new GameObject("PlayerCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cameraFollow = cameraObj.AddComponent<PlayerCameraFollow>();
            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 0, -15);
        cameraFollow.smoothSpeed = 0.1f;
    }

    // Hook this up to a button to test spawning more boxes at runtime.
    public void AddRandomBox()
    {
        world.AddRandomBox(new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);
    }
}