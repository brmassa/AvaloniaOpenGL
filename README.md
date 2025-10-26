# AvaloniaOpenGL

Minimal demos showing how to host OpenGL rendering inside Avalonia UI controls.

## Projects

- `AvaloniaOpenGLSimple` — simplified single-view rotating cube
- `AvaloniaOpenGL4Views` — multi-viewport demo (Front/Top/Left/Perspective) with UI controls.

## Quick start

1. Build the solution:

    ```powershell
    dotnet build AvaloniaOpenGL.sln -c Debug
    ```

2. Run a demo (example):

    ```powershell
    dotnet run --project AvaloniaOpenGL4Views/AvaloniaOpenGL4Views.csproj -c Debug
    ```

## Notes

- Projects target .NET 9 and use Avalonia 11 and Silk.NET.OpenGL.
- Ensure GPU drivers are installed; shader compilation failures typically indicate driver/GL limitations.
