using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using FocusGrid.Interfaces;

namespace FocusGrid.Services;

public class DistractionBlockerService : IFocusEnvironmentController
{
    private const string BeginMarker = "# >>> FocusGrid BEGIN";
    private const string EndMarker = "# <<< FocusGrid END";

    private static readonly string[] BlockedDomains =
    {
        "youtube.com", "www.youtube.com", "m.youtube.com",
        "tiktok.com", "www.tiktok.com",
        "instagram.com", "www.instagram.com"
    };

    private static readonly string HostsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.System), "drivers", "etc", "hosts");

    private bool _grayscaleToggled;
    private bool _sitesBlocked;

    public bool BlockSitesEnabled { get; set; }
    public bool IsActive => _grayscaleToggled || _sitesBlocked;

    public bool IsAdministrator
    {
        get
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }

    public string? Activate(IFocusModifier modifier)
    {
        var notes = new List<string>();

        if (modifier.UsesGrayscaleFilter)
        {
            try
            {
                SendWinCtrlC();
                _grayscaleToggled = true;
                notes.Add("Монохромный фильтр: отправлено Win+Ctrl+C. Если экран не стал чёрно-белым — включите " +
                          "«Сочетание клавиш для цветовых фильтров» и фильтр «Оттенки серого» " +
                          "(Параметры → Специальные возможности → Цветовые фильтры).");
            }
            catch (Exception ex)
            {
                notes.Add("Не удалось включить монохромный фильтр: " + ex.Message);
            }
        }

        if (BlockSitesEnabled)
        {
            if (!IsAdministrator)
            {
                notes.Add("Сайты не заблокированы: запустите приложение от имени администратора.");
            }
            else
            {
                try
                {
                    AddHostsBlock();
                    _sitesBlocked = true;
                    FlushDns();
                }
                catch (Exception ex)
                {
                    notes.Add("Не удалось заблокировать сайты: " + ex.Message);
                }
            }
        }

        return notes.Count == 0 ? null : string.Join("\n", notes);
    }

    public void Deactivate()
    {
        if (_grayscaleToggled)
        {
            try { SendWinCtrlC(); } catch { }
            _grayscaleToggled = false;
        }

        // Если админ — чистим блок и «хвосты» от аварийно завершённого прошлого запуска.
        if (_sitesBlocked || IsAdministrator)
        {
            try { if (RemoveHostsBlock()) FlushDns(); } catch { }
            _sitesBlocked = false;
        }
    }

    // ---------- hosts ----------
    private static void AddHostsBlock()
    {
        RemoveHostsBlock();

        var lines = File.Exists(HostsPath) ? File.ReadAllLines(HostsPath).ToList() : new List<string>();
        lines.Add(BeginMarker);
        foreach (var domain in BlockedDomains)
        {
            lines.Add($"127.0.0.1 {domain}");
            lines.Add($"::1 {domain}");
        }
        lines.Add(EndMarker);

        File.WriteAllLines(HostsPath, lines, new UTF8Encoding(false));
    }

    private static bool RemoveHostsBlock()
    {
        if (!File.Exists(HostsPath)) return false;

        var lines = File.ReadAllLines(HostsPath).ToList();
        int begin = lines.FindIndex(l => l.Trim() == BeginMarker);
        if (begin < 0) return false;
        int end = lines.FindIndex(begin, l => l.Trim() == EndMarker);
        if (end < 0) return false;

        lines.RemoveRange(begin, end - begin + 1);
        File.WriteAllLines(HostsPath, lines, new UTF8Encoding(false));
        return true;
    }

    private static void FlushDns()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("ipconfig", "/flushdns")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
            p?.WaitForExit(1500);
        }
        catch { }
    }

    // ---------- Win+Ctrl+C ----------
    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    private const byte VK_LWIN = 0x5B;
    private const byte VK_CONTROL = 0x11;
    private const byte VK_C = 0x43;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    private static void SendWinCtrlC()
    {
        keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
        keybd_event(VK_CONTROL, 0, 0, UIntPtr.Zero);
        keybd_event(VK_C, 0, 0, UIntPtr.Zero);
        keybd_event(VK_C, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        keybd_event(VK_CONTROL, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }
}