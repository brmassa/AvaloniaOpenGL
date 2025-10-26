using System.Numerics;
using Silk.NET.OpenGL;

namespace AvaloniaOpenGLSimple;

public class CubeRenderer : IDisposable
{
    private GL? _gl;
    private uint _vao;
    private uint _vbo;
    private uint _ebo;
    private uint _program;
    private bool _initialized;

    private readonly float[] _vertices = new float[]
    {
        // position (3) + color (3)
        -0.5f, -0.5f,  0.5f,  1,0,0,
         0.5f, -0.5f,  0.5f,  1,0,0,
         0.5f,  0.5f,  0.5f,  1,0,0,
        -0.5f,  0.5f,  0.5f,  1,0,0,
        -0.5f, -0.5f, -0.5f,  0,1,0,
         0.5f, -0.5f, -0.5f,  0,1,0,
         0.5f,  0.5f, -0.5f,  0,1,0,
        -0.5f,  0.5f, -0.5f,  0,1,0,
    };

    private readonly uint[] _indices = new uint[]
    {
        0,1,2, 2,3,0,
        4,5,6, 6,7,4,
        3,2,6, 6,7,3,
        0,1,5, 5,4,0,
        1,2,6, 6,5,1,
        0,3,7, 7,4,0
    };

    public void Initialize(GL gl)
    {
        if (_initialized) return;
        _gl = gl ?? throw new ArgumentNullException(nameof(gl));

        try
        {
            var ver = _gl.GetStringS(StringName.Version);
            var rend = _gl.GetStringS(StringName.Renderer);
            Console.WriteLine($"[CubeRenderer] GL Version: {ver}, Renderer: {rend}");
        }
        catch { }

        _vao = _gl.GenVertexArray();
        _gl.BindVertexArray(_vao);

        _vbo = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ArrayBuffer, _vbo);
        unsafe
        {
            fixed (float* ptr = _vertices)
            {
                _gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(_vertices.Length * sizeof(float)), ptr, BufferUsageARB.StaticDraw);
            }
        }

        _ebo = _gl.GenBuffer();
        _gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, _ebo);
        unsafe
        {
            fixed (uint* ptr = _indices)
            {
                _gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(_indices.Length * sizeof(uint)), ptr, BufferUsageARB.StaticDraw);
            }
        }

        _gl.EnableVertexAttribArray(0);
        unsafe { _gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 6 * sizeof(float), (void*)0); }
        _gl.EnableVertexAttribArray(1);
        unsafe { _gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 6 * sizeof(float), (void*)(3 * sizeof(float))); }

        _gl.BindVertexArray(0);

    Console.WriteLine("[CubeRenderer] Buffers setup complete");

        // Determine a GLSL version directive that compiles on this implementation
        var versionDirective = GetBestGlslVersion();
        Console.WriteLine($"[CubeRenderer] Selected GLSL directive: '{versionDirective}'");

        // Choose attribute/varying vs in/out depending on directive heuristics
        bool useInOut = UsesInOutKeywords(versionDirective);

        string attrPos = useInOut ? "in vec3 aPos;" : "attribute vec3 aPos;";
        string attrCol = useInOut ? "in vec3 aCol;" : "attribute vec3 aCol;";
        string varyDecl = useInOut ? "out vec3 vCol;" : "varying vec3 vCol;";
        string fragIn = useInOut ? "in vec3 vCol;" : "varying vec3 vCol;";
        string fragOut = useInOut ? "out vec4 FragColor;" : string.Empty;

        var vs = $@"{versionDirective}

{(useInOut && versionDirective.Contains("300 es") ? "precision mediump float;" : string.Empty)}
{(useInOut ? attrPos : attrPos)}
{(useInOut ? attrCol : attrCol)}
uniform mat4 u_mvp;
{varyDecl}
void main(){{
    vCol = aCol;
    gl_Position = u_mvp * vec4(aPos,1.0);
}}";

        var fs = $@"{versionDirective}

