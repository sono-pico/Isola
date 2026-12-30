// Isola - finestra "Collega un calendario". E' un programma a parte (Isola.exe --calendario): si apre solo quando serve, cosi' l'isola resta leggera.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Isola
{
    static class Veste
    {
        public static readonly Color Fondo = C(0x1C1C1E), Carta = C(0x2C2C2E), Rilievo = C(0x4A4A4D), Bianco = C(0xF5F5F7), Grigio = C(0xA3A3AA), Blu = C(0x0070E0), Verde = C(0x30D158), Arancio = C(0xFFA726);
        static Color C(int c) { return Color.FromArgb(255, Color.FromArgb(c)); }
        public static Color Mix(Color a, Color b, double t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        public static Font Carattere(float px, bool forte) { foreach (var n in forte ? new[] { "Segoe UI Variable Text Semibold", "Segoe UI Semibold" } : new[] { "Segoe UI Variable Text", "Segoe UI" }) { var f = new Font(n, px, FontStyle.Regular, GraphicsUnit.Pixel); if (f.Name == n) return f; f.Dispose(); } return new Font(FontFamily.GenericSansSerif, px, forte ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
        public static void Tonda(Graphics g, RectangleF r, float q, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.Half; float d = Math.Min(q * 2, Math.Min(r.Width, r.Height));
            using (var p = new GraphicsPath()) using (var b = new SolidBrush(c)) { p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); g.FillPath(b, p); }
        }
        public const TextFormatFlags Testo = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        public static int Larga(Graphics g, string s, Font f) { return TextRenderer.MeasureText(g, s, f, new Size(int.MaxValue, int.MaxValue), Testo).Width; }
    }

    sealed class Tondo : Button
    {
        public Color Base = Veste.Rilievo, Scritta = Veste.Bianco, Dietro = Veste.Fondo; public float Raggio = 10; bool su, giu;
        public Tondo() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); Cursor = Cursors.Hand; }
        protected override void OnMouseEnter(EventArgs e) { su = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { su = giu = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { giu = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { giu = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(Dietro); var r = new RectangleF(0, 0, Width, Height); Color c = !Enabled ? Veste.Carta : giu ? Veste.Mix(Base, Color.Black, 0.12) : su ? Veste.Mix(Base, Color.White, 0.10) : Base;
            if (Focused && ShowFocusCues) { Veste.Tonda(g, r, Raggio, Veste.Bianco); r.Inflate(-2, -2); Veste.Tonda(g, r, Raggio - 2, Dietro); r.Inflate(-1, -1); Veste.Tonda(g, r, Raggio - 3, c); } else Veste.Tonda(g, r, Raggio, c);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Scritta : Veste.Mix(Veste.Grigio, Veste.Carta, 0.45), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | Veste.Testo);
        }
    }

    // Testo che va a capo da solo. Le parole tra asterischi sono quelle da cercare sullo schermo: restano bianche, il resto e' grigio.
    sealed class Riga : Control
    {
        struct Pezzo { public string S; public bool Forte, Stacca; public int W; } public Font Forte;
        public Riga() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); TabStop = false; ForeColor = Veste.Grigio; AccessibleRole = AccessibleRole.StaticText; }
        public void Di(string s) { if (Text == s) return; Text = s; AccessibleName = s.Replace("*", ""); Invalidate(); }
        public int Alta(int w) { using (var g = CreateGraphics()) return Text == "" ? 0 : Scorri(g, w, false); }
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(BackColor); Scorri(e.Graphics, Width, true); }
        int Scorri(Graphics g, int w, bool disegna)
        {
            int riga = (int)Math.Ceiling(Font.GetHeight(g) * 1.08f), spazio = Veste.Larga(g, "a a", Font) - Veste.Larga(g, "aa", Font), x = 0, y = 0; bool forte = false, stacca = false; var l = new List<Pezzo>();
            foreach (var t in Text.Split('*')) { var p = t.Split(' '); for (int i = 0; i < p.Length; i++) { if (i > 0) stacca = true; if (p[i] == "") continue; l.Add(new Pezzo { S = p[i], Forte = forte, Stacca = stacca, W = Veste.Larga(g, p[i], forte ? Forte : Font) }); stacca = false; } forte = !forte; }
            for (int i = 0; i < l.Count; i++)
            {
                int tutto = l[i].W; for (int j = i + 1; j < l.Count && !l[j].Stacca; j++) tutto += l[j].W; if (l[i].Stacca && x > 0) { if (x + spazio + tutto > w) { x = 0; y += riga; } else x += spazio; }   // la punteggiatura non va a capo da sola
                if (disegna) TextRenderer.DrawText(g, l[i].S, l[i].Forte ? Forte : Font, new Point(x, y), l[i].Forte ? Veste.Bianco : ForeColor, Veste.Testo); x += l[i].W;
            }
            return y + riga;
        }
    }

    sealed class Casella : TextBox
    {
        public string Vuota = "";
        protected override void WndProc(ref Message m) { base.WndProc(ref m); if ((m.Msg == 0xF || m.Msg == 0x318) && TextLength == 0) using (var g = m.Msg == 0xF ? CreateGraphics() : Graphics.FromHdc(m.WParam)) TextRenderer.DrawText(g, Vuota, Font, new Point(0, 0), Veste.Grigio, Veste.Testo); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
    }

    sealed class Collega : Form
    {
        // Nome, pulsante, pagina che apre, e i tre passi con le scritte esatte da cercare.
        static readonly string[][] siti = {
            new[] { "iPhone", "Apri iCloud", "https://www.icloud.com/calendar/", "e accedi con l'account dell'iPhone.", "A sinistra passa sul nome del calendario, premi l'icona *Informazioni calendario* e accendi *Calendario pubblico*.", "Premi *Copia*: il link arriva qui da solo." },
            new[] { "Google", "Apri Google Calendar", "https://calendar.google.com/calendar/r/settings", "e accedi.", "A sinistra, sotto *Impostazioni per i miei calendari*, premi il tuo calendario e poi *Integra calendario*.", "Copia *Indirizzo segreto in formato iCal*: arriva qui da solo." },
            new[] { "Outlook", "Apri Outlook", "https://outlook.live.com/calendar/0/options/calendar/SharedCalendars", "e accedi.", "In Impostazioni vai su *Calendari condivisi*. Sotto *Pubblica un calendario* scegli il calendario e tutti i dettagli, poi *Pubblica*.", "Copia il link *ICS*: arriva qui da solo." } };
        const string TITOLO = "Isola - Calendario"; const int LARGA = 460, BORDO = 24;
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);

        readonly float k; readonly List<Fonte> fonti = Fonte.Tutte(); int dove, copiatoAlle; bool occupata, angolo; string copiato = ""; Rectangle campo; readonly int[] numeri = new int[3]; readonly Font normale, forte, piccolo, piccoloForte, titolo;
        readonly Tondo[] scelte = new Tondo[3]; readonly Tondo apri = new Tondo { Base = Veste.Blu }, pulsante = new Tondo { Base = Veste.Blu, Text = "Collega", Enabled = false }; readonly Riga dopo = new Riga(), due = new Riga(), tre = new Riga(), esito = new Riga(), nota = new Riga(); readonly Casella casella = new Casella { Vuota = "Oppure incolla qui il link" }; readonly Panel elenco = new Panel { AutoScroll = true };
        int P(double v) { return (int)Math.Round(v * k); }

        public static void Vai()
        {
            bool nuova; using (var unica = new Mutex(true, "Isola.calendario", out nuova))
            {
                if (!nuova) { IntPtr h = N.FindWindow(null, TITOLO); if (h != IntPtr.Zero) { if (N.IsIconic(h)) N.ShowWindow(h, 9); N.SetForegroundWindow(h); } return; }
                try { N.SetPreferredAppMode(1); N.FlushMenuThemes(); } catch { } Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Dati.Errore("finestra del calendario", e.Exception); };
                Application.Run(new Collega()); GC.KeepAlive(unica);
            }
        }
        static Screen Schermo() { var p = (Environment.GetEnvironmentVariable("ISOLA_SCHERMO") ?? "").Split(','); int x, y; return Screen.FromPoint(p.Length == 2 && int.TryParse(p[0], out x) && int.TryParse(p[1], out y) ? new Point(x, y) : Cursor.Position); }

        public Collega()
        {
            var s = Schermo().WorkingArea; uint dx = 96, dy; try { N.GetDpiForMonitor(N.MonitorFromPoint(new N.POINT { x = s.X + s.Width / 2, y = s.Y + s.Height / 2 }, 2), 0, out dx, out dy); } catch { } k = dx / 96f;
            normale = Veste.Carattere(14 * k, false); forte = Veste.Carattere(14 * k, true); piccolo = Veste.Carattere(12.5f * k, false); piccoloForte = Veste.Carattere(12.5f * k, true); titolo = Veste.Carattere(21 * k, true);
            Text = TITOLO; Font = normale; BackColor = Veste.Fondo; ForeColor = Veste.Bianco; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; AutoScaleMode = AutoScaleMode.None; StartPosition = FormStartPosition.Manual; KeyPreview = true; DoubleBuffered = true; try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            for (int i = 0; i < 3; i++) { int n = i; scelte[i] = new Tondo { Text = siti[i][0], Font = forte, Dietro = Veste.Carta, Raggio = 8 * k }; scelte[i].Click += delegate { dove = n; if (!occupata) Di("", Veste.Grigio); Disponi(); }; Controls.Add(scelte[i]); }
            apri.Font = pulsante.Font = forte; apri.Raggio = 8 * k; pulsante.Raggio = 10 * k; foreach (var r in new[] { dopo, due, tre, esito, nota }) { r.Font = normale; r.Forte = forte; r.BackColor = Veste.Fondo; } nota.Font = piccolo; nota.Forte = piccoloForte;
            nota.Di("Chi ha questo link pu\u00f2 leggere il calendario: non darlo a nessuno. Qui resta salvato cifrato."); casella.Font = normale; casella.BorderStyle = BorderStyle.None; casella.BackColor = Veste.Carta; casella.ForeColor = Veste.Bianco; casella.AccessibleName = "Link del calendario"; elenco.BackColor = Veste.Fondo;
            Controls.AddRange(new Control[] { apri, dopo, due, tre, casella, pulsante, esito, elenco, nota }); AcceptButton = pulsante; if (fonti.Count > 0) dove = Provenienza(fonti[fonti.Count - 1]);
            apri.Click += delegate { Process.Start(new ProcessStartInfo(siti[dove][2]) { UseShellExecute = true }); TopMost = angolo = true; Posto(); }; pulsante.Click += delegate { Prova(); }; casella.TextChanged += delegate { Pronto(); }; KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };
            CreateHandle(); int si = 1, tinta = Veste.Fondo.B << 16 | Veste.Fondo.G << 8 | Veste.Fondo.R; DwmSetWindowAttribute(Handle, 20, ref si, 4); DwmSetWindowAttribute(Handle, 35, ref tinta, 4); SetWindowTheme(elenco.Handle, "DarkMode_Explorer", null); AddClipboardFormatListener(Handle); Disponi(); Location = new Point(s.X + (s.Width - Width) / 2, s.Y + (s.Height - Height) / 2);
            Shown += delegate { Activate(); N.SetForegroundWindow(Handle); ActiveControl = apri; Appunti(false, false); }; foreach (var f in fonti) { var q = f; ThreadPool.QueueUserWorkItem(delegate { q.Scarica(); Qui(Disponi); }); }
        }
        static int Provenienza(Fonte f) { string s = f.Sito; return s == "google" ? 1 : s == "outlook" || s == "office" ? 2 : 0; }
        static string Nome(Fonte f) { return f.Nome != "" ? f.Nome : f.Sito == "" ? "Calendario" : siti[Provenienza(f)][0]; }
        void Qui(Action a) { try { if (!IsDisposed && IsHandleCreated) BeginInvoke(a); } catch (InvalidOperationException) { } }
        void Pronto() { pulsante.Enabled = casella.TextLength > 0 && !occupata; }

        // ---- disposizione: tutto dall'alto in basso, la finestra e' alta quanto serve ----
        void Disponi()
        {
            SuspendLayout(); var s = siti[dove]; int x = P(BORDO), w = P(LARGA) - 2 * x, y = P(86), xt = P(60), wt = P(LARGA) - xt - x, a, terzo = (w - P(6)) / 3;
            for (int i = 0; i < 3; i++) { scelte[i].Base = i == dove ? Veste.Rilievo : Veste.Carta; scelte[i].Scritta = i == dove ? Veste.Bianco : Veste.Grigio; scelte[i].SetBounds(x + P(3) + i * terzo, y + P(3), terzo, P(30)); scelte[i].AccessibleDescription = i == dove ? "Scelto" : ""; scelte[i].Invalidate(); } y += P(36) + P(20);
            apri.Text = s[1]; using (var g = CreateGraphics()) a = Veste.Larga(g, s[1], forte) + P(28); apri.SetBounds(xt, y, a, P(32)); dopo.Di(s[3]); int h = dopo.Alta(xt + wt - apri.Right - P(10)); dopo.SetBounds(apri.Right + P(10), y + (P(32) - h) / 2, xt + wt - apri.Right - P(10), h); numeri[0] = y + P(16); y += P(32) + P(14);
            for (int i = 1; i < 3; i++) { var r = i == 1 ? due : tre; r.Di(s[3 + i]); h = r.Alta(wt); r.SetBounds(xt, y + P(1.5), wt, h); numeri[i] = y + P(11.5); y += Math.Max(h, P(23)) + P(14); }
            campo = new Rectangle(x, y + P(4), w - P(104), P(40)); casella.SetBounds(campo.X + P(14), campo.Y + (campo.Height - casella.PreferredHeight) / 2, campo.Width - P(28), casella.PreferredHeight); pulsante.SetBounds(campo.Right + P(8), campo.Y, P(96), P(40)); y = campo.Bottom + P(10);
            h = esito.Alta(w); esito.SetBounds(x, y, w, h); y += h + (h > 0 ? P(12) : P(4)); elenco.Visible = fonti.Count > 0; if (fonti.Count > 0) { h = Math.Min(fonti.Count, 4) * P(52) - P(6); elenco.SetBounds(x, y + P(4), w, h); Elenco(w); y += h + P(18); }
            h = nota.Alta(w); nota.SetBounds(x, y, w, h); y += h + P(20); if (ClientSize != new Size(P(LARGA), y)) { ClientSize = new Size(P(LARGA), y); if (angolo) Posto(); } ResumeLayout(); Invalidate();
        }
        // Mentre si segue la pagina nel browser la finestra resta davanti, nell'angolo in basso a destra.
        void Posto() { var s = Screen.FromControl(this).WorkingArea; Location = new Point(s.Right - Width - P(16), s.Bottom - Height - P(16)); }
        void Elenco(int w)
        {
            foreach (var c in elenco.Controls.Cast<Control>().ToArray()) c.Dispose(); bool barra = fonti.Count > 4; int lw = w - (barra ? SystemInformation.VerticalScrollBarWidth + P(6) : 0), y = 0;
            foreach (var q in fonti)
            {
                var f = q; string stato = f.Guasto == "link" ? "Il link non funziona pi\u00f9: toglilo e ricollegalo" : f.Guasto == "rete" ? "Il sito non risponde, riprovo da solo" : f.Letto == null ? "Controllo\u2026" : f.Letto.Quanti == 0 ? "Nessun impegno" : f.Letto.Quanti == 1 ? "1 impegno" : f.Letto.Quanti + " impegni"; var c = f.Colore; Color tinta = Color.FromArgb((int)(c.R * 255), (int)(c.G * 255), (int)(c.B * 255));
                var r = new Panel { BackColor = Veste.Fondo, AccessibleName = Nome(f) + ", " + stato }; r.SetBounds(0, y, lw, P(46)); y += P(52); var via = new Tondo { Text = "Togli", Font = piccoloForte, Dietro = Veste.Carta, Raggio = 7 * k, AccessibleName = "Togli " + Nome(f) }; via.SetBounds(lw - P(74), P(9), P(64), P(28)); r.Controls.Add(via);
                r.Paint += delegate(object o, PaintEventArgs e) { Veste.Tonda(e.Graphics, new RectangleF(0, 0, r.Width, r.Height), 10 * k, Veste.Carta); Veste.Tonda(e.Graphics, new RectangleF(P(14), P(18), P(10), P(10)), 5 * k, tinta); var t = new Rectangle(P(34), P(5), lw - P(34) - P(84), P(19)); TextRenderer.DrawText(e.Graphics, Nome(f), forte, t, Veste.Bianco, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | Veste.Testo); t.Offset(0, P(18)); TextRenderer.DrawText(e.Graphics, stato, piccolo, t, f.Guasto != "" ? Veste.Arancio : Veste.Grigio, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | Veste.Testo); };
                var ripensa = new System.Windows.Forms.Timer { Interval = 3500 }; ripensa.Tick += delegate { ripensa.Stop(); via.Text = "Togli"; via.Scritta = Veste.Bianco; via.Invalidate(); }; via.Disposed += delegate { ripensa.Dispose(); };
                via.Click += delegate { if (!ripensa.Enabled) { via.Text = "Sicuro?"; via.Scritta = Veste.Arancio; via.Invalidate(); ripensa.Start(); return; } fonti.Remove(f); if (Salva()) Avvisa(false); Di("", Veste.Grigio); Qui(Disponi); }; elenco.Controls.Add(r);
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.Clear(BackColor); TextRenderer.DrawText(g, "Collega il tuo calendario", titolo, new Point(P(BORDO), P(18)), Veste.Bianco, Veste.Testo); TextRenderer.DrawText(g, "Dove tieni gli impegni?", normale, new Point(P(BORDO), P(52)), Veste.Grigio, Veste.Testo);
            Veste.Tonda(g, new RectangleF(P(BORDO), P(86), P(LARGA) - 2 * P(BORDO), P(36)), 10 * k, Veste.Carta); Veste.Tonda(g, campo, 10 * k, Veste.Carta);
            for (int i = 0; i < 3; i++) { var r = new Rectangle(P(BORDO), numeri[i] - P(12), P(24), P(24)); Veste.Tonda(g, r, 12 * k, Veste.Carta); TextRenderer.DrawText(g, (i + 1).ToString(), piccoloForte, r, Veste.Bianco, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | Veste.Testo); }
        }

        // ---- il link ----
        protected override void WndProc(ref Message m) { if (m.Msg == 0x31D) { Appunti(true, false); return; } base.WndProc(ref m); }
        // Quando si copia un link di calendario arriva qui da solo. Tutto il resto che passa dagli appunti si ignora.
        void Appunti(bool ora, bool soloNuovo)
        {
            if (occupata) return; string s = ""; for (int i = 0; i < 6; i++) try { s = Clipboard.ContainsText() ? Clipboard.GetText().Trim() : ""; break; } catch (ExternalException) { Thread.Sleep(25); } if (!Fonte.Riconosce(s)) return;
            if (s == copiato && (soloNuovo || Environment.TickCount - copiatoAlle < 2500)) return; copiato = s; copiatoAlle = Environment.TickCount; if (!ora && Gia(s)) return; casella.Text = s; if (ora) Prova(); else { Di("Hai gi\u00e0 copiato un link: premi *Collega*.", Veste.Grigio); Disponi(); }
        }
        bool Gia(string s) { s = Fonte.Pulito(s); return fonti.Exists(f => string.Equals(Fonte.Pulito(f.Link), s, StringComparison.OrdinalIgnoreCase)); }
        void Di(string s, Color c) { esito.ForeColor = c; esito.Di(s); esito.Invalidate(); }
        void Prova()
        {
            string s = casella.Text.Trim(); if (s == "" || occupata) return; if (Gia(s)) { casella.Text = ""; Di("Questo calendario \u00e8 gi\u00e0 collegato.", Veste.Grigio); Disponi(); return; }
            if (!Fonte.Pulito(s).StartsWith("http", StringComparison.OrdinalIgnoreCase)) { Di("Questo non \u00e8 un link: copialo dalla pagina, come nel passo 3.", Veste.Arancio); Disponi(); return; }
            occupata = true; casella.ReadOnly = true; Pronto(); Di("Controllo il link\u2026", Veste.Grigio); Disponi(); int posto = 0; while (fonti.Exists(q => q.Posto == posto)) posto++; var f = new Fonte { Link = s, Posto = posto };
            ThreadPool.QueueUserWorkItem(delegate { bool va = f.Scarica(); Qui(delegate { occupata = false; casella.ReadOnly = false; if (va) Fatto(f); else Di(Perche(f), Veste.Arancio); Pronto(); Disponi(); Appunti(true, true); }); });   // intanto puo' essere stato copiato un altro link
        }
        void Fatto(Fonte f)
        {
            fonti.Add(f); if (!Salva()) { fonti.Remove(f); return; } casella.Text = ""; dove = Provenienza(f); Avvisa(true);
            if (f.Letto.Quanti == 0) Di("Collegato, ma \u00e8 vuoto: forse gli impegni sono in un altro calendario.", Veste.Arancio); else Di("Fatto! Apri l'isola per vederlo. Se hai altri calendari, ripeti i passi per ognuno.", Veste.Verde);
        }
        static string Perche(Fonte f)
        {
            string s = f.Link; if (f.Guasto == "rete") return "Il sito non risponde. Controlla la connessione e riprova."; if (f.Sito != "google") return "Questo link non porta a un calendario. Ricontrolla i passi qui sopra.";
            return s.IndexOf("/public/", StringComparison.OrdinalIgnoreCase) > 0 ? "Questo calendario non \u00e8 pubblico: pi\u00f9 in basso, copia invece *Indirizzo segreto in formato iCal*." : "Non \u00e8 il link giusto: serve *Indirizzo segreto in formato iCal*, in fondo a quella pagina.";
        }
        bool Salva() { try { Fonte.Salva(fonti); return true; } catch (Exception e) { Dati.Errore("salvataggio dei calendari", e); Di("Non riesco a salvare il link. Riprova.", Veste.Arancio); return false; } }
        static void Avvisa(bool nuovo) { IntPtr h = N.FindWindow(Messaggero.Finestra, null); if (h != IntPtr.Zero) N.PostMessage(h, N.WM_APP + 4, new IntPtr(nuovo ? 1 : 0), IntPtr.Zero); }
    }
}
