// Isola - tutto quello che si vede: forme compatte, avvisi e pagine aperte.
using System;
using System.Collections.Generic;
using System.Globalization;
using SharpDX.Mathematics.Interop;

namespace Isola
{
    sealed partial class Scena
    {
        static readonly CultureInfo It = new CultureInfo("it-IT"); static readonly Action<Tela, float, float> Vuota = delegate { };
        static RawColor4 B(double a) { return Tela.C(0xFFFFFF, a); }
        double Adesso { get { return Musica.Adesso; } }

        // ======== linea sottile sopra le finestre ========
        void VLinea(Tela t, float w, float h)
        {
            float x0 = 8, x1 = w - 8; if (seconda != Cosa.Niente) x1 -= 18.667f; if (prima != Cosa.Niente) Striscia(t, prima, x0, 2 / SCALA, x1 - x0); if (seconda != Cosa.Niente) Striscia(t, seconda, x1 + 5.333f, 2 / SCALA, 13.333f);
        }
        void Striscia(Tela t, Cosa c, float x, float y, float w)
        {
            double s = Adesso; const float h = 2 / SCALA; switch (c)
            {
                case Cosa.Musica: { double p = Brano.Durata > 0 ? Brano.Ora(s) / Brano.Durata : 1, a = Brano.Suona ? 1 : 0.5; t.Riempi(x, y, w, h, 1, Tela.A(Brano.T1, 0.30 * a)); t.Riempi(x, y, w * (float)p, h, 1, Tela.A(Brano.T1, a)); if (Brano.Suona) Fra(1); break; }
                case Cosa.Timer: { double p = Conto.Scaduto ? 1 : Conto.Durata > 0 ? Conto.Rimane / Conto.Durata : 0; t.Riempi(x, y, w, h, 1, Tela.A(Tinta.Arancio, 0.30)); t.Riempi(x, y, w * (float)p, h, 1, Tela.A(Tinta.Arancio, Conto.Pausa ? 0.5 : 1)); Fra(0.5); break; }
                case Cosa.Attesa: t.Riempi(x, y, w, h, 1, Tela.A(Tinta.Arancio, 0.55 + 0.45 * Math.Sin(s * 5))); Fra(0.05); break;
                default: t.Riempi(x, y, w, h, 1, Tela.A(c == Cosa.Codex ? Tinta.Codex : Tinta.Claude, 0.62 + 0.34 * Math.Sin(s * 2.4))); Fra(0.1); break;
            }
        }

        // ======== forme compatte ========
        const float SU = -1 / SCALA;   // nella riga chiusa le scritte salgono di un pixel: cosi' le cifre stanno a meta' altezza
        float Compatta(Cosa c, out Action<Tela, float, float> d, out Action<float, float> e)
        {
            e = null; switch (c)
            {
                case Cosa.Musica: d = Vuota; e = delegate { copertina.Metti(22.667f, RIGA / 2, 26.667f); ondeE.Metti(22, RIGA / 2, 22.667f); }; return 196;
                case Cosa.Timer: d = VTimerC; return Conto.Scaduto ? 176 : Conto.Rimane >= 3600 ? 196 : 176;
                case Cosa.Attesa: d = VAttesaC; e = delegate { if (attesa != null) MettiAiutante(attesa.Codex, Umore.Aspetta, 24, 18, 1.333f); }; return 190;
                default: { bool cx = c == Cosa.Codex; d = delegate(Tela t, float w, float h) { VLavoroC(t, w, h, cx ? codex : claude, cx); }; e = delegate { MettiAiutante(cx, Umore.Lavora, 24, 18, 1.333f); }; return 176; }
            }
        }
        void VTimerC(Tela t, float w, float h)
        {
            if (Conto.Scaduto) { double v = Math.Sin(Adesso * 2) > 0.2 ? Math.Sin(Adesso * 34) * 0.22 : 0; t.Con(Tela.Gira(v, 22.667f, 10), delegate { t.Icona(0xEA8F, 22.667f, h / 2, 18.667f, Tinta.Arancio); }); t.Testo("Finito", 60, SU, w - 74.667f, h, 15.5f, Peso.Semi, Tinta.Arancio, 1); Fra(0.03); return; }
            double r = Conto.Rimane; Anello(t, 22.667f, h / 2, 8.667f, 2.667f, r / Math.Max(1, Conto.Durata)); t.Testo(Aiuto.Tempo(Math.Ceiling(r)), 40, SU, w - 54.667f, h, 16, Peso.Semi, Tela.A(Tinta.Arancio, Conto.Pausa ? 0.55 : 1), 1, true, 1); if (!Conto.Pausa) Fra(r - Math.Floor(r) + 0.004);
        }
        void Anello(Tela t, float cx, float cy, float r, float sp, double p) { t.Anello(cx, cy, r, sp, 1, Tela.A(Tinta.Arancio, 0.28)); t.Anello(cx, cy, r, sp, p, Tela.A(Tinta.Arancio, Conto.Pausa ? 0.6 : 1)); }
        void VLavoroC(Tela t, float w, float h, Lavoro l, bool cx) { if (l == null) return; double s = Math.Max(0, Adesso - l.Inizio); t.Testo(Aiuto.Tempo(s), 40, SU, w - 54.667f, h, 16, Peso.Semi, cx ? Tinta.Codex : Tinta.Claude, 1, true, 1); Fra(1 - (s - Math.Floor(s)) + 0.004); }
        void VAttesaC(Tela t, float w, float h) { t.Testo("Ti aspetta", 40, SU, w - 54.667f, h, 15.5f, Peso.Semi, Tela.A(Tinta.Arancio, 0.88 + 0.12 * Math.Sin(Adesso * 4)), 1); Fra(0.033); }

