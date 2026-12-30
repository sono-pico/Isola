// Isola - il cervello: decide che forma prendere, muove le molle, ascolta il mouse.
// Non sa nulla di finestre, cosi' si puo' provare anche fuori schermo (modalita' --foto).
using System;
using System.Collections.Generic;
using SharpDX.Mathematics.Interop;

namespace Isola
{
    enum Forma { Nascosta, Linea, Riposo, Compatta, Volume, Avviso, Aperta }
    enum Pagina { Ora, Musica, Timer, Claude }
    enum Cosa { Niente, Attesa, Musica, Timer, Claude, Codex }

    sealed class Cronometro
    {
        public double Durata, Fine, Resto; public bool Attivo, Pausa, Scaduto;
        public double Rimane { get { return !Attivo ? 0 : Pausa ? Resto : Math.Max(0, Fine - Musica.Adesso); } }
        public void Parti(double sec) { Durata = sec; Fine = Musica.Adesso + sec; Attivo = true; Pausa = false; }
        public void Ferma() { Attivo = Pausa = false; }
        public void Sospendi() { if (!Attivo) return; if (Pausa) { Fine = Musica.Adesso + Resto; Pausa = false; } else { Resto = Rimane; Pausa = true; } }
    }

    // Avviso che allarga l'isola per qualche secondo. "Fisso" = resta finche' non lo si chiude.
    sealed class Avviso
    {
        public string Chiave = ""; public float W, H; public double Dura = 5, Da, Fine; public bool Importante, SuVideo, Fisso; public Action<Tela, float, float> Disegna; public Action<float, float> Eroi; public Action Clic, Chiuso; public RawColor4 Luce; public double Quanta;
    }

    sealed class Tasto { public readonly Molla Su = new Molla(0, 0.22, 1), Giu = new Molla(0, 0.18, 0.75); }
    struct Zona { public string Nome; public float X, Y, W, H; public Action Fai; public Action<float, bool> Trascina; }
    struct Sagoma { public float X, Y, W, H, R; }

    // Elemento che non sparisce quando l'isola cambia forma: si sposta e cresce (copertina, onde, Clawd).
    sealed class Eroe
    {
        public readonly Molla X = new Molla(0, 0.42, 0.78), Y = new Molla(0, 0.42, 0.78), L = new Molla(0, 0.42, 0.78), P = new Molla(0, 0.28, 1); public bool Visto;
        public void Metti(float x, float y, float l) { Visto = true; if (P.V < 0.03) { X.Salta(x); Y.Salta(y); L.Salta(l); } X.A = x; Y.A = y; L.A = l; }
        public bool Passo(double dt) { P.Modo(Visto ? 0.30 : 0.16, 1).A = Visto ? 1 : 0; return X.Passo(dt) | Y.Passo(dt) | L.Passo(dt, 0.004) | P.Passo(dt, 0.003); }
    }

    sealed class Foglio { public string Chiave; public float W, H, Dx, Sx; public bool Alto, Via; public double Da; public readonly Molla P = new Molla(0, 0.35, 1); public Action<Tela, float, float> Disegna; public Action<float, float> Eroi; }

    // Contenuti sovrapposti: il vecchio esce veloce, il nuovo entra un attimo dopo. "sx" = quanto il foglio e' spostato rispetto al centro dell'isola.
    sealed class Pila
    {
        readonly List<Foglio> l = new List<Foglio>(); public Foglio Ora;
        public bool Mostra(string k, float w, float h, bool alto, double ritardo, float dx, Action<Tela, float, float> disegna, Action<float, float> eroi, float sx)
        {
            if (Ora != null && Ora.Chiave == k) { Ora.W = w; Ora.H = h; Ora.Sx = sx; Ora.Disegna = disegna; Ora.Eroi = eroi; return false; }
            bool c = Ora != null || disegna != null; foreach (var f in l) if (!f.Via) { f.Via = true; f.Dx = -dx; f.P.Modo(0.18, 1).A = 0; } Ora = null; if (disegna == null) return c;
            Ora = new Foglio { Chiave = k, W = w, H = h, Alto = alto, Dx = dx, Sx = sx, Da = Musica.Adesso + ritardo, Disegna = disegna, Eroi = eroi }; Ora.P.A = 1; l.Add(Ora); return true;
        }
        public bool Passo(double dt)
        {
            bool m = false; double t = Musica.Adesso; for (int i = l.Count - 1; i >= 0; i--) { var f = l[i]; if (f.Via || t >= f.Da) m |= f.P.Passo(dt, 0.003); else m = true; if (f.Via && f.P.V < 0.012) l.RemoveAt(i); } return m;
        }
        public void Disegna(Tela t, float cx, float cy, float sopra, float k, Scena s)
        {
            foreach (var g in l)
            {
                var f = g; double p = Aiuto.Tra(f.P.V, 0, 1); if (p < 0.01) continue; float c = cx + f.Sx, x0 = c - f.W / 2 + f.Dx * (float)(1 - p), y0 = f.Alto ? sopra : cy - f.H / 2;
                t.Strato(p, (f.Via ? Aiuto.Mix(0.92, 1, p) : Aiuto.Mix(0.84, 1, p)) * k, c, f.Alto ? sopra + f.H * 0.42f : cy, delegate { t.Con(Tela.Sposta(x0, y0), delegate { s.Origine(x0, y0, !f.Via && p > 0.5); f.Disegna(t, f.W, f.H); }); });
            }
        }
    }

