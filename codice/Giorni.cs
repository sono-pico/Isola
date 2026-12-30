// Isola - il calendario accanto a ogni pagina: mese, striscia dei giorni e impegni del giorno scelto.
using System;
using System.Collections.Generic;
using SharpDX.Mathematics.Interop;

namespace Isola
{
    sealed partial class Scena
    {
        // PAGINA = larghezza delle schede di sinistra, FIANCO = quella del calendario, CELLA = un giorno (22 pixel), SCELTO = dove si ferma il giorno scelto: due prima e tre dopo. Sotto la striscia gli impegni partono da SOPRAIMP e occupano ALTAIMP l'uno.
        public const float PAGINA = 392, FIANCO = 240; const float CELLA = 22 / SCALA, SCELTO = 90 / SCALA, SOPRAIMP = 78, ALTAIMP = 38;
        public bool ConCalendario = true; public Agenda Impegni = new Agenda(); int scelto, mostrato, verso = 1; string mesePrima = "", annoPrima = "";
        readonly Molla striscia = new Molla(0, 0.42, 0.9), meseM = new Molla(1, 0.36, 1), oggiM = new Molla(0, 0.28, 1); readonly Pila fianco = new Pila(), giornata = new Pila();
        float Fianco { get { return ConCalendario ? FIANCO : 0; } }
        int Oggi { get { return Agenda.Num(Orario()); } }
        static string Mese(int n) { return Agenda.Data(n).ToString("MMM", It); }
        static string Anno(int n) { return Agenda.Data(n).ToString("yyyy"); }

        void Scegli(int n)
        {
            int o = Oggi; n = Math.Max(o - 3650, Math.Min(o + 3650, n)); if (n == scelto) return; if (Mese(n) != Mese(scelto) || Anno(n) != Anno(scelto)) { mesePrima = Mese(scelto); annoPrima = Anno(scelto); meseM.Salta(0); meseM.A = 1; }
            verso = n > scelto ? 1 : -1; scelto = n; if (!Impegni.Copre(n)) Fai("copri", n); Sporca = true;
        }
        public void Sfoglia(int giorni) { Scegli(scelto + giorni); }
        void RipartiDaOggi() { scelto = mostrato = Oggi; striscia.Salta(scelto); meseM.Salta(1); oggiM.Salta(0); }
        bool SulCalendario(float x) { return aperta && ConCalendario && x > bx.A2() - bw.A2() / 2 + PAGINA; }

        // Quello che resta da vedere in un giorno: le feste, poi gli impegni; di oggi solo quelli non ancora finiti.
        List<Impegno> Lista(int n, DateTime ora, out bool finiti)
        {
            var l = new List<Impegno>(); var tutti = Impegni.Di(n); finiti = false; string f = Feste.Nome(Agenda.Data(n)); if (f != "" && !tutti.Exists(q => q.Intero && Feste.Stessa(f, q.Titolo))) l.Add(new Impegno { Titolo = f, Intero = true, Festa = true, Colore = Tinta.Rosso });
            bool oggi = n == Agenda.Num(ora); foreach (var i in tutti) if (!oggi || i.Intero || i.A > ora || i.A == i.Da && i.Da.AddMinutes(10) > ora) l.Add(i); else finiti = true; return l;
        }
        // Cambia solo se cambia qualcosa che si vede: una rilettura senza novita' non fa muovere nulla.
        string Firma(int n, DateTime ora) { bool finiti; int k = (Impegni.Collegata ? 1 : 0) + (Impegni.Attende ? 2 : 0) + (Impegni.Ferma ? 4 : 0) + (Impegni.Copre(n) ? 8 : 0); foreach (var i in Lista(n, ora, out finiti)) k = k * 31 + (i.Titolo + "|" + i.Luogo + "|" + i.Da.Ticks + "|" + i.A.Ticks).GetHashCode(); return n + "|" + k; }

