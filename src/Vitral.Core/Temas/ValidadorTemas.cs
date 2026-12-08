using System.Globalization;

namespace Vitral.Core.Temas;

public static class ValidadorTemas
{
    public const int MaximoCapas = 64;
    public const int LargoMaximoTexto = 200;
    public const int LargoMaximoNombre = 60;

    public static Tema Normalizar(Tema tema)
    {
        ArgumentNullException.ThrowIfNull(tema);
        var ancho = Math.Clamp(tema.Ancho, 64, 4096);
        var alto = Math.Clamp(tema.Alto, 64, 4096);
        var fondoEntrada = tema.Fondo ?? new Fondo();
        var listaEntrada = (tema.Capas ?? []).Where(c => c is not null);
        if (fondoEntrada.Tipo == TipoFondo.Reloj)
        {
            listaEntrada = listaEntrada.Prepend(MigrarFondoReloj(fondoEntrada, ancho, alto));
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var capas = listaEntrada
            .Take(MaximoCapas)
            .Select(c => NormalizarCapa(c, ancho, alto, ids))
            .ToList();

        return tema with
        {
            Version = Tema.VersionActual,
            Nombre = Recortar(tema.Nombre, LargoMaximoNombre, "Tema sin nombre"),
            Ancho = ancho,
            Alto = alto,
            Fondo = NormalizarFondo(fondoEntrada, ancho, alto),
            Capas = capas,
        };
    }

    private static CapaEsfera MigrarFondoReloj(Fondo fondo, int ancho, int alto)
    {
        var estilo = fondo.EstiloReloj is { } e && Enum.IsDefined(e) ? e : EstiloFondoReloj.Cronografo;
        var acento = Color(fondo.ColorAcento, "#6ea8ff");
        var colorFondo = Color(fondo.Color, "#0d0f14");
        var marco = NormalizarMarco(fondo.Marco, ancho, alto);
        var areaX = marco?.X ?? 0f;
        var areaY = marco?.Y ?? 0f;
        var areaW = marco?.Ancho ?? ancho;
        var areaH = marco?.Alto ?? alto;
        var tamano = MathF.Round(Math.Min(areaW, areaH) * 0.88f);
        var (hora, minuto, marcas, opacidad) = estilo switch
        {
            EstiloFondoReloj.Orbital => ("#ff9d2e", "#88f3ff", "#d8e4ff", 35),
            EstiloFondoReloj.Radar => ("#ffffff", "#9efcd0", acento, 35),
            EstiloFondoReloj.Minimal => ("#f4efe6", "#f4efe6", "#f4efe6", 35),
            EstiloFondoReloj.Matriz => ("#ffffff", "#f0a6ff", acento, 35),
            _ => ("#f4efe6", "#e6ebf5", "#9aa3b5", 45),
        };
        return new CapaEsfera
        {
            Id = "cfdial01",
            Nombre = "Clockface",
            Visible = true,
            X = MathF.Round(areaX + ((areaW - tamano) / 2f)),
            Y = MathF.Round(areaY + ((areaH - tamano) / 2f)),
            Estilo = estilo,
            Tamano = tamano,
            ColorAcento = acento,
            ColorHora = hora,
            ColorMinuto = minuto,
            ColorMarcas = marcas,
            ColorFondo = colorFondo,
            OpacidadFondo = opacidad,
            Rotacion = 0,
        };
    }

    public static string? ArchivoSeguro(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 120)
        {
            return null;
        }
        var limpio = nombre.Trim();
        if (limpio != Path.GetFileName(limpio)
            || limpio.StartsWith('.')
            || limpio.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }
        return limpio;
    }

