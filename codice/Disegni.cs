// Isola - icone, onde della musica, Clawd (Claude Code) e Pico (Codex).
using System;
using System.Collections.Generic;
using SharpDX.Mathematics.Interop;

namespace Isola
{
    enum Umore { Lavora, Aspetta, Finito, Errore, Riposo, Fermo }

    static class Tinta
    {
        public static readonly RawColor4 Bianco = Tela.C(0xFFFFFF, 1);
        public static RawColor4 Grigio, Tenue, Velo, Scheda; public static double Vetro; static Tinta() { Sul(0); }
        // Sul vetro i grigi si schiariscono, perche' dietro non c'e' piu' il nero.
        public static void Sul(double v) { Vetro = v = Aiuto.Tra(v, 0, 1); Grigio = Tela.C(0xEBEBF5, 0.60 + 0.26 * v); Tenue = Tela.C(0xEBEBF5, 0.30 + 0.22 * v); Velo = Tela.Mix(Tela.C(0x787880, 0.34), Tela.C(0xFFFFFF, 0.24), (float)v); Scheda = Tela.Mix(Tela.C(0x787880, 0.36), Tela.C(0xFFFFFF, 0.22), (float)v); }
        public static readonly RawColor4 Arancio = Tela.C(0xFF9F0A, 1), Verde = Tela.C(0x30D158, 1), Rosso = Tela.C(0xFF453A, 1), Azzurro = Tela.C(0x0A84FF, 1), Cielo = Tela.C(0x64B5FF, 1), Claude = Tela.C(0xE07A55, 1), Codex = Tela.C(0x51B5FF, 1);
    }

    static class Disegni
    {
        // Blocco di pixel con i bordi agganciati allo schermo: i disegni a quadretti restano nitidi.
        static void B(Tela t, float ox, float oy, float k, double x, double y, double w, double h, RawColor4 c)
        {
            double S = t.S; float l = (float)(Math.Floor((ox + x * k) * S + 0.5) / S), a = (float)(Math.Floor((oy + y * k) * S + 0.5) / S), r = (float)(Math.Floor((ox + (x + w) * k) * S + 0.5) / S), b = (float)(Math.Floor((oy + (y + h) * k) * S + 0.5) / S);
            t.Riempi(l, a, Math.Max(r - l, 0), Math.Max(b - a, 0), 0, c);
        }

        // ---- Clawd: 22 x 15 quadretti ----
        public static void Clawd(Tela t, float x, float y, float k, double s, Umore u, double alfa)
        {
            var c = Tela.A(Tinta.Claude, alfa); var nero = Tela.C(0x000000, alfa); double su = 0; bool passo = (int)(s * 5.4) % 2 == 0; double sx = 0, dx = 0; bool suSx = false, suDx = false; double occhi = 0;
            if (u == Umore.Lavora) { su = passo ? 0 : -1; sx = passo ? -1 : 1; dx = passo ? 1 : -1; double g = s % 5; occhi = g < 1.6 ? 0 : g < 3 ? 1 : g < 3.6 ? 0 : -1; }
            else if (u == Umore.Aspetta) { suDx = true; dx = Math.Sin(s * 9) * 1.1; su = 0; }
            else if (u == Umore.Finito) { double f = s % 0.95 / 0.95; su = -Math.Max(0, Math.Sin(f * Math.PI * 1.35)) * 4.2; suSx = suDx = su < -0.6; }
            else if (u == Umore.Riposo) su = Math.Sin(s * 1.6) > 0.4 ? -1 : 0;
            double giu = Math.Min(0, su + (u == Umore.Lavora ? 1 : 0));
            B(t, x, y, k, 3, su, 16, 12, c);
            if (suSx) B(t, x, y, k, 0, su - 3, 3, 7, c); else B(t, x, y, k, 0, su + 5 + sx, 3, 3, c);
            if (suDx) B(t, x, y, k, 19, su - 3 + dx, 3, 7, c); else B(t, x, y, k, 19, su + 5 + dx, 3, 3, c);
            for (int i = 0; i < 4; i++) { double lx = i == 0 ? 4 : i == 1 ? 7 : i == 2 ? 13 : 16; bool alza = u == Umore.Lavora && ((i % 2 == 0) == passo); double y0 = su + 12, y1 = alza ? 14 : 15 + (u == Umore.Lavora ? 0 : giu); B(t, x, y, k, lx, y0, 2, Math.Max(1, y1 - y0), c); }
            bool batte = s % 3.4 > 3.27;
            if (u == Umore.Finito) { foreach (var o in new[] { 6, 12 }) { B(t, x, y, k, o, su + 5, 1, 1, nero); B(t, x, y, k, o + 1, su + 4, 2, 1, nero); B(t, x, y, k, o + 3, su + 5, 1, 1, nero); } }
            else if (u == Umore.Errore) { B(t, x, y, k, 7, su + 3, 1, 1, nero); B(t, x, y, k, 8, su + 4, 1, 1, nero); B(t, x, y, k, 7, su + 5, 1, 1, nero); B(t, x, y, k, 14, su + 3, 1, 1, nero); B(t, x, y, k, 13, su + 4, 1, 1, nero); B(t, x, y, k, 14, su + 5, 1, 1, nero); }
            else if (batte || u == Umore.Riposo) { B(t, x, y, k, 7, su + 5, 2, 1, nero); B(t, x, y, k, 13, su + 5, 2, 1, nero); }
            else { double oy = u == Umore.Aspetta ? 2 : 3; B(t, x, y, k, 7 + occhi, su + oy, 2, 3, nero); B(t, x, y, k, 13 + occhi, su + oy, 2, 3, nero); }
        }

