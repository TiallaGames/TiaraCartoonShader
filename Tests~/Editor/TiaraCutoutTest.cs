using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Run manually in a disposable Unity project. Requires a graphics device.
public static class TiaraCutoutTest
{
    [MenuItem("Tools/Tiara/Test alpha coverage")]
    public static void Run()
    {
        var shader = Shader.Find("GenshinCharacterShaderZhihuVer");
        var probe = Shader.Find("Hidden/Tiara/CoverageProbe");
        if (!shader || !probe || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            throw new InvalidOperationException("Import both shaders and enable graphics.");

        const int size = 32;
        var target = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
        var mask = new Texture2D(2, 1, TextureFormat.RGBA32, false, true);
        var mat = new Material(shader);
        var reveal = new Material(probe);
        var quad = new Mesh();
        int failures = 0;
        try
        {
            quad.vertices = new[] { new Vector3(-1,-1,-1), new Vector3(-1,1,-1),
                                    new Vector3(1,1,-1), new Vector3(1,-1,-1) };
            quad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            // Both windings let us sample back-face outlines on the same quad.
            quad.triangles = new[] { 0,1,2, 2,3,0, 2,1,0, 0,3,2 };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mask.filterMode = FilterMode.Point;
            // Deliberately make blue the inverse of alpha.
            mask.SetPixels(new[] { new Color(0,0,1,0), new Color(1,0,0,1) });
            mask.Apply();
            mat.SetTexture("_BaseMap", mask);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_OutlineWidth", 0f);
            foreach (bool cutout in new[] { false, true })
            {
                if (cutout) mat.EnableKeyword("ENABLE_ALPHA_CLIPPING");
                else mat.DisableKeyword("ENABLE_ALPHA_CLIPPING");
                foreach (string name in new[] { "CHARACTER_BASE", "CHARACTER_OUTLINE", "ShadowCaster", "DepthOnly" })
                {
                    int pass = mat.FindPass(name);
                    if (pass < 0) throw new InvalidOperationException("Missing pass " + name);
                    using (var cmd = new CommandBuffer())
                    {
                        cmd.SetRenderTarget(target);
                        cmd.ClearRenderTarget(true, true, Color.black);
                        cmd.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(-1,1,-1,1,0.1f,10f));
                        cmd.DrawMesh(quad, Matrix4x4.identity, mat, 0, pass);
                        // Preserve only depth, including for ColorMask 0 passes.
                        cmd.ClearRenderTarget(false, true, Color.black);
                        cmd.DrawMesh(quad, Matrix4x4.identity, reveal, 0, 0);
                        Graphics.ExecuteCommandBuffer(cmd);
                    }
                    RenderTexture.active = target;
                    pixels.ReadPixels(new Rect(0,0,size,size), 0, 0);
                    bool left = pixels.GetPixel(8,16).r > 0.5f;
                    bool right = pixels.GetPixel(24,16).r > 0.5f;
                    Debug.Log($"TIARA {name} clip={cutout} left={left} right={right}");
                    if (left != !cutout || !right) failures++;
                }
            }
            foreach (Shader current in new[] { shader, probe })
                foreach (var msg in ShaderUtil.GetShaderMessages(current))
                    if (msg.severity.ToString() == "Error")
                        throw new InvalidOperationException($"{current.name} line {msg.line}: {msg.message}");
            if (failures != 0) throw new InvalidOperationException($"TIARA {failures}/8 coverage checks failed.");
            Debug.Log("TIARA 8/8 coverage checks passed.");
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            foreach (Object resource in new Object[] { pixels, mask, mat, reveal, quad })
                Object.DestroyImmediate(resource);
        }
    }
}