{(versionDirective.Contains("es") ? "precision mediump float;" : string.Empty)}
{fragIn}
{fragOut}
void main(){{
    {(useInOut ? "FragColor = vec4(vCol,1.0);" : "gl_FragColor = vec4(vCol,1.0);")}
}}";

        var vShader = _gl.CreateShader(ShaderType.VertexShader);
        _gl.ShaderSource(vShader, vs);
        _gl.CompileShader(vShader);
        _gl.GetShader(vShader, ShaderParameterName.CompileStatus, out var ok);
        if (ok == 0)
        {
            var log = _gl.GetShaderInfoLog(vShader);
            Console.WriteLine($"[CubeRenderer] Vertex shader compile failed: {log}");
            throw new InvalidOperationException(log);
        }

        var fShader = _gl.CreateShader(ShaderType.FragmentShader);
        _gl.ShaderSource(fShader, fs);
        _gl.CompileShader(fShader);
        _gl.GetShader(fShader, ShaderParameterName.CompileStatus, out ok);
        if (ok == 0)
        {
            var log = _gl.GetShaderInfoLog(fShader);
            Console.WriteLine($"[CubeRenderer] Fragment shader compile failed: {log}");
            throw new InvalidOperationException(log);
        }

        _program = _gl.CreateProgram();
        _gl.AttachShader(_program, vShader);
        _gl.AttachShader(_program, fShader);
        _gl.LinkProgram(_program);
        _gl.GetProgram(_program, ProgramPropertyARB.LinkStatus, out ok);
        if (ok == 0)
        {
            var log = _gl.GetProgramInfoLog(_program);
            Console.WriteLine($"[CubeRenderer] Program link failed: {log}");
            throw new InvalidOperationException(log);
        }

        Console.WriteLine("[CubeRenderer] Shaders compiled and program linked");

        _gl.DeleteShader(vShader);
        _gl.DeleteShader(fShader);

        _initialized = true;
    }

    public void Render(Matrix4x4 mvp)
    {
        if (!_initialized || _gl == null) return;

        _gl.UseProgram(_program);
        var loc = _gl.GetUniformLocation(_program, "u_mvp");
        unsafe
        {
            var t = Matrix4x4.Transpose(mvp);
            _gl.UniformMatrix4(loc, 1, false, (float*)&t);
        }

        _gl.BindVertexArray(_vao);
        unsafe { _gl.DrawElements(PrimitiveType.Triangles, (uint)_indices.Length, DrawElementsType.UnsignedInt, (void*)0); }
        _gl.BindVertexArray(0);
        _gl.UseProgram(0);
    }

    public void Dispose()
    {
        if (_gl != null && _initialized)
        {
            _gl.DeleteVertexArray(_vao);
            _gl.DeleteBuffer(_vbo);
            _gl.DeleteBuffer(_ebo);
            _gl.DeleteProgram(_program);
        }
    }

    private string GetBestGlslVersion()
    {
        try
        {
            var version = _gl!.GetStringS(StringName.Version) ?? string.Empty;
            // Try common desktop and ES directives
            var candidates = new[] { "#version 330 core", "#version 150", "#version 120", "#version 300 es", "#version 100" };
            foreach (var cand in candidates)
            {
                if (TestShaderVersion(cand))
                    return cand;
            }

            return string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private bool TestShaderVersion(string versionDirective)
    {
        try
        {
            var testSrc = $@"{versionDirective}
void main(){{ gl_Position = vec4(0.0); }}";
            var shader = _gl!.CreateShader(ShaderType.VertexShader);
            _gl.ShaderSource(shader, testSrc);
            _gl.CompileShader(shader);
            _gl.GetShader(shader, ShaderParameterName.CompileStatus, out var ok);
            _gl.DeleteShader(shader);
            return ok != 0;
        }
        catch { return false; }
    }

    private bool UsesInOutKeywords(string versionDirective)
    {
        if (string.IsNullOrEmpty(versionDirective)) return true; // assume modern
        return versionDirective.Contains("330") || versionDirective.Contains("150") || versionDirective.Contains("300");
    }
}
