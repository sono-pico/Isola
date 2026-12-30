// Isola - foto di controllo: disegna le scene fuori schermo, con dati finti e tempo finto, e le salva come immagini.
// Uso: Isola.exe --foto <cartella> [copertina.png] [solo queste scene, separate da virgola] [pixel per unita': 0.75 = grandezza vera, 1.5 = doppia]
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Isola
{
    static class Prove
    {
        sealed class Scatto { public string Nome; public bool Chiaro; public int Colonne = 3; public float Alta = 250, Larga = 470; public double[] Quando; public List<KeyValuePair<double, Action<Scena>>> Eventi = new List<KeyValuePair<double, Action<Scena>>>(); public Scatto Poi(double t, Action<Scena> a) { Eventi.Add(new KeyValuePair<double, Action<Scena>>(t, a)); return this; } }
        static Immagine g, p; static byte[] cop;
        static StatoMusica Brano(string t, string a) { var r = new StatoMusica { Presente = true, Suona = true, Spotify = true, Titolo = t, Artista = a, Chiave = t, Durata = 214, Pos = 83, Letto = Musica.Adesso, Grande = g, Piccola = p }; SharpDX.Mathematics.Interop.RawColor4 x, y; g.Tinte(out x, out y); r.T1 = x; r.T2 = y; return r; }
        static byte[] Finta() { using (var b = new Bitmap(300, 300)) using (var gr = Graphics.FromImage(b)) { using (var l = new LinearGradientBrush(new Rectangle(0, 0, 300, 300), Color.FromArgb(255, 94, 58), Color.FromArgb(60, 30, 140), 60)) gr.FillRectangle(l, 0, 0, 300, 300); using (var s = new SolidBrush(Color.FromArgb(255, 214, 120))) gr.FillEllipse(s, 90, 60, 130, 130); var m = new MemoryStream(); b.Save(m, ImageFormat.Png); return m.ToArray(); } }
        static Lavoro L(string id, string t, Umore u, string att, double da) { return new Lavoro { Id = id, Titolo = t, Stato = u, Attivita = att, Inizio = Musica.Adesso - da, Cambio = Musica.Adesso - 1, Durata = da }; }
        static List<Limite> Lim() { return new List<Limite> { new Limite { Nome = "Limite di 5 ore", Usato = 0.21, Azzera = Ora().Date.AddHours(19.33) }, new Limite { Nome = "Settimanale", Usato = 0.82, Azzera = Ora().Date.AddDays(4) } }; }
        static DateTime Ora() { return new DateTime(2026, 12, 28, 9, 41, 22).AddSeconds(Musica.Adesso - 1000); }

        // Impegni finti per le foto: due oggi, tanti domani, uno a cavallo di Capodanno.
        static Impegno I(string t, int g, double da, double a, int col, string dove) { var d = Ora().Date.AddDays(g); return new Impegno { Titolo = t, Da = d.AddHours(da), A = d.AddHours(a), Intero = a - da >= 24, Colore = Fonte.Chiara(col), Luogo = dove }; }
        static Agenda Impegni(bool pieni)
        {
            int o = Agenda.Num(Ora()); var g = new Agenda { Da = o - 45, A = o + 400, Collegata = true, Sito = "google" }; if (pieni) foreach (var i in new[] { I("Riunione con il gruppo", 0, 9.25, 10.5, 0x5E9CFF, ""), I("Dentista", 0, 15, 15.75, 0xFF9F0A, "Via Roma 12"), I("Colazione", 0, 7.5, 8, 0x30D158, ""), I("Consegna relazione", 1, 0, 24, 0xBF5AF2, ""), I("Palestra", 1, 8, 9.5, 0x30D158, ""), I("Pranzo da mamma, porta il dolce", 1, 13, 15, 0xFF9F0A, ""), I("Calcetto", 1, 19, 20.5, 0x30D158, "Campo sportivo"), I("Cena", 1, 21, 23, 0xFF6482, ""), I("Festa da Giulia", 3, 20, 27, 0xFF6482, "Milano") }) g.Metti(i); g.Ordina(); return g;
        }

        static List<Scatto> Tutti(string icona)
        {
            var r = new List<Scatto>(); Action<string, double[], Action<Scatto>> n = delegate(string nome, double[] q, Action<Scatto> f) { var s = new Scatto { Nome = nome, Quando = q }; f(s); r.Add(s); }; double[] apre = { 0.62, 0.66, 0.70, 0.76, 0.82, 0.90, 1.0, 1.15, 1.9 }; double[] uno = { 1.6 };
            Action<Scena> mus = s => s.NuovoBrano(Brano("Blinding Lights", "The Weeknd")), claude = s => { s.Lavori = new List<Lavoro> { L("a", "Dynamic Island per PC", Umore.Lavora, "Modifica Viste.cs", 252) }; s.Limiti = Lim(); };
            n("riposo", uno, s => { }); n("riposo-chiaro", uno, s => s.Chiaro = true); n("riposo-mic", uno, s => s.Poi(0, q => { q.Mic = true; q.Cam = true; })); n("riposo-mouse", uno, s => s.Poi(0.5, q => q.Topo(Scena.CX, 20)));
            n("c-musica", uno, s => s.Poi(0, mus)); n("c-musica-chiaro", uno, s => { s.Chiaro = true; s.Poi(0, mus); }); n("c-claude", new[] { 1.5, 1.7 }, s => { s.Colonne = 2; s.Poi(0, claude); }); n("c-codex", uno, s => s.Poi(0, q => { var l = L("b", "Sistema la griglia", Umore.Lavora, "", 71); l.Codex = true; q.Lavori = new List<Lavoro> { l }; })); n("c-timer", uno, s => s.Poi(0, q => q.Conto.Parti(272))); n("c-attesa", uno, s => s.Poi(0, q => q.Lavori = new List<Lavoro> { L("a", "x", Umore.Aspetta, "", 30) }));
            n("c-due", uno, s => s.Poi(0, mus).Poi(0, claude)); n("c-due-timer", uno, s => s.Poi(0, mus).Poi(0, q => q.Conto.Parti(272))); n("c-due-codex", uno, s => s.Poi(0, claude).Poi(0, q => { var l = L("b", "Sistema la griglia", Umore.Lavora, "", 71); l.Codex = true; q.Lavori.Add(l); }));
            n("goccia-esce", new[] { 0.62, 0.68, 0.74, 0.80, 0.88, 0.96, 1.05, 1.2, 1.9 }, s => { s.Alta = 60; s.Poi(0, mus).Poi(0.6, claude); }); n("goccia-rientra", new[] { 1.22, 1.26, 1.30, 1.34, 1.40, 1.48, 1.56, 1.7, 2.2 }, s => { s.Alta = 60; s.Poi(0, mus).Poi(0, claude).Poi(1.2, q => q.Lavori = new List<Lavoro>()); });
            n("linea", new[] { 1.4 }, s => { s.Alta = 40; s.Chiaro = true; s.Poi(0, q => q.Fondo = Sotto.Finestra); }); n("linea-musica", uno, s => { s.Alta = 40; s.Chiaro = true; s.Poi(0, mus).Poi(0, q => q.Fondo = Sotto.Finestra); }); n("linea-due", uno, s => { s.Alta = 40; s.Poi(0, mus).Poi(0, claude).Poi(0, q => q.Fondo = Sotto.Finestra); }); n("linea-cresce", new[] { 0.72, 0.76, 0.80, 0.86, 0.94, 1.02, 1.1, 1.3, 1.8 }, s => { s.Alta = 60; s.Chiaro = true; s.Poi(0, mus).Poi(0, q => q.Fondo = Sotto.Finestra).Poi(0.55, q => q.Topo(Scena.CX, 2)); });
            n("volume", new[] { 0.7, 0.8, 1.2 }, s => { s.Alta = 60; s.Poi(0, mus).Poi(0, q => q.PrimoVolume(0.3f, false)).Poi(0.6, q => q.NuovoVolume(0.42f, false)).Poi(0.9, q => q.NuovoVolume(0.64f, false)); }); n("volume-muto", new[] { 1.2 }, s => { s.Alta = 60; s.Poi(0, q => q.PrimoVolume(0.3f, false)).Poi(0.6, q => q.NuovoVolume(0.3f, true)); });
            var wa = Notifiche.DaCartellaApp(icona); Func<string, string, Messaggio> msg = (a, b) => new Messaggio { App = "WhatsApp", Codice = "w", Titolo = a, Testo = b, Icona = wa };
            n("a-notifica", apre, s => { s.Alta = 120; s.Poi(0, mus).Poi(0.6, q => q.Notifica(msg("Marco", "Stasera ci sei? Ho prenotato per le 21, passo a prenderti io verso le otto e mezza."))); }); n("a-notifica-corta", uno, s => s.Poi(0.2, q => q.Notifica(msg("Giulia Ferrari", "Arrivo tra 5 minuti")))); n("a-notifica-senza", uno, s => s.Poi(0.2, q => q.Notifica(new Messaggio { App = "Discord", Codice = "d", Titolo = "#generale", Testo = "Marco: chi gioca stasera?" }))); n("a-notifica-mouse", uno, s => s.Poi(0.2, q => q.Notifica(msg("Giulia Ferrari", "Arrivo tra 5 minuti"))).Poi(1.0, q => q.Topo(Scena.CX, 40)));
            n("a-finito", new[] { 0.66, 0.74, 0.84, 1.0, 1.25, 1.9 }, s => { s.Alta = 110; s.Poi(0, claude).Poi(0.6, q => { q.Lavori = new List<Lavoro>(); q.Assistente(L("a", "Dynamic Island per PC", Umore.Finito, "", 252), false); }); }); n("a-finito-qui", new[] { 1.0 }, s => s.Poi(0.4, q => q.Assistente(L("a", "x", Umore.Finito, "", 252), true))); n("a-codex", uno, s => s.Poi(0.4, q => { var l = L("b", "Sistema la griglia delle foto", Umore.Finito, "", 71); l.Codex = true; q.Assistente(l, false); }));
            n("a-attesa", uno, s => s.Poi(0.2, q => { var l = L("a", "Dynamic Island per PC", Umore.Aspetta, "", 71); l.Domanda = "Dove la vuoi?"; q.Assistente(l, false); })); n("a-attesa-lunga", uno, s => s.Poi(0.2, q => { var l = L("a", "Dynamic Island per PC", Umore.Aspetta, "", 71); l.Domanda = "Cosa deve succedere quando apri una finestra a tutto schermo, per esempio un gioco o un film, mentre arriva un messaggio?"; q.Assistente(l, false); })); n("a-errore", uno, s => s.Poi(0.2, q => { var l = L("a", "Dynamic Island per PC", Umore.Errore, "", 71); l.Domanda = "Limite di utilizzo raggiunto"; q.Assistente(l, false); }));
            n("a-cuffie", uno, s => s.Poi(0.2, q => q.Dispositivo("AirPods Pro di Marco", true, 0xE7F6, "Collegate"))); n("a-chiavetta", uno, s => s.Poi(0.2, q => q.Dispositivo("KINGSTON", true, 0xE88E, "12 GB liberi"))); n("a-timer", uno, s => s.Poi(0.2, q => { q.Conto.Durata = 300; q.TimerFinito(); })); n("a-ciao", uno, s => s.Poi(0.2, q => q.Benvenuto()));
            Func<string, double, double, int, string, Impegno> pr = (a, m, lu, co, dv) => new Impegno { Titolo = a, Luogo = dv, Da = Ora().AddMinutes(m), A = Ora().AddMinutes(m + lu), Colore = Fonte.Chiara(co) };
            n("a-impegno", apre, s => { s.Alta = 120; s.Poi(0, mus).Poi(0.6, q => q.Imminente(pr("Dentista", 9.9, 45, 0xFF9F0A, "Via Roma 12"))); }); n("a-impegno-solo", uno, s => s.Poi(0.2, q => q.Imminente(pr("Riunione con il gruppo", 9.9, 60, 0x5E9CFF, "")))); n("a-impegno-lungo", uno, s => s.Poi(0.2, q => q.Imminente(pr("Consegna della relazione di impianti elettrici", 4.2, 60, 0xBF5AF2, "Istituto tecnico superiore, Via delle Industrie 45, Bergamo")))); n("a-impegno-link", uno, s => s.Poi(0.2, q => q.Imminente(pr("Lezione online", 59.9, 60, 0x30D158, "https://www.zoom.us/j/123456789?pwd=abc")))); n("a-impegno-cominciato", uno, s => s.Poi(0.2, q => q.Imminente(pr("Palestra", -4.3, 90, 0xFF6482, "")))); n("a-impegno-mouse", uno, s => s.Poi(0.2, q => q.Imminente(pr("Dentista", 9.9, 45, 0xFF9F0A, "Via Roma 12"))).Poi(1.0, q => q.Topo(Scena.CX, 40))); n("a-impegno-intero", uno, s => s.Poi(0, q => q.Fondo = Sotto.Intero).Poi(0.2, q => q.Imminente(pr("Dentista", 9.9, 45, 0xFF9F0A, "Via Roma 12")))); n("c-timer-finito", uno, s => s.Poi(0, q => q.Conto.Scaduto = true));
            Action<Scena, int> giorni = delegate(Scena q, int d) { q.Topo(Scena.CX + 200, 40); for (int i = 0; i < Math.Abs(d); i++) q.Rotella(-Math.Sign(d)); };
            n("p-ora", uno, s => s.Poi(0.3, q => q.Apri(Pagina.Ora))); n("p-ora-senza", uno, s => s.Poi(0, q => q.ConCalendario = false).Poi(0.3, q => q.Apri(Pagina.Ora))); n("p-ora-scollegata", uno, s => s.Poi(0, q => q.Impegni = new Agenda()).Poi(0.3, q => q.Apri(Pagina.Ora))); n("p-ora-libera", uno, s => s.Poi(0, q => q.Impegni = Impegni(false)).Poi(0.3, q => q.Apri(Pagina.Ora)));
            n("g-domani", uno, s => s.Poi(0, mus).Poi(0.3, q => q.Apri(Pagina.Musica)).Poi(0.8, q => giorni(q, 1))); n("g-capodanno", uno, s => s.Poi(0, mus).Poi(0.3, q => q.Apri(Pagina.Musica)).Poi(0.8, q => giorni(q, 4))); n("g-ieri", uno, s => s.Poi(0.3, q => q.Apri(Pagina.Ora)).Poi(0.8, q => giorni(q, -1))); n("g-epifania-scollegata", uno, s => s.Poi(0, q => q.Impegni = new Agenda()).Poi(0.3, q => q.Apri(Pagina.Ora)).Poi(0.8, q => giorni(q, 9)));
            n("g-ferma", uno, s => s.Poi(0, q => { q.Impegni = Impegni(false); q.Impegni.Ferma = true; }).Poi(0.3, q => q.Apri(Pagina.Timer))); n("g-attende", uno, s => s.Poi(0, q => { q.Impegni = Impegni(false); q.Impegni.Attende = true; }).Poi(0.3, q => q.Apri(Pagina.Claude))); n("g-scorre", new[] { 1.02, 1.08, 1.14, 1.22, 1.32, 1.7 }, s => s.Poi(0, mus).Poi(0.3, q => q.Apri(Pagina.Musica)).Poi(1.0, q => giorni(q, 4))); n("g-mouse", uno, s => s.Poi(0.3, q => q.Apri(Pagina.Ora)).Poi(0.8, q => q.Topo(Scena.CX + 230, 40)).Poi(1.2, q => q.Topo(Scena.CX + 180, 110))); n("p-ora-mic", uno, s => s.Poi(0, q => q.Mic = true).Poi(0.3, q => q.Apri(Pagina.Ora))); n("p-musica", uno, s => s.Poi(0, mus).Poi(0.3, q => q.Apri(Pagina.Musica))); n("p-musica-lungo", new[] { 1.6, 5.5 }, s => { s.Colonne = 2; s.Poi(0, q => { q.NuovoBrano(Brano("Everybody Wants To Rule The World (Remastered 2014)", "Tears For Fears, qualcun altro e ancora altri artisti")); q.Brano.Suona = false; q.Brano.Casuale = true; q.Brano.Ripeti = 2; }).Poi(0.3, q => { q.Apri(Pagina.Musica); q.Topo(Scena.CX, 30); }); }); n("p-musica-vuota", uno, s => s.Poi(0.3, q => q.Apri(Pagina.Musica))); n("p-timer", uno, s => s.Poi(0.3, q => q.Apri(Pagina.Timer))); n("p-timer-va", uno, s => s.Poi(0, q => q.Conto.Parti(272)).Poi(0.3, q => q.Apri(Pagina.Timer))); n("p-timer-pausa", uno, s => s.Poi(0, q => { q.Conto.Parti(4272); q.Conto.Sospendi(); }).Poi(0.3, q => q.Apri(Pagina.Timer)));
            n("p-claude", uno, s => { s.Alta = 280; s.Poi(0, q => { claude(q); q.Lavori.Insert(0, L("c", "Sito del ristorante", Umore.Aspetta, "", 400)); q.Lavori[0].Domanda = "Vuoi che pubblichi subito?"; var l = L("d", "Sistema la griglia delle foto", Umore.Finito, "", 71); l.Codex = true; l.Cambio = Musica.Adesso - 190; q.Lavori.Add(l); }).Poi(0.3, q => q.Apri(Pagina.Claude)); }); n("p-claude-vuota", uno, s => s.Poi(0, q => q.Limiti = Lim()).Poi(0.3, q => q.Apri(Pagina.Claude)));
            n("apre-musica", apre, s => s.Poi(0, mus).Poi(0.6, q => q.Apri(Pagina.Musica))); n("chiude-musica", new[] { 1.62, 1.66, 1.70, 1.76, 1.82, 1.90, 2.0, 2.2, 2.9 }, s => s.Poi(0, mus).Poi(0.6, q => q.Apri(Pagina.Musica)).Poi(1.6, q => q.Chiudi())); n("cambia-pagina", new[] { 1.62, 1.68, 1.74, 1.80, 1.90, 2.4 }, s => s.Poi(0, mus).Poi(0.4, q => q.Apri(Pagina.Musica)).Poi(1.6, q => q.Apri(Pagina.Timer))); n("cambia-brano", new[] { 1.62, 1.70, 1.80, 1.92, 2.05, 2.6 }, s => s.Poi(0, mus).Poi(0.4, q => q.Apri(Pagina.Musica)).Poi(1.6, q => q.NuovoBrano(Brano("Save Your Tears", "The Weeknd, Ariana Grande"))));
            n("schermo-intero", new[] { 0.62, 0.70, 0.80, 0.95, 1.4 }, s => { s.Alta = 60; s.Poi(0, mus).Poi(0.6, q => q.Fondo = Sotto.Intero); });
            n("intero-notifica", new[] { 0.7, 1.3 }, s => { s.Alta = 100; s.Poi(0, q => q.Fondo = Sotto.Intero).Poi(0.3, q => q.Notifica(msg("Giulia Ferrari", "Arrivo tra 5 minuti"))); });
            n("intero-avviso", new[] { 0.25, 1.0, 1.7, 1.8, 1.9, 2.0, 2.2, 2.6, 3.5 }, s => { s.Alta = 100; s.Poi(0, claude).Poi(0, q => q.Fondo = Sotto.Intero).Poi(0.3, q => { var l = L("a", "Prova", Umore.Aspetta, "", 71); l.Domanda = "Dove la vuoi?"; q.Assistente(l, false); }).Poi(1.65, q => q.TogliAvviso("chat:a")); }); return r;
        }

        public static void Foto(string[] a)
        {
            string dir = a[1]; Directory.CreateDirectory(dir); cop = a.Length > 2 && File.Exists(a[2]) ? File.ReadAllBytes(a[2]) : Finta(); g = Immagine.Da(cop, 160, true); p = Immagine.Da(cop, 56, true); var solo = a.Length > 3 && a[3] != "" ? a[3].Split(',') : null; float sc = a.Length > 4 ? float.Parse(a[4], System.Globalization.CultureInfo.InvariantCulture) : Scena.SCALA * 2; int w = (int)(Scena.CW * sc), h = (int)(Scena.CH * sc);
            // Con la variabile ISOLA_SFONDO=<immagine> si prova anche il vetro.
            string fs = Environment.GetEnvironmentVariable("ISOLA_SFONDO"); byte[] sf = null; if (!string.IsNullOrEmpty(fs)) using (var b = new Bitmap(w, h, PixelFormat.Format32bppRgb)) { using (var im = Image.FromFile(fs)) using (var gr = Graphics.FromImage(b)) { double k = Math.Max((double)w / im.Width, (double)h / im.Height); gr.InterpolationMode = InterpolationMode.HighQualityBicubic; gr.DrawImage(im, (float)(w - im.Width * k) / 2, 0, (float)(im.Width * k), (float)(im.Height * k)); } var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); sf = new byte[w * h * 4]; Marshal.Copy(d.Scan0, sf, 0, sf.Length); b.UnlockBits(d); }
            using (var tela = new Tela(IntPtr.Zero, w, h, sc))
            {
                if (sf != null) tela.Sfondo(sf);
                foreach (var s in Tutti("5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App"))
                {
                    if (solo != null && !solo.Any(q => q.EndsWith("*") ? s.Nome.StartsWith(q.TrimEnd('*')) : s.Nome == q)) continue; Musica.Finta = 1000; var scena = new Scena { T = tela, Orario = Ora, Impegni = Impegni(true), VetroPronto = sf != null }; bool pagina = s.Nome.StartsWith("p-") || s.Nome.StartsWith("g-") && !s.Nome.StartsWith("goccia") || s.Nome.Contains("-musica") && !s.Nome.StartsWith("c-") && !s.Nome.StartsWith("linea") || s.Nome.StartsWith("cambia"); if (pagina && s.Larga == 470) s.Larga = 710; int col = Math.Min(s.Colonne, s.Quando.Length), rig = (s.Quando.Length + col - 1) / col, lw = (int)(s.Larga * sc), lh = (int)(s.Alta * sc);
                    using (var foglio = new Bitmap(col * lw + (col - 1) * 8, rig * lh + (rig - 1) * 8, PixelFormat.Format32bppArgb))
                    {
                        using (var gr = Graphics.FromImage(foglio)) gr.Clear(Color.FromArgb(255, 0, 255)); int n = 0, e = 0; double t = 0; while (n < s.Quando.Length)
                        {
                            Musica.Finta = 1000 + t; while (e < s.Eventi.Count && s.Eventi[e].Key <= t) s.Eventi[e++].Value(scena); scena.Passo(1 / 200.0); scena.Disegna(tela); tela.Finisci(0);
                            if (t >= s.Quando[n] - 1e-9) { using (var q = Su(tela.Pixel(), sf, w, h, s.Chiaro, (w - lw) / 2, lw, lh)) using (var gr = Graphics.FromImage(foglio)) gr.DrawImageUnscaled(q, (n % col) * (lw + 8), n / col * (lh + 8)); n++; } t += 1 / 200.0;
                        }
                        foglio.Save(Path.Combine(dir, s.Nome + ".png"), ImageFormat.Png);
                    }
                }
            }
        }
        public static void Salva(Tela t, string file) { var px = t.Pixel(); using (var b = new Bitmap(t.Wpx, t.Hpx, PixelFormat.Format32bppPArgb)) { var d = b.LockBits(new Rectangle(0, 0, t.Wpx, t.Hpx), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb); Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d); b.Save(file, ImageFormat.Png); } }
        // Mette il disegno trasparente sopra uno sfondo finto, scuro o chiaro.
        static Bitmap Su(byte[] px, byte[] sf, int w, int h, bool chiaro, int x0, int lw, int lh)
        {
            var b = new Bitmap(lw, lh, PixelFormat.Format32bppArgb); var d = b.LockBits(new Rectangle(0, 0, lw, lh), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); var r = new byte[d.Stride * lh];
            for (int y = 0; y < lh; y++) for (int x = 0; x < lw; x++)
            {
                int i = (y * w + x + x0) * 4, o = y * d.Stride + x * 4; double u = (double)x / lw, v = (double)y / lh, R, G, B; if (chiaro) { R = 236 + 8 * u; G = 238 + 6 * v; B = 243; if (y > 80 && y < 84) { R = G = B = 205; } } else { R = 38 + 70 * u + 30 * v; G = 52 + 40 * v; B = 98 + 60 * (1 - u) + 20 * v; }
                if (sf != null) { B = sf[i]; G = sf[i + 1]; R = sf[i + 2]; }
                double al = px[i + 3] / 255.0; r[o] = (byte)Math.Min(255, px[i] + B * (1 - al)); r[o + 1] = (byte)Math.Min(255, px[i + 1] + G * (1 - al)); r[o + 2] = (byte)Math.Min(255, px[i + 2] + R * (1 - al)); r[o + 3] = 255;
            }
            Marshal.Copy(r, 0, d.Scan0, r.Length); b.UnlockBits(d); return b;
        }
    }
}