        // Linguetta a destra: la seconda cosa in corso.
        void GMusica(Tela t, float w, float h) { float l = 26.667f; if (picA != null) t.Foto(picA, w / 2 - l / 2, h / 2 - l / 2, l, 7, 1); else t.Icona(0xE8D6, w / 2, h / 2, 16, Tinta.Bianco); }
        void GTimer(Tela t, float w, float h)
        {
            if (Conto.Scaduto) { t.Icona(0xEA8F, w / 2, h / 2, 18.667f, Tinta.Arancio); return; } double r = Math.Ceiling(Conto.Rimane); Anello(t, w / 2, h / 2, 12.667f, 2.667f, Conto.Rimane / Math.Max(1, Conto.Durata)); t.Testo(r > 60 ? Math.Ceiling(r / 60).ToString("0") : r.ToString("0"), 0, 0, w, h - 0.6f, 13, Peso.Grasso, Tinta.Arancio, 0, true, 1); if (!Conto.Pausa) Fra(Conto.Rimane - Math.Floor(Conto.Rimane) + 0.004);
        }
        void GClaude(Tela t, float w, float h) { Disegni.Aiutante(t, false, w / 2, h / 2 - 0.667f, Quadro(1.333f), Adesso, Umore.Lavora, 1); Fra(1 / 15.0); }
        void GCodex(Tela t, float w, float h) { Disegni.Aiutante(t, true, w / 2, h / 2 - 0.667f, Quadro(1.333f), Adesso, Umore.Lavora, 1); Fra(1 / 15.0); }

        // ======== volume ========
        int IconaVolume() { return Muto || Volume < 0.005f ? 0xE74F : Volume < 0.34f ? 0xE993 : Volume < 0.67f ? 0xE994 : 0xE995; }
        void BarraVolume(Tela t, float x, float y, float w, float h) { t.Riempi(x, y - h / 2, w, h, h / 2, B(0.22)); float p = (float)Aiuto.Tra(volM.V, 0, 1); if (p > 0.003f) t.Riempi(x, y - h / 2, Math.Max(h, w * p), h, h / 2, Tinta.Bianco); }
        void VVolume(Tela t, float w, float h) { t.Icona(IconaVolume(), 22.667f, h / 2, 17.333f, Tinta.Bianco); BarraVolume(t, 42.667f, h / 2, w - 42.667f - 58.667f, 5.333f); t.Testo(Muto ? "Muto" : Math.Round(Volume * 100).ToString("0"), w - 56, SU, 41.333f, h, 15, Peso.Semi, Tela.A(Tinta.Bianco, 0.85), 1, true, 1); }
        void PVolume(Tela t, float w, float h) { t.Icona(IconaVolume(), 38.667f, 20, 18.667f, Tinta.Bianco); BarraVolume(t, 64, 20, w - 64 - 77.333f, 5.333f); t.Testo(Muto ? "Muto" : Math.Round(Volume * 100).ToString("0"), w - 72, 8, 45.333f, 24, 15, Peso.Semi, Tela.A(Tinta.Bianco, 0.85), 1, true, 1); }

        // ======== avvisi ========
        static readonly int[] colori = { 0x0A84FF, 0x30D158, 0xFF9F0A, 0xBF5AF2, 0xFF375F, 0x64D2FF };
        void IconaApp(Tela t, Immagine i, string nome, float x, float y, float l) { if (i != null) { t.Foto(i, x, y, l, l * 0.235f, 1); return; } int c = 0; foreach (char q in nome) c = (c * 31 + q) & 0xFFFF; t.Riempi(x, y, l, l, l * 0.235f, Tela.C(colori[c % colori.Length], 1)); t.Testo(nome == "" ? "?" : nome.Substring(0, 1).ToUpper(), x, y - 1, l, l, l * 0.5f, Peso.Semi, Tinta.Bianco, 0); }
        void Chiudino(Tela t, float w, string chiave) { if (sopraM.V < 0.05) return; var k = Area("via", w - 36, 8, 28, 28, delegate { TogliAvviso(chiave); }); float a = (float)Aiuto.Tra(sopraM.V, 0, 1); t.Cerchio(w - 22, 22, 10.5f * (1 - 0.1f * k.Giu.F), B(a * (0.13 + 0.12 * k.Su.V))); t.Icona(0xE711, w - 22, 22, 10, B(a * 0.9)); }

