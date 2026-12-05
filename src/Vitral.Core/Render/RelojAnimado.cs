using SkiaSharp;
using Vitral.Core.Temas;

namespace Vitral.Core.Render;

public static class RelojAnimado
{
    public static void Dibujar(SKCanvas lienzo, SKRect area, EstiloFondoReloj estilo, SKColor fondo, SKColor acento, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(lienzo);
        var cx = area.MidX;
        var cy = area.MidY;
        var r = Math.Min(area.Width, area.Height) * 0.44f;
        if (r < 12)
        {
            return;
        }

        var seg = ahora.Second + (ahora.Millisecond / 1000f);
        var min = ahora.Minute + (seg / 60f);
        var hor = (ahora.Hour % 12) + (min / 60f);

        switch (estilo)
        {
            case EstiloFondoReloj.Orbital:
                DibujarOrbital(lienzo, cx, cy, r, fondo, acento, hor, min, seg);
                break;
            case EstiloFondoReloj.Radar:
                DibujarRadar(lienzo, cx, cy, r, acento, hor, min, seg);
                break;
            case EstiloFondoReloj.Minimal:
                DibujarMinimal(lienzo, cx, cy, r, acento, hor, min, seg);
                break;
            case EstiloFondoReloj.Matriz:
                DibujarMatriz(lienzo, area, cx, cy, r, acento, hor, min, seg);
                break;
            default:
                DibujarCronografo(lienzo, cx, cy, r, fondo, acento, hor, min, seg);
                break;
        }
    }