        // ---- Pico: 16 x 21 quadretti, dal disegno originale di Omino Chat ----
        static readonly Dictionary<char, int> tinte = new Dictionary<char, int> { { 'x', 0x102339 }, { 'd', 0x174d92 }, { 'b', 0x2680de }, { 's', 0x51b5ff }, { 'i', 0xa0e3ff }, { 'w', 0xedffff }, { 'v', 0x102d48 }, { 'l', 0x245073 }, { 't', 0x73fff2 }, { 'k', 0x476683 }, { 'g', 0x7999b0 }, { 'h', 0xc9dfef } };
        static readonly string[] casco = { "...xxxxxxxxxx...", "..xiiiiiiiiiisx.", ".xiwssssssssssbx", ".xissbbbbbbbbsbx", "xssxxxxxxxxxxsbx", "xbxllllllllllxbx", "xbxvvvvvvvvvvxbx", "xdxvvvvvvvvvvxdx", ".bxvvvvvvvvvvxb.", ".dsxxxxxxxxxxbd.", "..dbssssssssbd..", "...dddddddddd..." };
        static readonly string[] portatile = { ".hhhhhhhhhh.", "hggggggggggk", "hkkwkkkkkkkx", "hkkkwkkkkkkx", "hkkwktttkkkx", ".kkkkkkkkkx.", "xhhhhhhhhhhx", ".xxxxxxxxxx." };
        static void Figura(Tela t, float ox, float oy, float k, string[] r, double x, double y, double alfa)
        {
            for (int j = 0; j < r.Length; j++) for (int i = 0; i < r[j].Length; ) { char ch = r[j][i]; int n = 1; while (i + n < r[j].Length && r[j][i + n] == ch) n++; int col; if (tinte.TryGetValue(ch, out col)) B(t, ox, oy, k, x + i, y + j, n, 1, Tela.C(col, alfa)); i += n; }
        }
        public static void Pico(Tela t, float x, float y, float k, double s, Umore u, double alfa)
        {
            float ox = x + 8 * k, oy = y + 21 * k; double su = 0, testa = 0; bool passo = (int)(s * 5) % 2 == 0; int deep = 0x174d92, blue = 0x2680de, sky = 0x51b5ff, ice = 0xa0e3ff; double lx = -7, ly = -5, rx = 7, ry = -5, sguardo = 0;
            if (u == Umore.Lavora) { testa = Math.Sin(s * 5) > 0.3 ? 1 : 0; ly = passo ? -4 : -5; ry = passo ? -5 : -4; }
            else if (u == Umore.Aspetta) { rx = 8; ry = -12 + Math.Sin(s * 9) * 1.4; sguardo = Math.Sin(s * 1.4) > 0 ? 1 : 0; }
            else if (u == Umore.Finito) { su = -Math.Max(0, Math.Sin(s % 0.95 / 0.95 * Math.PI * 1.35)) * 4; lx = -8; rx = 8; ly = ry = su < -0.6 ? -12 : -7; }
            else if (u == Umore.Riposo) testa = 1;
            oy += (float)su * k;
            foreach (int d in new[] { -1, 1 })
            {
                B(t, ox, oy, k, d * 3 - 1, -4, 2, 4, Tela.C(deep, alfa)); B(t, ox, oy, k, d * 3 - 1, -2, 2, 1, Tela.C(ice, alfa)); B(t, ox, oy, k, d * 3 - 1 + (d < 0 ? -1 : 0), -1, 3, 1, Tela.C(sky, alfa));
                double hx = d < 0 ? lx : rx, hy = d < 0 ? ly : ry; B(t, ox, oy, k, d > 0 ? 5 : hx, Math.Min(hy + 1, -7), Math.Abs(hx - d * 5) + (d > 0 ? 0 : 0), Math.Max(2, Math.Abs(hy + 7)), Tela.C(blue, alfa));
                B(t, ox, oy, k, hx - 1, hy, 2, 3, Tela.C(deep, alfa)); B(t, ox, oy, k, hx - 1, hy, 2, 2, Tela.C(sky, alfa)); B(t, ox, oy, k, hx - 1, hy, 2, 1, Tela.C(ice, alfa));
            }
            B(t, ox, oy, k, -5, -8, 10, 5, Tela.C(deep, alfa)); B(t, ox, oy, k, -4, -7, 8, 3, Tela.C(blue, alfa)); B(t, ox, oy, k, -2, -6, 4, 2, Tela.C(0x102339, alfa)); B(t, ox, oy, k, -1, -6, 2, 1, Tela.C(0x73fff2, alfa));
            double cy = -18 + testa; B(t, ox, oy, k, -1, cy - 2, 1, 3, Tela.C(deep, alfa)); B(t, ox, oy, k, -1.5, cy - 3, 2, 2, Tela.C(0xffb649, alfa)); Figura(t, ox, oy, k, casco, -8, cy, alfa);
            bool batte = s % 3.6 > 3.47; foreach (int d in new[] { -1, 1 })
            {
                double ex = d * 3 - 1 + sguardo, ey = cy + 6; if (u == Umore.Finito) { B(t, ox, oy, k, ex, ey, 2, 1, Tela.C(0x73fff2, alfa)); B(t, ox, oy, k, ex - 1, ey + 1, 1, 1, Tela.C(0x73fff2, alfa)); B(t, ox, oy, k, ex + 2, ey + 1, 1, 1, Tela.C(0x73fff2, alfa)); }
                else if (batte || u == Umore.Riposo) B(t, ox, oy, k, ex, ey + 2, 2, 1, Tela.C(0x73fff2, alfa)); else { B(t, ox, oy, k, ex, ey, 2, 3, Tela.C(0x73fff2, alfa)); B(t, ox, oy, k, ex, ey, 1, 1, Tela.C(0xedffff, alfa)); }
            }
            if (u == Umore.Lavora) Figura(t, ox, oy, k, portatile, -6, -8, alfa);
        }
        // Disegna l'aiutante giusto centrato in un punto; "k" e' la misura di un quadretto.
        public static void Aiutante(Tela t, bool codex, float cx, float cy, float k, double s, Umore u, double alfa) { if (codex) Pico(t, cx - 8 * k, cy - 10.5f * k, k, s, u, alfa); else Clawd(t, cx - 11 * k, cy - 7.5f * k, k, s, u, alfa); }