        void MostraCalendario(float h)
        {
            if (scelto == 0) RipartiDaOggi(); striscia.A = scelto; oggiM.A = scelto == Oggi ? 0 : 1; bool nuovo = fianco.Ora == null, altro = scelto != mostrato; int n = scelto; mostrato = n; fianco.Mostra("giorni", FIANCO, h, true, 0.10, 0, VGiorni, null, PAGINA / 2);
            giornata.Mostra(Firma(n, Orario()), FIANCO, h, true, nuovo ? 0.15 : 0.03, nuovo || !altro ? 0 : 18 * verso, delegate(Tela t, float w, float hh) { VGiornata(t, w, hh, n); }, null, PAGINA / 2);
        }
        void NascondiCalendario() { fianco.Mostra("", 0, 0, true, 0, 0, null, null, 0); giornata.Mostra("", 0, 0, true, 0, 0, null, null, 0); }

        // ======== mese e striscia dei giorni ========
        void VGiorni(Tela t, float w, float h)
        {
            int oggi = Oggi; double v = striscia.V; const float cx = SCELTO, meta = CELLA / 2; double p0 = Aiuto.Tra(1 - meseM.V * 2.4, 0, 1), p1 = Aiuto.Dolce((meseM.V - 0.3) / 0.7); double via = Aiuto.Tra(oggiM.V, 0, 1);
            var km = Area("mese", 0, 6, 44, 64, delegate { Scegli(Oggi); }); double su = km.Su.V * via;
            if (p0 > 0 && meseM.V < 0.99) { float dy = -7 * verso * (float)(1 - p0); t.Testo(mesePrima, 6, 11 + dy, 44, 22, 16.5f, Peso.Semi, B(p0), -1); t.Testo(annoPrima, 6, 32.5f + dy, 44, 21, 14, Peso.Normale, Tela.A(Tinta.Grigio, p0), -1, true, 1); }
            { float dy = 7 * verso * (float)(1 - p1); t.Testo(Mese(scelto), 6, 11 + dy, 44, 22, 16.5f, Peso.Semi, B(p1), -1); t.Testo(Anno(scelto), 6, 32.5f + dy, 44, 21, 14, Peso.Normale, Tela.A(Tinta.Grigio, p1), -1, true, 1); }
            if (via > 0.01) t.Testo("Oggi", 6, 51.5f, 44, 18, 13.5f, Peso.Semi, Tela.Mix(Tela.A(Tinta.Cielo, via), B(via), (float)(0.5 * su)), -1);
            float blu = (float)(1 - Math.Min(1, Math.Abs(v - oggi))); t.Riempi(cx - meta, 8, CELLA, 60, 11, Tela.Mix(B(0.13), Tela.A(Tinta.Azzurro, 0.32), blu));
            for (int i = (int)Math.Floor(v) - 3; i <= v + 5; i++)
            {
                int n = i; float x = cx + (float)(n - v) * CELLA; double bordo = Aiuto.Dolce((x - 42) / 16) * Aiuto.Dolce((w - 6 - x) / 20), c = 1 - Math.Min(1, Math.Abs(n - v)); if (bordo < 0.02) continue; var g = Agenda.Data(n);
                var k = Area("g" + (n & 15), x - meta, 6, CELLA, 64, delegate { Scegli(n); }); if (k.Su.V > 0.01 && c < 0.99) t.Riempi(x - meta, 8, CELLA, 60, 11, B(0.08 * k.Su.V * (1 - c) * bordo));
                t.Testo(g.ToString("ddd", It), x - 20, 13, 40, 18, 13, c > 0.5 ? Peso.Semi : Peso.Normale, Tela.Mix(Tela.A(Tinta.Grigio, bordo), B(bordo), (float)c), 0); bool eOggi = n == oggi; if (eOggi) t.Cerchio(x, 43.5f, 12.5f - 1.5f * (1 - (float)c), Tela.A(Tinta.Azzurro, bordo * (0.42 + 0.58 * c)));
                t.Testo(g.Day.ToString("00"), x - 20, 33, 40, 21, 15.5f, eOggi || c > 0.5 ? Peso.Semi : Peso.Medio, B(bordo * (0.86 + 0.14 * c)), 0, true, 1);
                bool finiti; var l = Lista(n, Orario(), out finiti); if (l.Count > 0) t.Cerchio(x, 62, 2, Tela.A(l[0].Colore, bordo));
            }
        }

