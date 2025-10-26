using System.Numerics;
using Microsoft.Extensions.Logging;
using Silk.NET.OpenGL;

namespace AvaloniaOpenGL;

/// <summary>
/// OpenGL cube renderer that handles vertex buffers, shaders, and rendering
/// </summary>
public class CubeRenderer(ILogger logger) : IDisposable
{
    private readonly ILogger _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    private GL? _gl;
    private uint _vao;
    private uint _vbo;
    private uint _ebo;
    private uint _shaderProgram;
    private bool _initialized;
    private bool _disposed;

    // Simple cube vertices with positions and colors
    private readonly float[] _vertices =
    [
        // Front face (red)
        -0.5f, -0.5f,  0.5f,  1.0f, 0.0f, 0.0f,  // Bottom Left
         0.5f, -0.5f,  0.5f,  1.0f, 0.0f, 0.0f,  // Bottom Right
         0.5f,  0.5f,  0.5f,  1.0f, 0.0f, 0.0f,  // Top Right
        -0.5f,  0.5f,  0.5f,  1.0f, 0.0f, 0.0f,  // Top Left

        // Back face (green)
        -0.5f, -0.5f, -0.5f,  0.0f, 1.0f, 0.0f,
         0.5f, -0.5f, -0.5f,  0.0f, 1.0f, 0.0f,
         0.5f,  0.5f, -0.5f,  0.0f, 1.0f, 0.0f,
        -0.5f,  0.5f, -0.5f,  0.0f, 1.0f, 0.0f,

        // Left face (blue)
        -0.5f,  0.5f,  0.5f,  0.0f, 0.0f, 1.0f,
        -0.5f,  0.5f, -0.5f,  0.0f, 0.0f, 1.0f,
        -0.5f, -0.5f, -0.5f,  0.0f, 0.0f, 1.0f,
        -0.5f, -0.5f,  0.5f,  0.0f, 0.0f, 1.0f,

        // Right face (yellow)
         0.5f,  0.5f,  0.5f,  1.0f, 1.0f, 0.0f,
         0.5f,  0.5f, -0.5f,  1.0f, 1.0f, 0.0f,
         0.5f, -0.5f, -0.5f,  1.0f, 1.0f, 0.0f,
         0.5f, -0.5f,  0.5f,  1.0f, 1.0f, 0.0f,

        // Bottom face (magenta)
        -0.5f, -0.5f, -0.5f,  1.0f, 0.0f, 1.0f,
         0.5f, -0.5f, -0.5f,  1.0f, 0.0f, 1.0f,
         0.5f, -0.5f,  0.5f,  1.0f, 0.0f, 1.0f,
        -0.5f, -0.5f,  0.5f,  1.0f, 0.0f, 1.0f,

        // Top face (cyan)
        -0.5f,  0.5f, -0.5f,  0.0f, 1.0f, 1.0f,
         0.5f,  0.5f, -0.5f,  0.0f, 1.0f, 1.0f,
         0.5f,  0.5f,  0.5f,  0.0f, 1.0f, 1.0f,
        -0.5f,  0.5f,  0.5f,  0.0f, 1.0f, 1.0f
    ];

    // Cube indices with corrected winding order
    private readonly uint[] _indices =
    [
        // Front face (red)
        0, 1, 2,   2, 3, 0,

        // Back face (green)
        5, 4, 7,   7, 6, 5,

        // Left face (blue)
        8, 9, 10,  10, 11, 8,

        // Right face (yellow)
        13, 12, 15, 15, 14, 13,

        // Bottom face (magenta)
        16, 17, 18, 18, 19, 16,

        // Top face (cyan)
        21, 20, 23, 23, 22, 21
    ];

    public void Initialize(GL gl)
    {
        if (_initialized)
            return;

        _gl = gl ?? throw new ArgumentNullException(nameof(gl));

        try
        {
            _logger.LogInformation("Initializing cube renderer...");

            // Check OpenGL version
            var version = _gl.GetStringS(StringName.Version);
            var renderer = _gl.GetStringS(StringName.Renderer);
            _logger.LogInformation("OpenGL Version: {Version}, Renderer: {Renderer}", version, renderer);

            SetupBuffers();
            SetupShaders();

            _initialized = true;
            _logger.LogInformation("Cube renderer initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize cube renderer: {Message}", ex.Message);
            throw;
        }
    }

