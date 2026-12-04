using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only job: read input, apply gravity, and move the player against CollisionManager.
// This is where jump (assignment requirement 1) belongs.
public class PlayerController
{
    private readonly BoxWorld world;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float speed;
    private readonly float airSpeedMultiplier;
    private readonly float jumpSpeed;
    private readonly float riseGravity;
    private readonly float fallGravity;
    private readonly float maxFallSpeed;
    private readonly float damageCooldown;
    private readonly float invincibilityDuration;
    private readonly float fireballDuration;
    private readonly float fireballInterval;
    private readonly float fireballSpeed;
    private readonly float fireballLifetime;
    private readonly float fireballSize;

    private Vector3 position;
    private float verticalStep;
    private bool isGrounded;
    private int facingDirection = 1;
    private float damageCooldownTimer;
    private float invincibilityTimer;
    private float fireballDurationTimer;
    private float fireballFireTimer;
    private bool isReloading;

    public int Lives { get; private set; }
    public int MaxLives { get; }
    public bool IsInvincible => invincibilityTimer > 0f;

    public PlayerController(
        BoxWorld world,
        PlayerCameraFollow cameraFollow,
        Vector3 startPosition,
        float speed,
        float airSpeedMultiplier,
        float jumpSpeed,
        float riseGravity,
        float fallGravity,
        float maxFallSpeed,
        int maxLives,
        float damageCooldown,
        float invincibilityDuration,
        float fireballDuration,
        float fireballInterval,
        float fireballSpeed,
        float fireballLifetime,
        float fireballSize)
    {
        this.world = world;
        this.cameraFollow = cameraFollow;
        this.speed = speed;
        this.airSpeedMultiplier = airSpeedMultiplier;
        this.jumpSpeed = jumpSpeed;
        this.riseGravity = riseGravity;
        this.fallGravity = fallGravity;
        this.maxFallSpeed = maxFallSpeed;
        this.MaxLives = maxLives;
        this.Lives = maxLives;
        this.damageCooldown = damageCooldown;
        this.invincibilityDuration = invincibilityDuration;
        this.fireballDuration = fireballDuration;
        this.fireballInterval = fireballInterval;
        this.fireballSpeed = fireballSpeed;
        this.fireballLifetime = fireballLifetime;
        this.fireballSize = fireballSize;
        position = startPosition;
    }

    public void Tick(float deltaTime)
    {
        if (isReloading) return;

        UpdateTimers(deltaTime);
        CheckGrounded();
        HandleJumpInput();
        ApplyGravity(deltaTime);
        MoveHorizontal(deltaTime);
        MoveVertical(deltaTime);

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);

        CheckGameplayCollisions();
    }

    private void UpdateTimers(float deltaTime)
    {
        if (damageCooldownTimer > 0f)
        {
            damageCooldownTimer -= deltaTime;
        }

        if (invincibilityTimer > 0f)
        {
            invincibilityTimer -= deltaTime;
        }

        if (fireballDurationTimer > 0f)
        {
            fireballDurationTimer -= deltaTime;
            fireballFireTimer -= deltaTime;

            if (fireballFireTimer <= 0f)
            {
                FireProjectile();
                fireballFireTimer = fireballInterval;
            }
        }
    }

    private void CheckGrounded()
    {
        if (verticalStep > 0f)
        {
            isGrounded = false;
            return;
        }

        Vector3 probe = position + Vector3.down * 0.1f;
        isGrounded = IsBlocked(probe);
    }

    private void HandleJumpInput()
    {
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            verticalStep = jumpSpeed;
            isGrounded = false;
        }
    }

    private void ApplyGravity(float deltaTime)
    {
        if (isGrounded)
        {
            verticalStep = 0f;
        }
        else if (verticalStep > 0f)
        {
            verticalStep -= riseGravity * deltaTime;
        }
        else
        {
            verticalStep -= fallGravity * deltaTime;
            if (verticalStep < -maxFallSpeed)
            {
                verticalStep = -maxFallSpeed;
            }
        }
    }

    private void MoveHorizontal(float deltaTime)
    {
        float input = 0f;
        if (Input.GetKey(KeyCode.A))
        {
            input -= 1f;
            facingDirection = -1;
        }
        if (Input.GetKey(KeyCode.D))
        {
            input += 1f;
            facingDirection = 1;
        }

        float currentSpeed = isGrounded ? speed : speed * airSpeedMultiplier;
        Vector3 target = position;
        target.x += input * currentSpeed * deltaTime;

        if (!IsBlocked(target))
        {
            position.x = target.x;
        }
    }

    private void MoveVertical(float deltaTime)
    {
        float step = verticalStep * deltaTime;
        if (Mathf.Approximately(step, 0f)) return;

        Vector3 target = position;
        target.y += step;

        if (IsBlocked(target))
        {
            if (verticalStep < 0) isGrounded = true; // hit something while falling
            verticalStep = 0f;
        }
        else
        {
            position.y = target.y;
            isGrounded = false;
        }
    }

    private void CheckGameplayCollisions()
    {
        if (CollisionManager.Instance.CheckCollisionByTypes(world.PlayerId, position, out List<int> powerupIds, BoxType.Powerup))
        {
            for (int i = 0; i < powerupIds.Count; i++)
            {
                if (world.TryCollectPowerup(powerupIds[i], out PowerupType type))
                {
                    ApplyPowerup(type);
                }
            }
        }

        if (CollisionManager.Instance.CheckCollisionByTypes(world.PlayerId, position, out _, BoxType.Instakill))
        {
            if (!IsInvincible)
            {
                ReloadScene();
                return;
            }
        }

        if (CollisionManager.Instance.CheckCollisionByTypes(world.PlayerId, position, out List<int> enemyIds, BoxType.Enemy))
        {
            if (IsInvincible)
            {
                for (int i = 0; i < enemyIds.Count; i++)
                {
                    world.RemoveEnemy(enemyIds[i]);
                }
            }
            else if (damageCooldownTimer <= 0f)
            {
                Lives -= 1;
                damageCooldownTimer = damageCooldown;

                if (Lives <= 0)
                {
                    ReloadScene();
                }
            }
        }
    }

    private void ApplyPowerup(PowerupType type)
    {
        switch (type)
        {
            case PowerupType.Fireball:
                fireballDurationTimer = fireballDuration;
                fireballFireTimer = fireballInterval;
                FireProjectile();
                break;
            case PowerupType.ExtraLife:
                Lives = Mathf.Min(Lives + 1, MaxLives);
                break;
            case PowerupType.Invincibility:
                invincibilityTimer = invincibilityDuration;
                break;
        }
    }

    private void FireProjectile()
    {
        Vector3 spawnPos = position + new Vector3(facingDirection * 0.9f, 0f, 0f);
        world.SpawnFireball(spawnPos, facingDirection, fireballSpeed, fireballLifetime, fireballSize);
    }

    private void ReloadScene()
    {
        if (isReloading) return;
        isReloading = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private bool IsBlocked(Vector3 proposedPosition)
    {
        return CollisionManager.Instance.CheckCollisionByTypes(world.PlayerId, proposedPosition, out _, BoxType.Ground, BoxType.Obstacle);
    }
}