        // ---- musica ----
        public static void Onde(Tela t, float x, float y, float w, float h, float[] v, RawColor4 a, RawColor4 b, double alfa)
        {
            int n = v.Length; float bw = w / (n * 1.5f - 0.5f), passo = bw * 1.5f; for (int i = 0; i < n; i++) { float hh = Math.Max(bw, Math.Min(1, v[i]) * h); t.Riempi(x + i * passo, y + (h - hh) / 2, bw, hh, bw / 2, Tela.A(Tela.Mix(a, b, (float)i / (n - 1)), alfa)); }
        }
        public static void Play(Tela t, float cx, float cy, float m, RawColor4 c) { float s = m * 0.13f; t.Forma(new[] { cx - m * 0.30f, cy - m * 0.40f, cx + m * 0.42f, cy, cx - m * 0.30f, cy + m * 0.40f }, s, c, true); }
        public static void Pausa(Tela t, float cx, float cy, float m, RawColor4 c) { float w = m * 0.27f, h = m * 0.90f; t.Riempi(cx - m * 0.38f, cy - h / 2, w, h, w * 0.32f, c); t.Riempi(cx + m * 0.11f, cy - h / 2, w, h, w * 0.32f, c); }
        public static void Salta(Tela t, float cx, float cy, float m, int verso, RawColor4 c) { float s = m * 0.09f, w = m * 0.44f, h = m * 0.29f; for (int i = 0; i < 2; i++) { float x0 = cx + verso * (i * w - w + m * 0.02f); t.Forma(new[] { x0, cy - h, x0 + verso * (w - s), cy, x0, cy + h }, s, c, true); } }
        // Cerchio che si chiude e spunta che si disegna: p va da 0 a 1.
        public static void Spunta(Tela t, float cx, float cy, float r, double p, RawColor4 c)
        {
            t.Anello(cx, cy, r, r * 0.16f, 1, Tela.A(c, 0.22)); t.Anello(cx, cy, r, r * 0.16f, Aiuto.Dolce(p / 0.62), c); double q = Aiuto.Dolce((p - 0.45) / 0.5); if (q <= 0) return;
            float x0 = cx - r * 0.42f, y0 = cy + r * 0.04f, x1 = cx - r * 0.10f, y1 = cy + r * 0.36f, x2 = cx + r * 0.46f, y2 = cy - r * 0.34f; double a = Math.Min(1, q / 0.35), b = Math.Max(0, (q - 0.35) / 0.65);
            t.Linea(x0, y0, x0 + (x1 - x0) * (float)a, y0 + (y1 - y0) * (float)a, r * 0.17f, c); if (b > 0) t.Linea(x1, y1, x1 + (x2 - x1) * (float)b, y1 + (y2 - y1) * (float)b, r * 0.17f, c);
        }
    }
}