        // ======== impegni del giorno ========
        static string Quando(Impegno i, int n, DateTime ora)
        {
            if (i.Festa) return "Festa nazionale"; if (i.Intero) return "Tutto il giorno"; int a = Agenda.Num(i.Da), b = i.A > i.Da ? Agenda.Num(i.A.AddTicks(-1)) : a; string da = i.Da.ToString("HH:mm"), al = i.A.ToString("HH:mm");
            if (i.Da <= ora && i.A > ora && n == Agenda.Num(ora)) return b > n ? "Adesso" : "Adesso, fino alle " + al; if (a == b) return i.A > i.Da ? da + " \u2013 " + al : da; return n == a ? "Dalle " + da : n == b ? "Fino alle " + al : "Tutto il giorno";
        }
        // "h" e' l'altezza della pagina: resta quella anche mentre l'isola si chiude, cosi' le righe non cambiano sotto gli occhi.
        void VGiornata(Tela t, float w, float h, int n)
        {
            const float X = 7; float alto = bh.F, wt = w - X - 12 - 20; var ora = Orario(); bool finiti; var l = Lista(n, ora, out finiti); int oggi = Agenda.Num(ora), righe = Math.Max(1, (int)((h - SOPRAIMP - 6) / ALTAIMP)); bool vuoto = l.Count == 0 || l[0].Festa && l.Count == 1;
            if (Impegni.Sito != "") { var k = Area("giornata", 0, SOPRAIMP - 6, w - 10, Math.Max(10, alto - SOPRAIMP - 2), delegate { Fai("giornata", n); }); if (k.Su.V > 0.01) t.Riempi(0, SOPRAIMP - 6, w - 12, Math.Max(10, (vuoto ? alto - SOPRAIMP - 4 : Math.Min(l.Count, righe) * ALTAIMP + 6)), 12, B(0.055 * k.Su.V + 0.05 * k.Giu.V)); }
            for (int i = 0; i < l.Count && i < righe + 1; i++)
            {
                var q = l[i]; float y = SOPRAIMP + i * ALTAIMP; double a = Aiuto.Tra((alto - y - 30) / 10, 0, 1) * (i < righe ? 1 : Aiuto.Tra((alto - h) / 14, 0, 1)); if (a < 0.01) break; int resto = l.Count - righe; float pi = i == righe - 1 && resto > 0 ? 32 : 0;
                bool ora1 = !q.Intero && n == oggi && q.Da <= ora && q.A > ora; t.Riempi(X, y + 1.5f, 4, 30, 2, Tela.A(q.Colore, a)); t.Testo(q.Titolo, X + 12, y - 1.5f, wt - pi, 19.5f, 14.5f, Peso.Semi, B(a), -1);
                string s = Quando(q, n, ora); if (q.Luogo != "") s += " \u00b7 " + Dove(q.Luogo); t.Testo(s, X + 12, y + 16.5f, wt - pi, 18, 13.5f, Peso.Normale, ora1 ? Tela.A(q.Colore, a) : Tela.A(Tinta.Grigio, a), -1);
                if (pi > 0) { t.Riempi(X + 12 + wt - 28, y + 6, 30, 21, 10.5f, B(0.14 * a)); t.Testo("+" + resto, X + 12 + wt - 28, y + 5.5f, 30, 21, 13, Peso.Semi, B(0.9 * a), 0, true, 1); }
            }
            if (n == oggi && l.Count > 0) { double tra = double.MaxValue; foreach (var q in l) if (!q.Intero) foreach (var d in new[] { q.Da, q.A }) if (d > ora) tra = Math.Min(tra, (d - ora).TotalSeconds); if (tra < 86400) Fra(tra + 0.05); }   // si ridisegna quando qualcosa comincia o finisce
            if (!vuoto) { if (Impegni.Ferma) Fermo(t, w, alto); return; }
            float da = SOPRAIMP + l.Count * ALTAIMP - 4, spazio = alto - 10 - da, m = da + spazio / 2, cx = (w - 12) / 2; bool spazioso = h - 10 - da > 66;
            if (!Impegni.Collegata)
            {
                float y = spazioso ? m - 34 : m - 15; if (spazioso) { t.Testo("Qui vedi i tuoi impegni", 0, y, w - 12, 21, 14.5f, Peso.Semi, Tinta.Bianco, 0); t.Testo("iPhone, Google o Outlook", 0, y + 18.5f, w - 12, 19, 13.5f, Peso.Normale, Tinta.Grigio, 0); y += 42; }
                var k = Area("collega", cx - 78, y, 156, 30, delegate { Fai("collega", null); }); float s = 1 - 0.05f * k.Giu.F; t.Riempi(cx - 78 * s, y + 15 - 15 * s, 156 * s, 30 * s, 15, Tinta.Azzurro); t.Riempi(cx - 78 * s, y + 15 - 15 * s, 156 * s, 30 * s, 15, B(0.14 * k.Su.V)); t.Testo("Collega il calendario", cx - 78, y - 0.5f, 156, 30, 14, Peso.Semi, Tinta.Bianco, 0); return;
            }
            if (l.Count > 0) { if (Impegni.Ferma) Fermo(t, w, alto); return; } string t1 = Impegni.Ferma ? "Calendario non aggiornato" : Impegni.Attende || !Impegni.Copre(n) ? "Leggo il calendario" : finiti ? "Per oggi hai finito" : "Non ci sono eventi", t2 = Impegni.Ferma ? "Riprovo tra poco" : Impegni.Attende || !Impegni.Copre(n) ? "Un attimo" : n < oggi ? "" : "Goditi il tuo tempo libero!";
            float y1 = spazioso ? m - 32 : m - 19; if (spazioso) { t.Icona(0xE787, cx, y1 + 11, 22, Impegni.Ferma ? Tinta.Arancio : Tinta.Grigio); y1 += 28; } t.Testo(t1, 0, y1, w - 12, 20, 14.5f, Peso.Semi, Tinta.Bianco, 0); t.Testo(t2, 0, y1 + 18, w - 12, 19, 13.5f, Peso.Normale, Tinta.Grigio, 0);
        }
        // Se il calendario non risponde da ore si dice, invece di far finta che sia tutto aggiornato.
        void Fermo(Tela t, float w, float alto) { t.Icona(0xE7BA, w - 22, alto - 20, 13, Tinta.Arancio); }