    sealed partial class Scena
    {
        // Le misure sono in unita': SCALA dice quanto e' grande l'isola sullo schermo (0,75 = un quarto piu' piccola del disegno).
        // RIGA = altezza da chiusa (28 pixel), LINEA = altezza sopra le finestre (5), LATO e VUOTO = seconda linguetta e spazio che la separa.
        public const float SCALA = 0.75f, CW = 752, CH = 340, CX = CW / 2, RIGA = 28 / SCALA, LINEA = 5 / SCALA, LATO = 28 / SCALA, VUOTO = 8 / SCALA;
        // ---- dati che arrivano da fuori ----
        public StatoMusica Brano = new StatoMusica(); public List<Lavoro> Lavori = new List<Lavoro>(); public List<Limite> Limiti = new List<Limite>(); public float Volume; public bool Muto, Mic, Cam; public Sotto Fondo; public bool Trascinano; public readonly Cronometro Conto = new Cronometro();
        public Func<DateTime> Orario = delegate { return DateTime.Now; }; public Action<string, object> Fai = delegate { }; public Tela T; public bool ConMusica = true, ConClaude = true, ConSistema = true;
        // ---- ritmo chiesto a chi disegna ----
        public bool Anima; public double Prossimo = double.MaxValue; public bool Sporca = true;
        public void Fra(double sec) { Prossimo = Math.Min(Prossimo, Musica.Adesso + sec); }

        Forma forma = Forma.Nascosta; public Forma Ora { get { return forma; } } bool aperta; Pagina pagina; public Pagina Pag { get { return pagina; } }
        readonly Molla bw = new Molla(126, 0.44, 0.72), bh = new Molla(RIGA, 0.44, 0.72), br = new Molla(15, 0.44, 0.9), bs = new Molla(8, 0.44, 0.9), by = new Molla(-60, 0.35, 0.8), bx = new Molla(CX, 0.44, 0.78), goccia = new Molla(0, 0.5, 0.7), sopraM = new Molla(0, 0.25, 0.65), premeM = new Molla(0, 0.2, 0.7), ombraM = new Molla(0, 0.35, 1), filoM = new Molla(0, 0.35, 1), luceM = new Molla(0, 0.5, 1), volM = new Molla(0, 0.18, 1), schedaX = new Molla(0, 0.32, 0.8), micM = new Molla(0, 0.35, 0.7), camM = new Molla(0, 0.35, 0.7), puntoX = new Molla(43, 0.44, 0.78), barraM = new Molla(0, 0.22, 1), cambioM = new Molla(1, 0.38, 1), copM = new Molla(1, 0.4, 1), playM = new Molla(1, 0.3, 0.75), piedeY = new Molla(0, 0.38, 0.86), vetroM = new Molla(0, 0.34, 1);
        readonly Molla[] tutte, unita; readonly Pila corpo = new Pila(), bolla = new Pila(), piede = new Pila(); readonly Eroe copertina = new Eroe(), ondeE = new Eroe(), aiutante = new Eroe(); bool aiuCodex; Umore aiuUmore; double aiuDa;
        readonly Dictionary<string, Tasto> tasti = new Dictionary<string, Tasto>(); readonly List<Zona> zone = new List<Zona>(); float ox, oy; bool corrente; RawColor4 luceC = Tinta.Arancio;
        Cosa prima, seconda; Lavoro attesa, claude, codex; double pausaDa = -1000, volFino = -1, dentroDa, fuoriDa, apertaDa, tempoTit, ultimoSuono; bool dentro, ingrandita; float mx, my; string premuto, sopraZona = ""; Zona trascina; bool trascinando; double trascinaA;
        Avviso avviso; readonly List<Avviso> coda = new List<Avviso>(); readonly float[] fv = new float[6]; StatoMusica branoPrima = new StatoMusica(); Immagine copA, copB, picA, picB; public int Minuti = 5;

