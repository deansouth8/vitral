using System.IO.Pipes;
using Vitral.Core.Ejecucion;
using Vitral.Core.Sensores;

namespace Vitral.Sensores;

public sealed class SensoresServicio : IFuenteSensores
{
    private const int EsperaConexionMs = 300;
    private const int ReintentoMs = 5000;
    private const int RefrescoListaMs = 60_000;

    private readonly Lock _candado = new();
    private readonly AutoResetEvent _pedir = new(true);
    private readonly Thread _hilo;
    private NamedPipeClientStream? _tuberia;
    private volatile IReadOnlySet<string>? _interes;
    private volatile LecturaSensores _ultima = LecturaSensores.Vacia;
    private volatile bool _detener;
    private long _proximoIntento;
    private long _proximaLista;

    public SensoresServicio()
    {
        _hilo = new Thread(Bucle) { IsBackground = true, Name = "Vitral · sensores", Priority = ThreadPriority.BelowNormal };
        _hilo.Start();
    }

    public IReadOnlyList<SensorInfo> Sensores { get; private set; } = [];

    public string? VersionServicio { get; private set; }

    public static bool Disponible()
    {
        using var prueba = new NamedPipeClientStream(".", CanalSensores.NombreTuberia, PipeDirection.InOut);
        try
        {
            prueba.Connect(EsperaConexionMs);
            return true;
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public void Interes(IReadOnlySet<string>? ids)
    {
        _interes = ids;
        Despertar();
    }

    public LecturaSensores Leer()
    {
        Despertar();
        return _ultima;
    }

    public void Dispose()
    {
        lock (_candado)
        {
            if (_detener)
            {
                return;
            }
            _detener = true;
            _pedir.Set();
        }
        Soltar();
        _hilo.Join(TimeSpan.FromSeconds(2));
        _pedir.Dispose();
    }

    private void Despertar()
    {
        lock (_candado)
        {
            if (!_detener)
            {
                _pedir.Set();
            }
        }
    }

    private void Bucle()
    {
        while (!_detener)
        {
            _pedir.WaitOne();
            if (_detener)
            {
                break;
            }
            Consultar();
        }
        Soltar();
    }

    private void Consultar()
    {
        var ahora = Environment.TickCount64;
        var tuberia = _tuberia ?? Conectar(ahora);
        if (tuberia is null)
        {
            return;
        }
        try
        {
            var lista = Sensores.Count == 0 || ahora >= _proximaLista;
            CanalSensores.Escribir(tuberia, new PedidoSensores(lista, _interes?.ToList()));
            var respuesta = CanalSensores.Leer<RespuestaSensores>(tuberia)
                ?? throw new EndOfStreamException("El servicio de sensores cerró la conexión.");
            VersionServicio = respuesta.Version;
            if (respuesta.Sensores is { Count: > 0 } sensores)
            {
                Sensores = sensores;
                _proximaLista = ahora + RefrescoListaMs;
            }
            _ultima = new LecturaSensores(respuesta.Valores);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException or ObjectDisposedException)
        {
            if (!_detener)
            {
                Registro.Escribir($"Servicio de sensores: {e.Message}");
                _proximoIntento = ahora + ReintentoMs;
            }
            Soltar();
        }
    }

    private NamedPipeClientStream? Conectar(long ahora)
    {
        if (ahora < _proximoIntento)
        {
            return null;
        }
        var tuberia = new NamedPipeClientStream(".", CanalSensores.NombreTuberia, PipeDirection.InOut);
        try
        {
            tuberia.Connect(EsperaConexionMs);
            _tuberia = tuberia;
            _proximaLista = 0;
            return tuberia;
        }
        catch (Exception e) when (e is TimeoutException or IOException or UnauthorizedAccessException)
        {
            tuberia.Dispose();
            _proximoIntento = ahora + ReintentoMs;
            return null;
        }
    }

    private void Soltar() => Interlocked.Exchange(ref _tuberia, null)?.Dispose();
}
