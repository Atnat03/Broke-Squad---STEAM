using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Renderer))]
public class Paintable : MonoBehaviour
{
    public int resolution = 1024;
    public RenderTexture mask;
    Renderer rend;
    CommandBuffer cmd;

    void Start()
    {
        rend = GetComponent<Renderer>();
        mask = new RenderTexture(resolution, resolution, 0, RenderTextureFormat.ARGB32);
        mask.filterMode = FilterMode.Bilinear;
        mask.Create();

        var prev = RenderTexture.active;
        RenderTexture.active = mask;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = prev;

        rend.material.SetTexture("_PaintMask", mask);
        
        Debug.Log("Material : " + rend.material.shader.name
                                + " | HasProperty _PaintMask : " + rend.material.HasProperty("_PaintMask"));
        
        cmd = new CommandBuffer { name = "Paint" };
    }

    public void Paint(Material paintMat, Vector3 point, float radius, float hardness, Color color)
    {
        paintMat.SetVector("_HitPos", point);
        paintMat.SetFloat("_Radius", radius);
        paintMat.SetFloat("_Hardness", hardness);
        paintMat.SetColor("_Color", color);

        cmd.Clear();
        cmd.SetRenderTarget(mask);
        cmd.DrawRenderer(rend, paintMat, 0, 0);
        Graphics.ExecuteCommandBuffer(cmd);
    }

    void OnDestroy() { if (mask) mask.Release(); }
}