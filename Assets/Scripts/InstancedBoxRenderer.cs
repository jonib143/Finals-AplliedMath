using System.Collections.Generic;
using UnityEngine;

// Only job: draw a list of matrices with one mesh + material.
// Splits into batches of 1023 because that's the GPU instancing limit.
public class InstancedBoxRenderer
{
    private const int MaxBatchSize = 1023;

    private readonly Mesh mesh;
    private readonly Material material;
    private readonly Matrix4x4[] batch = new Matrix4x4[MaxBatchSize];

    public InstancedBoxRenderer(Mesh mesh, Material material)
    {
        this.mesh = mesh;
        this.material = material;
        if (this.material != null && !this.material.enableInstancing)
        {
            this.material.enableInstancing = true;
        }
    }

    public void Render(List<Matrix4x4> matrices)
    {
        if (matrices == null || matrices.Count == 0 || mesh == null || material == null)
            return;

        for (int i = 0; i < matrices.Count; i += MaxBatchSize)
        {
            int count = Mathf.Min(MaxBatchSize, matrices.Count - i);
            for (int j = 0; j < count; j++)
            {
                batch[j] = matrices[i + j];
            }
            Graphics.DrawMeshInstanced(mesh, 0, material, batch, count);
        }
    }

    public void Render(List<Matrix4x4> matrices, Vector3 camPos, Vector3 camForward, float dotThreshold, float maxRange, bool skipCulling = false)
    {
        if (matrices == null || matrices.Count == 0 || mesh == null || material == null)
            return;

        float maxRangeSqr = maxRange * maxRange;
        Vector3 forward = camForward.normalized;

        for (int i = 0; i < matrices.Count; i += MaxBatchSize)
        {
            int count = Mathf.Min(MaxBatchSize, matrices.Count - i);
            for (int j = 0; j < count; j++)
            {
                Matrix4x4 m = matrices[i + j];

                if (!skipCulling)
                {
                    Vector3 pos = m.GetPosition();
                    Vector3 toMesh = pos - camPos;
                    float sqrDist = toMesh.sqrMagnitude;
                    bool outside = sqrDist > maxRangeSqr;

                    if (!outside && sqrDist > 0.0001f)
                    {
                        float dot = Vector3.Dot(forward, toMesh.normalized);
                        if (dot < dotThreshold)
                        {
                            outside = true;
                        }
                    }

                    if (outside)
                    {
                        m = Matrix4x4.TRS(pos, m.rotation, Vector3.zero);
                    }
                }

                batch[j] = m;
            }
            Graphics.DrawMeshInstanced(mesh, 0, material, batch, count);
        }
    }
}