        public Scena()
        {
            tutte = new[] { bw, bh, br, bs, by, bx, schedaX, puntoX, piedeY }; unita = new[] { goccia, sopraM, premeM, ombraM, filoM, luceM, volM, micM, camM, barraM, cambioM, copM, playM, vetroM, striscia, meseM, oggiM };
        }
        // Di vetro sono l'isola aperta e gli avvisi grandi; da chiusa resta nera come la tacca. A schermo intero non si copia lo schermo.
        public bool ConVetro = true, VetroPronto; bool Trasparente { get { return ConVetro && Fondo != Sotto.Intero && (forma == Forma.Aperta || forma == Forma.Avviso && bh.A > RIGA + 4); } }
        public bool VetroVisibile { get { return Trasparente || vetroM.V > 0.01; } } public bool VetroServe { get { return VetroVisibile || ConVetro && Fondo != Sotto.Intero && dentro; } }
        public bool Dentro { get { return dentro; } }
        public bool Invisibile { get { return forma == Forma.Nascosta && by.V < -bh.V - 4; } }
        public void Origine(float x, float y, bool c) { ox = x; oy = y; corrente = c; }

        // ======== che cosa sta succedendo ========
        void Attive(double t)
        {
            attesa = claude = codex = null; if (ConClaude) foreach (var l in Lavori) { if (l.Stato == Umore.Aspetta && attesa == null) attesa = l; else if (l.Stato == Umore.Lavora) { if (l.Codex) { if (codex == null) codex = l; } else if (claude == null) claude = l; } }
            prima = seconda = Cosa.Niente; bool mus = ConMusica && Brano.Presente && (Brano.Suona || t - pausaDa < 20); if (mus && !Brano.Suona) Fra(20 - (t - pausaDa) + 0.02);
            if (attesa != null) Metti(Cosa.Attesa); if (mus) Metti(Cosa.Musica); if (Conto.Attivo || Conto.Scaduto) Metti(Cosa.Timer); if (claude != null) Metti(Cosa.Claude); if (codex != null) Metti(Cosa.Codex);
        }
        void Metti(Cosa c) { if (prima == Cosa.Niente) prima = c; else if (seconda == Cosa.Niente) seconda = c; }

        public void NuovoBrano(StatoMusica b)
        {
            double t = Musica.Adesso; if (Brano.Suona && !b.Suona) pausaDa = t; if (!Brano.Presente && b.Presente && !b.Suona) pausaDa = t - 18; if (b.Chiave != Brano.Chiave) { branoPrima = Brano; if (b.Presente && Brano.Presente) cambioM.Salta(0); cambioM.A = 1; tempoTit = t; }
            if (b.Grande != copA) { copB = copA; picB = picA; copA = b.Grande; picA = b.Piccola; if (copB != null) { copM.Salta(0); copM.A = 1; } }
            playM.A = b.Suona ? 1 : 0; Brano = b; Sporca = true;
        }
        public void NuovoVolume(float v, bool m)
        {
            bool uguale = Math.Abs(v - Volume) < 0.002 && m == Muto; Volume = v; Muto = m; volM.A = m ? 0 : v; if (uguale || !ConSistema) return; volFino = Musica.Adesso + 1.5; Sporca = true;
        }
        // Il tasto del volume mostra la barra anche se si e' gia' al massimo o al minimo.
        public void TastoVolume() { if (!ConSistema) return; volFino = Musica.Adesso + 1.5; Sporca = true; }
        public void PrimoVolume(float v, bool m) { Volume = v; Muto = m; volM.Salta(m ? 0 : v); }

