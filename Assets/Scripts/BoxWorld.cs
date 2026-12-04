using System.Collections.Generic;
using UnityEngine;

public enum PowerupType
{
    Fireball,
    ExtraLife,
    Invincibility
}

// Only job: create and hold every box in the world (player, ground, random boxes),
// keeping each one's render matrix and CollisionManager entry in sync.
public class BoxWorld
{
    private class EnemyEntity
    {
        public int id;
        public Vector3 position;
        public Vector3 scale;
        public float minX;
        public float maxX;
        public float speed;
        public int direction;
    }

    private class PowerupEntity
    {
        public int id;
        public Vector3 position;
        public Vector3 scale;
        public PowerupType type;
    }

    private class FireballEntity
    {
        public int id;
        public Vector3 position;
        public Vector3 scale;
        public int direction;
        public float speed;
        public float remainingLife;
    }

    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> PlayerMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> GroundMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> ObstacleMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> InstakillMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> EnemyMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> FireballPowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> ExtraLifePowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> InvincibilityPowerupMatrices { get; } = new List<Matrix4x4>();
    public List<Matrix4x4> FireballMatrices { get; } = new List<Matrix4x4>();

    public int PlayerId { get; private set; } = -1;

    private readonly float width;
    private readonly float height;
    private readonly float depth;
    private int playerMatrixIndex = -1;

    private readonly List<EnemyEntity> enemies = new List<EnemyEntity>();
    private readonly List<PowerupEntity> powerups = new List<PowerupEntity>();
    private readonly List<FireballEntity> fireballs = new List<FireballEntity>();

    public BoxWorld(float width, float height, float depth)
    {
        this.width = width;
        this.height = height;
        this.depth = depth;
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(position, Quaternion.identity, Vector3.one, ScaledSize(Vector3.one), isPlayer: true, BoxType.Player, PlayerMatrices);
        playerMatrixIndex = Matrices.Count - 1;
    }