        public void Notifica(Messaggio m)
        {
            string k = "n:" + m.Codice + "|" + m.Titolo; const float xt = 74.667f, wt = 384 - xt - 22; int righe = T == null ? 1 : Math.Max(1, Math.Min(2, T.Righe(m.Testo, wt, 15.5f, Peso.Normale))); float h0 = righe > 1 ? 98.667f : 77.333f;
            Avvisa(new Avviso
            {
                Chiave = k, SuVideo = true, W = 384, H = h0, Dura = Math.Min(9, 4.8 + m.Testo.Length * 0.03), Clic = delegate { Fai("notifica", m); },
                Disegna = delegate(Tela t, float w, float h)
                {
                    IconaApp(t, m.Icona, m.App, 17.333f, (h - 42.667f) / 2, 42.667f); float y = 16.667f, wa = m.App == m.Titolo ? 0 : Math.Min(120, t.Larghezza(m.App, 14, Peso.Normale, false)) + 12;
                    t.Testo(m.Titolo, xt, y, w - xt - 22 - Math.Max(wa, sopraM.F * 24), 22, 16.5f, Peso.Semi, Tinta.Bianco, -1); if (wa > 0) t.Testo(m.App, w - 152, y + 0.5f, 130, 21, 14, Peso.Normale, Tela.A(Tinta.Grigio, 1 - Aiuto.Tra(sopraM.V, 0, 1)), 1); t.Testo(m.Testo, xt, y + 21.5f, wt, righe > 1 ? 44 : 21, 15.5f, Peso.Normale, B(0.82), -1, false, righe); Chiudino(t, w, k);
                }
            });
        }
        static string Quanto(double s) { return s < 60 ? Math.Max(1, Math.Round(s)).ToString("0") + " s" : s < 3600 ? Math.Floor(s / 60) + " min" + (s < 600 && s % 60 >= 1 ? " " + Math.Floor(s % 60) + " s" : "") : Math.Floor(s / 3600) + " h " + Math.Floor(s / 60 % 60) + " min"; }
        // davanti = l'utente sta gia' guardando il programma dove gira la chat: basta un cenno.
        public void Assistente(Lavoro l, bool davanti)
        {
            string k = "chat:" + l.Id, chi = l.Codex ? "Codex" : "Claude"; var tinta = l.Codex ? Tinta.Codex : Tinta.Claude; Action clic = delegate { Fai("chat", l); }; double nato = -1;
            if (l.Stato == Umore.Finito && davanti)
            {
                Avvisa(new Avviso { Chiave = k, W = 176, H = RIGA, Dura = 2.6, Clic = clic, Eroi = delegate { MettiAiutante(l.Codex, Umore.Finito, 24, l.Codex ? 20 : 21.333f, 1.333f); }, Disegna = delegate(Tela t, float w, float h) { if (nato < 0) nato = Adesso; Disegni.Spunta(t, w - 22.667f, h / 2, 9.333f, (Adesso - nato) / 0.7, Tinta.Verde); if (Adesso - nato < 0.8) Anima = true; } }); return;
            }
            const float xt = 90.667f; float bassa = l.Codex ? 88 : 77.333f;   // Codex e' piu' alto di Clawd
            if (l.Stato == Umore.Finito)
            {
                Avvisa(new Avviso
                {
                    Chiave = k, W = 373.333f, H = bassa, Dura = 6, Importante = true, Clic = clic, Eroi = delegate { MettiAiutante(l.Codex, Umore.Finito, 48, bassa / 2 + 4, 2.667f); },
                    Disegna = delegate(Tela t, float w, float h) { if (nato < 0) nato = Adesso; string a = chi + " ha finito"; float y = (h - 43) / 2; t.Testo(a, xt, y, 200, 19.5f, 14.5f, Peso.Semi, tinta, -1); if (l.Durata >= 1) t.Testo("in " + Quanto(l.Durata), xt + t.Larghezza(a, 14.5f, Peso.Semi, false) + 7, y, 120, 19.5f, 14.5f, Peso.Normale, Tinta.Grigio, -1); t.Testo(l.Titolo, xt, y + 19.5f, w - xt - 62, 24, 17, Peso.Semi, Tinta.Bianco, -1); Disegni.Spunta(t, w - 36, h / 2, 13.333f, (Adesso - nato) / 0.75, Tinta.Verde); if (Adesso - nato < 0.85) Anima = true; }
                }); return;
            }
            if (l.Stato == Umore.Aspetta && davanti) return;
            bool err = l.Stato == Umore.Errore; string dom = l.Domanda == "" ? "Ha bisogno di te" : l.Domanda; int righe = T == null ? 1 : Math.Max(1, Math.Min(3, T.Righe(dom, 381.333f - xt - 24, 16, Peso.Medio))); var col = err ? Tinta.Rosso : Tinta.Arancio; float alta = Math.Max(bassa, 56 + righe * 21.333f);
            Avvisa(new Avviso
            {
                Chiave = k, W = 381.333f, H = alta, Dura = err ? 8 : 9, Importante = true, Clic = clic, Luce = col, Quanta = 0.42, Eroi = delegate { MettiAiutante(l.Codex, err ? Umore.Errore : Umore.Aspetta, 48, alta / 2 + 1.333f, 2.667f); },
                Disegna = delegate(Tela t, float w, float h) { string a = err ? chi + " si \u00e8 fermato" : chi + " ti aspetta"; float y = (h - 20 - righe * 21.333f) / 2; t.Testo(a, xt, y, 170, 19.5f, 14.5f, Peso.Semi, col, -1); float wa = t.Larghezza(a, 14.5f, Peso.Semi, false); t.Testo(l.Titolo, xt + wa + 12, y, w - xt - wa - 12 - 24, 19.5f, 14, Peso.Normale, Tela.A(Tinta.Grigio, 0.85), 1); t.Testo(dom, xt, y + 20, w - xt - 24, righe * 21.333f + 4, 16, Peso.Medio, Tinta.Bianco, -1, false, Math.Max(2, righe)); }
            });
        }
        public void Dispositivo(string nome, bool su, int icona, string sotto, Action clic = null)
        {
            double nato = -1; Avvisa(new Avviso { Chiave = "d:" + nome, W = (float)Aiuto.Tra(152 + (T == null ? 110 : T.Larghezza(nome, 16.5f, Peso.Semi, false)), 250, 384), H = 61.333f, Dura = 3.2, Clic = clic, Disegna = delegate(Tela t, float w, float h) { if (nato < 0) nato = Adesso; t.Cerchio(33.333f, h / 2, 18.667f, Tela.C(0x2C2C2E, 1)); t.Icona(icona, 33.333f, h / 2, 18.667f, su ? Tinta.Bianco : Tinta.Grigio); t.Testo(nome, 66.667f, 9.5f, w - 66 - 56, 22, 16.5f, Peso.Semi, Tinta.Bianco, -1); t.Testo(sotto, 66.667f, 30.5f, w - 66 - 56, 20, 14.5f, Peso.Normale, Tinta.Grigio, -1); if (su) Disegni.Spunta(t, w - 33.333f, h / 2, 11.333f, (Adesso - nato) / 0.75, Tinta.Verde); else t.Icona(0xE711, w - 33.333f, h / 2, 12, Tinta.Tenue); if (Adesso - nato < 0.85) Anima = true; } });
        }
        public void TimerFinito()
        {
            double dur = Conto.Durata; Fai("sveglia", true); bool preso = false; Action basta = delegate { preso = true; TogliAvviso("timer"); }, ancora = delegate { preso = true; TogliAvviso("timer"); Conto.Parti(dur); Fai("timer", null); };
            Avvisa(new Avviso
            {
                Chiave = "timer", W = 376, H = 85.333f, Fisso = true, Importante = true, Clic = basta, Chiuso = delegate { Fai("sveglia", false); if (!preso) { Conto.Scaduto = true; Conto.Fine = Adesso; } Fai("timer", null); }, Luce = Tinta.Arancio, Quanta = 0.5,
                Disegna = delegate(Tela t, float w, float h)
                {
                    double s = Adesso, v = s % 1.6 < 0.9 ? Math.Sin(s * 38) * 0.24 : 0; t.Cerchio(42.667f, h / 2, 24, Tela.A(Tinta.Arancio, 0.20)); t.Con(Tela.Gira(v, 42.667f, h / 2 - 9), delegate { t.Icona(0xEA8F, 42.667f, h / 2, 24, Tinta.Arancio); }); t.Testo("Timer", 82.667f, 19.5f, 120, 19.5f, 14.5f, Peso.Semi, Tinta.Arancio, -1); t.Testo(Quanto(dur) + " passati", 82.667f, 39, w - 82 - 120, 26, 18.5f, Peso.Semi, Tinta.Bianco, -1);
                    TondoPieno(t, "ripeti", w - 93.333f, h / 2, 21.333f, Tela.C(0x3A3A3C, 1), ancora, delegate(float k) { t.Icona(0xE72C, w - 93.333f, h / 2, 18.667f * k, Tinta.Bianco); }); TondoPieno(t, "basta", w - 42.667f, h / 2, 21.333f, Tinta.Arancio, basta, delegate(float k) { t.Icona(0xE711, w - 42.667f, h / 2, 16 * k, Tela.C(0, 1)); }); Anima = true;
                }
            });
        }
        void Suoneria(double t) { if (avviso != null && avviso.Chiave == "timer" && avviso.Fisso) { double q = 30 - (t - avviso.Da); if (q <= 0) { avviso.Fisso = false; avviso.Fine = 0; } else Fra(q + 0.01); } if (Conto.Scaduto && t - Conto.Fine > 3600) Conto.Scaduto = false; }
        public void Benvenuto()
        {
            Avvisa(new Avviso { Chiave = "ciao", W = 373.333f, H = 96, Dura = 9, Clic = delegate { Apri(Pagina.Ora); }, Eroi = delegate { MettiAiutante(false, Umore.Aspetta, 48, 49.333f, 2.667f); }, Disegna = delegate(Tela t, float w, float h) { t.Testo("Ciao, sono l'Isola", 90.667f, 15, w - 110, 25, 18, Peso.Semi, Tinta.Bianco, -1); t.Testo("Cliccami quando vuoi. Col tasto destro scegli che cosa ti mostro.", 90.667f, 40.5f, w - 90.667f - 18, 42, 14.5f, Peso.Normale, Tinta.Grigio, -1, false, 2); } });
        }