    public void Render(Matrix4x4 mvpMatrix)
    {
        if (!_initialized || _disposed || _gl == null)
            return;

        try
        {
            // Use the shader program
            _gl.UseProgram(_shaderProgram);

            // Set the MVP matrix uniform
            SetMatrix4(_gl, _shaderProgram, "u_mvp", mvpMatrix);

            // Bind vertex array and draw
            _gl.BindVertexArray(_vao);

            unsafe
            {
                _gl.DrawElements(PrimitiveType.Triangles, (uint)_indices.Length, DrawElementsType.UnsignedInt, (void*)0);
            }

            // Cleanup
            _gl.BindVertexArray(0);
            _gl.UseProgram(0);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cube rendering: {Message}", ex.Message);
        }
    }

    private void SetupBuffers()
    {
        _logger.LogDebug("Setting up vertex buffers...");

        // Generate and bind VAO
        _vao = _gl!.GenVertexArray();
        _gl.BindVertexArray(_vao);

        // Generate and setup VBO
        _vbo = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);

        unsafe
        {
            fixed (float* verticesPtr = _vertices)
            {
                _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(_vertices.Length * sizeof(float)),
                    verticesPtr, BufferUsageARB.StaticDraw);
            }
        }

        // Generate and setup EBO
        _ebo = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);

        unsafe
        {
            fixed (uint* indicesPtr = _indices)
            {
                _gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(_indices.Length * sizeof(uint)),
                    indicesPtr, BufferUsageARB.StaticDraw);
            }
        }

        // Setup vertex attributes
        // Position attribute (location = 0)
        _gl.EnableVertexAttribArray(0);
        unsafe
        {
            _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 6 * sizeof(float), (void*)0);
        }

        // Color attribute (location = 1)
        _gl.EnableVertexAttribArray(1);
        unsafe
        {
            _gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 6 * sizeof(float), (void*)(3 * sizeof(float)));
        }

        // Unbind
        _gl.BindVertexArray(0);

        _logger.LogDebug("Vertex buffers setup complete");
    }

    private void SetupShaders()
    {
        _logger.LogDebug("Setting up shaders...");

        // Try to determine the best GLSL version to use
        var glslVersion = GetBestGlslVersion();
        _logger.LogInformation("Using GLSL version: {Version}", glslVersion);

        // Simple vertex shader with dynamic version
        var vertexShaderSource = $@"{glslVersion}

{GetVertexShaderAttributes()}

uniform mat4 u_mvp;

{GetVertexShaderVarying()}

void main()
{{
    v_color = a_color;
    gl_Position = u_mvp * vec4(a_position, 1.0);
}}";

        // Simple fragment shader with dynamic version
        var fragmentShaderSource = $@"{glslVersion}

{GetFragmentShaderVarying()}

void main()
{{
    {GetFragmentShaderOutput()}
}}";

        var vertexShader = CompileShader(ShaderType.VertexShader, vertexShaderSource);
        var fragmentShader = CompileShader(ShaderType.FragmentShader, fragmentShaderSource);

        _shaderProgram = _gl!.CreateProgram();
        _gl.AttachShader(_shaderProgram, vertexShader);
        _gl.AttachShader(_shaderProgram, fragmentShader);

        // Bind attribute locations for GLSL 1.20 compatibility
        _gl.BindAttribLocation(_shaderProgram, 0, "a_position");
        _gl.BindAttribLocation(_shaderProgram, 1, "a_color");

        _gl.LinkProgram(_shaderProgram);

        _gl.GetProgram(_shaderProgram, ProgramPropertyARB.LinkStatus, out var success);
        if (success == 0)
        {
            var infoLog = _gl.GetProgramInfoLog(_shaderProgram);
            _logger.LogError("Shader program link failed: {InfoLog}", infoLog);
            throw new InvalidOperationException($"Failed to link shader program: {infoLog}");
        }

        _gl.DeleteShader(vertexShader);
        _gl.DeleteShader(fragmentShader);

        _logger.LogDebug("Shaders setup complete");
    }

    private string GetBestGlslVersion()
    {
        try
        {
            var version = _gl!.GetStringS(StringName.Version);
            _logger.LogDebug("OpenGL version string: {Version}", version);

            // Check if this is OpenGL ES
            if (version.Contains("OpenGL ES"))
            {
                // Try OpenGL ES GLSL versions
                string[] esVersionsToTry = ["#version 300 es", "#version 100"];

                foreach (var versionDirective in esVersionsToTry)
                {
                    if (TestShaderVersion(versionDirective))
                    {
                        return versionDirective;
                    }
                }
            }
            else
            {
                // Try regular OpenGL GLSL versions
                string[] glVersionsToTry = ["#version 330 core", "#version 150", "#version 120"];

                foreach (var versionDirective in glVersionsToTry)
                {
                    if (TestShaderVersion(versionDirective))
                    {
                        return versionDirective;
                    }
                }
            }

            // Fallback to no version directive
            _logger.LogWarning("No GLSL version worked, using no version directive");
            return "";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error determining GLSL version, using no version directive");
            return "";
        }
    }

    private bool TestShaderVersion(string versionDirective)
    {
        try
        {
            var testShader = $@"{versionDirective}
void main()
{{
    gl_Position = vec4(0.0);
}}";

            var shader = _gl!.CreateShader(ShaderType.VertexShader);
            _gl.ShaderSource(shader, testShader);
            _gl.CompileShader(shader);

            _gl.GetShader(shader, ShaderParameterName.CompileStatus, out var success);
            _gl.DeleteShader(shader);

            _logger.LogDebug("Testing GLSL version '{Version}': {Result}", versionDirective, success != 0 ? "Success" : "Failed");
            return success != 0;
        }
        catch
        {
            return false;
        }
    }

    private string GetVertexShaderAttributes()
    {
        var version = _gl!.GetStringS(StringName.Version);

        if (version.Contains("OpenGL ES") && version.Contains("3.0"))
        {
            // OpenGL ES 3.0+ uses in/out instead of attribute/varying
            return @"in vec3 a_position;
in vec3 a_color;";
        }
        else
        {
            // OpenGL ES 2.0 and regular OpenGL use attribute
            return @"attribute vec3 a_position;
attribute vec3 a_color;";
        }
    }

    private string GetVertexShaderVarying()
    {
        var version = _gl!.GetStringS(StringName.Version);

        if (version.Contains("OpenGL ES") && version.Contains("3.0"))
        {
            return "out vec3 v_color;";
        }
        else
        {
            return "varying vec3 v_color;";
        }
    }

    private string GetFragmentShaderVarying()
    {
        var version = _gl!.GetStringS(StringName.Version);

        if (version.Contains("OpenGL ES") && version.Contains("3.0"))
        {
            return @"precision mediump float;
in vec3 v_color;
out vec4 FragColor;";
        }
        else if (version.Contains("OpenGL ES"))
        {
            return @"precision mediump float;
varying vec3 v_color;";
        }
        else
        {
            return "varying vec3 v_color;";
        }
    }

    private string GetFragmentShaderOutput()
    {
        var version = _gl!.GetStringS(StringName.Version);

        if (version.Contains("OpenGL ES") && version.Contains("3.0"))
        {
            return "FragColor = vec4(v_color, 1.0);";
        }
        else
        {
            return "gl_FragColor = vec4(v_color, 1.0);";
        }
    }

    private uint CompileShader(ShaderType type, string source)
    {
        _logger.LogDebug("Compiling {ShaderType} shader...", type);

        var shader = _gl!.CreateShader(type);
        _gl.ShaderSource(shader, source);
        _gl.CompileShader(shader);

        _gl.GetShader(shader, ShaderParameterName.CompileStatus, out var success);
        if (success == 0)
        {
            var infoLog = _gl.GetShaderInfoLog(shader);
            _logger.LogError("Shader compilation failed for {ShaderType}: {InfoLog}", type, infoLog);
            throw new InvalidOperationException($"Failed to compile {type} shader: {infoLog}");
        }

        _logger.LogDebug("{ShaderType} shader compiled successfully", type);
        return shader;
    }

    private static void SetMatrix4(GL gl, uint program, string name, Matrix4x4 matrix)
    {
        var location = gl.GetUniformLocation(program, name);
        if (location >= 0)
        {
            unsafe
            {
                // System.Numerics matrices are row-major, OpenGL expects column-major
                var transposed = Matrix4x4.Transpose(matrix);
                gl.UniformMatrix4(location, 1, false, (float*)&transposed);
            }
        }
        else
        {
            // Don't log warning for now - uniform might be optimized out
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            if (_gl != null && _initialized)
            {
                _gl.DeleteVertexArray(_vao);
                _gl.DeleteBuffer(_vbo);
                _gl.DeleteBuffer(_ebo);
                _gl.DeleteProgram(_shaderProgram);
            }
            _disposed = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cube renderer disposal");
        }
    }
}
