## AvaloniaOpenGL4Views

Small Avalonia (11.x) desktop demo that renders a colored cube using Silk.NET/OpenGL inside Avalonia OpenGL viewport controls.

Summary
- Multi-viewport demo: Front, Top, Left (orthographic) and Perspective (perspective).
- Uses Avalonia 11.3.8 and Silk.NET.OpenGL for native GL calls.
- Includes a simple cube renderer that compiles shaders at runtime and attempts to pick a suitable GLSL version.

Prerequisites
- .NET 9 SDK (the project targets `net9.0`).
- A GPU or system OpenGL implementation supported by your OS and drivers. On Windows this typically means a system OpenGL driver or using ANGLE depending on platform/driver configuration.
- Up-to-date GPU drivers (black screen or shader compile failures often point to missing/old drivers).

Where to find things
- Project file: `AvaloniaOpenGL4Views/AvaloniaOpenGL4Views.csproj` (targets net9.0; references Avalonia 11.3.8 and Silk.NET.OpenGL 2.22.0).
- App entry point: `Program.cs` -> `App`.
- Main window: `MainWindow.axaml` / `MainWindow.axaml.cs` — creates and wires four `OpenGlViewport` controls and a rotation-speed slider, FPS and status text.
- OpenGL control: `OpenGLViewport.cs` — manages GL init, per-frame rendering and view/projection matrices for each viewport.
- Cube renderer: `CubeRenderer.cs` — creates VAO/VBO/EBO, builds and links shaders at runtime, and draws the cube using a single shader program.
- Shaders: `Shaders/cube.vert` and `Shaders/cube.frag` (also shader source is generated/adapted at runtime inside `CubeRenderer` to support multiple GLSL versions).

Key runtime behavior
- The app starts a Dispatcher timer (~16ms) that updates a shared rotation angle and pushes it to each viewport via `UpdateRotation`.
- Each viewport requests frame rendering through Avalonia's `OpenGlControlBase` lifecycle.
- `CubeRenderer` probes the GL implementation and tries multiple GLSL directives (`#version ...`) to find one that compiles — if none work it falls back to no `#version` directive.
- Logging: Microsoft.Extensions.Logging console logger is used (logger factory created in `MainWindow`). Logs include GL version, renderer string, shader compile/link diagnostics and runtime errors.

Build & run
From the repository root (where `AvaloniaOpenGL.sln` lives) you can build and run with dotnet CLI:

```powershell
dotnet build "c:\Users\brmas\Desktop\massa\dev\AvaloniaOpenGL\AvaloniaOpenGL.sln" -c Debug
dotnet run --project "c:\Users\brmas\Desktop\massa\dev\AvaloniaOpenGL\AvaloniaOpenGL4Views\AvaloniaOpenGL4Views.csproj" -c Debug
```

Notes and troubleshooting
- If you see a black window or no geometry:
  - Check console logs for shader compile/link errors. The runtime logs shader info when compilation/link fails.
  - Verify your system supports the OpenGL version or GLSL profile the code tries to use. Old GPUs or missing drivers often cause failures.
  - On Windows, ensure GPU drivers are installed and updated. If using Intel integrated graphics, confirm driver OpenGL support.

- If shaders fail to compile consistently, try forcing a simpler GLSL version directive in `CubeRenderer.GetBestGlslVersion()` or adapt `GetVertexShaderAttributes`/`GetFragmentShaderVarying` accordingly.

- Performance: the demo requests a new frame each render tick and uses a Dispatcher timer to advance rotation; this is lightweight but not optimized for high throughput — profiling and throttling may be required for production scenarios.

Developer notes
- The project enables unsafe code (for buffer uploads) and uses Silk.NET for raw GL calls while Avalonia provides the OpenGL context via `GlInterface`.
- Matrices: `System.Numerics.Matrix4x4` is used; note the code transposes matrices before sending to GL because System.Numerics is row-major while GLSL expects column-major.
- Disposal: `OnOpenGlDeinit` attempts to dispose renderer resources. Main window stops the timer and disposes viewports on close.

Suggested next steps
- Add runtime option to force a GLSL version to debug shader issues on specific drivers.
- Add unit/integration tests around non-GL logic (e.g., matrix math helpers) and CI build configuration.
- Provide a small fallback shader path or precompiled shader variants for environments with limited GLSL support.

License & contact
- This repository does not include an explicit license file. If you plan to reuse code, add an appropriate license.

If you'd like, I can run a build now and add the build result or adapt the README with build-specific notes.  
## Build verification

I ran a local build (on Windows) from the solution root using the .NET SDK available in this environment. The solution built successfully and `AvaloniaOpenGL4Views` produced the assembly at `AvaloniaOpenGL4Views/bin/Debug/net9.0/AvaloniaOpenGL4Views.dll`.

Note: the `dotnet` output recommended checking `dotnet workload list` — if you plan to publish self-contained workloads for specific platforms you may want to ensure required workloads are installed, but a standard `dotnet build` succeeded here.