        // ======== pezzi comuni delle pagine ========
        void TondoPieno(Tela t, string nome, float cx, float cy, float r, RawColor4 c, Action fai, Action<float> icona) { var k = Area(nome, cx - r, cy - r, r * 2, r * 2, fai); float s = 1 - 0.10f * k.Giu.F; t.Cerchio(cx, cy, r * s, c); t.Cerchio(cx, cy, r * s, B(0.10 * k.Su.V)); icona(s); }
        void Tocco(Tela t, string nome, float cx, float cy, float r, Action fai, Action<float> icona) { var k = Area(nome, cx - r, cy - r, r * 2, r * 2, fai); float s = 1 - 0.14f * k.Giu.F; t.Cerchio(cx, cy, r * (0.9f + 0.1f * k.Su.F) * s, B(0.09 * k.Su.V + 0.07 * k.Giu.V)); icona(s); }

        float AltaPagina(Pagina p)
        {
            switch (p) { case Pagina.Ora: return 180; case Pagina.Musica: return Brano.Presente ? 224 : 164; case Pagina.Timer: return Conto.Attivo ? 172 : 196; default: { int n = Math.Min(3, Lavori.Count); return Math.Max(ConCalendario ? 164 : 0, 13.333f + (n == 0 ? 80 : n * 48) + (Limiti.Count > 0 ? 58.667f : 0) + 50.667f); } }
        }
        Action<Tela, float, float> VistaPagina(Pagina p, out Action<float, float> e)
        {
            e = null; switch (p) { case Pagina.Ora: return VOra; case Pagina.Musica: if (Brano.Presente) e = delegate { copertina.Metti(52, 50.667f, 64); ondeE.Metti(34 + Fianco, 46.667f, 22.667f); }; return VMusica; case Pagina.Timer: return VTimer; default: if (Lavori.Count == 0) e = delegate { MettiAiutante(false, Umore.Riposo, 52, 53.333f, 2.667f); }; return VClaude; }
        }
        static float SchedaX(Pagina p) { return 196 + ((int)p - 1.5f) * 64; }
        void PSchede(Tela t, float w, float h)
        {
            schedaX.A = SchedaX(pagina); if (schedaX.V < 1) schedaX.Salta(schedaX.A); t.Riempi(schedaX.F - 28, 5.333f, 56, 32, 16, Tinta.Scheda);
            for (int i = 0; i < 4; i++)
            {
                var p = (Pagina)i; float x = SchedaX(p), y = 21.333f; var k = Area("s" + i, x - 32, 0, 64, 44, delegate { if (pagina != p) { pagina = p; tempoTit = Adesso; Sporca = true; } }); bool qui = p == pagina; float s = 1 - 0.12f * k.Giu.F; var c = qui ? Tinta.Bianco : Tela.A(B(1), 0.50 + 0.28 * Tinta.Vetro + (0.30 - 0.12 * Tinta.Vetro) * k.Su.V);
                if (i < 3) t.Icona(i == 0 ? 0xE823 : i == 1 ? 0xE8D6 : 0xE916, x, y, 18.667f * s, c); else Disegni.Clawd(t, x - 11 * Quadro(1.333f), y - 10, Quadro(1.333f), 0.5, Umore.Fermo, qui ? 1 : 0.55 + 0.2 * Tinta.Vetro + 0.25 * k.Su.V);
            }
        }