    public void CreateGround(Vector3 position, float groundWidth, float groundDepth)
    {
        Vector3 scale = new Vector3(groundWidth, 1f, groundDepth);
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false, BoxType.Ground, GroundMatrices);
    }

    public void CreateObstacle(Vector3 position, Vector3 scale)
    {
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false, BoxType.Obstacle, ObstacleMatrices);
    }

    public void CreateInstakillObstacle(Vector3 position, Vector3 scale)
    {
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false, BoxType.Instakill, InstakillMatrices);
    }

    public void CreateEnemy(Vector3 position, Vector3 scale, float minX, float maxX, float speed)
    {
        int id = AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false, BoxType.Enemy, null);
        enemies.Add(new EnemyEntity
        {
            id = id,
            position = position,
            scale = scale,
            minX = minX,
            maxX = maxX,
            speed = speed,
            direction = 1
        });
        RebuildEnemyMatrices();
    }

    public void CreatePowerup(Vector3 position, float diameter, PowerupType type)
    {
        Vector3 scale = Vector3.one * diameter;
        int id = AddBox(position, Quaternion.identity, scale, scale, isPlayer: false, BoxType.Powerup, null);
        powerups.Add(new PowerupEntity
        {
            id = id,
            position = position,
            scale = scale,
            type = type
        });
        RebuildPowerupMatrices();
    }

    public void SpawnFireball(Vector3 position, int direction, float speed, float lifetime, float diameter)
    {
        Vector3 scale = Vector3.one * diameter;
        int id = AddBox(position, Quaternion.identity, scale, scale, isPlayer: false, BoxType.Fireball, null);
        fireballs.Add(new FireballEntity
        {
            id = id,
            position = position,
            scale = scale,
            direction = direction >= 0 ? 1 : -1,
            speed = speed,
            remainingLife = lifetime
        });
        RebuildFireballMatrices();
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
        Vector3 scale = new Vector3(Random.Range(0.5f, 3f), Random.Range(0.5f, 3f), Random.Range(0.5f, 3f));
        AddBox(position, Quaternion.identity, scale, ScaledSize(scale), isPlayer: false, BoxType.Obstacle, ObstacleMatrices);
    }

    // Called every frame by PlayerController to write the player's new position back.
    public void MovePlayer(Vector3 position)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one);
        Matrices[playerMatrixIndex] = matrix;
        if (PlayerMatrices.Count > 0)
        {
            PlayerMatrices[0] = matrix;
        }
        CollisionManager.Instance.UpdateCollider(PlayerId, position, ScaledSize(Vector3.one));
        CollisionManager.Instance.UpdateMatrix(PlayerId, matrix);
    }

    public void TickEnemies(float deltaTime)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyEntity enemy = enemies[i];
            float nextX = enemy.position.x + enemy.direction * enemy.speed * deltaTime;

            if (nextX <= enemy.minX)
            {
                nextX = enemy.minX;
                enemy.direction = 1;
            }
            else if (nextX >= enemy.maxX)
            {
                nextX = enemy.maxX;
                enemy.direction = -1;
            }

            Vector3 proposed = new Vector3(nextX, enemy.position.y, enemy.position.z);
            if (CollisionManager.Instance.CheckCollisionByTypes(enemy.id, proposed, out _, BoxType.Ground, BoxType.Obstacle, BoxType.Instakill))
            {
                enemy.direction *= -1;
            }
            else
            {
                enemy.position = proposed;
            }

            Matrix4x4 matrix = Matrix4x4.TRS(enemy.position, Quaternion.identity, enemy.scale);
            CollisionManager.Instance.UpdateCollider(enemy.id, enemy.position, ScaledSize(enemy.scale));
            CollisionManager.Instance.UpdateMatrix(enemy.id, matrix);
        }

        RebuildEnemyMatrices();
    }

    public void TickFireballs(float deltaTime)
    {
        bool changed = false;

        for (int i = fireballs.Count - 1; i >= 0; i--)
        {
            FireballEntity fb = fireballs[i];
            fb.remainingLife -= deltaTime;

            if (fb.remainingLife <= 0f)
            {
                CollisionManager.Instance.RemoveCollider(fb.id);
                fireballs.RemoveAt(i);
                changed = true;
                continue;
            }

            Vector3 proposed = fb.position;
            proposed.x += fb.direction * fb.speed * deltaTime;

            if (CollisionManager.Instance.CheckCollisionByTypes(fb.id, proposed, out List<int> hitEnemies, BoxType.Enemy))
            {
                for (int j = 0; j < hitEnemies.Count; j++)
                {
                    RemoveEnemy(hitEnemies[j]);
                }
                CollisionManager.Instance.RemoveCollider(fb.id);
                fireballs.RemoveAt(i);
                changed = true;
                continue;
            }

            if (CollisionManager.Instance.CheckCollisionByTypes(fb.id, proposed, out _, BoxType.Ground, BoxType.Obstacle, BoxType.Instakill))
            {
                CollisionManager.Instance.RemoveCollider(fb.id);
                fireballs.RemoveAt(i);
                changed = true;
                continue;
            }

            fb.position = proposed;
            Matrix4x4 matrix = Matrix4x4.TRS(fb.position, Quaternion.identity, fb.scale);
            CollisionManager.Instance.UpdateCollider(fb.id, fb.position, fb.scale);
            CollisionManager.Instance.UpdateMatrix(fb.id, matrix);
            changed = true;
        }

        if (changed)
        {
            RebuildFireballMatrices();
        }
    }

    public bool TryCollectPowerup(int colliderId, out PowerupType collectedType)
    {
        for (int i = 0; i < powerups.Count; i++)
        {
            if (powerups[i].id == colliderId)
            {
                collectedType = powerups[i].type;
                CollisionManager.Instance.RemoveCollider(colliderId);
                powerups.RemoveAt(i);
                RebuildPowerupMatrices();
                return true;
            }
        }

        collectedType = PowerupType.Fireball;
        return false;
    }

    public void RemoveEnemy(int enemyId)
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            if (enemies[i].id == enemyId)
            {
                CollisionManager.Instance.RemoveCollider(enemyId);
                enemies.RemoveAt(i);
                RebuildEnemyMatrices();
                return;
            }
        }
    }

    private void RebuildEnemyMatrices()
    {
        EnemyMatrices.Clear();
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyMatrices.Add(Matrix4x4.TRS(enemies[i].position, Quaternion.identity, enemies[i].scale));
        }
    }

    private void RebuildPowerupMatrices()
    {
        FireballPowerupMatrices.Clear();
        ExtraLifePowerupMatrices.Clear();
        InvincibilityPowerupMatrices.Clear();

        for (int i = 0; i < powerups.Count; i++)
        {
            Matrix4x4 m = Matrix4x4.TRS(powerups[i].position, Quaternion.identity, powerups[i].scale);
            switch (powerups[i].type)
            {
                case PowerupType.Fireball:
                    FireballPowerupMatrices.Add(m);
                    break;
                case PowerupType.ExtraLife:
                    ExtraLifePowerupMatrices.Add(m);
                    break;
                case PowerupType.Invincibility:
                    InvincibilityPowerupMatrices.Add(m);
                    break;
            }
        }
    }

    private void RebuildFireballMatrices()
    {
        FireballMatrices.Clear();
        for (int i = 0; i < fireballs.Count; i++)
        {
            FireballMatrices.Add(Matrix4x4.TRS(fireballs[i].position, Quaternion.identity, fireballs[i].scale));
        }
    }

    private Vector3 ScaledSize(Vector3 scale) => new Vector3(width * scale.x, height * scale.y, depth * scale.z);

    private int AddBox(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 colliderSize, bool isPlayer, BoxType type, List<Matrix4x4> groupList)
    {
        int id = CollisionManager.Instance.RegisterCollider(position, colliderSize, isPlayer, type);
        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);
        Matrices.Add(matrix);
        groupList?.Add(matrix);
        CollisionManager.Instance.UpdateMatrix(id, matrix);
        return id;
    }
}