    public static string Color(string? valor, string respaldo)
    {
        if (valor is { Length: 7 or 9 } && valor[0] == '#'
            && uint.TryParse(valor.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
        {
            return valor.ToLowerInvariant();
        }
        return respaldo;
    }

    private static Fondo NormalizarFondo(Fondo fondo, int ancho, int alto)
    {
        var archivo = ArchivoSeguro(fondo.Archivo);
        var tipo = fondo.Tipo is TipoFondo.Imagen or TipoFondo.Animacion && archivo is not null ? fondo.Tipo : TipoFondo.Color;
        var marco = NormalizarMarco(fondo.Marco, ancho, alto);
        var lado = marco is null ? Math.Min(ancho, alto) : Math.Min(marco.Ancho, marco.Alto);
        return fondo with
        {
            Tipo = tipo,
            Color = Color(fondo.Color, "#0d0f14"),
            Archivo = tipo is TipoFondo.Imagen or TipoFondo.Animacion ? archivo : null,
            Ajuste = Enum.IsDefined(fondo.Ajuste) ? fondo.Ajuste : AjusteFondo.Cubrir,
            Marco = marco,
            RadioMarco = Limitar(fondo.RadioMarco, 0, lado / 2),
            EstiloReloj = null,
            ColorAcento = null,
        };
    }

    private static Marco? NormalizarMarco(Marco? marco, int ancho, int alto)
    {
        if (marco is null)
        {
            return null;
        }
        var x = Limitar(marco.X, 0, ancho - 16);
        var y = Limitar(marco.Y, 0, alto - 16);
        var w = Limitar(marco.Ancho, 16, ancho - x);
        var h = Limitar(marco.Alto, 16, alto - y);
        return x == 0 && y == 0 && w >= ancho && h >= alto ? null : new Marco(x, y, w, h);
    }

    private static Capa NormalizarCapa(Capa capa, int ancho, int alto, HashSet<string> ids)
    {
        var id = string.IsNullOrWhiteSpace(capa.Id) || capa.Id.Length > 32 || !ids.Add(capa.Id)
            ? NuevoId(ids)
            : capa.Id;
        var baseNormal = capa with
        {
            Id = id,
            Nombre = Recortar(capa.Nombre, LargoMaximoNombre, "Capa"),
            X = Limitar(capa.X, -ancho, ancho * 2),
            Y = Limitar(capa.Y, -alto, alto * 2),
        };

        return baseNormal switch
        {
            CapaSensor s => s with
            {
                SensorId = Recortar(s.SensorId, 200, string.Empty),
                Etiqueta = Recortar(s.Etiqueta, LargoMaximoNombre, string.Empty),
                Tamano = Limitar(s.Tamano, 8, 400),
                TamanoEtiqueta = Limitar(s.TamanoEtiqueta, 8, 200),
                Color = Color(s.Color, "#f4efe6"),
                ColorEtiqueta = Color(s.ColorEtiqueta, "#9aa3b5"),
                Fuente = Render.Fuentes.Normalizar(s.Fuente),
                FuenteEtiqueta = Render.Fuentes.Normalizar(s.FuenteEtiqueta),
                PosicionEtiqueta = Enum.IsDefined(s.PosicionEtiqueta) ? s.PosicionEtiqueta : PosicionEtiqueta.Encima,
                Formato = Enum.IsDefined(s.Formato) ? s.Formato : FormatoValor.Corto,
                Alineacion = Enum.IsDefined(s.Alineacion) ? s.Alineacion : Alineacion.Izquierda,
            },
            CapaTexto t => t with
            {
                Texto = Recortar(t.Texto, LargoMaximoTexto, string.Empty),
                Tamano = Limitar(t.Tamano, 8, 400),
                Color = Color(t.Color, "#f4efe6"),
                Fuente = Render.Fuentes.Normalizar(t.Fuente),
                Alineacion = Enum.IsDefined(t.Alineacion) ? t.Alineacion : Alineacion.Izquierda,
            },
            CapaMedidor m => NormalizarMedidor(m),
            CapaReloj r => r with
            {
                Formato = Enum.IsDefined(r.Formato) ? r.Formato : FormatoReloj.Hora12,
                Tamano = Limitar(r.Tamano, 8, 400),
                Color = Color(r.Color, "#f4efe6"),
                Fuente = Render.Fuentes.Normalizar(r.Fuente),
                Alineacion = Enum.IsDefined(r.Alineacion) ? r.Alineacion : Alineacion.Centro,
            },
            CapaEsfera f => NormalizarEsfera(f),
            CapaEspejo e => NormalizarEspejo(e),
            _ => baseNormal,
        };
    }

    private static CapaMedidor NormalizarMedidor(CapaMedidor m)
    {
        var minimo = Limitar(m.Minimo, -100_000, 100_000);
        var maximo = Limitar(m.Maximo, -100_000, 100_000);
        if (maximo <= minimo)
        {
            (minimo, maximo) = maximo < minimo ? (maximo, minimo) : (minimo, minimo + 100);
        }
        return m with
        {
            SensorId = Recortar(m.SensorId, 200, string.Empty),
            Estilo = Enum.IsDefined(m.Estilo) ? m.Estilo : EstiloMedidor.Anillo,
            Minimo = minimo,
            Maximo = maximo,
            Ancho = Limitar(m.Ancho, 16, 2000),
            Grosor = Limitar(m.Grosor, 1, 200),
            Color = Color(m.Color, "#ffb020"),
            ColorPista = Color(m.ColorPista, "#2a2f3a"),
            Fuente = Render.Fuentes.Normalizar(m.Fuente),
            Formato = Enum.IsDefined(m.Formato) ? m.Formato : FormatoValor.Corto,
        };
    }

    private static CapaEsfera NormalizarEsfera(CapaEsfera f) => f with
    {
        Estilo = Enum.IsDefined(f.Estilo) ? f.Estilo : EstiloFondoReloj.Cronografo,
        Tamano = Limitar(f.Tamano, 64, 2048),
        ColorAcento = Color(f.ColorAcento, "#6ea8ff"),
        ColorHora = Color(f.ColorHora, "#f4efe6"),
        ColorMinuto = Color(f.ColorMinuto, "#e6ebf5"),
        ColorMarcas = Color(f.ColorMarcas, "#9aa3b5"),
        ColorFondo = Color(f.ColorFondo, "#0b0e14"),
        OpacidadFondo = Math.Clamp(f.OpacidadFondo, 0, 100),
        Rotacion = Render.AjustesSalida.NormalizarRotacion(f.Rotacion),
    };

    private static CapaEspejo NormalizarEspejo(CapaEspejo e)
    {
        var ancho = Limitar(e.Ancho, 32, 4096);
        var alto = Limitar(e.Alto, 32, 4096);
        var rx = Limitar(e.RecorteX, 0, 95);
        var ry = Limitar(e.RecorteY, 0, 95);
        var rw = Limitar(e.RecorteAncho, 5, 100 - rx);
        var rh = Limitar(e.RecorteAlto, 5, 100 - ry);
        return e with
        {
            Monitor = Math.Clamp(e.Monitor, 0, 15),
            Ancho = ancho,
            Alto = alto,
            Ajuste = Enum.IsDefined(e.Ajuste) ? e.Ajuste : AjusteFondo.Contener,
            Radio = Limitar(e.Radio, 0, Math.Min(ancho, alto) / 2),
            Fps = Math.Clamp(e.Fps, 1, 30),
            RecorteX = rx,
            RecorteY = ry,
            RecorteAncho = rw,
            RecorteAlto = rh,
        };
    }

    private static string NuevoId(HashSet<string> ids)
    {
        string id;
        do
        {
            id = Guid.NewGuid().ToString("N")[..8];
        }
        while (!ids.Add(id));
        return id;
    }

    private static float Limitar(float valor, float minimo, float maximo) =>
        float.IsFinite(valor) ? Math.Clamp(valor, minimo, maximo) : minimo;

    private static string Recortar(string? texto, int largo, string respaldo)
    {
        var limpio = texto?.Trim() ?? string.Empty;
        if (limpio.Length == 0)
        {
            return respaldo;
        }
        return limpio.Length <= largo ? limpio : limpio[..largo];
    }
}
