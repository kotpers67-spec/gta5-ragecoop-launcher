using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Windows.UI;

namespace GTA5RageCoopLauncher.Services;

/// <summary>
/// Hardware-accelerated 60fps dynamic neon background visual engine.
/// Hosts 4 Lissajous floating radial gradient orbs (Magenta, Cyan, Purple, Gold)
/// and 30 glowing neon micro-particles on the Microsoft.UI.Composition thread.
/// </summary>
public sealed class NeonPulseVisualManager : IDisposable
{
    private readonly Canvas _canvas;
    private readonly Compositor _compositor;
    private readonly ContainerVisual _rootVisual;
    private readonly ContainerVisual _orbsContainer;
    private readonly ContainerVisual _particlesContainer;

    private readonly List<SpriteVisual> _orbVisuals = new();
    private readonly List<SpriteVisual> _particleVisuals = new();
    private readonly List<Vector2> _particleBasePositions = new();

    private bool _isRunning;
    private double _width = 1280;
    private double _height = 800;

    // GTA Los Santos Neon Palette
    private static readonly Color MagentaNeon = Color.FromArgb(255, 0xE0, 0x24, 0x7C);
    private static readonly Color CyanNeon = Color.FromArgb(255, 0x00, 0xE5, 0xFF);
    private static readonly Color PurpleNeon = Color.FromArgb(255, 0x8A, 0x2B, 0xE2);
    private static readonly Color GoldNeon = Color.FromArgb(255, 0xFF, 0x99, 0x00);

    public bool IsRunning => _isRunning;

