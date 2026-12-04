using UnityEngine;

public static class SphereMeshBuilder
{
    public static Mesh Build(float radius, int segments = 12)
    {
        int segs = Mathf.Max(6, segments);
        int rings = segs;

        Mesh mesh = new Mesh();

        int vertexCount = (rings + 1) * (segs + 1);
        Vector3[] vertices = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        Vector2[] uvs = new Vector2[vertexCount];

        int v = 0;
        for (int lat = 0; lat <= rings; lat++)
        {
            float phi = Mathf.PI * lat / rings;
            float y = Mathf.Cos(phi) * radius;
            float ringRadius = Mathf.Sin(phi) * radius;

            for (int lon = 0; lon <= segs; lon++)
            {
                float theta = 2f * Mathf.PI * lon / segs;
                float x = Mathf.Cos(theta) * ringRadius;
                float z = Mathf.Sin(theta) * ringRadius;

                Vector3 pos = new Vector3(x, y, z);
                vertices[v] = pos;
                normals[v] = pos.normalized;
                uvs[v] = new Vector2((float)lon / segs, 1f - (float)lat / rings);
                v++;
            }
        }

        int[] triangles = new int[rings * segs * 6];
        int t = 0;
        for (int lat = 0; lat < rings; lat++)
        {
            for (int lon = 0; lon < segs; lon++)
            {
                int current = lat * (segs + 1) + lon;
                int next = current + segs + 1;

                triangles[t++] = current;
                triangles[t++] = current + 1;
                triangles[t++] = next;

                triangles[t++] = current + 1;
                triangles[t++] = next + 1;
                triangles[t++] = next;
            }
        }

        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }
}