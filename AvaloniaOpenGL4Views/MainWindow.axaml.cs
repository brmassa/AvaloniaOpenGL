using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Microsoft.Extensions.Logging;

namespace AvaloniaOpenGL;

public partial class MainWindow : Window
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<MainWindow> _logger;

    // OpenGL viewports
    private OpenGlViewport? _frontViewport;
    private OpenGlViewport? _topViewport;
    private OpenGlViewport? _leftViewport;
    private OpenGlViewport? _perspectiveViewport;

    // Animation state
    private float _rotationAngle;
    private float _rotationSpeed = 45.0f; // degrees per second
    private DateTime _lastFrameTime;
    private int _frameCount;
    private DateTime _fpsStartTime;
    private readonly DispatcherTimer? _renderTimer;

    public float RotationAngle => _rotationAngle;

    public MainWindow() : this(CreateDefaultLoggerFactory())
    {
    }

    public MainWindow(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory ?? throw new ArgumentNullException(nameof(loggerFactory));
        _logger = _loggerFactory.CreateLogger<MainWindow>();

        _logger.LogInformation("MainWindow constructor started");

        InitializeComponent();
        _logger.LogInformation("InitializeComponent completed");

        InitializeViewports();
        _logger.LogInformation("InitializeViewports completed");

        _lastFrameTime = DateTime.Now;
        _fpsStartTime = DateTime.Now;

        // Start render timer
        _renderTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16) // ~60 FPS
        };
        _renderTimer.Tick += OnRenderTick;
        _renderTimer.Start();
        _logger.LogInformation("Render timer started");

        // Subscribe to window size changes
        SizeChanged += OnWindowSizeChanged;

        // Setup rotation speed control
        SetupRotationSpeedControl();

        _logger.LogInformation("MainWindow constructor completed");
    }

    private static ILoggerFactory CreateDefaultLoggerFactory()
    {
        return LoggerFactory.Create(builder =>
            builder.AddConsole().SetMinimumLevel(LogLevel.Information));
    }

    private void InitializeViewports()
    {
        try
        {
            _logger.LogInformation("Initializing OpenGL multi-viewport rendering");

            // Create OpenGL viewport controls
            _frontViewport = new OpenGlViewport(
                _loggerFactory.CreateLogger<OpenGlViewport>(),
                OpenGlViewport.ViewportType.Front);

            _topViewport = new OpenGlViewport(
                _loggerFactory.CreateLogger<OpenGlViewport>(),
                OpenGlViewport.ViewportType.Top);

            _leftViewport = new OpenGlViewport(
                _loggerFactory.CreateLogger<OpenGlViewport>(),
                OpenGlViewport.ViewportType.Left);

            _perspectiveViewport = new OpenGlViewport(
                _loggerFactory.CreateLogger<OpenGlViewport>(),
                OpenGlViewport.ViewportType.Perspective);

            // Set up viewports in the UI
            SetupViewportContainers();

            _logger.LogInformation("OpenGL multi-viewport rendering initialized successfully");
            UpdateStatus("OpenGL multi-viewport initialized - 4 views active");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize OpenGL viewports: {Message}", ex.Message);
            UpdateStatus($"Error: {ex.Message}");
        }
    }

    private void SetupViewportContainers()
    {
        // Find viewport containers from XAML
        var frontContainer = this.FindControl<Border>("FrontViewport");
        var topContainer = this.FindControl<Border>("TopViewport");
        var leftContainer = this.FindControl<Border>("LeftViewport");
        var perspectiveContainer = this.FindControl<Border>("PerspectiveViewport");

        if (frontContainer != null && _frontViewport != null)
            frontContainer.Child = _frontViewport;

        if (topContainer != null && _topViewport != null)
            topContainer.Child = _topViewport;

        if (leftContainer != null && _leftViewport != null)
            leftContainer.Child = _leftViewport;

        if (perspectiveContainer != null && _perspectiveViewport != null)
            perspectiveContainer.Child = _perspectiveViewport;
    }

    private void OnWindowSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        UpdateViewportSize();
    }

    private void UpdateViewportSize()
    {
        var frontContainer = this.FindControl<Border>("FrontViewport");
        if (frontContainer != null)
        {
            var size = frontContainer.Bounds;
            UpdateViewportSizeDisplay($"{(int)size.Width}x{(int)size.Height}");
        }
    }

    private void OnRenderTick(object? sender, EventArgs e)
    {
        try
        {
            var now = DateTime.Now;
            var deltaTime = (now - _lastFrameTime).TotalSeconds;
            _lastFrameTime = now;

            // Update rotation
            _rotationAngle += (float)(deltaTime * _rotationSpeed); // configurable degrees per second
            if (_rotationAngle >= 360.0f)
                _rotationAngle -= 360.0f;

            // Update displays
            UpdateRotationDisplay(_rotationAngle);

            // Update FPS counter
            _frameCount++;
            var elapsed = now - _fpsStartTime;
            if (elapsed.TotalSeconds >= 1.0)
            {
                var fps = _frameCount / elapsed.TotalSeconds;
                UpdateFps((int)fps);
                _frameCount = 0;
                _fpsStartTime = now;
                _logger.LogDebug("FPS: {FPS}, Rotation: {Rotation:F1}°", fps, _rotationAngle);
            }

            // Update all OpenGL viewports with current rotation
            _frontViewport?.UpdateRotation(_rotationAngle);
            _topViewport?.UpdateRotation(_rotationAngle);
            _leftViewport?.UpdateRotation(_rotationAngle);
            _perspectiveViewport?.UpdateRotation(_rotationAngle);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in render tick: {Message}", ex.Message);
        }
    }

    private void UpdateStatus(string message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var statusText = this.FindControl<TextBlock>("StatusText");
            if (statusText != null)
            {
                statusText.Text = message;
            }
        });
    }

    private void UpdateFps(int fps)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var fpsCounter = this.FindControl<TextBlock>("FpsCounter");
            if (fpsCounter != null)
            {
                fpsCounter.Text = $"FPS: {fps}";
            }
        });
    }

    private void UpdateRotationDisplay(float angle)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var rotationDisplay = this.FindControl<TextBlock>("RotationDisplay");
            if (rotationDisplay != null)
            {
                rotationDisplay.Text = $"Rotation: {angle:F1}°";
            }
        });
    }

    private void UpdateViewportSizeDisplay(string size)
    {
        Dispatcher.UIThread.Post(() =>
        {
            var viewportDisplay = this.FindControl<TextBlock>("ViewportSizeDisplay");
            if (viewportDisplay != null)
            {
                viewportDisplay.Text = $"Viewport: {size}";
            }
        });
    }

    private void SetupRotationSpeedControl()
    {
        var slider = this.FindControl<Slider>("RotationSpeedSlider");
        var speedText = this.FindControl<TextBlock>("SpeedValueText");

        if (slider != null)
        {
            // Set initial value
            slider.Value = _rotationSpeed;

            // Handle value changes
            slider.PropertyChanged += (sender, e) =>
            {
                if (e.Property == RangeBase.ValueProperty)
                {
                    _rotationSpeed = (float)slider.Value;

                    // Update speed display
                    if (speedText != null)
                    {
                        speedText.Text = $"{_rotationSpeed:F0}°/s";
                    }

                    _logger.LogDebug("Rotation speed changed to {Speed}°/s", _rotationSpeed);
                }
            };
        }

        // Initialize speed display
        if (speedText != null)
        {
            speedText.Text = $"{_rotationSpeed:F0}°/s";
        }
    }

    protected override void OnOpened(EventArgs e)
    {
        _logger.LogInformation("Window opened successfully");
        base.OnOpened(e);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        _logger.LogInformation("Window is closing");
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        try
        {
            _logger.LogInformation("Window closing - cleaning up resources");
            _renderTimer?.Stop();

            // Dispose OpenGL viewports
            _frontViewport?.Dispose();
            _topViewport?.Dispose();
            _leftViewport?.Dispose();
            _perspectiveViewport?.Dispose();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during cleanup: {Message}", ex.Message);
        }
        finally
        {
            base.OnClosed(e);
        }
    }
}