        // ======== pagina: ora ========
        void VOra(Tela t, float w, float h)
        {
            var o = Orario(); string uso = Mic && Cam ? "Microfono e webcam in uso" : Mic ? "Microfono in uso" : Cam ? "Webcam in uso" : ""; float g = uso == "" ? 8 : 0; t.Testo(o.ToString("HH:mm"), 24, 14 + g, 230, 66, 64, Peso.Medio, Tinta.Bianco, -1, true, 1);
            string d = o.ToString("dddd d MMMM", It); d = char.ToUpper(d[0], It) + d.Substring(1); t.Testo(d, 27, 81 + g, 230, 22, 16.5f, Peso.Medio, Tinta.Grigio, -1); if (uso != "") { t.Cerchio(31.333f, 116, 4, Cam ? Tinta.Verde : Tinta.Arancio); t.Testo(uso, 42.667f, 106, 220, 19, 14, Peso.Normale, Tinta.Grigio, -1); }
            Quadrante(t, w - 76, 72, 50.667f, o); Anima = true;
        }
        static void Lancetta(Tela t, float cx, float cy, double a, float da, float al, float sp, RawColor4 c) { float s = (float)Math.Sin(a), k = -(float)Math.Cos(a); t.Linea(cx + s * da, cy + k * da, cx + s * al, cy + k * al, sp, c); }
        static void Quadrante(Tela t, float cx, float cy, float r, DateTime o)
        {
            t.Cerchio(cx, cy, r, Tela.C(0x1C1C1E, 1)); double s = o.Second + o.Millisecond / 1000.0, m = o.Minute + s / 60, h = o.Hour % 12 + m / 60; for (int i = 0; i < 60; i++) { bool ora = i % 5 == 0; Lancetta(t, cx, cy, i * Math.PI / 30, r - (ora ? 9.5f : 6.5f), r - 4, ora ? 2 : 1.333f, B(ora ? 0.85 : 0.26)); }
            double ah = h * Math.PI / 6, am = m * Math.PI / 30, sec = s * Math.PI / 30; Lancetta(t, cx, cy, ah, 0, r * 0.5f, 1.6f, Tinta.Bianco); Lancetta(t, cx, cy, ah, 8, r * 0.5f, 4.4f, Tinta.Bianco); Lancetta(t, cx, cy, am, 0, r * 0.78f, 1.6f, Tinta.Bianco); Lancetta(t, cx, cy, am, 8, r * 0.78f, 3.6f, Tinta.Bianco);
            t.Cerchio(cx, cy, 3.4f, Tinta.Bianco); Lancetta(t, cx, cy, sec, -10, r * 0.86f, 1.4f, Tinta.Arancio); t.Cerchio(cx, cy, 2.3f, Tinta.Arancio); t.Cerchio(cx, cy, 0.9f, Tela.C(0x1C1C1E, 1));
        }