        // ======== avvisi ========
        public void Avvisa(Avviso a)
        {
            double t = Musica.Adesso; Sporca = true; if (Fondo == Sotto.Intero && !a.Importante && !a.SuVideo) return;
            if (avviso != null && avviso.Chiave == a.Chiave) { a.Da = avviso.Da; a.Fine = t + a.Dura; avviso = a; return; } coda.RemoveAll(q => q.Chiave == a.Chiave);
            coda.Add(a); if (coda.Count > 5) { int i = coda.FindIndex(q => !q.Importante); if (i < 0) i = coda.FindIndex(q => !q.Fisso); Scarta(coda[i < 0 ? 0 : i]); } if (avviso != null && !avviso.Fisso) avviso.Fine = Math.Min(avviso.Fine, Math.Max(t + 0.2, avviso.Da + 2.4));
        }
        // Anche un avviso mai comparso va chiuso per bene: quello del timer deve spegnere la sveglia.
        void Scarta(Avviso a) { coda.Remove(a); if (a.Chiuso != null) a.Chiuso(); }
        public void TogliAvviso(string chiave) { foreach (var a in coda.FindAll(q => q.Chiave == chiave)) Scarta(a); if (avviso != null && avviso.Chiave == chiave) { avviso.Fisso = false; avviso.Fine = 0; } Sporca = true; }
        public bool Mostra(string chiave) { return avviso != null && avviso.Chiave == chiave; }
        void Scadenze(double t)
        {
            if (avviso != null) { if (dentro && !avviso.Fisso && avviso.Fine > 0 && !coda.Exists(q => q.Fisso)) avviso.Fine = Math.Max(avviso.Fine, t + 1.4); if (!avviso.Fisso && t >= avviso.Fine) { var a = avviso; avviso = null; if (a.Chiuso != null) a.Chiuso(); } else if (!avviso.Fisso) Fra(avviso.Fine - t + 0.005); }
            if (avviso == null && coda.Count > 0)
            {
                int i = coda.FindIndex(q => q.Importante); if (i < 0) i = 0; var a = coda[i]; bool libera = !aperta || a.Fisso || !dentro; if (libera) { coda.RemoveAt(i); aperta = false; a.Da = t; a.Fine = t + a.Dura; avviso = a; if (!a.Fisso) Fra(a.Dura + 0.005); }
            }
            if (aperta && !dentro && !trascinando) { double q = 4 - (t - Math.Max(fuoriDa, apertaDa)); if (q <= 0) Chiudi(); else Fra(q + 0.005); }
            if (t < volFino) Fra(volFino - t + 0.005);
            if (forma == Forma.Linea || ingrandita)
            {
                if (dentro) { if (!ingrandita) { double q = 0.26 - (t - dentroDa); if (q <= 0) ingrandita = true; else Fra(q + 0.002); } } else if (ingrandita) { double q = 0.45 - (t - fuoriDa); if (q <= 0) ingrandita = false; else Fra(q + 0.002); }
            }
            Suoneria(t); if (Conto.Attivo && !Conto.Pausa) { double q = Conto.Rimane; if (q <= 0) { Conto.Ferma(); TimerFinito(); } else Fra(q + 0.002); }
        }
        public void Apri(Pagina p) { if (!aperta) { apertaDa = Musica.Adesso; fuoriDa = apertaDa; schedaX.Salta(SchedaX(p)); RipartiDaOggi(); Fai("agenda", null); } aperta = true; pagina = p; tempoTit = Musica.Adesso; Sporca = true; }
        public void Chiudi() { aperta = false; trascinando = false; Sporca = true; }
        public bool Aperta { get { return aperta; } }

