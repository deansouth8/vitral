using System.Runtime.InteropServices;
using SkiaSharp;

namespace Vitral.Core.Render;

public sealed record InfoMonitor(int Indice, int X, int Y, int Ancho, int Alto, bool Principal);

public static partial class CapturaPantalla
{
    private const uint MonitorinfoPrimary = 1;
    private const uint Srccopy = 0x00CC0020;
    private const uint DibRgbColors = 0;

    private static readonly Lock CandadoMonitores = new();
    private static List<InfoMonitor> _monitoresCache = [];
    private static long _ultimaConsultaMs;

    public static IReadOnlyList<InfoMonitor> ListarMonitores(bool forzar = false)
    {
        lock (CandadoMonitores)
        {
            var ahora = Environment.TickCount64;
            if (!forzar && _monitoresCache.Count > 0 && ahora - _ultimaConsultaMs < 5000)
            {
                return _monitoresCache;
            }
            var encontrados = new List<(int X, int Y, int Ancho, int Alto, bool Principal)>();
            EnumDisplayMonitors(
                nint.Zero,
                nint.Zero,
                (hMon, _, _, _) =>
                {
                    var info = new MonitorInfo { cbSize = (uint)Marshal.SizeOf<MonitorInfo>() };
                    if (GetMonitorInfoW(hMon, ref info))
                    {
                        var r = info.rcMonitor;
                        var w = r.Right - r.Left;
                        var h = r.Bottom - r.Top;
                        if (w > 0 && h > 0)
                        {
                            encontrados.Add((r.Left, r.Top, w, h, (info.dwFlags & MonitorinfoPrimary) != 0));
                        }
                    }
                    return true;
                },
                nint.Zero);

            _monitoresCache = encontrados
                .OrderByDescending(m => m.Principal)
                .ThenBy(m => m.X)
                .ThenBy(m => m.Y)
                .Select((m, i) => new InfoMonitor(i, m.X, m.Y, m.Ancho, m.Alto, m.Principal))
                .ToList();
            _ultimaConsultaMs = ahora;
            return _monitoresCache;
        }
    }

    public static SKImage? Capturar(int indiceMonitor, bool recortar, float recorteX, float recorteY, float recorteAncho, float recorteAlto)
    {
        var monitores = ListarMonitores();
        if (monitores.Count == 0)
        {
            return null;
        }
        var mon = monitores[Math.Clamp(indiceMonitor, 0, monitores.Count - 1)];
        var sx = mon.X;
        var sy = mon.Y;
        var sw = mon.Ancho;
        var sh = mon.Alto;
        if (recortar)
        {
            var rx = Math.Clamp(recorteX, 0f, 95f) / 100f;
            var ry = Math.Clamp(recorteY, 0f, 95f) / 100f;
            var rw = Math.Clamp(recorteAncho, 5f, 100f - (rx * 100f)) / 100f;
            var rh = Math.Clamp(recorteAlto, 5f, 100f - (ry * 100f)) / 100f;
            sx = mon.X + (int)Math.Round(mon.Ancho * rx);
            sy = mon.Y + (int)Math.Round(mon.Alto * ry);
            sw = Math.Max(16, (int)Math.Round(mon.Ancho * rw));
            sh = Math.Max(16, (int)Math.Round(mon.Alto * rh));
        }
        return CapturarRectangulo(sx, sy, sw, sh);
    }

    private static unsafe SKImage? CapturarRectangulo(int x, int y, int ancho, int alto)
    {
        var dcPantalla = GetDC(nint.Zero);
        if (dcPantalla == nint.Zero)
        {
            return null;
        }
        var dcMem = nint.Zero;
        var hBmp = nint.Zero;
        var hPrev = nint.Zero;
        try
        {
            dcMem = CreateCompatibleDC(dcPantalla);
            if (dcMem == nint.Zero)
            {
                return null;
            }
            var bmi = new BitmapInfo
            {
                bmiHeader = new BitmapInfoHeader
                {
                    biSize = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    biWidth = ancho,
                    biHeight = -alto, // top-down DIB
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0, // BI_RGB
                },
            };
            hBmp = CreateDIBSection(dcMem, ref bmi, DibRgbColors, out var bits, nint.Zero, 0);
            if (hBmp == nint.Zero || bits == nint.Zero)
            {
                return null;
            }
            hPrev = SelectObject(dcMem, hBmp);
            if (!BitBlt(dcMem, 0, 0, ancho, alto, dcPantalla, x, y, Srccopy))
            {
                return null;
            }

            var info = new SKImageInfo(ancho, alto, SKColorType.Bgra8888, SKAlphaType.Opaque);
            using var mapa = new SKBitmap(info);
            var bytes = (long)ancho * alto * 4;
            Buffer.MemoryCopy((void*)bits, (void*)mapa.GetPixels(), bytes, bytes);
            return SKImage.FromBitmap(mapa);
        }
        finally
        {
            if (hPrev != nint.Zero && dcMem != nint.Zero)
            {
                _ = SelectObject(dcMem, hPrev);
            }
            if (hBmp != nint.Zero)
            {
                _ = DeleteObject(hBmp);
            }
            if (dcMem != nint.Zero)
            {
                _ = DeleteDC(dcMem);
            }
            _ = ReleaseDC(nint.Zero, dcPantalla);
        }
    }

    private delegate bool MonitorEnumProc(nint hMonitor, nint hdcMonitor, nint lprcMonitor, nint dwData);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint cbSize;
        public Rect rcMonitor;
        public Rect rcWork;
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader bmiHeader;
        public uint bmiColors;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(nint hdc, nint lprcClip, MonitorEnumProc lpfnEnum, nint dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(nint hMonitor, ref MonitorInfo lpmi);

    [LibraryImport("user32.dll")]
    private static partial nint GetDC(nint hWnd);

    [LibraryImport("user32.dll")]
    private static partial int ReleaseDC(nint hWnd, nint hDc);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleDC(nint hdc);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint hdc);

    [LibraryImport("gdi32.dll")]
    private static partial nint SelectObject(nint hdc, nint h);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint ho);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool BitBlt(nint hdc, int x, int y, int cx, int cy, nint hdcSrc, int x1, int y1, uint rop);

    [DllImport("gdi32.dll")]
    private static extern nint CreateDIBSection(nint hdc, ref BitmapInfo pbmi, uint usage, out nint ppvBits, nint hSection, uint offset);
}