        // ======== pagina: musica ========
        void Titoli(Tela t, StatoMusica b, float w, double tempo) { if (t.Scorre(b.Titolo, 98.667f, 24.5f, w - 98 - 64, 26, 18, Peso.Semi, Tinta.Bianco, tempo)) Anima = true; t.Testo(b.Artista, 98.667f, 50.5f, w - 98 - 64, 21, 15.5f, Peso.Normale, Tinta.Grigio, -1); }
        void VMusica(Tela t, float w, float h)
        {
            if (!Brano.Presente)
            {
                t.Riempi(20, 20, 64, 64, 14.667f, Tela.C(0x1C1C1E, 1)); t.Icona(0xE8D6, 52, 52, 29.333f, Tinta.Tenue); t.Testo("Niente in riproduzione", 102.667f, 21, 270, 25, 17, Peso.Semi, Tinta.Bianco, -1); var kk = Area("apriSp", 102.667f, 52, 120, 32, delegate { Fai("spotify", null); }); float q = 1 - 0.05f * kk.Giu.F; t.Riempi(162.667f - 60 * q, 68 - 16 * q, 120 * q, 32 * q, 16, Tela.C(0x1ED760, 1)); t.Riempi(162.667f - 60 * q, 68 - 16 * q, 120 * q, 32 * q, 16, B(0.14 * kk.Su.V)); t.Testo("Apri Spotify", 102.667f, 51.5f, 120, 32, 15, Peso.Semi, Tela.C(0, 1), 0); return;
            }
            double ora = Adesso; Area("brano", 16, 14, w - 32, 72, delegate { Fai("spotify", null); });
            if (cambioM.V < 0.99) { t.Strato(1 - cambioM.V * 1.6, 1, 98, 48, delegate { Titoli(t, branoPrima, w, 0); }); t.Strato((cambioM.V - 0.25) / 0.75, 1, 98, 48, delegate { Titoli(t, Brano, w, 0); }); } else Titoli(t, Brano, w, ora - tempoTit);
            double dur = Brano.Durata; float lt = dur >= 3600 ? 60 : 45.333f, x0 = 21.333f + lt, lw = w - 2 * x0 - 4, y = 104.667f; double pos = trascinando ? trascinaA * dur : Brano.Ora(ora), p = dur > 0 ? pos / dur : 0;
            var k = Area("barra", x0 - 8, y - 14, lw + 16, 28, null, dur <= 0 || Brano.Pubblicita ? (Action<float, bool>)null : delegate(float x, bool fine) { trascinaA = Aiuto.Tra((x - 8) / lw, 0, 1); if (fine) { Brano.Pos = trascinaA * dur; Brano.Letto = Adesso; Fai("vai", trascinaA * dur); } }); barraM.A = trascinando || k.Su.A > 0 ? 1 : 0; float sp = 6.667f + 4 * barraM.F;
            t.Riempi(x0, y - sp / 2, lw, sp, sp / 2, B(0.22)); if (p > 0) t.Riempi(x0, y - sp / 2, Math.Max(sp, lw * (float)p), sp, sp / 2, B(0.80 + 0.20 * barraM.V)); t.Testo(Aiuto.Tempo(pos), 21.333f, y - 10.5f, lt, 20, 13.5f, Peso.Medio, Tinta.Grigio, -1, true, 1); t.Testo("-" + Aiuto.Tempo(Math.Max(0, dur - pos)), w - 25.333f - lt, y - 10.5f, lt + 4, 20, 13.5f, Peso.Medio, Tinta.Grigio, 1, true, 1); if (Brano.Suona) Fra(0.25);
            float cy = 146.667f, c0 = w / 2; Tocco(t, "prima", c0 - 69.333f, cy, 23, delegate { Fai("prima", null); }, delegate(float s) { Disegni.Salta(t, c0 - 69.333f, cy, 25 * s, -1, Tinta.Bianco); }); Tocco(t, "dopo", c0 + 69.333f, cy, 23, delegate { Fai("dopo", null); }, delegate(float s) { Disegni.Salta(t, c0 + 69.333f, cy, 25 * s, 1, Tinta.Bianco); });
            Tocco(t, "suona", c0, cy, 27, delegate { Brano.Suona = !Brano.Suona; Brano.Pos = pos; Brano.Letto = Adesso; if (!Brano.Suona) pausaDa = Adesso; playM.A = Brano.Suona ? 1 : 0; Fai("suona", null); }, delegate(float s) { float m = (float)Aiuto.Tra(playM.V, 0, 1); if (m > 0.02f) Disegni.Pausa(t, c0, cy, 27 * s * (0.6f + 0.4f * m), B(m)); if (m < 0.98f) Disegni.Play(t, c0, cy, 28 * s * (1 - 0.4f * m), B(1 - m)); });
            var viva = Brano.T1; Tocco(t, "casuale", c0 - 141.333f, cy, 20, delegate { Fai("casuale", null); }, delegate(float s) { t.Icona(0xE8B1, c0 - 141.333f, cy, 18.667f * s, Brano.Casuale ? viva : Tinta.Grigio); }); Tocco(t, "ripeti", c0 + 141.333f, cy, 20, delegate { Fai("ripeti", null); }, delegate(float s) { t.Icona(Brano.Ripeti == 2 ? 0xE8ED : 0xE8EE, c0 + 141.333f, cy, 18.667f * s, Brano.Ripeti > 0 ? viva : Tinta.Grigio); });
        }