        // ======== forma e contenuto ========
        // Da ferma i bordi cadono sempre su pixel interi: fianchi e fondo restano netti.
        float Punto { get { return T == null ? SCALA : T.S; } }
        float Pari(double v) { return (float)Math.Round(v * Punto / 2) * 2 / Punto; }
        float Intera(double v) { return (float)Math.Round(v * Punto) / Punto; }
        void Decidi()
        {
            double t = Musica.Adesso; Scadenze(t); Attive(t);
            Forma f = aperta ? Forma.Aperta : avviso != null && (Fondo != Sotto.Intero || avviso.Importante || avviso.SuVideo) ? Forma.Avviso : Fondo == Sotto.Intero || Trascinano ? Forma.Nascosta : t < volFino ? Forma.Volume : Fondo == Sotto.Finestra && !ingrandita ? Forma.Linea : prima != Cosa.Niente ? Forma.Compatta : Forma.Riposo;
            float w = 126, h = RIGA, r = 15, sv = 8, y = 0, cx = CX, dx = 0, wf = 0, sx = 0; string k = ""; bool alto = false; double rit = 0.07; float om = 0.16f, fi = 0.085f, lu = 0; Action<Tela, float, float> d = null; Action<float, float> e = null; bool gocciaSu = false;
            switch (f)
            {
                case Forma.Nascosta: y = -h - 20; om = 0; break;
                case Forma.Linea: h = LINEA; r = 4.5f; sv = 4; om = 0; fi = 0; k = "linea"; d = VLinea; rit = 0.12; break;
                case Forma.Riposo: break;
                case Forma.Compatta: k = "c:" + prima; rit = 0.05; w = Compatta(prima, out d, out e); if (seconda != Cosa.Niente) { gocciaSu = true; cx = CX - (LATO + VUOTO) / 2; } break;
                case Forma.Volume: w = 236; k = "volume"; d = VVolume; rit = 0.05; break;
                case Forma.Avviso: w = avviso.W; h = avviso.H; if (h > RIGA + 4) { r = 28; sv = 14; } k = "a:" + avviso.Chiave; d = avviso.Disegna; e = avviso.Eroi; om = 0.34f; lu = (float)avviso.Quanta; luceC = avviso.Luce; break;
                case Forma.Aperta: w = PAGINA + Fianco; wf = PAGINA; sx = -Fianco / 2; h = AltaPagina(pagina); r = 32; sv = 17; k = "p:" + pagina; alto = true; om = 0.40f; d = VistaPagina(pagina, out e); if (corpo.Ora != null && corpo.Ora.Chiave.StartsWith("p:") && corpo.Ora.Chiave != k) { dx = PagDi(corpo.Ora.Chiave) < (int)pagina ? 30 : -30; rit = 0.03; } break;
            }
            w = Pari(w); h = Intera(h); cx = Intera(cx); if (f != forma || Math.Abs(w - bw.A) > 0.4 || Math.Abs(h - bh.A) > 0.4)
            {
                bool linea = f == Forma.Linea || forma == Forma.Linea || f == Forma.Nascosta || forma == Forma.Nascosta, cresce = w * h > bw.A * bh.A; bool grande = f == Forma.Aperta || f == Forma.Avviso; double ri = linea && !grande ? 0.36 : cresce ? 0.44 : 0.38, sm = linea && !grande ? 0.82 : cresce ? 0.72 : 0.82; if (f == Forma.Aperta && forma == Forma.Aperta) { ri = 0.38; sm = 0.86; }
                bw.Modo(ri, sm); bh.Modo(ri * 1.04, sm); br.Modo(ri * 0.9, 1); bs.Modo(ri * 0.9, 1); by.Modo(linea ? 0.36 : ri, linea ? 0.84 : sm); bx.Modo(ri, sm); forma = f; Sporca = true;
            }
            bw.A = w; bh.A = h; br.A = r; bs.A = sv; by.A = y; bx.A = cx; ombraM.A = om; filoM.A = fi; luceM.A = lu; vetroM.A = Trasparente && VetroPronto ? 1 : 0;
            goccia.Modo(gocciaSu ? 0.5 : 0.26, gocciaSu ? 0.7 : 1).A = gocciaSu ? 1 : 0; sopraM.A = dentro && (f == Forma.Riposo || f == Forma.Compatta || f == Forma.Avviso || f == Forma.Volume) ? 1 : 0; if (f == Forma.Aperta) premeM.A = 0;
            if (corpo.Mostra(k, wf > 0 ? wf : w, h, alto, rit, dx, d, e, sx)) Sporca = true;
            if (f == Forma.Aperta) { bool v = t < volFino; if (piede.Ora == null) piedeY.Salta(h - 48); piedeY.A = h - 48; piede.Mostra(v ? "vol" : "schede", PAGINA, 48, true, piede.Ora == null ? 0.13 : 0, 0, v ? (Action<Tela, float, float>)PVolume : PSchede, null, sx); } else piede.Mostra("", 0, 0, true, 0, 0, null, null, 0);
            if (f == Forma.Aperta && ConCalendario) MostraCalendario(h); else NascondiCalendario();
            Action<Tela, float, float> g = null; if (gocciaSu) switch (seconda) { case Cosa.Musica: g = GMusica; break; case Cosa.Timer: g = GTimer; break; case Cosa.Claude: g = GClaude; break; case Cosa.Codex: g = GCodex; break; } if (gocciaSu || goccia.V < 0.5) bolla.Mostra(g == null ? "" : seconda.ToString(), LATO, RIGA, false, goccia.V < 0.5 ? 0.12 : 0, 0, g, null, 0);
            bool punti = f == Forma.Riposo || f == Forma.Compatta || f == Forma.Linea; micM.A = ConSistema && Mic && punti ? 1 : 0; camM.A = ConSistema && Cam && punti ? 1 : 0; puntoX.A = f == Forma.Linea ? 52 : f == Forma.Riposo ? 40 : 22;
        }
        static int PagDi(string k) { return (int)Enum.Parse(typeof(Pagina), k.Substring(2)); }

