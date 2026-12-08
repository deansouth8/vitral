using System.Reflection;
using Vitral.Core;
using Vitral.Core.Dispositivo;
using Vitral.Core.Dispositivo.WinUsb;
using Vitral.Core.Ejecucion;
using Vitral.Core.Sensores;
using Vitral.Core.Temas;
using Vitral.Sensores;

namespace Vitral.App;

internal sealed class Nucleo : IDisposable
{
    public static readonly string Version =
        typeof(Nucleo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0";

    private readonly AlmacenAjustes _almacenAjustes = new(Rutas.Ajustes);
    private readonly SensoresIntercambiables _sensores;
    private readonly TaskCompletionSource _iniciado = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Lock _candadoCarrusel = new();
    private readonly System.Threading.Timer _carrusel;
    private InfoPanel? _panel;

    public Nucleo()
    {
        Temas = new AlmacenTemas(Rutas.Temas);
        Ajustes = _almacenAjustes.Leer();
        _sensores = new SensoresIntercambiables(CrearFuente());
        Motor = new Motor(new Pantalla(new BuscadorWinUsb()), _sensores, new RelojSistema());
        Motor.CambiarSalida(Ajustes.Salida);
        Motor.ForzarModelo(Ajustes.ModeloForzado);
        Textos.Usar(Ajustes.Idioma);
        Motor.EstadoCambio += e => _panel = e.Pantalla.Info ?? _panel;
        _carrusel = new System.Threading.Timer(_ => AvanzarCarrusel(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public (int Ancho, int Alto) TamanoPantalla => (_panel?.Ancho ?? TemasIniciales.AnchoBase, _panel?.Alto ?? TemasIniciales.AltoBase);

    public Tema CrearTema(Distribucion distribucion)
    {
        var (ancho, alto) = TamanoPantalla;
        return Distribuciones.Crear(
            distribucion,
            Textos.T("temaNuevo"),
            _sensores.Sensores,
            ancho,
            alto,
            Textos.T("capa.cargaCpu"),
            Textos.T("capa.firma"));
    }

    public AlmacenTemas Temas { get; }

    public Ajustes Ajustes { get; private set; }

    public Motor Motor { get; }

    public Task Iniciado => _iniciado.Task;

    public bool Editando { get; set; }

    public int IndiceCarrusel { get; private set; } = -1;

    public bool CarruselPausado { get; private set; }

    public bool ConServicio => _sensores.Actual is SensoresServicio;

    public string? VersionServicio => (_sensores.Actual as SensoresServicio)?.VersionServicio;

    public IReadOnlyList<SensorInfo> Sensores => _sensores.Sensores;

    public event Action? TemasCambiaron;

    public event Action? AjustesCambiaron;

    public event Action? CarruselCambio;

    public async Task IniciarAsync()
    {
        try
        {
            Motor.Iniciar();
            if (Ajustes.Carrusel.Activo && TemasDelCarrusel().Count > 0)
            {
                ReprogramarCarrusel(aplicarAhora: true);
                return;
            }
            if (Activo() is { } activo)
            {
                Motor.UsarTema(activo.Tema, activo.Carpeta);
                return;
            }
            var sensores = await EsperarSensoresAsync().ConfigureAwait(true);
            var tema = Temas.Primero() ?? Temas.Crear(TemasIniciales.Plantilla(
                sensores,
                _panel?.Ancho ?? TemasIniciales.AnchoBase,
                _panel?.Alto ?? TemasIniciales.AltoBase,
                Textos.T("capa.cargaCpu"),
                Textos.T("capa.firma"),
                Textos.T("temaPlantilla")));
            CambiarAjustes(a => a with { TemaActivo = tema.Id });
            Motor.UsarTema(tema.Tema, tema.Carpeta);
            TemasCambiaron?.Invoke();
        }
        finally
        {
            _iniciado.TrySetResult();
        }
    }

    public async Task<IReadOnlyList<SensorInfo>> EsperarSensoresAsync()
    {
        for (var i = 0; i < 80 && _sensores.Sensores.Count == 0; i++)
        {
            if (_sensores.Actual is SensoresServicio servicio)
            {
                await Task.Run(servicio.Leer).ConfigureAwait(true);
            }
            if (_sensores.Sensores.Count == 0)
            {
                await Task.Delay(250).ConfigureAwait(true);
            }
        }
        return _sensores.Sensores;
    }

    public bool PuedeLeerCpu => ConServicio || !ServicioSensores.Incluido;

    public event Action? LectorCpuListo;

    public async Task<bool> InstalarLectorCpuAsync()
    {
        var instalado = await Task.Run(ServicioSensores.PedirInstalacion).ConfigureAwait(true);
        if (instalado && !ConServicio)
        {
            _sensores.Cambiar(new SensoresServicio());
            await EsperarSensoresAsync().ConfigureAwait(true);
            LectorCpuListo?.Invoke();
        }
        return instalado;
    }


    public TemaGuardado? Activo() =>
        Ajustes.TemaActivo is { } id ? Temas.Intentar(id) ?? Temas.Primero() : Temas.Primero();

    public void ActivarTema(string id)
    {
        if (Temas.Intentar(id) is not { } tema)
        {
            return;
        }
        CambiarAjustes(a => a with { TemaActivo = id, Carrusel = a.Carrusel with { Activo = false } });
        ReprogramarCarrusel(aplicarAhora: false);
        if (!Editando)
        {
            Motor.UsarTema(tema.Tema, tema.Carpeta);
        }
    }

    public void VolverAlActivo()
    {
        CarruselPausado = false;
        if (Ajustes.Carrusel.Activo && TemasDelCarrusel().Count > 0)
        {
            ReprogramarCarrusel(aplicarAhora: true);
            Motor.Pausar(false);
            return;
        }
        if (Activo() is { } activo)
        {
            Motor.UsarTema(activo.Tema, activo.Carpeta);
        }
        Motor.Pausar(false);
    }

    public void CambiarCarrusel(AjustesCarrusel carrusel, bool reiniciar = false)
    {
        CarruselPausado = false;
        if (reiniciar)
        {
            IndiceCarrusel = 0;
        }
        CambiarAjustes(a => a with { Carrusel = carrusel });
        ReprogramarCarrusel(aplicarAhora: Ajustes.Carrusel.Activo);
    }

    public void PausarCarruselPorEdicion()
    {
        lock (_candadoCarrusel)
        {
            if (!Ajustes.Carrusel.Activo || CarruselPausado)
            {
                return;
            }
            CarruselPausado = true;
            _carrusel.Change(Timeout.Infinite, Timeout.Infinite);
        }
        CarruselCambio?.Invoke();
    }

    public void ReanudarCarrusel()
    {
        CarruselPausado = false;
        ReprogramarCarrusel(aplicarAhora: true);
    }

    private List<TemaGuardado> TemasDelCarrusel()
    {
        var lista = new List<TemaGuardado>();
        foreach (var id in Ajustes.Carrusel.Temas)
        {
            if (Temas.Intentar(id) is { } tema)
            {
                lista.Add(tema);
            }
        }
        return lista;
    }

    private void ReprogramarCarrusel(bool aplicarAhora)
    {
        TemaGuardado? actual = null;
        lock (_candadoCarrusel)
        {
            var c = Ajustes.Carrusel;
            var validos = TemasDelCarrusel();
            if (!c.Activo || CarruselPausado || validos.Count == 0)
            {
                _carrusel.Change(Timeout.Infinite, Timeout.Infinite);
                if (!c.Activo)
                {
                    IndiceCarrusel = -1;
                }
            }
            else
            {
                if (IndiceCarrusel < 0 || IndiceCarrusel >= validos.Count)
                {
                    IndiceCarrusel = 0;
                }
                if (aplicarAhora)
                {
                    actual = validos[IndiceCarrusel];
                }
                var ms = c.Segundos * 1000;
                _carrusel.Change(validos.Count >= 2 ? ms : Timeout.Infinite, validos.Count >= 2 ? ms : Timeout.Infinite);
            }
        }
        if (actual is not null)
        {
            Motor.UsarTema(actual.Tema, actual.Carpeta);
            Motor.Pausar(false);
        }
        CarruselCambio?.Invoke();
    }

    private void AvanzarCarrusel()
    {
        TemaGuardado? siguiente = null;
        lock (_candadoCarrusel)
        {
            var c = Ajustes.Carrusel;
            if (!c.Activo || CarruselPausado)
            {
                _carrusel.Change(Timeout.Infinite, Timeout.Infinite);
                return;
            }
            var validos = TemasDelCarrusel();
            if (validos.Count < 2)
            {
                _carrusel.Change(Timeout.Infinite, Timeout.Infinite);
                return;
            }
            IndiceCarrusel = (IndiceCarrusel + 1) % validos.Count;
            siguiente = validos[IndiceCarrusel];
        }
        if (siguiente is not null)
        {
            Motor.UsarTema(siguiente.Tema, siguiente.Carpeta);
            CarruselCambio?.Invoke();
        }
    }

    public void CambiarAjustes(Func<Ajustes, Ajustes> cambio)
    {
        Ajustes = cambio(Ajustes).Normalizado();
        _almacenAjustes.Guardar(Ajustes);
        Motor.CambiarSalida(Ajustes.Salida);
        Motor.ForzarModelo(Ajustes.ModeloForzado);
        Textos.Usar(Ajustes.Idioma);
        AjustesCambiaron?.Invoke();
    }

    public void AvisarTemas() => TemasCambiaron?.Invoke();

    public void Dispose()
    {
        _carrusel.Dispose();
        Motor.Dispose();
        _sensores.Dispose();
    }

    private static IFuenteSensores CrearFuente() =>
        ServicioSensores.Instalado()
            ? new SensoresServicio()
            : new SensoresDiferidos(() => new SensoresLhm());
}
