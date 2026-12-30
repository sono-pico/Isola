// Isola - che cosa c'e' sotto (finestre, giochi), microfono e webcam in uso, chiavette, attivazione delle finestre.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Isola
{
    enum Sotto { Libero, Finestra, Intero }
    enum Pieno { Niente, Video, Altro }   // che cosa c'e' a schermo intero: un film o un sito, oppure un gioco o altro da non disturbare

    [Guid("D0CEF145-B3F4-4340-A2E5-7A5080CA05CB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMFSensorActivityMonitor { [PreserveSig] int Start(); [PreserveSig] int Stop(); }
    [ComVisible(true), Guid("DE5072EE-DBE3-46DC-8A87-B6F631194751"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFSensorActivitiesReportCallback { [PreserveSig] int OnActivitiesReport(IMFSensorActivitiesReport r); }
    [ComVisible(true), Guid("683F7A5E-4A19-43CD-B1A9-DBF4AB3F7777"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFSensorActivitiesReport { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetActivityReport(int i, out IMFSensorActivityReport r); }
    [ComVisible(true), Guid("3E8C4BE1-A8C2-4528-90DE-2851BDE5FEAD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFSensorActivityReport { [PreserveSig] int GetFriendlyName(IntPtr s, int c, out int w); [PreserveSig] int GetSymbolicLink([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int c, out int w); [PreserveSig] int GetProcessCount(out int n); [PreserveSig] int GetProcessActivity(int i, out IMFSensorProcessActivity a); }
    [ComVisible(true), Guid("39DC7F4A-B141-4719-813C-A7F46162A2B8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMFSensorProcessActivity { [PreserveSig] int GetProcessId(out int p); [PreserveSig] int GetStreamingState([MarshalAs(UnmanagedType.Bool)] out bool s); }

    // Webcam in uso: Windows avvisa quando un programma comincia o smette di usarla. L'isola non la apre mai.
    sealed class Webcam : IMFSensorActivitiesReportCallback
    {
        [DllImport("mfplat.dll")] static extern int MFStartup(int v, int f);
        [DllImport("mfsensorgroup.dll")] static extern int MFCreateSensorActivityMonitor(IMFSensorActivitiesReportCallback c, out IMFSensorActivityMonitor m);
        readonly IMFSensorActivityMonitor mon; readonly Dictionary<string, bool> stato = new Dictionary<string, bool>(); public volatile bool InUso;
        public Webcam() { MFStartup(0x20070, 1); int r = MFCreateSensorActivityMonitor(this, out mon); if (r != 0) throw new COMException("errore " + r.ToString("X")); mon.Start(); }
        public void Ferma() { try { mon.Stop(); } catch { } }
        int IMFSensorActivitiesReportCallback.OnActivitiesReport(IMFSensorActivitiesReport r)
        {
            try
            {
                lock (stato)
                {
                    int n; r.GetCount(out n);
                    for (int i = 0; i < n; i++) { IMFSensorActivityReport a; if (r.GetActivityReport(i, out a) != 0) continue; var nome = new StringBuilder(1024); int w, k; a.GetSymbolicLink(nome, 1024, out w); a.GetProcessCount(out k); bool si = false; for (int j = 0; j < k; j++) { IMFSensorProcessActivity p; bool viva; if (a.GetProcessActivity(j, out p) == 0 && p.GetStreamingState(out viva) == 0 && viva) si = true; } stato[nome.ToString()] = si; }
                    InUso = stato.ContainsValue(true);
                }
            }
            catch { }
            return 0;
        }
    }

    static class Sistema
    {
        static readonly Dictionary<uint, bool> ignorati = new Dictionary<uint, bool>(); static readonly HashSet<string> nomiIgnorati = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "NVIDIA Overlay", "TextInputHost", "GameBar", "ShellExperienceHost", "StartMenuExperienceHost", "SearchHost", "wallpaper32", "wallpaper64", "Isola" };
        static bool Ignorato(IntPtr h) { uint p; N.GetWindowThreadProcessId(h, out p); bool r; if (ignorati.TryGetValue(p, out r)) return r; try { using (var q = Process.GetProcessById((int)p)) r = nomiIgnorati.Contains(q.ProcessName); } catch { r = false; } if (ignorati.Count > 400) ignorati.Clear(); ignorati[p] = r; return r; }

        // Guarda la prima finestra vera che passa sotto la zona dell'isola.
        public static Sotto Guarda(N.RECT mon, N.RECT zona, IntPtr mia1, IntPtr mia2) { IntPtr chi; return Guarda(mon, zona, mia1, mia2, out chi); }
        static Sotto Guarda(N.RECT mon, N.RECT zona, IntPtr mia1, IntPtr mia2, out IntPtr chi)
        {
            var esito = Sotto.Libero; IntPtr piena = IntPtr.Zero;
            N.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (h == mia1 || h == mia2 || !N.IsWindowVisible(h) || N.IsIconic(h)) return true; N.RECT r; if (!N.GetWindowRect(h, out r)) return true; if (r.r <= zona.l || r.l >= zona.r || r.b <= zona.t || r.t >= zona.b) return true;
                int st = N.GetWindowLong(h, -16), ex = N.GetWindowLong(h, -20); if ((ex & 0x20) != 0 || (ex & 0x80) != 0 && !(r.l <= mon.l && r.t <= mon.t && r.r >= mon.r && r.b >= mon.b && (ex & 0x80000) == 0)) { string k0 = N.Classe(h); if (k0 != "Progman" && k0 != "WorkerW") return true; }
                if (N.Velata(h)) return true; string k = N.Classe(h); if (k == "Progman" || k == "WorkerW") return false; if (k == "Shell_TrayWnd" || k == "Shell_SecondaryTrayWnd" || k == "tooltips_class32" || k == "#32768" || Ignorato(h)) return true;
                bool copre = r.l <= mon.l && r.t <= mon.t && r.r >= mon.r && r.b >= mon.b, barra = (st & 0x00C00000) == 0x00C00000, max = (st & 0x01000000) != 0; if (copre && !(max && barra) && !(barra && r.t < mon.t)) { esito = Sotto.Intero; piena = h; return false; }
                // Un riquadro piccolo senza barra del titolo ("premi Esc per uscire" del browser) non basta: si guarda anche che cosa c'e' dietro.
                esito = Sotto.Finestra; return !barra && (long)(r.r - r.l) * (r.b - r.t) * 4 < (long)(mon.r - mon.l) * (mon.b - mon.t);
            }, IntPtr.Zero);
            chi = piena; return esito;
        }

        // Browser e lettori video: a schermo intero fanno vedere un film o un sito, quindi le notifiche escono lo stesso.
        // Tutto il resto (giochi, presentazioni, programmi sconosciuti) non si disturba.
        static readonly HashSet<string> video = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "chrome", "msedge", "firefox", "brave", "opera", "opera_gx", "vivaldi", "chromium", "arc", "zen", "librewolf", "waterfox", "iexplore",
            "vlc", "mpv", "mpvnet", "mpc-hc", "mpc-hc64", "mpc-be", "mpc-be64", "PotPlayer", "PotPlayerMini", "PotPlayerMini64", "KMPlayer", "KMPlayer64", "GOM", "smplayer", "wmplayer", "Microsoft.Media.Player", "Video.UI", "WWAHost", "Netflix", "PrimeVideo", "Disney+", "DisneyPlus", "Plex", "Plex HTPC", "Stremio", "stremio-shell-ng", "kodi", "Spotify" };
        static string NomeDi(IntPtr h)
        {
            uint p; N.GetWindowThreadProcessId(h, out p); string n = Nome(p); if (!string.Equals(n, "ApplicationFrameHost", StringComparison.OrdinalIgnoreCase)) return n;
            // Le app dello Store stanno dentro una cornice di Windows: conta il programma che c'e' dentro.
            IntPtr f = N.FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null); if (f == IntPtr.Zero) return n; N.GetWindowThreadProcessId(f, out p); return Nome(p);
        }
        static string Nome(uint p) { try { using (var q = Process.GetProcessById((int)p)) return q.ProcessName; } catch { return ""; } }
        // Guarda tutti i monitor: basta un gioco su uno per non disturbare.
        public static Pieno AIntero(IntPtr mia1, IntPtr mia2, out string nome)
        {
            var r = Pieno.Niente; string chi = "";
            N.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr m, IntPtr dc, IntPtr q, IntPtr l)
            {
                var i = new N.MONITORINFO { cb = Marshal.SizeOf(typeof(N.MONITORINFO)) }; if (!N.GetMonitorInfo(m, ref i)) return true; int c = (i.mon.l + i.mon.r) / 2; var zona = new N.RECT { l = c - 90, r = c + 90, t = i.mon.t, b = i.mon.t + 35 };
                IntPtr h; if (Guarda(i.mon, zona, mia1, mia2, out h) != Sotto.Intero) return true; string n = NomeDi(h); bool v = video.Contains(n); if (v && r == Pieno.Altro) return true; r = v ? Pieno.Video : Pieno.Altro; chi = n; return true;
            }, IntPtr.Zero); nome = chi; return r;
        }

        // Porta davanti la finestra di uno di questi processi, dal piu' vicino al piu' lontano.
        public static bool PortaDavanti(string pids)
        {
            foreach (var s in (pids ?? "").Split(',')) { uint p; if (!uint.TryParse(s, out p)) continue; IntPtr f = Finestra(p); if (f != IntPtr.Zero) { Davanti(f); return true; } } return false;
        }
        public static bool PortaDavantiNome(params string[] nomi) { foreach (var n in nomi) foreach (var p in Process.GetProcessesByName(n)) using (p) { IntPtr f = Finestra((uint)p.Id); if (f != IntPtr.Zero) { Davanti(f); return true; } } return false; }
        static IntPtr Finestra(uint pid)
        {
            IntPtr r = IntPtr.Zero; N.EnumWindows(delegate(IntPtr h, IntPtr l) { uint q; N.GetWindowThreadProcessId(h, out q); if (q != pid || !N.IsWindowVisible(h) || N.GetWindow(h, 4) != IntPtr.Zero || (N.GetWindowLong(h, -20) & 0x80) != 0 || N.Titolo(h) == "") return true; if (N.Velata(h) && !N.IsIconic(h)) return true; r = h; return false; }, IntPtr.Zero); return r;
        }
        static void Davanti(IntPtr h) { if (N.IsIconic(h)) N.ShowWindow(h, 9); N.SetForegroundWindow(h); }
        public static bool DavantiE(string pids) { uint p; N.GetWindowThreadProcessId(N.GetForegroundWindow(), out p); return p != 0 && (pids ?? "").Split(',').Contains(p.ToString()); }
        public static bool DavantiNome(params string[] nomi) { uint p; N.GetWindowThreadProcessId(N.GetForegroundWindow(), out p); try { using (var q = Process.GetProcessById((int)p)) return nomi.Any(n => string.Equals(n, q.ProcessName, StringComparison.OrdinalIgnoreCase)); } catch { return false; } }

        public static void Apri(string cosa) { var t = new Thread(delegate() { try { Process.Start(new ProcessStartInfo(cosa) { UseShellExecute = true }); } catch (Exception e) { Dati.Errore("apertura", e); } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); }
        public static void ApriApp(string codice, string nome)
        {
            var t = new Thread(delegate()
            {
                try
                {
                    // Se l'app ha gia' una finestra la porta davanti, altrimenti la apre.
                    string corto = (nome ?? "").Split(' ')[0]; if (corto.Length > 2) { foreach (var p in Process.GetProcesses()) using (p) { string n = ""; try { n = p.ProcessName; } catch { } if (!n.StartsWith(corto, StringComparison.OrdinalIgnoreCase)) continue; IntPtr f = Finestra((uint)p.Id); if (f != IntPtr.Zero) { Davanti(f); return; } } }
                    if (!string.IsNullOrEmpty(codice)) Process.Start("explorer.exe", "shell:AppsFolder\\" + codice);
                }
                catch (Exception e) { Dati.Errore("apertura app", e); }
            }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }

        // ---- microfono e webcam ----
        public static Action<bool, bool> InUso; static volatile bool guarda; static int giro;
        public static void GuardaSensori(bool si) { if (guarda == si) return; guarda = si; int g = Interlocked.Increment(ref giro); if (si) { var t = new Thread(delegate() { GiroSensori(g); }); t.IsBackground = true; t.Start(); } }
        static void GiroSensori(int g)
        {
            bool m0 = false, c0 = false, male = false; Webcam w = null; try { w = new Webcam(); } catch (Exception e) { Dati.Scrivi("Webcam: non si puo' sapere se e' in uso (" + e.Message + ")"); }
            while (g == giro)
            {
                try { bool m = Microfoni.InUso(), c = w != null && w.InUso; if (m != m0 || c != c0) { m0 = m; c0 = c; if (InUso != null) InUso(m, c); } male = false; }
                catch (Exception e) { if (!male) Dati.Errore("microfono", e); male = true; Microfoni.Cambiati = true; }
                Thread.Sleep(male ? 5000 : 800);
            }
            if (w != null) w.Ferma(); if (!guarda && InUso != null) InUso(false, false);
        }

        // ---- chiavette e dischi ----
        public static string Unita(IntPtr l) { if (l == IntPtr.Zero || Marshal.ReadInt32(l, 4) != 2) return null; int m = Marshal.ReadInt32(l, 12); for (int i = 0; i < 26; i++) if ((m & (1 << i)) != 0) return (char)('A' + i) + ":"; return null; }
        public static string NomeUnita(string u) { try { var d = new DriveInfo(u); if (!d.IsReady) return ""; string n = string.IsNullOrEmpty(d.VolumeLabel) ? "Chiavetta" : d.VolumeLabel; double gb = d.TotalFreeSpace / 1073741824.0; return n + "|" + (gb >= 10 ? gb.ToString("0") : gb.ToString("0.0")) + " GB liberi"; } catch { return ""; } }
    }
}