        // Fa avanzare tutto di "dt" secondi. Restituisce true se qualcosa si sta ancora muovendo.
        public bool Passo(double dt)
        {
            // "Sporca" si azzera prima di decidere: se un avviso nasce proprio adesso (un timer che scade) deve seguire un altro fotogramma.
            Sporca = false; Prossimo = double.MaxValue; Decidi(); bool m = false; foreach (var q in tutte) m |= q.Passo(dt); foreach (var q in unita) m |= q.Passo(dt, 0.002); m |= corpo.Passo(dt) | bolla.Passo(dt) | piede.Passo(dt) | fianco.Passo(dt) | giornata.Passo(dt) | copertina.Passo(dt) | ondeE.Passo(dt) | aiutante.Passo(dt);
            string su = dentro ? Trova(mx, my).Nome ?? "" : ""; if (su != sopraZona) { sopraZona = su; m = true; } foreach (var q in tasti) { q.Value.Su.A = q.Key == su ? 1 : 0; q.Value.Giu.A = q.Key == premuto && (q.Key == su || trascinando) ? 1 : 0; m |= q.Value.Su.Passo(dt, 0.003) | q.Value.Giu.Passo(dt, 0.003); }
            MuoviOnde(dt); return m;
        }
        void MuoviOnde(double dt)
        {
            double t = Musica.Adesso; float mas = 0; for (int i = 0; i < 6; i++) mas = Math.Max(mas, Onde.Fasce[i]); if (mas > 0.03f) ultimoSuono = t; bool vero = t - ultimoSuono < 1.5;
            for (int i = 0; i < 6; i++) { double a = !Brano.Suona ? 0 : vero ? Onde.Fasce[i] : 0.22 + 0.62 * Math.Abs(Math.Sin(t * (3.1 + i * 0.83) + i * 1.7) * Math.Sin(t * (1.35 + i * 0.41) + i)); fv[i] += (float)((a - fv[i]) * (1 - Math.Exp(-dt * (a > fv[i] ? 30 : 12)))); }
        }
        public bool OndeVisibili { get { return Brano.Suona && ConMusica && (ondeE.Visto || ondeE.P.V > 0.02); } }

