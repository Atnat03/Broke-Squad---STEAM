using Bus;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Renderer))]
public class Paintable : NetworkBusListener
{
    [SerializeField] private Material _paintMat;
    
    private int _resolution = 1024;
    [SerializeField]private RenderTexture _mask;
    Renderer _rend;
    CommandBuffer _cmd;

    void Start()
    {
        _rend = GetComponent<Renderer>();
        _mask = new RenderTexture(_resolution, _resolution, 0, RenderTextureFormat.ARGB32);
        _mask.filterMode = FilterMode.Bilinear;
        _mask.Create();

        var prev = RenderTexture.active;
        RenderTexture.active = _mask;
        GL.Clear(false, true, Color.clear);
        RenderTexture.active = prev;

        _rend.material.SetTexture("_PaintMask", _mask);
        
        _cmd = new CommandBuffer { name = "Paint" };
    }

    public void Paint(Vector3 point, float radius, float hardness, byte r, byte g, byte b)
    {
        ReplicatePaintingRpc(point, radius, hardness, r, g, b);
    }

    [Rpc(SendTo.Everyone)]
    private void ReplicatePaintingRpc(Vector3 point, float radius, float hardness, byte r, byte g, byte b)
    {
        _paintMat.SetVector("_HitPos", point);
        _paintMat.SetFloat("_Radius", radius);
        _paintMat.SetFloat("_Hardness", hardness);

        Color32 color = new Color32(r, g, b, 1);
        
        _paintMat.SetColor("_Color", color);

        _cmd.Clear();
        _cmd.SetRenderTarget(_mask);
        _cmd.DrawRenderer(_rend, _paintMat, 0, 0);
        Graphics.ExecuteCommandBuffer(_cmd);
    }
    

    public override void OnDestroy() { if (_mask) _mask.Release(); }
}