using SkiaSharp;
using Vitral.Core.Temas;

namespace Vitral.Core.Render;

public readonly record struct PaletaReloj(
    SKColor Fondo,
    byte AlfaFondo,
    SKColor Acento,
    SKColor Hora,
    SKColor Minuto,
    SKColor Marcas);

public static class RelojAnimado
{
    public static void Dibujar(SKCanvas lienzo, SKRect area, EstiloFondoReloj estilo, PaletaReloj paleta, DateTime ahora)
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
                DibujarOrbital(lienzo, cx, cy, r, paleta, hor, min, seg);
                break;
            case EstiloFondoReloj.Radar:
                DibujarRadar(lienzo, cx, cy, r, paleta, hor, min, seg);
                break;
            case EstiloFondoReloj.Minimal:
                DibujarMinimal(lienzo, cx, cy, r, paleta, hor, min, seg);
                break;
            case EstiloFondoReloj.Matriz:
                DibujarMatriz(lienzo, area, cx, cy, r, paleta, hor, min, seg);
                break;
            default:
                DibujarCronografo(lienzo, cx, cy, r, paleta, hor, min, seg);
                break;
        }
    }

    private static void DibujarDiscoFondo(SKCanvas lienzo, float cx, float cy, float radio, PaletaReloj paleta, bool conGradiente = false)
    {
        if (paleta.AlfaFondo == 0)
        {
            return;
        }
        var baseColor = ConAlfa(paleta.Fondo, paleta.AlfaFondo);
        if (conGradiente)
        {
            var centro = ConAlfa(Mezclar(paleta.Fondo, SKColors.White, 0.08f), paleta.AlfaFondo);
            using var grad = SKShader.CreateRadialGradient(
                new SKPoint(cx, cy),
                radio * 1.1f,
                [centro, baseColor],
                SKShaderTileMode.Clamp);
            using var p = new SKPaint { IsAntialias = true, Shader = grad };
            lienzo.DrawCircle(cx, cy, radio, p);
            return;
        }
        using var disco = new SKPaint { IsAntialias = true, Color = baseColor };
        lienzo.DrawCircle(cx, cy, radio, disco);
    }

    private static void DibujarCronografo(SKCanvas lienzo, float cx, float cy, float r, PaletaReloj paleta, float hor, float min, float seg)
    {
        DibujarDiscoFondo(lienzo, cx, cy, r * 1.04f, paleta, conGradiente: true);

        using (var aro = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(2f, r * 0.018f), Color = ConAlfa(paleta.Marcas, 130) })
        {
            lienzo.DrawCircle(cx, cy, r * 1.02f, aro);
        }
        using (var aroInt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = ConAlfa(paleta.Acento, 95) })
        {
            lienzo.DrawCircle(cx, cy, r * 0.72f, aroInt);
        }

        var ovalo = new SKRect(cx - (r * 0.98f), cy - (r * 0.98f), cx + (r * 0.98f), cy + (r * 0.98f));
        using (var arco = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(2.5f, r * 0.022f), Color = ConAlfa(paleta.Acento, 210) })
        {
            lienzo.DrawArc(ovalo, -90f, seg * 6f, false, arco);
        }

        using var tickFino = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(1.2f, r * 0.009f), Color = ConAlfa(paleta.Marcas, 135) };
        using var tickHora = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(3f, r * 0.028f), Color = ConAlfa(Mezclar(paleta.Marcas, SKColors.White, 0.45f), 240) };
        using var tickCuarto = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(4f, r * 0.036f), Color = paleta.Acento };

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

        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.50f, r * 0.10f, Math.Max(5f, r * 0.048f), paleta.Hora);
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.74f, r * 0.13f, Math.Max(3.5f, r * 0.032f), paleta.Minuto);
        DibujarManecilla(lienzo, cx, cy, seg * 6f, r * 0.86f, r * 0.20f, Math.Max(2f, r * 0.015f), paleta.Acento);

        using var centroExt = new SKPaint { IsAntialias = true, Color = paleta.Acento };
        using var centroInt = new SKPaint { IsAntialias = true, Color = paleta.Fondo };
        lienzo.DrawCircle(cx, cy, Math.Max(5f, r * 0.045f), centroExt);
        lienzo.DrawCircle(cx, cy, Math.Max(2.2f, r * 0.02f), centroInt);
    }

    private static void DibujarOrbital(SKCanvas lienzo, float cx, float cy, float r, PaletaReloj paleta, float hor, float min, float seg)
    {
        DibujarDiscoFondo(lienzo, cx, cy, r * 1.06f, paleta);

        var grosor = Math.Max(8f, r * 0.075f);
        var radios = new[] { r * 0.96f, r * 0.78f, r * 0.60f };
        var angulos = new[] { seg * 6f, min * 6f, hor * 30f };
        var colores = new[] { paleta.Acento, paleta.Minuto, paleta.Hora };

        for (var i = 0; i < 3; i++)
        {
            var ri = radios[i];
            var rect = new SKRect(cx - ri, cy - ri, cx + ri, cy + ri);
            using var pista = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = grosor, Color = ConAlfa(colores[i], 42) };
            lienzo.DrawCircle(cx, cy, ri, pista);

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

            var rad = (angulos[i] - 90f) * MathF.PI / 180f;
            var px = cx + (MathF.Cos(rad) * ri);
            var py = cy + (MathF.Sin(rad) * ri);
            using var punto = new SKPaint { IsAntialias = true, Color = SKColors.White };
            lienzo.DrawCircle(px, py, grosor * 0.36f, punto);
        }

        using var pip = new SKPaint { IsAntialias = true, Color = ConAlfa(paleta.Marcas, 150) };
        for (var i = 0; i < 12; i++)
        {
            var rad = (i * 30f - 90f) * MathF.PI / 180f;
            lienzo.DrawCircle(cx + (MathF.Cos(rad) * r * 0.44f), cy + (MathF.Sin(rad) * r * 0.44f), i % 3 == 0 ? 3f : 1.6f, pip);
        }
    }

    private static void DibujarRadar(SKCanvas lienzo, float cx, float cy, float r, PaletaReloj paleta, float hor, float min, float seg)
    {
        DibujarDiscoFondo(lienzo, cx, cy, r * 1.03f, paleta);

        using var rejilla = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = ConAlfa(paleta.Marcas, 70) };
        foreach (var f in new[] { 0.25f, 0.50f, 0.75f, 1.0f })
        {
            lienzo.DrawCircle(cx, cy, r * f, rejilla);
        }
        lienzo.DrawLine(cx - r, cy, cx + r, cy, rejilla);
        lienzo.DrawLine(cx, cy - r, cx, cy + r, rejilla);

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
            using var sector = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = ConAlfa(paleta.Acento, alfa) };
            lienzo.DrawArc(rect, aInicio, barrido, true, sector);
        }

        using var marca = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = ConAlfa(paleta.Marcas, 180) };
        for (var i = 0; i < 12; i++)
        {
            var rad = (i * 30f - 90f) * MathF.PI / 180f;
            var rIn = i % 3 == 0 ? r * 0.87f : r * 0.92f;
            lienzo.DrawLine(cx + (MathF.Cos(rad) * rIn), cy + (MathF.Sin(rad) * rIn), cx + (MathF.Cos(rad) * r), cy + (MathF.Sin(rad) * r), marca);
        }

        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.50f, 0f, Math.Max(4f, r * 0.036f), paleta.Hora);
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.74f, 0f, Math.Max(2.6f, r * 0.024f), paleta.Minuto);
        DibujarManecilla(lienzo, cx, cy, seg * 6f, r * 0.99f, 0f, Math.Max(2f, r * 0.015f), paleta.Acento);

        var pulso = seg % 1f;
        using var onda = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = ConAlfa(paleta.Acento, (byte)((1f - pulso) * 180)) };
        lienzo.DrawCircle(cx, cy, r * (0.04f + (pulso * 0.16f)), onda);
        using var centro = new SKPaint { IsAntialias = true, Color = paleta.Hora };
        lienzo.DrawCircle(cx, cy, Math.Max(3.5f, r * 0.028f), centro);
    }

    private static void DibujarMinimal(SKCanvas lienzo, float cx, float cy, float r, PaletaReloj paleta, float hor, float min, float seg)
    {
        DibujarDiscoFondo(lienzo, cx, cy, r * 1.03f, paleta);

        using var batHora = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Butt, StrokeWidth = Math.Max(4.5f, r * 0.038f), Color = ConAlfa(paleta.Marcas, 240) };
        using var batMin = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Butt, StrokeWidth = Math.Max(1.5f, r * 0.011f), Color = ConAlfa(paleta.Marcas, 125) };

        for (var i = 0; i < 60; i++)
        {
            var rad = (i * 6f - 90f) * MathF.PI / 180f;
            var esHora = i % 5 == 0;
            var rIn = esHora ? r * 0.80f : r * 0.91f;
            var rOut = r * 0.97f;
            lienzo.DrawLine(cx + (MathF.Cos(rad) * rIn), cy + (MathF.Sin(rad) * rIn), cx + (MathF.Cos(rad) * rOut), cy + (MathF.Sin(rad) * rOut), esHora ? batHora : batMin);
        }

        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.56f, r * 0.12f, Math.Max(6.5f, r * 0.058f), paleta.Hora);
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.84f, r * 0.14f, Math.Max(4.5f, r * 0.040f), paleta.Minuto);

        var radSeg = (seg * 6f - 90f) * MathF.PI / 180f;
        var cos = MathF.Cos(radSeg);
        var sin = MathF.Sin(radSeg);
        using var pSeg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(2.2f, r * 0.018f), Color = paleta.Acento };
        lienzo.DrawLine(cx - (cos * r * 0.22f), cy - (sin * r * 0.22f), cx + (cos * r * 0.78f), cy + (sin * r * 0.78f), pSeg);
        using var bola = new SKPaint { IsAntialias = true, Color = paleta.Acento };
        lienzo.DrawCircle(cx + (cos * r * 0.72f), cy + (sin * r * 0.72f), Math.Max(6f, r * 0.055f), bola);
        lienzo.DrawCircle(cx, cy, Math.Max(4.5f, r * 0.038f), bola);
    }

    private static void DibujarMatriz(SKCanvas lienzo, SKRect area, float cx, float cy, float r, PaletaReloj paleta, float hor, float min, float seg)
    {
        DibujarDiscoFondo(lienzo, cx, cy, r * 1.04f, paleta);

        var paso = Math.Max(24f, r * 0.22f);
        lienzo.Save();
        var rClip = r * 1.02f;
        using (var clip = new SKRoundRect(new SKRect(cx - rClip, cy - rClip, cx + rClip, cy + rClip), rClip))
        {
            lienzo.ClipRoundRect(clip, antialias: true);
        }
        using (var rejilla = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1f, Color = ConAlfa(paleta.Marcas, 32) })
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
        lienzo.Restore();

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
                col = Mezclar(paleta.Acento, SKColors.White, 0.65f - (fracSeg * 0.35f));
            }
            else if (encendido)
            {
                col = ConAlfa(paleta.Acento, esHora ? (byte)245 : (byte)195);
            }
            else
            {
                col = ConAlfa(paleta.Marcas, esHora ? (byte)85 : (byte)42);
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

        using (var aro = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.8f, Color = ConAlfa(paleta.Marcas, 100) })
        {
            lienzo.DrawCircle(cx, cy, r * 0.70f, aro);
        }

        DibujarManecilla(lienzo, cx, cy, hor * 30f, r * 0.46f, r * 0.08f, Math.Max(5.5f, r * 0.048f), paleta.Hora);
        DibujarManecilla(lienzo, cx, cy, min * 6f, r * 0.67f, r * 0.10f, Math.Max(3.5f, r * 0.030f), paleta.Minuto);
        DibujarManecilla(lienzo, cx, cy, seg * 6f, r * 0.74f, r * 0.16f, Math.Max(2f, r * 0.015f), paleta.Acento);

        using var cap = new SKPaint { IsAntialias = true, Color = paleta.Acento };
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
