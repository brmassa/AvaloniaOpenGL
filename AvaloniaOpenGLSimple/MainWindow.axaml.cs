using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.Logging;

namespace AvaloniaOpenGLSimple;

public partial class MainWindow : Window
{
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<MainWindow> _logger;
    private OpenGlViewport? _viewport;
    private float _rotationAngle;
    private readonly DispatcherTimer _timer;

    public MainWindow()
    {
        _loggerFactory = LoggerFactory.Create(builder => builder.AddConsole().SetMinimumLevel(LogLevel.Information));
        _logger = _loggerFactory.CreateLogger<MainWindow>();

        InitializeComponent();

        _viewport = new OpenGlViewport(_loggerFactory.CreateLogger<OpenGlViewport>());

        var border = this.FindControl<Border>("ViewportBorder");
        if (border != null && _viewport != null)
        {
            border.Child = _viewport;
        }

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (s, e) =>
        {
            _rotationAngle += 1.0f;
            if (_rotationAngle >= 360.0f) _rotationAngle -= 360.0f;
            _viewport?.UpdateRotation(_rotationAngle);
        };

        _timer.Start();
    }

    // Minimal InitializeComponent to load XAML
    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
