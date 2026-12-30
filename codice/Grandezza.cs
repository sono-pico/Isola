// Isola - quanto e' grande sullo schermo: segue i pollici e la risoluzione del monitor, poi la scelta fatta dal menu.
using System;

namespace Isola
{
    static class Grandezza
    {
        // Monitor di riferimento, su cui sono state scelte le misure: 24 pollici Full HD, Windows al 100%.
        const double POLLICI = 24.7, DENSITA = 89.5;
        public static readonly int[] Scelte = { 70, 85, 100, 115, 130, 150 };
        public static readonly string[] Nomi = { "Molto piccola (70%)", "Piccola (85%)", "Automatica", "Grande (115%)", "Molto grande (130%)", "Enorme (150%)" };

        // Pixel per unita' del disegno. "punti" e' la scala di Windows (96 = 100%), "rx" e "ry" i pixel veri per pollice dichiarati dal monitor.
        public static float Calcola(int largo, int alto, uint punti, uint rx, uint ry, int scelta)
        {
            double win = punti / 96.0, f = win, d = Pollici(largo, alto, rx, ry);
            // Uno schermo piccolo si guarda da vicino e uno grande da lontano: la grandezza vera cresce con i pollici, ma un po' meno.
            // Non ci si allontana troppo dalla scala di Windows, che puo' essere stata scelta per leggere meglio, e su uno schermo piu' grande non si scende mai sotto.
            if (d > 0) f = Aiuto.Tra((rx + ry) / 2.0 / DENSITA * Math.Pow(d / POLLICI, 0.75), d > POLLICI * 1.05 ? win : win * 0.8, win * 1.5);
            f = Math.Min(f * Aiuto.Tra(scelta, 50, 200) / 100, largo * 0.94 / (Scena.CW * Scena.SCALA));
            return (float)(Math.Max(1, Math.Round(28 * f)) / 28 * Scena.SCALA);   // l'altezza da chiusa resta di pixel interi
        }
        // Un monitor ultralargo conta come un 16:9 della stessa altezza. Zero se il monitor non dice la sua misura o ne dice una assurda, come fanno alcuni televisori e proiettori.
        public static double Pollici(int largo, int alto, uint rx, uint ry)
        {
            if (rx == 0 || ry == 0) return 0; double a = (double)largo / rx, b = (double)alto / ry, d = Math.Min(Math.Sqrt(a * a + b * b), Math.Min(a, b) * 2.04); return d >= 9 && d <= 110 ? d : 0;
        }
    }
}