    private static void DibujarCronografo(SKCanvas lienzo, float cx, float cy, float r, SKColor fondo, SKColor acento, float hor, float min, float seg)
    {
        // Subtle radial dial depth
        using (var grad = SKShader.CreateRadialGradient(
            new SKPoint(cx, cy),
            r * 1.15f,
            [Mezclar(fondo, SKColors.White, 0.08f), fondo],
            SKShaderTileMode.Clamp))
        using (var p = new SKPaint { IsAntialias = true, Shader = grad })
        {
            lienzo.DrawCircle(cx, cy, r * 1.04f, p);
        }

        // Outer metallic bezel rings
        using (var aro = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(2f, r * 0.018f), Color = new SKColor(0x8a, 0x91, 0x9e, 110) })
        {
            lienzo.DrawCircle(cx, cy, r * 1.02f, aro);
        }
        using (var aroInt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = ConAlfa(acento, 85) })
        {
            lienzo.DrawCircle(cx, cy, r * 0.72f, aroInt);
        }

        // Live glowing seconds progress arc along outer rim
        var ovalo = new SKRect(cx - (r * 0.98f), cy - (r * 0.98f), cx + (r * 0.98f), cy + (r * 0.98f));
        using (var arco = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(2.5f, r * 0.022f), Color = ConAlfa(acento, 200) })
        {
            lienzo.DrawArc(ovalo, -90f, seg * 6f, false, arco);
        }

        // 60 minute/second ticks & 12 luminous hour indices
        using var tickFino = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(1.2f, r * 0.009f), Color = new SKColor(0x9a, 0xa3, 0xb5, 120) };
        using var tickHora = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(3f, r * 0.028f), Color = new SKColor(0xf4, 0xef, 0xe6, 235) };
        using var tickCuarto = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(4f, r * 0.036f), Color = acento };

        for (var i = 0; i < 60; i++)
        {
            var ang = (i * 6f - 90f) * MathF.PI / 180f;
            var cos = MathF.Cos(ang);
            var sin = MathF.Sin(ang);
            var esCuarto = i % 15 == 0;
            var esHora = i % 5 == 0;
            var rIn = esCuarto ? r * 0.78f : esHora ? r * 0.82f : r * 0.89f;
            var rOut = r * 0.94f;
            var pintura = esCuarto ? tickCuarto : esHora ? tickHora : tickFino;
            lienzo.DrawLine(cx + (cos * rIn), cy + (sin * rIn), cx + (cos * rOut), cy + (sin * rOut), pintura);
        }

        // Hands
        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.50f, r * 0.10f, Math.Max(5f, r * 0.048f), new SKColor(0xf4, 0xef, 0xe6));
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.74f, r * 0.13f, Math.Max(3.5f, r * 0.032f), new SKColor(0xe6, 0xeb, 0xf5));
        DibujarManecilla(lienzo, cx, cy, seg * 6f, r * 0.86f, r * 0.20f, Math.Max(2f, r * 0.015f), acento);

        // Center jewel cap
        using var centroExt = new SKPaint { IsAntialias = true, Color = acento };
        using var centroInt = new SKPaint { IsAntialias = true, Color = fondo };
        lienzo.DrawCircle(cx, cy, Math.Max(5f, r * 0.045f), centroExt);
        lienzo.DrawCircle(cx, cy, Math.Max(2.2f, r * 0.02f), centroInt);
    }

    private static void DibujarOrbital(SKCanvas lienzo, float cx, float cy, float r, SKColor fondo, SKColor acento, float hor, float min, float seg)
    {
        var grosor = Math.Max(8f, r * 0.075f);
        var colorMin = Mezclar(acento, SKColors.White, 0.35f);
        var colorHor = Mezclar(acento, new SKColor(0xff, 0xb0, 0x20), 0.45f);

        // Subtle orbital track rings
        var radios = new[] { r * 0.96f, r * 0.78f, r * 0.60f };
        var angulos = new[] { seg * 6f, min * 6f, hor * 30f };
        var colores = new[] { acento, colorMin, colorHor };

        for (var i = 0; i < 3; i++)
        {
            var ri = radios[i];
            var rect = new SKRect(cx - ri, cy - ri, cx + ri, cy + ri);
            using var pista = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = grosor, Color = ConAlfa(colores[i], 38) };
            lienzo.DrawCircle(cx, cy, ri, pista);

            // Soft outer glow behind active arc
            using var brillo = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeCap = SKStrokeCap.Round,
                StrokeWidth = grosor * 1.45f,
                Color = ConAlfa(colores[i], 55),
            };
            lienzo.DrawArc(rect, -90f, Math.Max(2f, angulos[i]), false, brillo);

            using var arco = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeCap = SKStrokeCap.Round,
                StrokeWidth = grosor,
                Color = colores[i],
            };
            lienzo.DrawArc(rect, -90f, Math.Max(2f, angulos[i]), false, arco);

            // Bright comet tip on each orbital arc
            var rad = (angulos[i] - 90f) * MathF.PI / 180f;
            var px = cx + (MathF.Cos(rad) * ri);
            var py = cy + (MathF.Sin(rad) * ri);
            using var punto = new SKPaint { IsAntialias = true, Color = SKColors.White };
            lienzo.DrawCircle(px, py, grosor * 0.36f, punto);
        }

        // Rotating inner tick ring (12 subtle hour pips inside innermost orbit)
        using var pip = new SKPaint { IsAntialias = true, Color = ConAlfa(SKColors.White, 110) };
        for (var i = 0; i < 12; i++)
        {
            var rad = (i * 30f - 90f) * MathF.PI / 180f;
            lienzo.DrawCircle(cx + (MathF.Cos(rad) * r * 0.44f), cy + (MathF.Sin(rad) * r * 0.44f), i % 3 == 0 ? 3f : 1.6f, pip);
        }

        // Dark clean inner face for crisp overlay readability
        using var centro = new SKPaint { IsAntialias = true, Color = ConAlfa(fondo, 160) };
        lienzo.DrawCircle(cx, cy, r * 0.38f, centro);
    }

    private static void DibujarRadar(SKCanvas lienzo, float cx, float cy, float r, SKColor acento, float hor, float min, float seg)
    {
        // Concentric radar grid rings & crosshairs
        using var rejilla = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = ConAlfa(acento, 55) };
        foreach (var f in new[] { 0.25f, 0.50f, 0.75f, 1.0f })
        {
            lienzo.DrawCircle(cx, cy, r * f, rejilla);
        }
        lienzo.DrawLine(cx - r, cy, cx + r, cy, rejilla);
        lienzo.DrawLine(cx, cy - r, cx, cy + r, rejilla);

        // Luminous sweeping radar sector trailing behind the live second hand
        var angSeg = seg * 6f - 90f;
        var rect = new SKRect(cx - r, cy - r, cx + r, cy + r);
        const int pasos = 24;
        const float colaGrados = 72f;
        for (var i = 0; i < pasos; i++)
        {
            var frac = 1f - ((float)i / pasos);
            var aInicio = angSeg - ((i + 1) * (colaGrados / pasos));
            var barrido = (colaGrados / pasos) + 0.6f;
            var alfa = (byte)(frac * frac * 115);
            using var sector = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = ConAlfa(acento, alfa) };
            lienzo.DrawArc(rect, aInicio, barrido, true, sector);
        }

        // Perimeter hour markers
        using var marca = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = ConAlfa(acento, 160) };
        for (var i = 0; i < 12; i++)
        {
            var rad = (i * 30f - 90f) * MathF.PI / 180f;
            var rIn = i % 3 == 0 ? r * 0.87f : r * 0.92f;
            lienzo.DrawLine(cx + (MathF.Cos(rad) * rIn), cy + (MathF.Sin(rad) * rIn), cx + (MathF.Cos(rad) * r), cy + (MathF.Sin(rad) * r), marca);
        }

        // Hour & minute radar blips + sleek tactical hands
        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.50f, 0f, Math.Max(4f, r * 0.036f), ConAlfa(SKColors.White, 220));
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.74f, 0f, Math.Max(2.6f, r * 0.024f), Mezclar(acento, SKColors.White, 0.6f));
        DibujarManecilla(lienzo, cx, cy, seg * 6f, r * 0.99f, 0f, Math.Max(2f, r * 0.015f), acento);

        // Pulsing center ping
        var pulso = (seg % 1f);
        using var onda = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = ConAlfa(acento, (byte)((1f - pulso) * 180)) };
        lienzo.DrawCircle(cx, cy, r * (0.04f + (pulso * 0.16f)), onda);
        using var centro = new SKPaint { IsAntialias = true, Color = SKColors.White };
        lienzo.DrawCircle(cx, cy, Math.Max(3.5f, r * 0.028f), centro);
    }

    private static void DibujarMinimal(SKCanvas lienzo, float cx, float cy, float r, SKColor acento, float hor, float min, float seg)
    {
        // Clean Swiss/Braun baton indices
        using var batHora = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Butt, StrokeWidth = Math.Max(4.5f, r * 0.038f), Color = new SKColor(0xf4, 0xef, 0xe6, 240) };
        using var batMin = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Butt, StrokeWidth = Math.Max(1.5f, r * 0.011f), Color = new SKColor(0x9a, 0xa3, 0xb5, 110) };

        for (var i = 0; i < 60; i++)
        {
            var rad = (i * 6f - 90f) * MathF.PI / 180f;
            var esHora = i % 5 == 0;
            var rIn = esHora ? r * 0.80f : r * 0.91f;
            var rOut = r * 0.97f;
            lienzo.DrawLine(cx + (MathF.Cos(rad) * rIn), cy + (MathF.Sin(rad) * rIn), cx + (MathF.Cos(rad) * rOut), cy + (MathF.Sin(rad) * rOut), esHora ? batHora : batMin);
        }

        // Bold geometric Swiss hands
        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.56f, r * 0.12f, Math.Max(6.5f, r * 0.058f), new SKColor(0xf4, 0xef, 0xe6));
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.84f, r * 0.14f, Math.Max(4.5f, r * 0.040f), new SKColor(0xf4, 0xef, 0xe6));

        // Signature lollipop sweeping second hand
        var radSeg = (seg * 6f - 90f) * MathF.PI / 180f;
        var cos = MathF.Cos(radSeg);
        var sin = MathF.Sin(radSeg);
        using var pSeg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(2.2f, r * 0.018f), Color = acento };
        lienzo.DrawLine(cx - (cos * r * 0.22f), cy - (sin * r * 0.22f), cx + (cos * r * 0.78f), cy + (sin * r * 0.78f), pSeg);
        using var bola = new SKPaint { IsAntialias = true, Color = acento };
        lienzo.DrawCircle(cx + (cos * r * 0.72f), cy + (sin * r * 0.72f), Math.Max(6f, r * 0.055f), bola);
        lienzo.DrawCircle(cx, cy, Math.Max(4.5f, r * 0.038f), bola);
    }

    private static void DibujarMatriz(SKCanvas lienzo, SKRect area, float cx, float cy, float r, SKColor acento, float hor, float min, float seg)
    {
        // Subtle cyber grid lines across background
        var paso = Math.Max(24f, r * 0.22f);
        using (var rejilla = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1f, Color = ConAlfa(acento, 24) })
        {
            for (var x = area.Left + (paso / 2); x < area.Right; x += paso)
            {
                lienzo.DrawLine(x, area.Top, x, area.Bottom, rejilla);
            }
            for (var y = area.Top + (paso / 2); y < area.Bottom; y += paso)
            {
                lienzo.DrawLine(area.Left, y, area.Right, y, rejilla);
            }
        }

        // 60 glowing radial LED segments filling around the dial as seconds advance
        var segEntero = (int)MathF.Floor(seg);
        var fracSeg = seg - segEntero;
        for (var i = 0; i < 60; i++)
        {
            var rad = (i * 6f - 90f) * MathF.PI / 180f;
            var cos = MathF.Cos(rad);
            var sin = MathF.Sin(rad);
            var esHora = i % 5 == 0;
            var rIn = esHora ? r * 0.78f : r * 0.84f;
            var rOut = r * 0.98f;
            var encendido = i <= segEntero;
            var esPunta = i == segEntero;
            SKColor col;
            if (esPunta)
            {
                col = Mezclar(acento, SKColors.White, 0.65f - (fracSeg * 0.35f));
            }
            else if (encendido)
            {
                col = ConAlfa(acento, esHora ? (byte)245 : (byte)195);
            }
            else
            {
                col = ConAlfa(acento, esHora ? (byte)75 : (byte)38);
            }
            using var segPaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                StrokeCap = SKStrokeCap.Round,
                StrokeWidth = esHora ? Math.Max(4.2f, r * 0.034f) : Math.Max(2.6f, r * 0.020f),
                Color = col,
            };
            lienzo.DrawLine(cx + (cos * rIn), cy + (sin * rIn), cx + (cos * rOut), cy + (sin * rOut), segPaint);
        }

        // Inner neon ring
        using (var aro = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.8f, Color = ConAlfa(acento, 90) })
        {
            lienzo.DrawCircle(cx, cy, r * 0.70f, aro);
        }

        // Crisp neon hands
        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.46f, r * 0.08f, Math.Max(5.5f, r * 0.048f), SKColors.White);
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.67f, r * 0.10f, Math.Max(3.5f, r * 0.030f), Mezclar(acento, SKColors.White, 0.5f));
        DibujarManecilla(lienzo, cx, cy, seg * 6f, r * 0.74f, r * 0.16f, Math.Max(2f, r * 0.015f), acento);

        using var cap = new SKPaint { IsAntialias = true, Color = acento };
        lienzo.DrawCircle(cx, cy, Math.Max(5f, r * 0.042f), cap);
    }

    private static void DibujarManecilla(SKCanvas lienzo, float cx, float cy, float grados, float largo, float cola, float grosor, SKColor color)
    {
        var rad = (grados - 90f) * MathF.PI / 180f;
        var cos = MathF.Cos(rad);
        var sin = MathF.Sin(rad);
        using var pintura = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeCap = SKStrokeCap.Round,
            StrokeWidth = grosor,
            Color = color,
        };
        lienzo.DrawLine(cx - (cos * cola), cy - (sin * cola), cx + (cos * largo), cy + (sin * largo), pintura);
    }

    private static SKColor ConAlfa(SKColor c, byte alfa) => new(c.Red, c.Green, c.Blue, alfa);

    private static SKColor Mezclar(SKColor a, SKColor b, float t)
    {
        var k = Math.Clamp(t, 0f, 1f);
        return new SKColor(
            (byte)Math.Round(a.Red + ((b.Red - a.Red) * k)),
            (byte)Math.Round(a.Green + ((b.Green - a.Green) * k)),
            (byte)Math.Round(a.Blue + ((b.Blue - a.Blue) * k)),
            255);
    }
}