        // ======== pagina: timer ========
        static readonly int[] pronti = { 1, 3, 5, 10, 15, 30 };
        void Avvia(int min) { Minuti = min; Conto.Scaduto = false; Conto.Parti(min * 60); Sporca = true; Fai("timer", null); }
        void VTimer(Tela t, float w, float h)
        {
            if (Conto.Attivo)
            {
                double r = Conto.Rimane; TondoPieno(t, "pausa", 46.667f, 52, 25.333f, Tela.A(Tinta.Arancio, 0.26), delegate { Conto.Sospendi(); Sporca = true; Fai("timer", null); }, delegate(float s) { if (Conto.Pausa) Disegni.Play(t, 46.667f, 52, 21 * s, Tinta.Arancio); else Disegni.Pausa(t, 46.667f, 52, 20 * s, Tinta.Arancio); }); TondoPieno(t, "annulla", 106.667f, 52, 25.333f, Tela.C(0x3A3A3C, 1), delegate { Conto.Ferma(); Sporca = true; Fai("timer", null); }, delegate(float s) { t.Icona(0xE711, 106.667f, 52, 18.667f * s, Tinta.Bianco); });
                string c = Aiuto.Tempo(Math.Ceiling(r)); float corpo2 = c.Length > 5 ? 44 : 54; t.Testo(c, 140, 20, w - 140 - 24, 62, corpo2, Peso.Normale, Tela.A(Tinta.Arancio, Conto.Pausa ? 0.6 : 1), 1, true, 1); float lw = w - 48; t.Riempi(24, 94.667f, lw, 5.333f, 2.667f, Tela.A(Tinta.Arancio, 0.24)); t.Riempi(24, 94.667f, Math.Max(5.333f, lw * (float)(r / Math.Max(1, Conto.Durata))), 5.333f, 2.667f, Tela.A(Tinta.Arancio, Conto.Pausa ? 0.6 : 1));
                t.Testo(Conto.Pausa ? "In pausa" : "Finisce alle " + Orario().AddSeconds(r).ToString("HH:mm"), 24, 103, lw, 19, 14, Peso.Normale, Tinta.Grigio, 1); if (!Conto.Pausa) Fra(Math.Min(0.25, r - Math.Floor(r) + 0.004)); return;
            }
            TondoPieno(t, "meno", 45.333f, 52, 21.333f, Tela.C(0x2C2C2E, 1), delegate { Minuti = Math.Max(1, Minuti - 1); Sporca = true; }, delegate(float s) { t.Icona(0xE738, 45.333f, 52, 16 * s, Tinta.Bianco); }); t.Testo(Aiuto.Tempo(Minuti * 60), 70, 21, 156, 60, Minuti >= 60 ? 42 : 52, Peso.Normale, Tinta.Bianco, 0, true, 1); TondoPieno(t, "piu", 250.667f, 52, 21.333f, Tela.C(0x2C2C2E, 1), delegate { Minuti = Math.Min(180, Minuti + 1); Sporca = true; }, delegate(float s) { t.Icona(0xE710, 250.667f, 52, 16 * s, Tinta.Bianco); });
            TondoPieno(t, "parti", w - 52, 52, 29.333f, Tinta.Arancio, delegate { Avvia(Minuti); }, delegate(float s) { Disegni.Play(t, w - 51, 52, 24 * s, Tela.C(0, 1)); });
            const float cw = 56, ch = 34.667f, y0 = 98.667f; for (int i = 0; i < 6; i++) { int m = pronti[i]; float x = 14.667f + i * (cw + 5.333f); var k = Area("t" + m, x, y0, cw, ch, delegate { Avvia(m); }); float s = 1 - 0.06f * k.Giu.F; t.Riempi(x + cw / 2 * (1 - s), y0 + ch / 2 * (1 - s), cw * s, ch * s, ch / 2, Tela.C(0x1C1C1E, 1)); t.Riempi(x + cw / 2 * (1 - s), y0 + ch / 2 * (1 - s), cw * s, ch * s, ch / 2, B(0.10 * k.Su.V)); t.Testo(m + " min", x, y0 - 0.5f, cw, ch, 14, Peso.Medio, Tinta.Bianco, 0); }
        }