        // ======== avviso prima di un impegno ========
        // "Anticipo" = quanti minuti prima, 0 = mai. "Zitta" = non e' il momento di disturbare. "detti" = quando e' uscito l'avviso di ogni impegno.
        public int Anticipo = 10; public Func<bool> Zitta = delegate { return false; }; readonly Dictionary<string, DateTime> detti = new Dictionary<string, DateTime>(); DateTime vistaOra, riletto; double fermoPrima;

        // Chiamata piu' volte al secondo, tranne a schermo bloccato. "fermo" = secondi da quando nessuno tocca mouse o tastiera.
        // L'avviso esce una volta sola. Se in quel momento non c'era nessuno (PC fermo, bloccato o in sospensione) esce di nuovo al ritorno, anche a impegno appena cominciato.
        public void Promemoria(double fermo)
        {
            DateTime ora = Orario(); if (vistaOra.Ticks == 0) vistaOra = ora; double assenza = Math.Max(fermoPrima, (ora - vistaOra).TotalSeconds); bool torna = assenza > 60 && fermo < 20, rileggi = torna && assenza > 600; DateTime via = ora.AddSeconds(-assenza); fermoPrima = fermo; vistaOra = ora;
            if (!ConCalendario || Anticipo <= 0) return; int oggi = Agenda.Num(ora);
            for (int n = oggi - 1; n <= oggi + 1; n++) foreach (var i in Impegni.Di(n))
            {
                if (i.Intero || Agenda.Num(i.Da) != n) continue; double m = (i.Da - ora).TotalMinutes; if (m > Anticipo) { if (m < Anticipo + 1.5) rileggi = true; continue; }
                if (m <= 0 && !(torna && i.Da > via && m > -30 && (i.A > ora || i.A == i.Da))) continue; string k = i.Da.Ticks + "|" + i.Titolo; DateTime q; if (detti.TryGetValue(k, out q) && !(torna && q > via) || Zitta()) continue;
                detti[k] = torna ? DateTime.MinValue : ora; Imminente(i);
            }
            if (rileggi && ora > riletto) { riletto = ora.AddMinutes(2); Fai("agenda", null); }   // poco prima si rilegge il calendario: l'impegno puo' essere stato spostato
        }
        static string Manca(DateTime da, DateTime ora)
        {
            double m = (da - ora).TotalMinutes; int n = (int)Math.Ceiling(m), p = (int)Math.Floor(-m); return m > 59 ? "Tra un'ora" : n > 1 ? "Tra " + n + " minuti" : m > 0 ? "Tra un minuto" : p < 1 ? "Comincia adesso" : p == 1 ? "Cominciato un minuto fa" : "Cominciato " + p + " minuti fa";
        }
        // Al posto del luogo a volte c'e' il link di una riunione o di una mappa: basta il nome del sito.
        static string Dove(string s) { Uri u; if (!s.StartsWith("http", StringComparison.OrdinalIgnoreCase) || !Uri.TryCreate(s.Split(' ')[0], UriKind.Absolute, out u)) return s; return u.Host.StartsWith("www.") ? u.Host.Substring(4) : u.Host; }
        public void Imminente(Impegno i)
        {
            string k = "i:" + i.Da.Ticks + "|" + i.Titolo, dove = Dove(i.Luogo); int n = Agenda.Num(i.Da); const float xt = 74.667f;
            Avvisa(new Avviso
            {
                Chiave = k, W = 384, H = 77.333f, Dura = 9, Importante = true, Luce = i.Colore, Quanta = 0.3, Clic = delegate { Apri(Pagina.Ora); Scegli(n); },
                Disegna = delegate(Tela t, float w, float h)
                {
                    var ora = Orario(); double m = (i.Da - ora).TotalMinutes; string q = Manca(i.Da, ora); float y = 16.667f, l = t.Larghezza(q, 15.5f, Peso.Medio, false); Foglietto(t, 17.333f, (h - 42.667f) / 2, 42.667f, i.Da);
                    t.Testo(i.Titolo, xt, y, w - xt - 74, 22, 16.5f, Peso.Semi, Tinta.Bianco, -1); t.Testo(i.Da.ToString("HH:mm"), w - 72, y + 0.5f, 50, 21, 14, Peso.Normale, Tela.A(Tinta.Grigio, 1 - Aiuto.Tra(sopraM.V, 0, 1)), 1, true, 1);
                    t.Testo(q, xt, y + 21.5f, w - xt - 22, 21, 15.5f, Peso.Medio, i.Colore, -1); if (dove != "") t.Testo("\u00b7 " + dove, xt + l + 5, y + 21.5f, w - xt - l - 27, 21, 15.5f, Peso.Normale, Tinta.Grigio, -1); Chiudino(t, w, k); Fra((m - Math.Floor(m)) * 60 + 0.05);
                }
            });
        }
        // L'icona del calendario con il giorno dell'impegno, come quella dell'iPhone.
        static void Foglietto(Tela t, float x, float y, float l, DateTime d)
        {
            float r = l * 0.235f; t.Riempi(x, y, l, l, r, Tela.C(0xF7F7F9, 1)); t.Testo(d.ToString("ddd", It).ToUpper(It), x, y + l * 0.10f, l, l * 0.26f, l * 0.23f, Peso.Grasso, Tela.C(0xFF3B30, 1), 0); t.Testo(d.Day.ToString(), x, y + l * 0.29f, l, l * 0.66f, l * 0.56f, Peso.Medio, Tela.C(0x1C1C1E, 1), 0, true, 1);
        }
    }
}
