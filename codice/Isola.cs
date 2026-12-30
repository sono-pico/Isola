// Isola - avvio, finestre, ciclo dei fotogrammi, menu del tasto destro.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

[assembly: AssemblyTitle("Isola")]
[assembly: AssemblyProduct("Isola")]
[assembly: AssemblyDescription("Isola dinamica per Windows")]
[assembly: AssemblyVersion("1.5.1.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Isola
{
    static class Programma
    {
        [STAThread]
        static int Main(string[] a)
        {
            string m = a.Length > 0 ? a[0] : "";
            if (m == "--claude") { try { Messaggero.Manda(); } catch { } return 0; }
            if (m == "--guardia" && a.Length > 1) { Guardia(int.Parse(a[1])); return 0; }
            if (m == "--foto" && a.Length > 1) { Foto(a); return 0; }
            if (m == "--calendario") { Calendari(); return 0; }
            if (m == "--ripristina") { if (N.FindWindow(Messaggero.Finestra, null) == IntPtr.Zero) Riquadri.Ripristina(); return 0; }   // usato da chi disinstalla
            IntPtr gia = N.FindWindow(Messaggero.Finestra, null); if (m == "--chiudi") { if (gia != IntPtr.Zero) N.PostMessage(gia, N.WM_APP + 3, IntPtr.Zero, IntPtr.Zero); return 0; }
            bool nuova; using (var unica = new Mutex(true, "Isola.unica", out nuova))
            {
                if (!nuova) { if (gia != IntPtr.Zero) N.PostMessage(gia, N.WM_APP + 2, IntPtr.Zero, IntPtr.Zero); return 0; }
                AppDomain.CurrentDomain.UnhandledException += delegate(object o, UnhandledExceptionEventArgs e) { var x = e.ExceptionObject as Exception; if (x != null) Dati.Errore("generale", x); try { Riquadri.Ripristina(); } catch { } };
                Vai(); GC.KeepAlive(unica);
            }
            return 0;
        }
        [MethodImpl(MethodImplOptions.NoInlining)] static void Vai() { new Finestra().Vai(); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void Foto(string[] a) { Prove.Foto(a); }
        [MethodImpl(MethodImplOptions.NoInlining)] static void Calendari() { Collega.Vai(); }

        // Secondo processo minuscolo: se l'isola muore all'improvviso rimette a posto gli avvisi di Windows.
        static void Guardia(int pid)
        {
            try { using (var p = Process.GetProcessById(pid)) p.WaitForExit(); } catch { }
            for (int i = 0; i < 6; i++) { if (!Riquadri.DaRipristinare) return; Thread.Sleep(400); if (N.FindWindow(Messaggero.Finestra, null) != IntPtr.Zero) return; }
            Riquadri.Ripristina(); Dati.Scrivi("La guardia ha rimesso a posto gli avvisi di Windows");
        }
    }

    sealed class Finestra
    {
        IntPtr vista, tocco; N.WndProc pVista, pTocco; Tela tela; readonly Scena scena = new Scena(); readonly ConcurrentQueue<Action> coda = new ConcurrentQueue<Action>(); readonly Audio audio = new Audio(); readonly Musica musica = new Musica(); readonly Notifiche notifiche = new Notifiche(); readonly Assistenti assistenti = new Assistenti(); readonly Calendario calendario = new Calendario();
        float S = 1; int x0, y0, wpx, hpx, tx, ty, lento = 3; double hz = 60; N.RECT mon, zona; bool gira = true, visibile, rifai, bloccato, muove, fermo = true, traccia, menu, pulito; double ultimo, sonda, cima, snella; string tocchi = ""; int rotella, rotellaX; Demo demo; bool tastiVol; N.WinEvent evento; double trascinaDa; readonly List<Action> dopo = new List<Action>(); IntPtr freccia, mano;

        public void Vai()
        {
            Dati.Scrivi("Avvio"); freccia = N.LoadCursor(IntPtr.Zero, new IntPtr(32512)); mano = N.LoadCursor(IntPtr.Zero, new IntPtr(32649)); try { N.SetPreferredAppMode(1); N.FlushMenuThemes(); } catch { }
            pVista = delegate(IntPtr h, uint m, IntPtr w, IntPtr l) { return N.DefWindowProc(h, m, w, l); }; pTocco = Messaggi; IntPtr inst = N.GetModuleHandle(null);
            var c = new N.WNDCLASSEX { cbSize = Marshal.SizeOf(typeof(N.WNDCLASSEX)), proc = pVista, inst = inst, name = "IsolaVista" }; N.RegisterClassEx(ref c); c.proc = pTocco; c.name = Messaggero.Finestra; c.bg = N.GetStockObject(4); N.RegisterClassEx(ref c); Misure();
            vista = N.CreateWindowEx(N.EX_TOPMOST | N.EX_TRASPARENTE | N.EX_TOOL | N.EX_STRATI | N.EX_NOATTIVA | N.EX_NOREDIR, "IsolaVista", "Isola", N.WS_POPUP, x0, y0, wpx, hpx, IntPtr.Zero, IntPtr.Zero, inst, IntPtr.Zero); N.SetLayeredWindowAttributes(vista, 0, 255, 2);
            tocco = N.CreateWindowEx(N.EX_TOPMOST | N.EX_TOOL | N.EX_STRATI | N.EX_NOATTIVA, Messaggero.Finestra, "Isola", N.WS_POPUP, x0, y0, 10, 10, IntPtr.Zero, IntPtr.Zero, inst, IntPtr.Zero); N.SetLayeredWindowAttributes(tocco, 0, 1, 2); N.WTSRegisterSessionNotification(tocco, 0);
            // Windows avvisa quando si trascina una finestra (l'isola si toglie di mezzo) e quando si cambia finestra.
            evento = delegate(IntPtr k, uint ev, IntPtr h, int ogg, int figlio, uint thr, uint ms) { if (ev == 0xA) { scena.Trascinano = true; trascinaDa = Musica.Adesso; } else if (ev == 0xB) scena.Trascinano = false; scena.Sporca = true; sonda = 0; };
            N.SetWinEventHook(0x3, 0x3, IntPtr.Zero, evento, 0, 0, 2); N.SetWinEventHook(0xA, 0xB, IntPtr.Zero, evento, 0, 0, 2);
            Rifai(); Accendi(); ultimo = Musica.Adesso; Ciclo(); Pulizia();
        }

        // Solo per i controlli (ISOLA_MISURA, ISOLA_SCHERMO=x,y): altro monitor e mouse finto, per provare senza disturbare chi sta usando il PC.
        static readonly N.POINT altroSchermo = Schermo(); static bool finto; static N.POINT puntoFinto;
        static N.POINT Schermo() { var r = new N.POINT(); var p = (Environment.GetEnvironmentVariable("ISOLA_SCHERMO") ?? "").Split(','); int x, y; if (p.Length == 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y)) { r.x = x; r.y = y; } return r; }
        static N.POINT Cursore() { N.POINT p = puntoFinto; if (!finto) N.GetCursorPos(out p); return p; }

        // ---- misure dello schermo principale ----
        string misure = ""; static int Percento() { int p; return int.TryParse(Dati.Leggi("grandezza", "100"), out p) ? p : 100; }
        void Misure()
        {
            IntPtr m = N.MonitorFromPoint(altroSchermo, 1); var i = new N.MONITORINFO { cb = Marshal.SizeOf(typeof(N.MONITORINFO)) }; N.GetMonitorInfo(m, ref i); mon = i.mon; uint dx = 96, dy; try { N.GetDpiForMonitor(m, 0, out dx, out dy); } catch { }
            uint rx = 0, ry = 0; try { if (N.GetDpiForMonitor(m, 2, out rx, out ry) != 0) rx = ry = 0; } catch { } int lar = mon.r - mon.l, alt = mon.b - mon.t; S = Grandezza.Calcola(lar, alt, dx, rx, ry, Percento());
            string g = "Grandezza " + (S / Scena.SCALA).ToString("0.00") + ": schermo " + lar + "x" + alt + ", " + Grandezza.Pollici(lar, alt, rx, ry).ToString("0.0") + " pollici, Windows al " + dx * 100 / 96 + "%, scelta " + Percento() + "%"; if (g != misure) { misure = g; Dati.Scrivi(g); }
            wpx = (int)Math.Round(Scena.CW * S / 2) * 2; hpx = (int)Math.Round(Scena.CH * S); x0 = (mon.l + mon.r) / 2 - wpx / 2; y0 = mon.t; int cx = (mon.l + mon.r) / 2; zona = new N.RECT { l = cx - (int)(118 * S), r = cx + (int)(118 * S), t = mon.t, b = mon.t + (int)(46 * S) };
            IntPtr dc = N.GetDC(IntPtr.Zero); int f = N.GetDeviceCaps(dc, 116); N.ReleaseDC(IntPtr.Zero, dc); hz = f > 20 ? f : 60; lento = Math.Max(1, (int)Math.Round(hz / 66));
        }
        void Rifai()
        {
            rifai = false; via = false; Spegni(); senzaVetro = false; Misure(); N.SetWindowPos(vista, N.IN_CIMA, x0, y0, wpx, hpx, 0x10); if (tela != null) { try { tela.Dispose(); } catch { } tela = null; scena.T = null; }
            try { tela = new Tela(vista, wpx, hpx, S); scena.T = tela; } catch (Exception e) { Dati.Errore("scheda video", e); tela = null; } tocchi = ""; scena.Sporca = true;
        }

        // ---- servizi: ognuno lavora per conto suo e passa i dati al ciclo principale ----
        public void Sul(Action a) { coda.Enqueue(a); N.PostMessage(tocco, N.WM_APP, IntPtr.Zero, IntPtr.Zero); }
        void Smaltisci() { Action a; while (coda.TryDequeue(out a)) try { a(); } catch (Exception e) { Dati.Errore("aggiornamento", e); } }
        void Accendi()
        {
            scena.Fai = Esegui; scena.Minuti = Math.Max(1, Math.Min(180, int.Parse("0" + Dati.Leggi("minuti", "5")))); Riprendi();
            audio.Cambiato = delegate(float v, bool m) { Sul(delegate { if (demo == null) scena.NuovoVolume(v, m); }); }; audio.Dispositivo = delegate(string n, bool su, bool cuffia, int forma) { Sul(delegate { if (scena.ConSistema && demo == null) scena.Dispositivo(n, su, cuffia ? 0xE7F6 : 0xE7F5, cuffia ? su ? "Collegate" : "Scollegate" : su ? "Collegata" : "Scollegata"); }); };
            audio.Uscita = delegate(float v, bool m) { Sul(delegate { if (demo == null) { scena.PrimoVolume(v, m); scena.Sporca = true; } }); };   // la barra riparte dal livello giusto, senza comparire
            try { audio.Avvia(); scena.PrimoVolume(audio.Volume, audio.Muto); } catch (Exception e) { Dati.Errore("audio", e); }
            musica.Nuovo = delegate(StatoMusica b) { Sul(delegate { if (demo != null) demo.Vero = b; else scena.NuovoBrano(b); }); };
            notifiche.Nuova = delegate(Messaggio m) { Sul(delegate { if (!bloccato && demo == null && (Notifiche.Prova || !Zitto())) scena.Notifica(m); }); };
            assistenti.Cambiati = delegate(List<Lavoro> l, List<Limite> q) { Sul(delegate { if (demo != null) { demo.Lavori = l; return; } foreach (var x in l) if (x.Stato == Umore.Lavora) scena.TogliAvviso("chat:" + x.Id); foreach (var x in scena.Lavori) if (x.Stato == Umore.Aspetta && !l.Any(z => z.Id == x.Id)) scena.TogliAvviso("chat:" + x.Id); scena.Lavori = l; scena.Limiti = q; scena.Sporca = true; }); };
            assistenti.Avviso = delegate(Lavoro l) { Sul(delegate { if (demo != null || !scena.ConClaude) return; Action fai = delegate { scena.Assistente(l, StaGuardando(l)); }; if (bloccato) dopo.Add(fai); else fai(); }); };
            scena.Zitta = delegate { return scena.Fondo != Sotto.Intero && Zitto(); };   // a schermo intero Windows lo accende da solo: li' l'avviso esce lo stesso
            scena.Impegni = new Agenda { Collegata = true, Attende = true }; calendario.Nuova = delegate(Agenda g) { Sul(delegate { if (demo != null) demo.Impegni = g; else scena.Impegni = g; scena.Sporca = true; }); };
            Sistema.InUso = delegate(bool m, bool c) { Sul(delegate { scena.Mic = m; scena.Cam = c; scena.Sporca = true; }); };
            Scelte(); if (!Dati.Si("ciao", false)) saluta = Musica.Adesso + 1.2;
        }
        double saluta = double.MaxValue;
        // Quando le notifiche devono tacere. Con un film o un sito a schermo intero Windows accende da solo "Non disturbare":
        // quello non conta, conta solo se era gia' acceso prima. Con un gioco si tace sempre.
        bool aMano; double videoAlle = -1000; string muta = "";
        Pieno Schermi(int nd, out string nome)
        {
            nome = ""; if (nd < 2) aMano = nd == 1; if (nd < 2 && scena.Fondo != Sotto.Intero) return Pieno.Niente;
            var p = Sistema.AIntero(vista, tocco, out nome); if (p == Pieno.Video) videoAlle = Musica.Adesso; return p;
        }
        bool Zitto()
        {
            int nd = Notifiche.NonDisturbare(); string nome; var p = Schermi(nd, out nome); string perche = "";
            if (p == Pieno.Altro) perche = "a schermo intero c'e' " + nome; else if (nd == 2 && Musica.Adesso - videoAlle < 3 ? aMano : nd != 0) perche = "Non disturbare e' acceso (" + nd + ")";
            if (perche != muta) { muta = perche; if (perche != "") Dati.Scrivi("Notifiche in silenzio: " + perche); } return perche != "";
        }
        void Scelte()
        {
            bool mu = Dati.Si("musica", true), cl = Dati.Si("claude", true), no = Dati.Si("notifiche", true), si = Dati.Si("sistema", true), ca = Dati.Si("calendario", true); int an; scena.Anticipo = int.TryParse(Dati.Leggi("anticipo", "10"), out an) ? an : 10; scena.ConCalendario = ca; scena.ConVetro = Dati.Si("vetro", true); if (ca) calendario.Avvia(); else calendario.Ferma(); scena.ConMusica = mu; scena.ConClaude = cl; scena.ConSistema = si; scena.Sporca = true;
            if (mu) { musica.Avvia(); musica.Rileggi(); } else { musica.Ferma(); scena.NuovoBrano(new StatoMusica()); } if (cl) assistenti.Avvia(); else { assistenti.Ferma(); scena.Lavori = new List<Lavoro>(); } Sistema.GuardaSensori(si);
            if (no) { notifiche.Avvia(); ThreadPool.QueueUserWorkItem(delegate { Riquadri.Spegni(); }); Guardia(); } else { notifiche.Ferma(); ThreadPool.QueueUserWorkItem(delegate { Riquadri.Ripristina(); }); }
        }
        bool guardia; void Guardia() { if (guardia) return; guardia = true; try { using (var p = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--guardia " + Process.GetCurrentProcess().Id) { UseShellExecute = false })) { } } catch (Exception e) { guardia = false; Dati.Errore("guardia", e); } }
        void Pulizia() { if (pulito) return; pulito = true; Onde.Accendi(false); Suona(false); notifiche.Ferma(); musica.Ferma(); assistenti.Ferma(); calendario.Ferma(); audio.Ferma(); Riquadri.Ripristina(); Dati.Scrivi("Chiusura"); Spegni(); if (tela != null) try { tela.Dispose(); } catch { } }

        static readonly string[] Ide = { "Antigravity IDE", "Antigravity", "Code", "Cursor", "Windsurf" };
        static bool Davanti(Lavoro l) { return l.Codex ? l.Dir == "ide" ? Sistema.DavantiNome(Ide) : Sistema.DavantiNome("ChatGPT", "Codex") : Sistema.DavantiE(l.Padri); }
        // Con la finestra della chat davanti basta un cenno, ma solo se l'utente e' li' davvero: se non tocca nulla da mezzo minuto,
        // o se guarda qualcosa a schermo intero mentre la chat e' su un altro monitor, l'avviso esce per intero.
        bool StaGuardando(Lavoro l)
        {
            if (!Davanti(l) || Fermo() > 30) return false; if (scena.Fondo != Sotto.Intero) return true;
            N.RECT r; return N.GetWindowRect(N.GetForegroundWindow(), out r) && r.l < mon.r - 40 && r.r > mon.l + 40 && r.t < mon.b - 40 && r.b > mon.t + 40;
        }
        // Secondi da quando nessuno tocca mouse o tastiera. L'ora dell'ultimo tocco puo' essere qualche millesimo avanti: vale zero.
        static double Fermo() { var q = new N.LASTINPUT { cb = 8 }; return N.GetLastInputInfo(ref q) ? Math.Max(0, unchecked(Environment.TickCount - (int)q.t)) / 1000.0 : 0; }
        static void Suona(bool si) { try { if (si) N.PlaySound(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + @"\Media\Alarm01.wav", IntPtr.Zero, 0x20000 | 1 | 8 | 2); else N.PlaySound(null, IntPtr.Zero, 0); } catch { } }
        void Esegui(string cosa, object o)
        {
            if (demo != null && cosa != "sveglia" && cosa != "volume") { if (cosa == "suona") demo.Vero = scena.Brano; if (cosa != "timer") return; }
            switch (cosa)
            {
                case "suona": musica.SuonaPausa(); break; case "dopo": musica.Avanti(); break; case "prima": musica.Indietro(); break; case "casuale": musica.Casuale(); break; case "ripeti": musica.Ripeti(); break; case "vai": musica.Vai((double)o); break;
                case "spotify": scena.Chiudi(); if (scena.Brano.Presente && !scena.Brano.Spotify) { Sistema.ApriApp(scena.Brano.App, ""); break; } if (!Sistema.PortaDavantiNome("Spotify")) Sistema.Apri("spotify:"); break;
                case "volume": audio.Regola((float)o); if (demo == null) scena.TastoVolume(); break; case "sveglia": Suona((bool)o); break;
                case "chat": { var l = (Lavoro)o; scena.Chiudi(); scena.TogliAvviso("chat:" + l.Id); if (l.Codex) { if (l.Dir != "ide" || !Sistema.PortaDavantiNome(Ide)) Sistema.PortaDavantiNome("ChatGPT", "Codex"); } else if (!Sistema.PortaDavanti(l.Padri)) Sistema.PortaDavantiNome(Ide); break; }
                case "notifica": { var m = (Messaggio)o; Sistema.ApriApp(m.Codice, m.App); notifiche.Togli(m.Id); break; }
                case "agenda": calendario.Rinfresca(); break; case "copri": calendario.Copri((int)o); break; case "collega": Collegamenti(); break;
                case "giornata": { int g = (int)o; string s = scena.Impegni.Di(g).Select(q => q.Sito).FirstOrDefault(q => q != "") ?? scena.Impegni.Sito; scena.Chiudi(); if (s != "") Sistema.Apri(Fonte.Pagina(s, Agenda.Data(g))); break; }
                case "timer": Dati.Salva("minuti", scena.Minuti.ToString()); if (demo == null) { var k = scena.Conto; Dati.Salva("timer", !k.Attivo ? "" : (k.Pausa ? "p" : "a") + "|" + (long)k.Durata + "|" + (k.Pausa ? ((long)(k.Resto * 1000)).ToString() : DateTime.UtcNow.AddSeconds(k.Rimane).Ticks.ToString())); } break;
            }
        }
        // La finestra per collegare un calendario e' un altro processo: quando si chiude non resta nulla in memoria.
        void Collegamenti() { scena.Chiudi(); try { using (var p = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--calendario") { UseShellExecute = false })) N.AllowSetForegroundWindow(p.Id); } catch (Exception e) { Dati.Errore("finestra del calendario", e); } }
        // Se l'isola viene riavviata con un timer in corso, riparte da dove era.
        void Riprendi()
        {
            var p = Dati.Leggi("timer", "").Split('|'); long d, v; if (p.Length != 3 || !long.TryParse(p[1], out d) || !long.TryParse(p[2], out v)) return; var k = scena.Conto; if (p[0] == "p") { k.Parti(d); k.Resto = v / 1000.0; k.Pausa = true; return; }
            double r = (new DateTime(v, DateTimeKind.Utc) - DateTime.UtcNow).TotalSeconds; if (r > 0.5) { k.Parti(d); k.Fine = Musica.Adesso + r; } else Dati.Salva("timer", "");
        }

        // ---- vetro ----
        // Finche' il vetro serve, l'isola non compare in catture e registrazioni dello schermo: altrimenti vedrebbe se stessa.
        Vetro vetro; double vetroAlle, vetroFino; bool senzaVetro;
        void Lastra(double t)
        {
            if (scena.VetroServe && !bloccato && !senzaVetro && tela != null) { vetroFino = t + 2; if (vetro == null) { N.SetWindowDisplayAffinity(vista, 0x11); vetro = new Vetro(tela, mon, x0 - mon.l, y0 - mon.t); vetroAlle = 0; } } else if (vetro != null && t > vetroFino) Spegni();
            if (vetro == null || t < vetroAlle) return; vetroAlle = t + (scena.VetroVisibile ? 0.011 : 0.1); bool n = vetro.Aggiorna(t); scena.VetroPronto = vetro.Pronto; if (vetro.Rotto) { senzaVetro = true; Spegni(); return; } if (n && scena.VetroVisibile) scena.Sporca = true;
        }
        void Spegni() { if (vetro == null) return; vetro.Dispose(); vetro = null; scena.VetroPronto = false; N.SetWindowDisplayAffinity(vista, 0); }

        // ---- ciclo dei fotogrammi ----
        void Ciclo()
        {
            while (gira)
            {
                N.MSG m; while (N.PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { if (m.m == 0x12) { gira = false; break; } N.TranslateMessage(ref m); N.DispatchMessage(ref m); } if (!gira) break;
                double t = Preparo(); if (Serve(t)) { if (tela == null) { Thread.Sleep(200); continue; } if (!Pronta(t, 100)) continue; Fotogramma(); continue; }
                // A schermo bloccato non si disegna, ma un timer che scade deve suonare lo stesso.
                if (bloccato && (scena.Sporca || t >= scena.Prossimo)) scena.Passo(0.005);
                fermo = true; double q = Math.Min(sonda, scena.Prossimo) - t; if (vetro != null) q = Math.Min(q, Math.Max(0.001, vetroAlle - t)); else if (scena.Aperta) q = Math.Min(q, 0.03); else if (scena.Ora == Forma.Linea) q = Math.Min(q, 0.045); N.MsgWaitForMultipleObjectsEx(0, null, (uint)Aiuto.Tra(Math.Ceiling(q * 1000), 1, 250), 0x4FF, 4);
            }
        }
        // La scheda video da' un via libera per ogni fotogramma consegnato. Se il fotogramma poi non si disegna (isola nascosta) il via libera
        // resta valido: riaspettarlo la bloccherebbe per sempre. Se non arriva per qualche secondo si riparte da capo con la scheda video.
        bool via; double attesaDa;
        bool Pronta(double t, uint ms)
        {
            if (via) return true; uint r = ms == 0 ? N.WaitForSingleObject(tela.Attesa, 0) : N.MsgWaitForMultipleObjectsEx(1, new[] { tela.Attesa }, ms, 0x4FF, 4); if (r == 0) { via = true; attesaDa = 0; return true; }
            if (attesaDa == 0) attesaDa = t; else if (t - attesaDa > 4) { attesaDa = t + 26; rifai = true; } return false;
        }
        double Preparo()
        {
            Smaltisci(); double t = Musica.Adesso; if (t >= sonda) { sonda = t + 0.25; try { Sonda(t); } catch (Exception e) { Dati.Errore("sonda", e); } } if (rifai || (tela == null && t > snella)) { snella = t + 2; Rifai(); }
            if (scena.Ora == Forma.Linea && !menu) { var p = Cursore(); float x = (p.x - x0) / S, y = (p.y - y0) / S; if (Scena.SullaLinea(x, y) && N.GetAsyncKeyState(1) >= 0) { if (!scena.Dentro) scena.Topo(x, y); } else if (scena.Dentro) scena.Fuori(); }
            Lastra(t);
            if (scena.Aperta && !menu && (N.GetAsyncKeyState(1) < 0 || N.GetAsyncKeyState(2) < 0 || N.GetAsyncKeyState(4) < 0) && !Sopra()) scena.ClicFuori(); return t;
        }
        bool Serve(double t) { return !bloccato && (muove || scena.Anima || scena.Sporca || t >= scena.Prossimo); }
        void Fotogramma()
        {
            double t = Musica.Adesso, dt = fermo ? 1 / hz : Aiuto.Tra(t - ultimo, 0.0005, 1 / 30.0); if (misura != null) Misura(t); ultimo = t; fermo = false; bool m = scena.Passo(dt); muove = m;
            if (scena.Invisibile) { scena.Anima = false; muove = false; if (visibile) { visibile = false; N.ShowWindow(vista, 0); N.ShowWindow(tocco, 0); } Onde.Accendi(false); return; }
            try { scena.Disegna(tela); tela.Finisci(m ? 1 : scena.Anima ? lento : 1); via = false; } catch (SharpDX.SharpDXException e) { Dati.Errore("disegno", e); rifai = true; return; }
            if (!visibile) { visibile = true; N.SetWindowPos(vista, N.IN_CIMA, 0, 0, 0, 0, 0x13 | 0x40); N.SetWindowPos(tocco, N.IN_CIMA, 0, 0, 0, 0, 0x13 | 0x40); } Tocchi(); Onde.Accendi(scena.OndeVisibili);
        }
        // Solo per i controlli (variabile ISOLA_MISURA): fluidita' vera dei movimenti e lavoro del processore, scritti nel diario.
        readonly List<double> misura = Environment.GetEnvironmentVariable("ISOLA_MISURA") == "1" ? new List<double>() : null; int disegni; double misuraDa; TimeSpan cpuDa;
        void Misura(double t)
        {
            disegni++; if (!fermo && muove) misura.Add((t - ultimo) * 1000); if (t - misuraDa < 5) return; var cpu = Process.GetCurrentProcess().TotalProcessorTime; double sec = t - misuraDa; misura.Sort();
            if (misuraDa > 0) Dati.Scrivi("misura " + scena.Ora + ": disegni/s " + (disegni / sec).ToString("0.0") + ", processore " + ((cpu - cpuDa).TotalMilliseconds / sec / 10).ToString("0.0") + "% di un core, memoria " + Process.GetCurrentProcess().PrivateMemorySize64 / 1048576 + " MB" + (misura.Count < 20 ? "" : ", in movimento: " + misura.Count + " fotogrammi, mediana " + misura[misura.Count / 2].ToString("0.00") + " ms, 99% " + misura[(int)(misura.Count * 0.99)].ToString("0.00") + ", max " + misura[misura.Count - 1].ToString("0.0")));
            misura.Clear(); disegni = 0; misuraDa = t; cpuDa = cpu;
        }
        // Ogni quarto di secondo: che finestra c'e' sotto, mouse uscito, posto in primo piano.
        void Sonda(double t)
        {
            string chi; Schermi(Notifiche.NonDisturbare(), out chi);
            var f = Sistema.Guarda(mon, zona, vista, tocco); if (f != scena.Fondo && !menu) { scena.Fondo = f; scena.Sporca = true; } if ((traccia || (misura == null || finto) && scena.Dentro) && scena.Ora != Forma.Linea && !Sopra() && N.GetAsyncKeyState(1) >= 0) { traccia = false; scena.Fuori(); }
            if (t >= cima && visibile) { cima = t + 2; N.SetWindowPos(vista, N.IN_CIMA, 0, 0, 0, 0, 0x13); N.SetWindowPos(tocco, N.IN_CIMA, 0, 0, 0, 0, 0x13); } if (snella == 0 && t > 8) { snella = t; GC.Collect(); N.SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, new IntPtr(-1), new IntPtr(-1)); }
            if (scena.Trascinano && t - trascinaDa > 1 && N.GetAsyncKeyState(1) >= 0) { scena.Trascinano = false; scena.Sporca = true; }
            // I tasti del volume passano dall'isola, cosi' non compare anche la barra di Windows. A schermo intero tornano a Windows.
            bool v = scena.ConSistema && f != Sotto.Intero; if (v != tastiVol) { tastiVol = v; for (int i = 0; i < 3; i++) if (v) N.RegisterHotKey(tocco, 10 + i, 0, 0xADu + (uint)i); else N.UnregisterHotKey(tocco, 10 + i); }
            if (demo != null && !demo.Passo(t)) FineDemo(); if (demo == null && !bloccato) scena.Promemoria(Fermo()); if (t >= saluta && f != Sotto.Intero && !bloccato) { saluta = double.MaxValue; Dati.Salva("ciao", "1"); scena.Benvenuto(); }   // il primo saluto aspetta che lo schermo sia libero
        }
        bool Sopra() { var p = Cursore(); float x = (p.x - x0) / S, y = (p.y - y0) / S; foreach (var r in scena.Tocco()) if (x >= r.X && x < r.X + r.W && y >= r.Y && y < r.Y + r.H) return true; return false; }
        // La zona che sente il mouse ha la stessa forma dell'isola: tutto il resto dello schermo resta cliccabile.
        void Tocchi()
        {
            var l = scena.Tocco(); string f = string.Join(";", l.Select(r => r.X + "," + r.Y + "," + r.W + "," + r.H)); if (f == tocchi) return; tocchi = f; if (l.Count == 0) { N.ShowWindow(tocco, 0); return; }
            float a = l.Min(r => r.X), b = l.Min(r => r.Y), c = l.Max(r => r.X + r.W), d = l.Max(r => r.Y + r.H); b = Math.Max(b, 0); tx = x0 + (int)Math.Floor(a * S); ty = y0 + (int)Math.Floor(b * S); int w = (int)Math.Ceiling((c - a) * S), h = (int)Math.Ceiling((d - b) * S); IntPtr tot = N.CreateRoundRectRgn(0, 0, 0, 0, 0, 0);
            foreach (var r in l) { int rl = (int)Math.Round((r.X - a) * S), rt = (int)Math.Round((r.Y - b) * S), rr = (int)Math.Round((r.X + r.W - a) * S), rb = (int)Math.Round((r.Y + r.H - b) * S), q = (int)(r.R * 2 * S); IntPtr g = N.CreateRoundRectRgn(rl, rt, rr + 1, rb + 1, q, q); N.CombineRgn(tot, tot, g, 2); N.DeleteObject(g); }
            N.SetWindowPos(tocco, N.IN_CIMA, tx, ty, w, h, 0x10 | 0x40); N.SetWindowRgn(tocco, tot, false);
        }

        // ---- messaggi di Windows ----
        IntPtr Messaggi(IntPtr h, uint m, IntPtr w, IntPtr l)
        {
            try
            {
                switch (m)
                {
                    case 0x200: if (!traccia) { traccia = true; var e = new N.TRACKMOUSEEVENT { cb = Marshal.SizeOf(typeof(N.TRACKMOUSEEVENT)), f = 2, h = h }; N.TrackMouseEvent(ref e); } scena.Topo(Px(l), Py(l)); return IntPtr.Zero;
                    case 0x2A3: traccia = false; if (!menu && !finto) scena.Fuori(); return IntPtr.Zero;
                    case 0x201: case 0x203: N.SetCapture(h); scena.Giu(Px(l), Py(l)); return IntPtr.Zero;
                    case 0x202: N.ReleaseCapture(); scena.Su(Px(l), Py(l)); return IntPtr.Zero;
                    case 0x205: Menu(); return IntPtr.Zero;
                    case 0x20A: rotella += (short)(w.ToInt64() >> 16); if (Math.Abs(rotella) >= 60) { int p = rotella / 60; rotella -= p * 60; scena.Rotella(Math.Abs(p) >= 2 ? p / 2 : p); } return IntPtr.Zero;
                    case 0x20E: rotellaX += (short)(w.ToInt64() >> 16); if (Math.Abs(rotellaX) >= 120) { int p = rotellaX / 120; rotellaX -= p * 120; scena.RotellaX(p); } return IntPtr.Zero;
                    case 0x20: N.SetCursor(scena.SuTasto ? mano : freccia); return new IntPtr(1);
                    case 0x21: return new IntPtr(3);
                    case N.WM_COPYDATA: { string s = Messaggero.Ricevi(l); if (s != null) assistenti.Messaggio(s); return new IntPtr(1); }
                    case N.WM_APP: if (menu) Smaltisci(); return IntPtr.Zero;
                    case N.WM_APP + 2: scena.Benvenuto(); return IntPtr.Zero;
                    case N.WM_APP + 3: gira = false; N.PostQuitMessage(0); return IntPtr.Zero;
                    case N.WM_APP + 4: Collegato(w.ToInt64() == 1); return IntPtr.Zero;
                    case N.WM_APP + 9: if (misura != null) { finto = w.ToInt64() != 0; puntoFinto = new N.POINT { x = (short)(l.ToInt64() & 0xFFFF), y = (short)((l.ToInt64() >> 16) & 0xFFFF) }; } return IntPtr.Zero;
                    case N.WM_APP + 10: if (misura != null && tela != null) Prove.Salva(tela, System.IO.Path.Combine(System.IO.Path.GetTempPath(), "isola-prova.png")); return IntPtr.Zero;   // il vetro non si puo' fotografare da fuori
                    case 0x113: if (menu) { double t = Preparo(); if (Serve(t) && tela != null && Pronta(t, 0)) Fotogramma(); } return IntPtr.Zero;
                    case 0x312: { int k = w.ToInt32() - 10; if (k == 0) audio.InvertiMuto(); else audio.Regola(k == 1 ? -0.02f : 0.02f); if (demo == null) scena.TastoVolume(); return IntPtr.Zero; }
                    case 0x219: Chiavetta(w.ToInt64(), l); return new IntPtr(1);
                    case 0x7E: case 0x2E0: rifai = true; scena.Sporca = true; return IntPtr.Zero;
                    case 0x2B1: if (w.ToInt64() == 7) { bloccato = true; Onde.Accendi(false); } else if (w.ToInt64() == 8) { bloccato = false; rifai = true; scena.Sporca = true; foreach (var a in dopo) a(); dopo.Clear(); musica.Rileggi(); } return IntPtr.Zero;
                    case 0x11: return new IntPtr(1);
                    case 0x16: if (w != IntPtr.Zero) Pulizia(); return IntPtr.Zero;
                }
            }
            catch (Exception e) { Dati.Errore("messaggio " + m.ToString("X"), e); }
            return N.DefWindowProc(h, m, w, l);
        }
        // La finestra dei calendari avvisa quando ne e' stato aggiunto (o tolto) uno.
        void Collegato(bool nuovo)
        {
            if (nuovo && !Dati.Si("calendario", true)) { Dati.Salva("calendario", "1"); Scelte(); } calendario.Rileggi(); if (nuovo && demo == null) scena.Dispositivo("Calendario", true, 0xE787, "Collegato", delegate { scena.Apri(Pagina.Ora); });
        }
        float Px(IntPtr l) { return ((short)(l.ToInt64() & 0xFFFF) + tx - x0) / S; }
        float Py(IntPtr l) { return ((short)((l.ToInt64() >> 16) & 0xFFFF) + ty - y0) / S; }
        void Chiavetta(long w, IntPtr l)
        {
            if (!scena.ConSistema || (w != 0x8000 && w != 0x8004)) return; string u = Sistema.Unita(l); if (u == null) return; if (w == 0x8004) { scena.Dispositivo("Chiavetta", false, 0xE88E, "Scollegata"); return; }
            ThreadPool.QueueUserWorkItem(delegate { string n = ""; for (int i = 0; i < 8 && n == ""; i++) { Thread.Sleep(350); n = Sistema.NomeUnita(u); } if (n == "") return; var p = n.Split('|'); Sul(delegate { scena.Dispositivo(p[0], true, 0xE88E, p[1]); }); });
        }

        // ---- menu del tasto destro ----
        void Menu()
        {
            if (menu) return; menu = true; IntPtr prima = N.GetForegroundWindow(), m = N.CreatePopupMenu(); Action<int, string, bool> voce = delegate(int id, string s, bool si) { N.AppendMenu(m, si ? 8u : 0u, new IntPtr(id), s); }; Action riga = delegate { N.AppendMenu(m, 0x800, IntPtr.Zero, null); };
            voce(1, "Musica", Dati.Si("musica", true)); voce(2, "Claude e Codex", Dati.Si("claude", true)); voce(3, "Notifiche delle app", Dati.Si("notifiche", true)); voce(4, "Volume, cuffie e microfono", Dati.Si("sistema", true)); voce(8, "Calendario", Dati.Si("calendario", true)); riga(); voce(5, "Musica anche da YouTube e altri", Dati.Si("altri", false)); voce(10, "Effetto vetro", Dati.Si("vetro", true));
            IntPtr quando = N.CreatePopupMenu(); foreach (int q in new[] { 5, 10, 15, 30, 60, 0 }) { if (q == 0) N.AppendMenu(quando, 0x800, IntPtr.Zero, null); N.AppendMenu(quando, scena.Anticipo == q ? 8u : 0u, new IntPtr(100 + q), q == 0 ? "Mai" : q == 60 ? "1 ora prima" : q + " minuti prima"); } N.AppendMenu(m, scena.ConCalendario ? 0x10u : 0x11u, quando, "Avviso prima degli impegni");
            IntPtr quanto = N.CreatePopupMenu(); for (int i = 0; i < Grandezza.Scelte.Length; i++) N.AppendMenu(quanto, Percento() == Grandezza.Scelte[i] ? 8u : 0u, new IntPtr(200 + Grandezza.Scelte[i]), Grandezza.Nomi[i]); N.AppendMenu(m, 0x10u, quanto, "Grandezza"); riga();
            voce(9, "Collega un calendario\u2026", false); voce(6, demo == null ? "Fammi vedere tutto" : "Ferma la dimostrazione", false); voce(7, "Chiudi l'isola", false);
            N.SetForegroundWindow(tocco); N.SetTimer(tocco, new IntPtr(1), 10, IntPtr.Zero); var p = Cursore(); int c = N.TrackPopupMenuEx(m, 0x100 | 0x2, p.x, p.y, tocco, IntPtr.Zero); N.KillTimer(tocco, new IntPtr(1)); N.DestroyMenu(m); menu = false; if (prima != IntPtr.Zero) N.SetForegroundWindow(prima); if (!Sopra()) { traccia = false; scena.Fuori(); }
            string k = c == 1 ? "musica" : c == 2 ? "claude" : c == 3 ? "notifiche" : c == 4 ? "sistema" : c == 5 ? "altri" : c == 8 ? "calendario" : c == 10 ? "vetro" : ""; if (k != "") { Dati.Salva(k, Dati.Si(k, k != "altri") ? "0" : "1"); Scelte(); } else if (c == 6) { if (demo == null) IniziaDemo(); else FineDemo(); } else if (c == 9) Collegamenti(); else if (c > 200) { Dati.Salva("grandezza", (c - 200).ToString()); rifai = true; scena.Apri(Pagina.Ora); }   // si apre, cosi' si vede subito com'e'
            else if (c >= 100) { Dati.Salva("anticipo", (c - 100).ToString()); scena.Anticipo = c - 100; } else if (c == 7) { gira = false; N.PostQuitMessage(0); }
        }
        void IniziaDemo() { scena.Chiudi(); demo = new Demo(scena, Musica.Adesso); }
        void FineDemo() { if (demo == null) return; var d = demo; demo = null; d.Fine(); musica.Rileggi(); scena.PrimoVolume(audio.Volume, audio.Muto); }
    }

    // "Fammi vedere tutto": una scena alla volta, con dati finti che non toccano quelli veri.
    sealed class Demo
    {
        readonly Scena s; readonly double t0; int n; public StatoMusica Vero; public List<Lavoro> Lavori; public Agenda Impegni; readonly bool timer; readonly List<KeyValuePair<double, Action>> passi = new List<KeyValuePair<double, Action>>();
        public Demo(Scena sc, double t)
        {
            s = sc; t0 = t; Vero = s.Brano; Lavori = s.Lavori; Impegni = s.Impegni; timer = s.Conto.Attivo; float v = s.Volume; bool m = s.Muto; Immagine wa = null; string cod = "5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App"; try { wa = Notifiche.DaCartellaApp(cod); } catch { }
            var c = new Lavoro { Id = "demo", Titolo = "Sistema il sito", Attivita = "Modifica pagina.html", Stato = Umore.Lavora };
            P(0.2, delegate { s.NuovoVolume(Math.Min(1, v + 0.12f), false); }); P(0.6, delegate { s.NuovoVolume(Math.Min(1, v + 0.24f), false); }); P(1.0, delegate { s.NuovoVolume(Math.Max(0, v - 0.1f), false); }); P(1.4, delegate { s.NuovoVolume(v, m); });
            P(3.2, delegate { s.Dispositivo("AirPods", true, 0xE7F6, "Collegate"); }); P(7, delegate { s.Notifica(new Messaggio { App = "WhatsApp", Codice = "", Titolo = "Marco", Testo = "Domani sera ci sei? Ho prenotato per le\u00a021, passo a prenderti io.", Icona = wa }); });
            P(13, delegate { c.Inizio = Musica.Adesso - 72; s.Lavori = new List<Lavoro> { c }; s.Sporca = true; }); P(16.5, delegate { c.Stato = Umore.Aspetta; c.Domanda = "Vuoi che pubblichi subito il sito?"; s.Sporca = true; s.Assistente(c.Copia(), false); }); P(22, delegate { s.TogliAvviso("chat:demo"); c.Stato = Umore.Lavora; s.Sporca = true; }); P(24, delegate { c.Stato = Umore.Finito; c.Cambio = Musica.Adesso; c.Durata = 184; s.Sporca = true; s.Assistente(c.Copia(), false); });
            if (!timer) { P(30.5, delegate { s.Conto.Parti(5); s.Sporca = true; }); P(39, delegate { s.TogliAvviso("timer"); }); P(39.3, delegate { s.Conto.Scaduto = false; }); }
            // L'avviso di un impegno finto, poi il clic che apre il calendario.
            P(39.5, delegate { s.Impegni = Finti(); }); P(40, delegate { s.Imminente(Prossimo); }); P(45.5, delegate { s.Apri(Pagina.Ora); s.Sfoglia(Agenda.Num(Prossimo.Da) - Agenda.Num(s.Orario())); }); P(47.8, delegate { s.Sfoglia(1); }); P(49.4, delegate { s.Apri(Pagina.Musica); }); P(51, delegate { s.Sfoglia(-1); }); P(52.5, delegate { s.Apri(Pagina.Timer); }); P(55.5, delegate { s.Apri(Pagina.Claude); }); P(59, delegate { s.Chiudi(); }); P(60, delegate { });
        }
        Impegno Prossimo;
        // Il primo impegno sta per cominciare. Gli altri cadono sempre a ore credibili, anche se la dimostrazione parte di sera o di notte: quello che non sta piu' in giornata passa a domani.
        Agenda Finti()
        {
            DateTime ora = s.Orario(), q = ora.Date.AddMinutes(Math.Ceiling((ora.TimeOfDay.TotalMinutes + 5) / 5) * 5), d = q.Date, domani = d.AddDays(1), fine = q.AddHours(1), b = q.AddHours(2); int n = Agenda.Num(d); var g = new Agenda { Da = n - 45, A = n + 400, Collegata = true };
            bool giorno = q.Hour >= 8 && q.Hour < 19; if (fine > domani) fine = domani; if (b < d.AddHours(9)) b = d.AddHours(10.5); else if (b > d.AddHours(17)) b = domani.AddHours(10.5);
            Prossimo = new Impegno { Titolo = giorno ? "Riunione con il gruppo" : "Chiamata con il gruppo", Luogo = giorno ? "Sala 2" : "Meet", Da = q, A = fine, Colore = Fonte.Chiara(0x5E9CFF) };
            foreach (var i in new[] { Prossimo, new Impegno { Titolo = "Dentista", Luogo = "Via Roma 12", Da = b, A = b.AddMinutes(45), Colore = Fonte.Chiara(0xFF9F0A) }, new Impegno { Titolo = "Compleanno di Giulia", Da = domani, A = domani.AddDays(1), Intero = true, Colore = Fonte.Chiara(0xFF6482) }, new Impegno { Titolo = "Palestra", Da = domani.AddHours(18), A = domani.AddHours(19.5), Colore = Fonte.Chiara(0x30D158) } }) g.Metti(i); g.Ordina(); return g;
        }
        void P(double q, Action a) { passi.Add(new KeyValuePair<double, Action>(q, a)); }
        public bool Passo(double t) { while (n < passi.Count && t - t0 >= passi[n].Key) passi[n++].Value(); return n < passi.Count; }
        public void Fine() { s.TogliAvviso("chat:demo"); if (Prossimo != null) s.TogliAvviso("i:" + Prossimo.Da.Ticks + "|" + Prossimo.Titolo); if (!timer) { s.TogliAvviso("timer"); s.Conto.Ferma(); s.Conto.Scaduto = false; } s.Chiudi(); s.Impegni = Impegni; s.Lavori = Lavori ?? new List<Lavoro>(); if (Vero != null) s.NuovoBrano(Vero); s.Sporca = true; }
    }
}