        // ======== pagina: Claude e Codex ========
        static string Corto(string n) { return n.StartsWith("Limite di ") ? n.Substring(10) : n.StartsWith("Settiman") ? "Settimana" : n; }
        void VClaude(Tela t, float w, float h)
        {
            float y = 13.333f; double ora = Adesso; int n = Math.Min(3, Lavori.Count);
            if (n == 0) { t.Testo("Nessuno al lavoro", 98.667f, 20, 270, 25, 17, Peso.Semi, Tinta.Bianco, -1); t.Testo("Quando Claude o Codex lavorano per te, li vedi qui.", 98.667f, 45, w - 98 - 24, 42, 14.5f, Peso.Normale, Tinta.Grigio, -1, false, 2); y += 80; }
            for (int i = 0; i < n; i++)
            {
                var l = Lavori[i]; var k = Area("chat" + i, 9.333f, y, w - 18.667f, 45.333f, delegate { Fai("chat", l); }); t.Riempi(9.333f, y, w - 18.667f, 45.333f, 16, B(0.07 * k.Su.V + 0.05 * k.Giu.V)); var col = l.Codex ? Tinta.Codex : Tinta.Claude; Disegni.Aiutante(t, l.Codex, 37.333f, y + 22, Quadro(1.333f), ora, l.Stato, 1); if (l.Stato == Umore.Aspetta || l.Stato == Umore.Finito) Anima = true; else Fra(1 / 15.0);
                string s = l.Stato == Umore.Lavora ? l.Attivita : l.Stato == Umore.Finito ? "Finito " + (ora - l.Cambio < 60 ? "adesso" : Quanto(Math.Floor((ora - l.Cambio) / 60) * 60) + " fa") : l.Domanda; var cs = l.Stato == Umore.Aspetta ? Tinta.Arancio : l.Stato == Umore.Errore ? Tinta.Rosso : Tinta.Grigio; t.Testo(l.Titolo, 68, y + 2.5f, w - 68 - 86, 21, 15.5f, Peso.Semi, Tinta.Bianco, -1); t.Testo(s, 68, y + 22.5f, w - 68 - 86, 19, 14, Peso.Normale, cs, -1);
                float xd = w - 34.667f; if (l.Stato == Umore.Lavora) { double d = Math.Max(0, ora - l.Inizio); t.Testo(Aiuto.Tempo(d), w - 86.667f, y, 64, 45.333f, 15.5f, Peso.Semi, col, 1, true, 1); } else if (l.Stato == Umore.Finito) Disegni.Spunta(t, xd, y + 22.667f, 10, 1, Tinta.Verde); else { t.Cerchio(xd, y + 22.667f, 10.667f, l.Stato == Umore.Errore ? Tinta.Rosso : Tinta.Arancio); t.Testo(l.Stato == Umore.Errore ? "!" : "?", xd - 12, y + 10, 24, 24, 15.5f, Peso.Grasso, Tela.C(0, 1), 0); } y += 48;
            }
            if (Limiti.Count > 0)
            {
                t.Riempi(24, y + 4, w - 48, 1.333f, 0, B(0.10)); y += 8; int q = Math.Min(2, Limiti.Count); for (int i = 0; i < q; i++)
                {
                    var l = Limiti[i]; float x = i == 0 ? 21.333f : w / 2 + 5.333f; var c = l.Usato >= 0.95 ? Tinta.Rosso : l.Usato >= 0.75 ? Tinta.Arancio : Tinta.Verde; t.Anello(x + 16, y + 24, 14.667f, 3.333f, 1, Tela.A(c, 0.24)); t.Anello(x + 16, y + 24, 14.667f, 3.333f, Aiuto.Tra(l.Usato, 0, 1), c); t.Testo((l.Usato * 100).ToString("0"), x, y + 11.5f, 32, 24, 12.5f, Peso.Semi, Tinta.Bianco, 0, true, 1);
                    t.Testo(Corto(l.Nome), x + 41.333f, y + 4.5f, 130, 19.5f, 14.5f, Peso.Semi, Tinta.Bianco, -1); var o = Orario(); string a = l.Azzera <= o ? "azzerato" : l.Azzera.Date == o.Date || (l.Azzera - o).TotalHours < 12 ? "si azzera alle " + l.Azzera.ToString("HH:mm") : "si azzera " + l.Azzera.ToString("ddd d MMM", It); t.Testo(a, x + 41.333f, y + 23.5f, 134, 18, 13.5f, Peso.Normale, Tinta.Grigio, -1);
                }
            }
        }
    }
}
