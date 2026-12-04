using UnityEngine;

public static class PyramidMeshBuilder
{
    public static Mesh Build(float width, float height, float depth)
    {
        Mesh mesh = new Mesh();

        float hw = width * 0.5f;
        float hh = height * 0.5f;
        float hd = depth * 0.5f;

        Vector3 b0 = new Vector3(-hw, -hh, -hd);
        Vector3 b1 = new Vector3(hw, -hh, -hd);
        Vector3 b2 = new Vector3(hw, -hh, hd);
        Vector3 b3 = new Vector3(-hw, -hh, hd);
        Vector3 apex = new Vector3(0f, hh, 0f);

        Vector3[] vertices = new Vector3[16]
        {
            b0, apex, b1,
            b1, apex, b2,
            b2, apex, b3,
            b3, apex, b0,
            b0, b1, b2, b3
        };

        int[] triangles = new int[18]
        {
            0, 1, 2,
            3, 4, 5,
            6, 7, 8,
            9, 10, 11,
            12, 13, 15,
            15, 13, 14
        };

        Vector2[] uvs = new Vector2[16]
        {
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(1f, 0f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}