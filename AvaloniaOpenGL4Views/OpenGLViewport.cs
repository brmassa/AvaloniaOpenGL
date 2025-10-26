using System.Numerics;
using Avalonia.OpenGL;
using Avalonia.OpenGL.Controls;
using Microsoft.Extensions.Logging;
using Silk.NET.OpenGL;

namespace AvaloniaOpenGL;

/// <summary>
/// Simplified OpenGL viewport control focused on basic cube rendering
/// </summary>
public class OpenGlViewport : OpenGlControlBase, IDisposable
{
    private readonly ILogger<OpenGlViewport> _logger;
    private GL? _gl;
    private CubeRenderer? _cubeRenderer;
    private readonly ViewportType _viewportType;
    private float _rotationAngle;
    private bool _isInitialized;

    public enum ViewportType
    {
        Front,
        Top,
        Left,
        Perspective
    }

    public OpenGlViewport(ILogger<OpenGlViewport> logger, ViewportType viewportType)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _viewportType = viewportType;

        // Ensure the control fills its container
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
    }

    public void UpdateRotation(float angle)
    {
        _rotationAngle = angle;
        if (_isInitialized)
        {
            RequestNextFrameRendering();
        }
    }

    protected override void OnOpenGlInit(GlInterface gl)
    {
        try
        {
            _logger.LogInformation("Initializing OpenGL for {ViewportType} viewport", _viewportType);

            // Create Silk.NET OpenGL context
            _gl = GL.GetApi(gl.GetProcAddress);

            // Set clear color based on viewport type for visual differentiation
            var clearColor = _viewportType switch
            {
                ViewportType.Front => (0.1f, 0.3f, 0.7f, 1.0f),      // Blue
                ViewportType.Top => (0.0f, 0.5f, 0.3f, 1.0f),        // Green-blue
                ViewportType.Left => (0.5f, 0.2f, 0.7f, 1.0f),       // Purple
                ViewportType.Perspective => (0.7f, 0.4f, 0.1f, 1.0f), // Orange
                _ => (0.2f, 0.2f, 0.2f, 1.0f)
            };

            _gl.ClearColor(clearColor.Item1, clearColor.Item2, clearColor.Item3, clearColor.Item4);

            // Enable depth testing
            _gl.Enable(EnableCap.DepthTest);
            _gl.DepthFunc(DepthFunction.Less);

            // Enable face culling
            _gl.Enable(EnableCap.CullFace);
            _gl.CullFace(TriangleFace.Back);
            _gl.FrontFace(FrontFaceDirection.Ccw);

            // Initialize cube renderer
            _cubeRenderer = new CubeRenderer(_logger);
            _cubeRenderer.Initialize(_gl);

            _isInitialized = true;
            _logger.LogInformation("OpenGL initialized successfully for {ViewportType} viewport", _viewportType);

            // Request first frame
            _logger.LogInformation("Requesting first frame for {ViewportType}", _viewportType);
            RequestNextFrameRendering();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize OpenGL for {ViewportType} viewport", _viewportType);
            throw;
        }
    }

    protected override void OnOpenGlDeinit(GlInterface gl)
    {
        try
        {
            _isInitialized = false;
            _cubeRenderer?.Dispose();
            _cubeRenderer = null;
            _gl = null;

            _logger.LogInformation("OpenGL cleanup completed for {ViewportType} viewport", _viewportType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during OpenGL cleanup for {ViewportType} viewport", _viewportType);
        }
    }

    protected override void OnOpenGlRender(GlInterface gl, int fb)
    {
        _logger.LogDebug("OnOpenGlRender called for {ViewportType}", _viewportType);

        if (_gl == null || _cubeRenderer == null || !_isInitialized)
        {
            _logger.LogWarning("Skipping render for {ViewportType}: not initialized (gl={GLNull}, renderer={RendererNull}, init={IsInit})",
                _viewportType, _gl == null, _cubeRenderer == null, _isInitialized);
            return;
        }

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            _logger.LogWarning("Skipping render for {ViewportType}: invalid bounds {Width}x{Height}", _viewportType, bounds.Width, bounds.Height);
            return;
        }

        try
        {
            _logger.LogDebug("Rendering {ViewportType} viewport: {Width}x{Height}", _viewportType, bounds.Width, bounds.Height);

            // Set viewport
            _gl.Viewport(0, 0, (uint)bounds.Width, (uint)bounds.Height);

            // Clear buffers
            _gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            // Calculate matrices
            var aspectRatio = (float)bounds.Width / (float)bounds.Height;
            var projectionMatrix = GetProjectionMatrix(aspectRatio);
            var viewMatrix = GetViewMatrix();
            var modelMatrix = GetModelMatrix();

            var mvpMatrix = modelMatrix * viewMatrix * projectionMatrix;

            // Render the cube
            _cubeRenderer.Render(mvpMatrix);

            // Check for errors
            var error = _gl.GetError();
            if (error != GLEnum.NoError)
            {
                _logger.LogError("OpenGL error in {ViewportType}: {Error}", _viewportType, error);
            }
            else
            {
                _logger.LogDebug("Successfully rendered {ViewportType} viewport", _viewportType);
            }

            // Request next frame - try a simpler approach
            RequestNextFrameRendering();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during rendering for {ViewportType} viewport", _viewportType);
        }
    }

    private Matrix4x4 GetProjectionMatrix(float aspectRatio)
    {
        return _viewportType switch
        {
            ViewportType.Front or ViewportType.Top or ViewportType.Left =>
                // Orthographic projection for orthographic views
                Matrix4x4.CreateOrthographic(4.0f * aspectRatio, 4.0f, 0.1f, 10.0f),

            ViewportType.Perspective =>
                // Perspective projection for 3D view
                Matrix4x4.CreatePerspectiveFieldOfView(
                    MathF.PI / 4.0f,  // 45 degree FOV
                    aspectRatio,
                    0.1f,
                    100.0f
                ),

            _ => Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4.0f, aspectRatio, 0.1f, 100.0f)
        };
    }

    private Matrix4x4 GetViewMatrix()
    {
        return _viewportType switch
        {
            ViewportType.Front => Matrix4x4.CreateLookAt(
                new Vector3(0, 0, 5),    // Camera position
                new Vector3(0, 0, 0),    // Look at origin
                new Vector3(0, 1, 0)     // Up vector
            ),

            ViewportType.Top => Matrix4x4.CreateLookAt(
                new Vector3(0, 5, 0),    // Camera above
                new Vector3(0, 0, 0),    // Look at origin
                new Vector3(0, 0, -1)    // Up vector (towards -Z)
            ),

            ViewportType.Left => Matrix4x4.CreateLookAt(
                new Vector3(-5, 0, 0),   // Camera to the left
                new Vector3(0, 0, 0),    // Look at origin
                new Vector3(0, 1, 0)     // Up vector
            ),

            ViewportType.Perspective => Matrix4x4.CreateLookAt(
                new Vector3(4, 4, 4),    // Camera at angle
                new Vector3(0, 0, 0),    // Look at origin
                new Vector3(0, 1, 0)     // Up vector
            ),

            _ => Matrix4x4.CreateLookAt(new Vector3(0, 0, 5), Vector3.Zero, Vector3.UnitY)
        };
    }

    private Matrix4x4 GetModelMatrix()
    {
        var rotationRadians = _rotationAngle * MathF.PI / 180.0f;

        return _viewportType switch
        {
            ViewportType.Front =>
                // Simple Y-axis rotation for front view
                Matrix4x4.CreateRotationY(rotationRadians),

            ViewportType.Top =>
                // Y-axis rotation visible from top
                Matrix4x4.CreateRotationY(rotationRadians),

            ViewportType.Left =>
                // Multiple axis rotation for better visibility
                Matrix4x4.CreateRotationY(rotationRadians) *
                Matrix4x4.CreateRotationZ(rotationRadians * 0.5f),

            ViewportType.Perspective =>
                // Complex rotation for interesting perspective
                Matrix4x4.CreateRotationY(rotationRadians) *
                Matrix4x4.CreateRotationX(rotationRadians * 0.3f) *
                Matrix4x4.CreateRotationZ(rotationRadians * 0.1f),

            _ => Matrix4x4.CreateRotationY(rotationRadians)
        };
    }

    public void Dispose()
    {
        // Disposal is handled by the base class
    }
}
