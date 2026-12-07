using UnityEngine;


[RequireComponent(typeof(BoxCollider))]
public class GuideBarrier : MonoBehaviour
{
    [SerializeField] Color arrowColor = new Color(0.1f, 0.9f, 1f, 0.85f);
    [SerializeField] float arrowSize = 1.5f;     // metres covered by one arrow
    [SerializeField] float scrollSpeed = 1.5f;   // metres per second the arrows travel
    [SerializeField] bool showWall = true;       // false = invisible wall, no arrows
    [SerializeField] Material customMaterial;    // optional, leave empty to auto-create

    Material material;
    Texture2D texture;

    void Start()
    {
        if (showWall) BuildVisual();
    }

    void Update()
    {
        if (material == null) return;

        // Arrows travel toward local +Z
        float t = Mathf.Repeat(Time.time * scrollSpeed / Mathf.Max(0.1f, arrowSize), 1f);
        material.mainTextureOffset = new Vector2(-t, 0f);
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
        if (texture != null) Destroy(texture);
    }

    void BuildVisual()
    {
        BoxCollider box = GetComponent<BoxCollider>();

        float hx = box.size.x * 0.5f + 0.01f;
        float hy = box.size.y * 0.5f;
        float hz = box.size.z * 0.5f;
        float size = Mathf.Max(0.1f, arrowSize);

        // Two quads (one for each side of the wall) so it can be seen from both sides
        Vector3[] verts =
        {
            new Vector3( hx, -hy,  hz), new Vector3( hx,  hy,  hz),
            new Vector3( hx,  hy, -hz), new Vector3( hx, -hy, -hz),
            new Vector3(-hx, -hy, -hz), new Vector3(-hx,  hy, -hz),
            new Vector3(-hx,  hy,  hz), new Vector3(-hx, -hy,  hz),
        };

        // The same UVs on both sides, so the arrows point to +Z on both sides
        Vector2[] uvs = new Vector2[8];
        for (int i = 0; i < 8; i++)
            uvs[i] = new Vector2((verts[i].z + hz) / size, (verts[i].y + hy) / size);

        for (int i = 0; i < 8; i++)
            verts[i] += box.center;

        Mesh mesh = new Mesh { name = "GuideBarrierMesh" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
        mesh.RecalculateBounds();

        GameObject visual = new GameObject("BarrierVisual");
        visual.transform.SetParent(transform, false);
        visual.AddComponent<MeshFilter>().sharedMesh = mesh;

        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        texture = MakeChevron(arrowColor);
        material = MakeMaterial();
        if (material != null) mr.sharedMaterial = material;
    }

    Material MakeMaterial()
    {
        if (customMaterial != null)
        {
            Material copy = new Material(customMaterial);
            copy.mainTexture = texture;
            return copy;
        }

        Shader shader = Shader.Find("Unlit/Transparent");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogWarning("GuideBarrier: no see-through shader found. Assign a Custom Material.", this);
            return null;
        }

        Material m = new Material(shader);
        m.mainTexture = texture;
        return m;
    }

    // Draws a ">" arrow on a see-through background, as a texture made in code
    static Texture2D MakeChevron(Color c)
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;

        Color[] pixels = new Color[size * size];
        const float tipX = 50f;      // where the arrow tip is
        const float slope = 0.8f;    // how wide the arrow opens
        const float half = 6f;       // line thickness
        const float glass = 0.10f;   // faint see-through fill

        for (int y = 0; y < size; y++)
        {
            float centre = tipX - Mathf.Abs(y - size * 0.5f) * slope;
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(x - centre);
                float a = Mathf.Clamp01((half - d) / 2f);
                pixels[y * size + x] = new Color(c.r, c.g, c.b, Mathf.Max(a, glass) * c.a);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    // Outline and direction arrow in the Scene view
    void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = arrowColor;
        Gizmos.DrawWireCube(box.center, box.size);

        Vector3 start = box.center - Vector3.forward * box.size.z * 0.3f;
        Vector3 end = box.center + Vector3.forward * box.size.z * 0.3f;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawLine(end, end + new Vector3(0.6f, 0f, -0.9f));
        Gizmos.DrawLine(end, end + new Vector3(-0.6f, 0f, -0.9f));
    }
}