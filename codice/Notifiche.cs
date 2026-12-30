// Isola - notifiche delle app. I messaggi si mostrano e basta: non vengono mai scritti su disco.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace Isola
{
    sealed class Messaggio { public uint Id; public string App = "", Codice = "", Titolo = "", Testo = ""; public Immagine Icona; }

    sealed class Notifiche
    {
        public Action<Messaggio> Nuova; volatile bool acceso; readonly HashSet<uint> viste = new HashSet<uint>(); readonly Dictionary<string, Immagine> icone = new Dictionary<string, Immagine>(); UserNotificationListener ascolto;
        public static readonly bool Prova = Environment.GetEnvironmentVariable("ISOLA_SCHERMO") != null;   // solo per i controlli su un altro monitor
        // Doppioni di avvisi che l'isola mostra gia' per conto suo.
        static readonly string[] salta = { "Windows.SystemToast.DefaultAudioEndpoint", "Windows.SystemToast.AutoPlay" };

        public void Avvia() { if (acceso) return; acceso = true; var t = new Thread(Giro); t.IsBackground = true; t.Start(); }
        public void Ferma() { acceso = false; }
        void Giro()
        {
            // Appena entrati in Windows il servizio delle notifiche puo' non essere pronto: si riprova per un minuto.
            for (int prove = 0; ; prove++) try { ascolto = UserNotificationListener.Current; if (ascolto.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed && ascolto.RequestAccessAsync().X(60000) != UserNotificationListenerAccessStatus.Allowed) { if (prove >= 20) { Dati.Scrivi("Notifiche: accesso negato in Impostazioni di Windows"); return; } if (!acceso) return; Thread.Sleep(3000); continue; } break; }
            catch (Exception e) { if (prove >= 20) { Dati.Errore("accesso notifiche", e); return; } if (!acceso) return; Thread.Sleep(3000); }
            bool primo = true, errore = false; long segno = -1; int giri = 0; FileStream reg = null; string via = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications\wpndatabase.db-wal");
            while (acceso)
            {
                try
                {
                    // Leggere l'elenco costa: si fa solo quando il registro di Windows e' cambiato (e ogni tanto per sicurezza).
                    long ora = 0; try { if (reg == null) reg = new FileStream(via, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1); long c, a, m; GetFileTime(reg.SafeFileHandle, out c, out a, out m); ora = m ^ (reg.Length << 1); } catch { reg = null; }
                    if (primo || ora == 0 || ora != segno || ++giri >= 130) { giri = 0; segno = ora; Leggi(primo); primo = false; if (reg != null && !File.Exists(via)) { reg.Dispose(); reg = null; } }
                    errore = false;
                }
                catch (Exception e) { if (!errore) Dati.Errore("lettura notifiche", e); errore = true; }
                Thread.Sleep(220);
            }
            if (reg != null) reg.Dispose();
        }
        [DllImport("kernel32.dll")] static extern bool GetFileTime(Microsoft.Win32.SafeHandles.SafeFileHandle h, out long c, out long a, out long m);
        void Leggi(bool primo)
        {
            var l = ascolto.GetNotificationsAsync(NotificationKinds.Toast).X(4000); var ids = new HashSet<uint>(); var nuove = new List<UserNotification>(); foreach (var n in l) { ids.Add(n.Id); if (viste.Add(n.Id) && !primo) nuove.Add(n); } viste.IntersectWith(ids);
            foreach (var n in nuove.OrderBy(q => q.CreationTime))
                try
                {
                    if ((DateTimeOffset.Now - n.CreationTime).TotalSeconds > 25) continue; string codice = "", nome = ""; try { codice = n.AppInfo.AppUserModelId; nome = n.AppInfo.DisplayInfo.DisplayName; } catch { } if (salta.Contains(codice) || Riquadri.SpentoDallUtente(codice)) continue;
                    Riquadri.Aggiungi(codice); var b = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric); if (b == null) continue; var t = b.GetTextElements().Select(q => Aiuto.Pulisci(q.Text)).Where(q => q != "").ToList(); if (t.Count == 0) continue;
                    var m = new Messaggio { Id = n.Id, App = nome, Codice = codice, Titolo = t[0], Testo = string.Join("  ", t.Skip(1).Take(2)) }; if (m.Testo == "") { m.Testo = m.Titolo; m.Titolo = nome; } m.Icona = Icona(n, codice); if (acceso && Nuova != null) Nuova(m);
                }
                catch (Exception e) { Dati.Errore("notifica", e); }
        }
        Immagine Icona(UserNotification n, string codice)
        {
            Immagine i; if (icone.TryGetValue(codice, out i)) return i; i = DaCartellaApp(codice);
            if (i == null) try { var by = Musica.Byte(n.AppInfo.DisplayInfo.GetLogo(new Windows.Foundation.Size(96, 96))); if (by != null) i = Immagine.Da(by, 96, false); } catch { }
            icone[codice] = i; return i;
        }
        // Icona dell'app come la mostra il menu Start.
        public static Immagine DaCartellaApp(string codice)
        {
            if (string.IsNullOrEmpty(codice)) return null; IntPtr h = IntPtr.Zero;
            try
            {
                N.IShellItemImageFactory f; Guid g = typeof(N.IShellItemImageFactory).GUID; N.SHCreateItemFromParsingName("shell:AppsFolder\\" + codice, IntPtr.Zero, ref g, out f); if (f.GetImage(new N.SIZE { w = 96, h = 96 }, 0x4, out h) != 0 || h == IntPtr.Zero) return null;
                N.BITMAP b; if (N.GetObject(h, Marshal.SizeOf(typeof(N.BITMAP)), out b) == 0 || b.bpp != 32) return null; int alt = Math.Abs(b.h); var px = new byte[b.w * alt * 4]; N.GetBitmapBits(h, px.Length, px); bool vuota = true; for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { vuota = false; break; } if (vuota) return null;
                int x0 = b.w, y0 = alt, x1 = 0, y1 = 0; for (int y = 0; y < alt; y++) for (int x = 0; x < b.w; x++) if (px[(y * b.w + x) * 4 + 3] > 24) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
                int lato = Math.Max(x1 - x0, y1 - y0) + 1; if (lato >= b.w * 0.9 || lato < 8) return new Immagine(px, b.w, alt);   // toglie il bordo vuoto attorno alle icone piccole
                int cx = (x0 + x1 + 1) / 2, cy = (y0 + y1 + 1) / 2, sx = Math.Max(0, Math.Min(b.w - lato, cx - lato / 2)), sy = Math.Max(0, Math.Min(alt - lato, cy - lato / 2)); var q = new byte[lato * lato * 4]; for (int y = 0; y < lato; y++) Buffer.BlockCopy(px, ((sy + y) * b.w + sx) * 4, q, y * lato * 4, lato * 4); return new Immagine(q, lato, lato);
            }
            catch { return null; }
            finally { if (h != IntPtr.Zero) N.DeleteObject(h); }
        }
        public void Togli(uint id) { ThreadPool.QueueUserWorkItem(delegate { try { ascolto.RemoveNotification(id); } catch { } }); }
        // "Non disturbare" di Windows: 0 spento, 1 acceso a mano, 2 acceso da Windows (schermo intero, schermo duplicato).
        public static int NonDisturbare() { try { ulong n = 0xd83063ea3bf1c75UL; uint c, l = 4096; var b = new byte[4096]; return N.NtQueryWnfStateData(ref n, IntPtr.Zero, IntPtr.Zero, out c, b, ref l) == 0 && l >= 4 ? BitConverter.ToInt32(b, 0) : 0; } catch { return 0; } }
    }

    // Spegne i riquadri di Windows in basso a destra mentre l'isola e' accesa. Prima di toccare qualcosa salva com'era;
    // la "guardia" (un secondo processo) rimette tutto a posto anche se l'isola si chiude male.
    static class Riquadri
    {
        const string Radice = @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"; static readonly object chiave = new object(); static Dictionary<string, string> prima; static string File_ { get { return Dati.File_("riquadri.txt"); } }
        static void Carica() { if (prima != null) return; prima = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); try { if (File.Exists(File_)) foreach (var r in File.ReadAllLines(File_, Encoding.UTF8)) { int i = r.IndexOf('\t'); if (i > 0) prima[r.Substring(i + 1)] = r.Substring(0, i); } } catch { } }
        public static void Spegni() { lock (chiave) { Carica(); try { using (var k = Registry.CurrentUser.OpenSubKey(Radice)) if (k != null) Scendi(k, ""); } catch (Exception e) { Dati.Errore("riquadri", e); } } }
        static void Scendi(RegistryKey k, string via) { if (via != "" && k.ValueCount > 0) Metti(via); foreach (var n in k.GetSubKeyNames()) try { using (var f = k.OpenSubKey(n)) if (f != null) Scendi(f, via == "" ? n : via + "\\" + n); } catch { } }
        static void Metti(string via)
        {
            if (prima.ContainsKey(via)) { using (var k = Registry.CurrentUser.OpenSubKey(Radice + "\\" + via, true)) if (k != null && prima[via] != "0") k.SetValue("ShowBanner", 0, RegistryValueKind.DWord); return; }
            using (var k = Registry.CurrentUser.OpenSubKey(Radice + "\\" + via, true)) { if (k == null) return; var v = k.GetValue("ShowBanner"); string era = v == null ? "-" : Convert.ToInt32(v).ToString(); Directory.CreateDirectory(Dati.Cartella); File.AppendAllText(File_, era + "\t" + via + "\r\n", Encoding.UTF8); prima[via] = era; if (era != "0") k.SetValue("ShowBanner", 0, RegistryValueKind.DWord); }
        }
        public static void Aggiungi(string codice) { if (string.IsNullOrEmpty(codice)) return; lock (chiave) { if (prima == null || !Dati.Si("notifiche", true)) return; try { if (!prima.ContainsKey(codice)) Metti(codice); } catch { } } }
        public static bool SpentoDallUtente(string codice) { lock (chiave) { string v; return prima != null && prima.TryGetValue(codice ?? "", out v) && v == "0"; } }
        public static void Ripristina()
        {
            lock (chiave)
            {
                prima = null; Carica(); if (prima.Count == 0) { prima = null; return; } bool tutto = true;
                foreach (var p in prima) try { using (var k = Registry.CurrentUser.OpenSubKey(Radice + "\\" + p.Key, true)) { if (k == null) continue; if (p.Value == "-") k.DeleteValue("ShowBanner", false); else k.SetValue("ShowBanner", int.Parse(p.Value), RegistryValueKind.DWord); } } catch (Exception e) { tutto = false; Dati.Errore("ripristino riquadro", e); }
                if (tutto) try { File.Delete(File_); } catch { } prima = null;
            }
        }
        public static bool DaRipristinare { get { return File.Exists(File_); } }
    }
}
