using System.Numerics;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Microsoft.Extensions.Logging;
using Silk.NET.OpenGL;
using System;

namespace AvaloniaOpenGLSimple;

public class OpenGlViewport : OpenGlControlBase, IDisposable
{
    private readonly ILogger<OpenGlViewport> _logger;
    private GL? _gl;
    private CubeRenderer? _renderer;
    private float _rotation;
    private bool _initialized;

    public OpenGlViewport(ILogger<OpenGlViewport> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
    }

    public void UpdateRotation(float angle)
    {
        _rotation = angle;
        if (_initialized)
            RequestNextFrameRendering();
    }

    protected override void OnOpenGlInit(GlInterface gl)
    {
        _gl = GL.GetApi(gl.GetProcAddress);
        try
        {
            var ver = _gl.GetStringS(StringName.Version);
            var rend = _gl.GetStringS(StringName.Renderer);
            Console.WriteLine($"[OpenGlViewport] GL Version: {ver}, Renderer: {rend}");
        }
        catch { }
        _gl.ClearColor(0.1f, 0.1f, 0.12f, 1.0f);
        _gl.Enable(EnableCap.DepthTest);

    _renderer = new CubeRenderer();
        _renderer.Initialize(_gl);
        _initialized = true;
        RequestNextFrameRendering();
        Console.WriteLine("[OpenGlViewport] Initialized renderer and requested first frame");
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        _initialized = false;
        _renderer?.Dispose();
        _renderer = null;
        _gl = null;
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        if (_gl == null || _renderer == null || !_initialized)
            return;

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        _gl.Viewport(0, 0, (uint)bounds.Width, (uint)bounds.Height);
        _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        var aspect = (float)bounds.Width / (float)bounds.Height;
        var proj = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4.0f, aspect, 0.1f, 100.0f);
        var view = Matrix4x4.CreateLookAt(new Vector3(3,3,3), Vector3.Zero, Vector3.UnitY);
        var model = Matrix4x4.CreateRotationY(_rotation * MathF.PI / 180.0f);
        var mvp = model * view * proj;

        _renderer.Render(mvp);
        var err = _gl.GetError();
        if (err != GLEnum.NoError)
            Console.WriteLine($"[OpenGlViewport] GL error after draw: {err}");
        else
            Console.WriteLine($"[OpenGlViewport] Rendered frame (bounds {bounds.Width}x{bounds.Height}) rotation {_rotation}");
        RequestNextFrameRendering();
    }

    public void Dispose()
    {
        // nothing here; deinit handled by base
    }
}
