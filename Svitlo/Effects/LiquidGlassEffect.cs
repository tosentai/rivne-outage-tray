using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Point = System.Windows.Point;

namespace Svitlo;

internal sealed class LiquidGlassEffect : ShaderEffect
{
    private static readonly PixelShader Shader = new()
    {
        UriSource = new Uri("pack://application:,,,/start;component/Effects/LiquidGlass.ps")
    };
    public static readonly DependencyProperty InputProperty =
        RegisterPixelShaderSamplerProperty("Input", typeof(LiquidGlassEffect), 0, SamplingMode.Bilinear);
    public static readonly DependencyProperty LightProperty = DependencyProperty.Register(
        nameof(Light), typeof(Point), typeof(LiquidGlassEffect),
        new UIPropertyMetadata(new Point(0.18, 0.05), PixelShaderConstantCallback(0)));
    public static readonly DependencyProperty DarkProperty = DependencyProperty.Register(
        nameof(Dark), typeof(double), typeof(LiquidGlassEffect), new UIPropertyMetadata(0d, PixelShaderConstantCallback(1)));
    public static readonly DependencyProperty AspectProperty = DependencyProperty.Register(
        nameof(Aspect), typeof(double), typeof(LiquidGlassEffect), new UIPropertyMetadata(1d, PixelShaderConstantCallback(2)));

    public Point Light { get => (Point)GetValue(LightProperty); set => SetValue(LightProperty, value); }
    public double Dark { get => (double)GetValue(DarkProperty); set => SetValue(DarkProperty, value); }
    public double Aspect { get => (double)GetValue(AspectProperty); set => SetValue(AspectProperty, value); }

    public LiquidGlassEffect()
    {
        PixelShader = Shader;
        UpdateShaderValue(InputProperty);
        UpdateShaderValue(LightProperty);
        UpdateShaderValue(DarkProperty);
        UpdateShaderValue(AspectProperty);
    }
}
