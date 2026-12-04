using UnityEngine;

[RequireComponent(typeof(EnhancedMeshGenerator))]
public class LevelGizmoVisualizer : MonoBehaviour
{
    [Header("gizmo settings")]
    public bool showGizmos = true;
    public bool showInPlayMode = false;

    private EnhancedMeshGenerator generator;

    void OnDrawGizmos()
    {
        if (!showGizmos) return;
        if (Application.isPlaying && !showInPlayMode) return;

        if (generator == null)
        {
            generator = GetComponent<EnhancedMeshGenerator>();
        }
        if (generator == null) return;

        Vector3 groundSize = new Vector3(generator.width * generator.groundWidth, generator.height, generator.depth * generator.groundDepth);
        Gizmos.color = new Color(0.35f, 0.35f, 0.38f, 0.45f);
        Gizmos.DrawCube(generator.GroundCenter, groundSize);
        Gizmos.color = new Color(0.6f, 0.6f, 0.65f, 1f);
        Gizmos.DrawWireCube(generator.GroundCenter, groundSize);

        Vector3 playerSize = new Vector3(generator.width, generator.height, generator.depth);
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.6f);
        Gizmos.DrawCube(generator.PlayerStartPosition, playerSize);
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 1f);
        Gizmos.DrawWireCube(generator.PlayerStartPosition, playerSize);

        if (generator.presetObstacles != null)
        {
            for (int i = 0; i < generator.presetObstacles.Count; i++)
            {
                EnhancedMeshGenerator.PresetPlacement o = generator.presetObstacles[i];
                Vector3 center = new Vector3(o.position.x, o.position.y, generator.constantZPosition);
                Vector3 size = new Vector3(generator.width * o.scale.x, generator.height * o.scale.y, generator.depth * o.scale.z);
                Gizmos.color = new Color(0.55f, 0.55f, 0.6f, 0.5f);
                Gizmos.DrawCube(center, size);
                Gizmos.color = Color.white;
                Gizmos.DrawWireCube(center, size);
            }
        }

        if (generator.presetInstakillPyramids != null)
        {
            Gizmos.color = new Color(0.95f, 0.15f, 0.15f, 1f);
            for (int i = 0; i < generator.presetInstakillPyramids.Count; i++)
            {
                EnhancedMeshGenerator.PresetPlacement p = generator.presetInstakillPyramids[i];
                Vector3 center = new Vector3(p.position.x, p.position.y, generator.constantZPosition);
                Vector3 size = new Vector3(generator.width * p.scale.x, generator.height * p.scale.y, generator.depth * p.scale.z);
                DrawPyramidGizmo(center, size);
            }
        }

        if (generator.presetEnemies != null)
        {
            for (int i = 0; i < generator.presetEnemies.Count; i++)
            {
                EnhancedMeshGenerator.PresetEnemy e = generator.presetEnemies[i];
                Vector3 center = new Vector3(e.position.x, e.position.y, generator.constantZPosition);
                Vector3 size = new Vector3(generator.width * e.scale.x, generator.height * e.scale.y, generator.depth * e.scale.z);
                Gizmos.color = new Color(0.65f, 0.2f, 0.85f, 0.55f);
                Gizmos.DrawCube(center, size);
                Gizmos.color = new Color(0.85f, 0.4f, 1f, 1f);
                Gizmos.DrawWireCube(center, size);

                Vector3 left = new Vector3(e.minX, e.position.y, generator.constantZPosition);
                Vector3 right = new Vector3(e.maxX, e.position.y, generator.constantZPosition);
                Gizmos.DrawLine(left, right);
                Gizmos.DrawLine(left + Vector3.down * 0.35f, left + Vector3.up * 0.35f);
                Gizmos.DrawLine(right + Vector3.down * 0.35f, right + Vector3.up * 0.35f);
            }
        }

        if (generator.presetPowerups != null)
        {
            for (int i = 0; i < generator.presetPowerups.Count; i++)
            {
                EnhancedMeshGenerator.PresetPowerup pu = generator.presetPowerups[i];
                Vector3 center = new Vector3(pu.position.x, pu.position.y, generator.constantZPosition);
                float radius = pu.size * 0.5f;
                Color c = GetPowerupGizmoColor(pu.type);

                Gizmos.color = new Color(c.r, c.g, c.b, 0.45f);
                Gizmos.DrawSphere(center, radius);
                Gizmos.color = c;
                Gizmos.DrawWireSphere(center, radius);
            }
        }
    }

    private void DrawPyramidGizmo(Vector3 center, Vector3 size)
    {
        float hw = size.x * 0.5f;
        float hh = size.y * 0.5f;
        float hd = size.z * 0.5f;

        Vector3 b0 = center + new Vector3(-hw, -hh, -hd);
        Vector3 b1 = center + new Vector3(hw, -hh, -hd);
        Vector3 b2 = center + new Vector3(hw, -hh, hd);
        Vector3 b3 = center + new Vector3(-hw, -hh, hd);
        Vector3 apex = center + new Vector3(0f, hh, 0f);

        Gizmos.DrawLine(b0, b1);
        Gizmos.DrawLine(b1, b2);
        Gizmos.DrawLine(b2, b3);
        Gizmos.DrawLine(b3, b0);

        Gizmos.DrawLine(b0, apex);
        Gizmos.DrawLine(b1, apex);
        Gizmos.DrawLine(b2, apex);
        Gizmos.DrawLine(b3, apex);
    }

    private Color GetPowerupGizmoColor(PowerupType type)
    {
        switch (type)
        {
            case PowerupType.Fireball:
                return new Color(1f, 0.45f, 0.1f, 1f);
            case PowerupType.ExtraLife:
                return new Color(0.2f, 0.9f, 0.35f, 1f);
            default:
                return new Color(1f, 0.85f, 0.15f, 1f);
        }
    }
}