        // ======== disegno ========
        public void Disegna(Tela t)
        {
            zone.Clear(); Anima = false; copertina.Visto = ondeE.Visto = aiutante.Visto = false; if (corpo.Ora != null && corpo.Ora.Eroi != null) corpo.Ora.Eroi(corpo.Ora.W, corpo.Ora.H);
            // Resta appesa al bordo: quando si gonfia o si schiaccia si muovono solo i fianchi e il fondo.
            bool grande = forma == Forma.Avviso; float so = sopraM.F, stretta = 1 - 0.035f * premeM.F, k = (1 + so * (grande ? 0.012f : 0.05f)) * stretta, W = Math.Max(8, (bw.F + so * (grande ? 8 : 11)) * stretta), H = Math.Max(2, (bh.F + so * (grande ? 3 : 4)) * stretta), g = goccia.F;
            float sopra = by.F, sotto = sopra + H, cx = bx.F, cy = sopra + H / 2, destra = cx + W / 2, R = Math.Min(br.F, H * 0.96f); double puls = luceM.V > 0.01 ? 0.72 + 0.28 * Math.Sin(Musica.Adesso * 4.2) : 1; if (luceM.V > 0.01) Anima = true;
            var c = new Corpo { Cx = cx, Sotto = sotto, W = W, R = R, Svaso = Math.Max(0, bs.F), Ombra = Math.Max(0, ombraM.F), Filo = Math.Max(0, filoM.F), Luce = (float)(Math.Max(0, luceM.V) * puls), Colore = luceC, Vetro = (float)vetroM.V, Sopra = sopra };
            if (g > 0.012f) { c.Bw = LATO * k * (0.74f + 0.26f * Math.Min(1, g)); c.Br = R; c.Bx = destra - LATO / 2 * k + g * (LATO + VUOTO); float sep = c.Bx - c.Bw / 2 - destra; c.Colla = 14 * (float)(Aiuto.Dolce(g * 2) * (1 - Aiuto.Tra(sep / 7.5, 0, 1))); }
            Tinta.Sul(vetroM.V); t.Inizia(c);
            using (var cl = t.Registra(delegate { corpo.Disegna(t, cx, cy, sopra, k, this); piede.Disegna(t, cx, cy, by.F + piedeY.F, 1, this); fianco.Disegna(t, cx, cy, sopra, 1, this); giornata.Disegna(t, cx, cy, sopra, 1, this); Eroi(t, cx - W / 2, destra, cy - bh.F * k / 2, k); Punti(t, cx, cy, sotto); })) t.Posa(cl, Tela.Q(cx - W / 2, -90, W, sotto + 90), R);
            if (c.Bw > 0 && g > 0.5f) using (var cl = t.Registra(delegate { bolla.Disegna(t, c.Bx, cy, sopra, k * (float)Aiuto.Tra(g, 0.6, 1.05), this); })) t.Posa(cl, Tela.Q(c.Bx - c.Bw / 2, -90, c.Bw, sotto + 90), c.Br);
        }
        void Eroi(Tela t, float sinistra, float destra, float sopra, float k)
        {
            if (copertina.P.V > 0.01) Copertina(t, sinistra + copertina.X.F * k, sopra + copertina.Y.F * k, copertina.L.F * k, copertina.P.V);
            if (ondeE.P.V > 0.01) { float l = ondeE.L.F * k, h = l * 0.78f; if (Brano.Suona) Anima = true; else if (fv[0] + fv[1] + fv[2] + fv[3] + fv[4] + fv[5] > 0.02f) Anima = true; Disegni.Onde(t, destra - ondeE.X.F * k - l / 2, sopra + ondeE.Y.F * k - h / 2, l, h, fv, Brano.T1, Tela.Mix(Brano.T1, Brano.T2, 0.75f), ondeE.P.V * (0.55 + 0.45 * playM.V)); }
            if (aiutante.P.V > 0.01) { double s = Musica.Adesso - aiuDa; Disegni.Aiutante(t, aiuCodex, sinistra + aiutante.X.F * k, sopra + aiutante.Y.F * k, aiutante.L.F, s, aiuUmore, Aiuto.Tra(aiutante.P.V, 0, 1)); if (aiuUmore == Umore.Lavora || aiuUmore == Umore.Riposo) Fra(1 / 15.0); else if (aiuUmore != Umore.Errore) Anima = true; }
        }
        // I disegni a quadretti stanno fermi solo su misure in cui ogni quadretto e' un numero intero di pixel.
        float Quadro(float k) { return Math.Max(1, (float)Math.Round(k * Punto)) / Punto; }
        void MettiAiutante(bool cx, Umore u, float x, float y, float l) { l = Quadro(l); if (cx != aiuCodex && aiutante.P.V > 0.05) aiutante.P.Salta(0.02); if (u != aiuUmore) aiuDa = Musica.Adesso; aiuCodex = cx; aiuUmore = u; aiutante.Metti(x, y, l); }
        void Copertina(Tela t, float cx, float cy, float l, double a)
        {
            float x = cx - l / 2, y = cy - l / 2, r = l * 0.19f + 2; var nuova = l > 40 ? copA : picA ?? copA; var vecchia = l > 40 ? copB : picB ?? copB;
            if (nuova == null || copM.V < 0.99) { t.Riempi(x, y, l, l, r, Tela.C(0x2C2C2E, a)); if (nuova == null) t.Icona(0xE8D6, cx, cy, l * 0.5f, Tela.A(Tinta.Grigio, a)); } if (copM.V < 0.99 && vecchia != null) t.Foto(vecchia, x, y, l, r, a); t.Foto(nuova, x, y, l, r, a * Aiuto.Tra(copM.V, 0, 1)); t.Bordo(x, y, l, l, r, B(0.11 * a));
        }
        void Punti(Tela t, float cx, float cy, float sotto)
        {
            float y = forma == Forma.Linea ? sotto - LINEA / 2 : cy, r = forma == Forma.Linea ? 2 : 3.6f, x = cx + puntoX.F; if (micM.V > 0.02) t.Cerchio(x, y, r * micM.F, Tela.A(Tinta.Arancio, Aiuto.Tra(micM.V, 0, 1))); if (camM.V > 0.02) t.Cerchio(x + (micM.V > 0.02 ? 10 * micM.F : 0), y, r * camM.F, Tela.A(Tinta.Verde, Aiuto.Tra(camM.V, 0, 1)));
        }