    public NeonPulseVisualManager(Canvas canvas)
    {
        _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));

        var elementVisual = ElementCompositionPreview.GetElementVisual(_canvas);
        _compositor = elementVisual.Compositor;

        _rootVisual = _compositor.CreateContainerVisual();
        _orbsContainer = _compositor.CreateContainerVisual();
        _particlesContainer = _compositor.CreateContainerVisual();

        _rootVisual.Children.InsertAtBottom(_orbsContainer);
        _rootVisual.Children.InsertAtTop(_particlesContainer);

        ElementCompositionPreview.SetElementChildVisual(_canvas, _rootVisual);

        InitializeOrbs();
        InitializeParticles();

        _rootVisual.IsVisible = false;
    }

    private void InitializeOrbs()
    {
        var orbDefs = new[]
        {
            new { Color = MagentaNeon, Size = 460f, A = 1, B = 2, Delta = MathF.PI / 2f, Duration = 20f },
            new { Color = CyanNeon,    Size = 520f, A = 3, B = 2, Delta = 0f,            Duration = 26f },
            new { Color = PurpleNeon,  Size = 580f, A = 2, B = 3, Delta = MathF.PI / 4f, Duration = 24f },
            new { Color = GoldNeon,    Size = 420f, A = 1, B = 3, Delta = MathF.PI / 3f, Duration = 28f }
        };

        foreach (var def in orbDefs)
        {
            var orbVisual = _compositor.CreateSpriteVisual();
            orbVisual.Size = new Vector2(def.Size, def.Size);

            // Create radial gradient brush for glowing neon orb falloff
            var brush = _compositor.CreateRadialGradientBrush();
            brush.EllipseCenter = new Vector2(0.5f, 0.5f);
            brush.EllipseRadius = new Vector2(0.5f, 0.5f);
            brush.MappingMode = CompositionMappingMode.Relative;

            // Center glow with soft alpha falloff towards transparent edge
            var centerColor = Color.FromArgb(100, def.Color.R, def.Color.G, def.Color.B);
            var midColor = Color.FromArgb(40, def.Color.R, def.Color.G, def.Color.B);
            var edgeColor = Color.FromArgb(0, def.Color.R, def.Color.G, def.Color.B);

            brush.ColorStops.Add(_compositor.CreateColorGradientStop(0.0f, centerColor));
            brush.ColorStops.Add(_compositor.CreateColorGradientStop(0.5f, midColor));
            brush.ColorStops.Add(_compositor.CreateColorGradientStop(1.0f, edgeColor));

            orbVisual.Brush = brush;
            _orbsContainer.Children.InsertAtTop(orbVisual);
            _orbVisuals.Add(orbVisual);
        }
    }

    private void InitializeParticles()
    {
        var rng = new Random(42); // Deterministic seed for pleasing distribution
        var palette = new[] { MagentaNeon, CyanNeon, PurpleNeon, GoldNeon, Color.FromArgb(255, 0xE6, 0xFA, 0xFF) };

        for (int i = 0; i < 30; i++)
        {
            var particleVisual = _compositor.CreateSpriteVisual();
            float size = (float)(rng.NextDouble() * 3.5 + 2.0); // 2.0px to 5.5px
            particleVisual.Size = new Vector2(size, size);

            var color = palette[i % palette.Length];
            var brush = _compositor.CreateColorBrush(Color.FromArgb(200, color.R, color.G, color.B));
            particleVisual.Brush = brush;

            float nx = (float)rng.NextDouble();
            float ny = (float)rng.NextDouble();
            _particleBasePositions.Add(new Vector2(nx, ny));

            _particlesContainer.Children.InsertAtTop(particleVisual);
            _particleVisuals.Add(particleVisual);
        }
    }

    public void Start()
    {
        if (_isRunning) return;
        _isRunning = true;
        _rootVisual.IsVisible = true;

        SetupOrbsAnimations();
        SetupParticlesAnimations();
    }

    public void Stop()
    {
        if (!_isRunning) return;
        _isRunning = false;
        _rootVisual.IsVisible = false;

        foreach (var visual in _orbVisuals)
        {
            visual.StopAnimation("Offset");
        }

        foreach (var visual in _particleVisuals)
        {
            visual.StopAnimation("Offset");
            visual.StopAnimation("Opacity");
        }
    }

    public void Resize(double width, double height)
    {
        if (width <= 0 || height <= 0) return;

        _width = width;
        _height = height;

        _rootVisual.Size = new Vector2((float)_width, (float)_height);
        _orbsContainer.Size = new Vector2((float)_width, (float)_height);
        _particlesContainer.Size = new Vector2((float)_width, (float)_height);

        if (_isRunning)
        {
            SetupOrbsAnimations();
            SetupParticlesAnimations();
        }
    }

    private void SetupOrbsAnimations()
    {
        var orbConfigs = new[]
        {
            new { A = 1, B = 2, Delta = MathF.PI / 2f, Duration = 20f, AmpX = 0.35f, AmpY = 0.30f },
            new { A = 3, B = 2, Delta = 0f,            Duration = 26f, AmpX = 0.40f, AmpY = 0.35f },
            new { A = 2, B = 3, Delta = MathF.PI / 4f, Duration = 24f, AmpX = 0.38f, AmpY = 0.32f },
            new { A = 1, B = 3, Delta = MathF.PI / 3f, Duration = 28f, AmpX = 0.32f, AmpY = 0.38f }
        };

        float cx = (float)(_width * 0.5);
        float cy = (float)(_height * 0.5);
        var cubicEasing = _compositor.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0.0f), new Vector2(0.58f, 1.0f));

        for (int i = 0; i < _orbVisuals.Count && i < orbConfigs.Length; i++)
        {
            var visual = _orbVisuals[i];
            var cfg = orbConfigs[i];
            float orbSize = visual.Size.X;

            float ampX = (float)(_width * cfg.AmpX);
            float ampY = (float)(_height * cfg.AmpY);

            var anim = _compositor.CreateVector3KeyFrameAnimation();
            anim.Duration = TimeSpan.FromSeconds(cfg.Duration);
            anim.IterationBehavior = AnimationIterationBehavior.Forever;

            const int steps = 24;
            for (int s = 0; s <= steps; s++)
            {
                float progress = (float)s / steps;
                float t = progress * 2.0f * MathF.PI;

                float x = cx + ampX * MathF.Sin(cfg.A * t + cfg.Delta) - orbSize * 0.5f;
                float y = cy + ampY * MathF.Sin(cfg.B * t) - orbSize * 0.5f;

                anim.InsertKeyFrame(progress, new Vector3(x, y, 0f), cubicEasing);
            }

            visual.StartAnimation("Offset", anim);
        }
    }

    private void SetupParticlesAnimations()
    {
        var cubicEasing = _compositor.CreateCubicBezierEasingFunction(new Vector2(0.25f, 0.1f), new Vector2(0.25f, 1.0f));

        for (int i = 0; i < _particleVisuals.Count; i++)
        {
            var visual = _particleVisuals[i];
            var normPos = _particleBasePositions[i];

            float startX = (float)(normPos.X * _width);
            float startY = (float)(normPos.Y * _height);

            float driftX = ((i % 5) - 2) * 25f;
            float driftY = 40f + (i % 7) * 12f;

            float duration = 7.0f + (i % 8) * 1.5f;

            var offsetAnim = _compositor.CreateVector3KeyFrameAnimation();
            offsetAnim.Duration = TimeSpan.FromSeconds(duration);
            offsetAnim.IterationBehavior = AnimationIterationBehavior.Forever;

            offsetAnim.InsertKeyFrame(0.0f, new Vector3(startX, startY, 0f));
            offsetAnim.InsertKeyFrame(0.5f, new Vector3(startX + driftX, startY - driftY, 0f), cubicEasing);
            offsetAnim.InsertKeyFrame(1.0f, new Vector3(startX, startY, 0f), cubicEasing);

            visual.StartAnimation("Offset", offsetAnim);

            var opacityAnim = _compositor.CreateScalarKeyFrameAnimation();
            opacityAnim.Duration = TimeSpan.FromSeconds(3.0 + (i % 6) * 0.9);
            opacityAnim.IterationBehavior = AnimationIterationBehavior.Forever;

            float minOp = 0.15f + (i % 3) * 0.05f;
            float maxOp = 0.65f + (i % 4) * 0.08f;

            opacityAnim.InsertKeyFrame(0.0f, minOp);
            opacityAnim.InsertKeyFrame(0.5f, maxOp);
            opacityAnim.InsertKeyFrame(1.0f, minOp);

            visual.StartAnimation("Opacity", opacityAnim);
        }
    }

    public void Dispose()
    {
        Stop();
        _orbsContainer.Children.RemoveAll();
        _particlesContainer.Children.RemoveAll();
        _rootVisual.Children.RemoveAll();
        _orbVisuals.Clear();
        _particleVisuals.Clear();
    }
}