        // ======== mouse ========
        Tasto Area(string nome, float x, float y, float w, float h, Action fai) { return Area(nome, x, y, w, h, fai, null); }
        Tasto Area(string nome, float x, float y, float w, float h, Action fai, Action<float, bool> trascina) { Tasto k; if (!tasti.TryGetValue(nome, out k)) tasti[nome] = k = new Tasto(); if (corrente) zone.Add(new Zona { Nome = nome, X = ox + x, Y = oy + y, W = w, H = h, Fai = fai, Trascina = trascina }); return k; }
        Zona Trova(float x, float y) { for (int i = zone.Count - 1; i >= 0; i--) { var z = zone[i]; if (x >= z.X && x < z.X + z.W && y >= z.Y && y < z.Y + z.H) return z; } return new Zona(); }
        public bool SuTasto { get { return dentro && sopraZona != ""; } }
        public void Topo(float x, float y) { mx = x; my = y; if (!dentro) { dentro = true; dentroDa = Musica.Adesso; } Sporca = true; if (trascinando) { trascina.Trascina(x - trascina.X, false); } }
        public void Fuori() { if (!dentro) return; dentro = false; fuoriDa = Musica.Adesso; premuto = null; premeM.A = 0; Sporca = true; }
        bool SullaGoccia(float x) { return goccia.A == 1 && x > bx.A + bw.A / 2 + 3; }
        public void Giu(float x, float y)
        {
            Topo(x, y); var z = Trova(x, y); if (z.Nome != null) { premuto = z.Nome; if (z.Trascina != null) { trascina = z; trascinando = true; z.Trascina(x - z.X, false); } } else { premuto = SullaGoccia(x) ? "*goccia" : "*corpo"; if (forma != Forma.Aperta) premeM.A = 1; }
        }
        public void Su(float x, float y)
        {
            string p = premuto; premuto = null; premeM.A = 0; Sporca = true; if (trascinando) { trascinando = false; trascina.Trascina(x - trascina.X, true); return; } if (p == null) return; var z = Trova(x, y); if (z.Nome != null) { if (z.Nome == p && z.Fai != null) z.Fai(); return; }
            if (p == "*goccia" && SullaGoccia(x)) Vai(seconda); else if (p == "*corpo" && !SullaGoccia(x)) switch (forma) { case Forma.Avviso: var a = avviso; if (a.Clic != null) a.Clic(); if (avviso == a && !a.Fisso) a.Fine = 0; break; case Forma.Riposo: case Forma.Linea: case Forma.Compatta: Vai(prima); break; case Forma.Volume: Apri(Pagina.Musica); break; }
        }
        void Vai(Cosa c) { if (c == Cosa.Timer) Conto.Scaduto = false; if (c == Cosa.Attesa && attesa != null) Fai("chat", attesa); else Apri(c == Cosa.Musica ? Pagina.Musica : c == Cosa.Timer ? Pagina.Timer : c == Cosa.Claude || c == Cosa.Codex ? Pagina.Claude : Pagina.Ora); }
        public void Rotella(int passi) { if (dentro && SulCalendario(mx)) Scegli(scelto - passi); else if (aperta && pagina == Pagina.Timer && !Conto.Attivo) { Minuti = (int)Aiuto.Tra(Minuti + passi, 1, 180); Sporca = true; } else Fai("volume", passi * 0.02f); }
        public void RotellaX(int passi) { if (dentro && SulCalendario(mx)) Scegli(scelto + passi); }
        public void ClicFuori() { if (aperta) Chiudi(); }

        // La linea non prende i clic: si guarda solo se il mouse ci si ferma sopra.
        public static bool SullaLinea(float x, float y) { return x > CX - 72 && x < CX + 72 && y >= -1 && y < 8; }
        // Dove l'isola deve sentire il mouse: segue la forma di arrivo, non quella in movimento.
        public List<Sagoma> Tocco()
        {
            var r = new List<Sagoma>(); if (forma == Forma.Nascosta || forma == Forma.Linea) return r;   // sulla linea i clic passano alla finestra sotto
            // Parte da sopra il bordo dello schermo: gli angoli tondi in alto restano fuori e il mouse la trova anche spinto fino in cima.
            float x = bx.A2() - bw.A2() / 2, w = bw.A2(), h = by.A2() + bh.A2() + 63, rr = br.A2(); r.Add(new Sagoma { X = x - 3, Y = -60, W = w + 6, H = h, R = rr + 3 });
            if (goccia.A == 1) r.Add(new Sagoma { X = x + w + VUOTO / 2, Y = -60, W = LATO + VUOTO / 2 + 3, H = h, R = rr + 3 }); return r;
        }
    }
    static class PerMolla { public static float A2(this Molla m) { return (float)m.A; } }
}
