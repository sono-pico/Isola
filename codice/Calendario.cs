// Isola - calendario: impegni dai link iCal (iPhone, Google, Outlook) e dal calendario di Windows, piu' le feste nazionali.
// L'isola legge soltanto. Gli impegni restano in memoria e non vengono mai scritti su disco; i link si salvano cifrati.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using SharpDX.Mathematics.Interop;
using Windows.ApplicationModel.Appointments;

namespace Isola
{
    // "A" e' esclusa: un impegno di un giorno intero va da mezzanotte alla mezzanotte dopo. "Sito" dice dove si apre con un clic.
    sealed class Impegno { public string Titolo = "", Luogo = "", Sito = ""; public DateTime Da, A; public bool Intero, Festa; public RawColor4 Colore; }

    // Impegni giorno per giorno. Un giorno e' un numero progressivo: si somma e si confronta senza pensare a mesi e anni.
    sealed class Agenda
    {
        public readonly Dictionary<int, List<Impegno>> Giorni = new Dictionary<int, List<Impegno>>(); public int Da, A = -1; public bool Collegata, Attende, Ferma; public string Sito = ""; static readonly List<Impegno> nulla = new List<Impegno>();
        public static int Num(DateTime d) { return (int)(d.Ticks / TimeSpan.TicksPerDay); }
        public static DateTime Data(int n) { return new DateTime(n * TimeSpan.TicksPerDay); }
        public bool Copre(int n) { return n >= Da && n <= A; }
        public List<Impegno> Di(int n) { List<Impegno> l; return Giorni.TryGetValue(n, out l) ? l : nulla; }
        public void Metti(Impegno i)
        {
            int a = Num(i.Da), b = i.A <= i.Da ? a : Num(i.A.AddTicks(-1)); for (int n = Math.Max(a, Da); n <= Math.Min(b, A); n++) { List<Impegno> l; if (!Giorni.TryGetValue(n, out l)) Giorni[n] = l = new List<Impegno>(); if (!l.Exists(q => q.Titolo == i.Titolo && q.Da == i.Da && q.A == i.A)) l.Add(i); }
        }
        public void Ordina() { foreach (var l in Giorni.Values) l.Sort(delegate(Impegno x, Impegno y) { int r = y.Intero.CompareTo(x.Intero); if (r == 0) r = x.Da.CompareTo(y.Da); if (r == 0) r = x.A.CompareTo(y.A); return r != 0 ? r : string.CompareOrdinal(x.Titolo, y.Titolo); }); }
    }

    static class Feste
    {
        static readonly Dictionary<int, string> fisse = new Dictionary<int, string> { { 101, "Capodanno" }, { 106, "Epifania" }, { 425, "Festa della Liberazione" }, { 501, "Festa dei lavoratori" }, { 602, "Festa della Repubblica" }, { 815, "Ferragosto" }, { 1101, "Ognissanti" }, { 1208, "Immacolata" }, { 1225, "Natale" }, { 1226, "Santo Stefano" } };
        public static string Nome(DateTime d)
        {
            string s; if (fisse.TryGetValue(d.Month * 100 + d.Day, out s)) return s; if (d.Month == 10 && d.Day == 4 && d.Year >= 2026) return "San Francesco";   // di nuovo festa dal 2026 (legge 151/2025)
            if (d.Month != 3 && d.Month != 4) return ""; var p = Pasqua(d.Year); return d.Date == p ? "Pasqua" : d.Date == p.AddDays(1) ? "Pasquetta" : "";
        }
        // "Liberazione", "Festa del Lavoro", "Tutti i Santi": la stessa festa scritta in un altro modo da un calendario collegato. Si mostra una volta sola.
        public static bool Stessa(string festa, string titolo)
        {
            string f = festa.ToLowerInvariant(), t = titolo.ToLowerInvariant(); if (f == "ferragosto" && t.Contains("assunzione")) return true; foreach (var p in t.Split(' ', '\'')) if (p.Length >= 5 && p != "festa" && f.Contains(p.Substring(0, 5))) return true; return false;
        }
        static DateTime Pasqua(int y) { int a = y % 19, b = y / 100, c = y % 100, h = (19 * a + b - b / 4 - (b - (b + 8) / 25 + 1) / 3 + 15) % 30, l = (32 + 2 * (b % 4) + 2 * (c / 4) - h - c % 4) % 7, m = (a + 11 * h + 22 * l) / 451, q = h + l - 7 * m + 114; return new DateTime(y, q / 31, q % 31 + 1); }
    }

    // Regola di ripetizione ("ogni secondo martedi' del mese", "ogni anno"...).
    sealed class Regola
    {
        char freq = '?'; int ogni = 1, volte; DateTime fino = DateTime.MaxValue; bool finoUtc, finoGiorno; int[] mesi, giorni, posti; List<KeyValuePair<int, DayOfWeek>> sett; DayOfWeek inizio = DayOfWeek.Monday;
        static readonly string[] sigle = { "SU", "MO", "TU", "WE", "TH", "FR", "SA" };
        static int[] Numeri(string s) { return s.Split(',').Select(q => int.Parse(q, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture)).ToArray(); }

        public Regola(string s)
        {
            foreach (var p in s.Split(';'))
            {
                int i = p.IndexOf('='); if (i < 0) continue; string k = p.Substring(0, i).Trim().ToUpperInvariant(), v = p.Substring(i + 1).Trim().ToUpperInvariant();
                switch (k)
                {
                    case "FREQ": if (freq == '?') freq = v == "DAILY" ? 'G' : v == "WEEKLY" ? 'S' : v == "MONTHLY" ? 'M' : v == "YEARLY" ? 'A' : 'x'; break;
                    case "INTERVAL": ogni = Math.Max(1, int.Parse(v)); break; case "COUNT": volte = int.Parse(v); break; case "BYMONTH": mesi = Numeri(v); break; case "BYMONTHDAY": giorni = Numeri(v); break; case "BYSETPOS": posti = Numeri(v); break;
                    case "WKST": inizio = (DayOfWeek)Math.Max(0, Array.IndexOf(sigle, v)); break;
                    case "UNTIL": { finoGiorno = v.Length == 8; finoUtc = v.EndsWith("Z"); fino = DateTime.ParseExact(v.TrimEnd('Z'), new[] { "yyyyMMdd", "yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm" }, CultureInfo.InvariantCulture, DateTimeStyles.None); break; }
                    case "BYDAY": sett = new List<KeyValuePair<int, DayOfWeek>>(); foreach (var q in v.Split(',')) { var t = q.Trim(); int g = Array.IndexOf(sigle, t.Substring(t.Length - 2)); if (g < 0) throw new FormatException(); sett.Add(new KeyValuePair<int, DayOfWeek>(t.Length > 2 ? int.Parse(t.Substring(0, t.Length - 2), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) : 0, (DayOfWeek)g)); } break;
                    case "BYWEEKNO": case "BYYEARDAY": case "BYHOUR": case "BYMINUTE": case "BYSECOND": freq = 'x'; break;   // casi rarissimi: si mostra solo la prima volta
                }
            }
        }
        // Le date in ordine, dalla prima fino a "fine". Le ore sono quelle del fuso dell'impegno: cosi' l'ora legale non le sposta.
        public IEnumerable<DateTime> Date(DateTime da, DateTime fine, Func<DateTime, DateTime> inUtc)
        {
            if (freq == 'x' || freq == '?') { yield return da; yield break; } int n = 0; DateTime g0 = da.Date;
            for (int i = 0; ; i++)
            {
                DateTime dal; List<DateTime> l; try { l = Periodo(g0, i, out dal); } catch (ArgumentOutOfRangeException) { yield break; } if (dal > fine) yield break;
                foreach (var d in l)
                {
                    if (d < g0) continue; var q = d + da.TimeOfDay; if (n == 0 && d > g0) { n = 1; yield return da; if (volte == 1) yield break; }   // la prima volta vale sempre, anche se non segue la regola
                    if (q > fine || (finoGiorno ? d > fino : (finoUtc ? inUtc(q) : q) > fino)) yield break; n++; yield return q; if (volte > 0 && n >= volte) yield break;
                }
            }
        }
        List<DateTime> Periodo(DateTime g0, int i, out DateTime dal)
        {
            var l = new List<DateTime>();
            if (freq == 'G') { dal = g0.AddDays((double)i * ogni); if ((mesi == null || mesi.Contains(dal.Month)) && (giorni == null || NelMese(dal)) && (sett == null || Giusto(dal))) l.Add(dal); return l; }
            if (freq == 'S') { dal = g0.AddDays(-(((int)g0.DayOfWeek - (int)inizio + 7) % 7) + 7.0 * i * ogni); for (int k = 0; k < 7; k++) { var d = dal.AddDays(k); if ((sett == null ? d.DayOfWeek == g0.DayOfWeek : Giusto(d)) && (mesi == null || mesi.Contains(d.Month))) l.Add(d); } }
            else if (freq == 'M') { dal = new DateTime(g0.Year, g0.Month, 1).AddMonths(checked(i * ogni)); if (mesi == null || mesi.Contains(dal.Month)) Mese(l, dal, g0.Day); }
            else
            {
                dal = new DateTime(g0.Year, 1, 1).AddYears(checked(i * ogni)); if (mesi != null) foreach (int m in mesi) Mese(l, new DateTime(dal.Year, m, 1), g0.Day); else if (giorni != null) for (int m = 1; m <= 12; m++) Mese(l, new DateTime(dal.Year, m, 1), g0.Day);
                else if (sett != null) Ennesimi(l, dal, dal.AddYears(1)); else if (g0.Day <= DateTime.DaysInMonth(dal.Year, g0.Month)) l.Add(new DateTime(dal.Year, g0.Month, g0.Day));
            }
            l = l.Distinct().OrderBy(d => d).ToList(); if (posti == null) return l; int t = l.Count; return posti.Select(p => p > 0 ? p - 1 : t + p).Where(p => p >= 0 && p < t).Distinct().OrderBy(p => p).Select(p => l[p]).ToList();
        }
        bool Giusto(DateTime d) { foreach (var s in sett) if (s.Value == d.DayOfWeek) return true; return false; }
        bool NelMese(DateTime d) { int t = DateTime.DaysInMonth(d.Year, d.Month); foreach (int g in giorni) if (d.Day == (g > 0 ? g : t + g + 1)) return true; return false; }
        void Mese(List<DateTime> l, DateTime m, int giorno)
        {
            int t = DateTime.DaysInMonth(m.Year, m.Month); if (giorni != null) { for (int g = 0; g < t; g++) { var d = m.AddDays(g); if (NelMese(d) && (sett == null || Giusto(d))) l.Add(d); } } else if (sett != null) Ennesimi(l, m, m.AddMonths(1)); else if (giorno <= t) l.Add(m.AddDays(giorno - 1));
        }
        // "Il primo lunedi'", "l'ultimo venerdi'", oppure tutti i giorni con quel nome nel periodo.
        void Ennesimi(List<DateTime> l, DateTime da, DateTime a)
        {
            foreach (var s in sett) { var primo = da.AddDays(((int)s.Value - (int)da.DayOfWeek + 7) % 7); int tot = (int)(a - primo).TotalDays; tot = (tot + 6) / 7; if (s.Key == 0) for (int k = 0; k < tot; k++) l.Add(primo.AddDays(7 * k)); else { int k = s.Key > 0 ? s.Key - 1 : tot + s.Key; if (k >= 0 && k < tot) l.Add(primo.AddDays(7 * k)); } }
        }
    }

    // Lettore del formato iCal: impegni singoli e ripetuti, eccezioni, fusi orari.
    sealed class Ical
    {
        struct Quando { public DateTime D; public bool Giorno; public TimeZoneInfo F; }   // F nullo = ora di questo PC
        sealed class Evento { public string Uid = "", Titolo = "", Luogo = ""; public Quando Da, A; public bool ConA, Via; public TimeSpan Dura; public Regola R; public readonly List<Quando> Piu = new List<Quando>(), Meno = new List<Quando>(); public Quando? Al; }
        readonly List<Evento> eventi = new List<Evento>(); public string Nome = ""; public int Colore = -1; public int Quanti { get { return eventi.Count; } }

        public Ical(byte[] file)
        {
            var dentro = new Stack<string>(); Evento e = null;
            foreach (var riga in Srotola(file).Split('\n'))
            {
                string n, v; Dictionary<string, string> p; if (!Spezza(riga.TrimEnd('\r'), out n, out p, out v)) continue; if (n == "BEGIN") { dentro.Push(v.Trim().ToUpperInvariant()); if (dentro.Peek() == "VEVENT") e = new Evento(); continue; }
                if (n == "END") { if (dentro.Count > 0 && dentro.Pop() == "VEVENT" && e != null) { if (e.Da.D.Year > 1) eventi.Add(e); e = null; } continue; } string dove = dentro.Count > 0 ? dentro.Peek() : "";
                try
                {
                    if (dove == "VCALENDAR") { int c; if (n == "X-WR-CALNAME") Nome = Aiuto.Pulisci(Testo(v)); else if (n == "X-APPLE-CALENDAR-COLOR" && v.Length >= 7 && int.TryParse(v.Substring(1, 6), NumberStyles.HexNumber, null, out c)) Colore = c; continue; }
                    if (dove != "VEVENT" || e == null) continue;   // gli allarmi dentro un impegno hanno titoli e date loro: non c'entrano
                    switch (n)
                    {
                        case "UID": e.Uid = v; break; case "SUMMARY": e.Titolo = Aiuto.Pulisci(Testo(v)); break; case "LOCATION": e.Luogo = Aiuto.Pulisci(Testo(v)); break; case "STATUS": e.Via = v.Trim().ToUpperInvariant() == "CANCELLED"; break;
                        case "DTSTART": e.Da = Leggi(v, p); break; case "DTEND": e.A = Leggi(v, p); e.ConA = true; break; case "DURATION": e.Dura = Durata(v); break; case "RRULE": e.R = new Regola(v); break;
                        case "EXDATE": foreach (var q in v.Split(',')) e.Meno.Add(Leggi(q, p)); break; case "RDATE": foreach (var q in v.Split(',')) e.Piu.Add(Leggi(q.Split('/')[0], p)); break; case "RECURRENCE-ID": e.Al = Leggi(v, p); break;
                    }
                }
                catch (FormatException) { } catch (OverflowException) { } catch (ArgumentException) { }
            }
        }
        // Le righe lunghe sono spezzate: la parte dopo comincia con uno spazio. Si ricuciono i byte, perche' il taglio puo' cadere dentro una lettera accentata.
        static string Srotola(byte[] b) { var r = new byte[b.Length]; int n = 0; for (int i = 0; i < b.Length; i++) { if (b[i] == 10 && i + 1 < b.Length && (b[i + 1] == 32 || b[i + 1] == 9)) { if (n > 0 && r[n - 1] == 13) n--; i++; continue; } r[n++] = b[i]; } int da = n > 2 && r[0] == 0xEF && r[1] == 0xBB && r[2] == 0xBF ? 3 : 0; return Encoding.UTF8.GetString(r, da, n - da); }
        // NOME;PARAMETRO=valore;ALTRO="valore: con; segni":contenuto
        static bool Spezza(string r, out string nome, out Dictionary<string, string> par, out string valore)
        {
            nome = valore = null; par = null; bool v = false; int a = 0;
            for (int i = 0; i < r.Length; i++)
            {
                char c = r[i]; if (c == '"') { v = !v; continue; } if (v || c != ';' && c != ':') continue; string s = r.Substring(a, i - a); a = i + 1;
                if (nome == null) nome = s.Trim().ToUpperInvariant(); else { int u = s.IndexOf('='); if (u > 0) { if (par == null) par = new Dictionary<string, string>(); par[s.Substring(0, u).ToUpperInvariant()] = s.Substring(u + 1).Trim('"'); } } if (c == ':') { valore = r.Substring(a); return nome != ""; }
            }
            return false;
        }
        static string Testo(string s) { if (s.IndexOf('\\') < 0) return s; var r = new StringBuilder(); for (int i = 0; i < s.Length; i++) { if (s[i] != '\\' || i + 1 == s.Length) { r.Append(s[i]); continue; } i++; r.Append(s[i] == 'n' || s[i] == 'N' ? ' ' : s[i]); } return r.ToString(); }
        static TimeSpan Durata(string s) { var m = Regex.Match(s.Trim().ToUpperInvariant(), @"^\+?P(?:(\d+)W)?(?:(\d+)D)?(?:T(?:(\d+)H)?(?:(\d+)M)?(?:(\d+)S)?)?$"); if (!m.Success) return TimeSpan.Zero; Func<int, int> n = delegate(int i) { return m.Groups[i].Success ? int.Parse(m.Groups[i].Value) : 0; }; return new TimeSpan(n(1) * 7 + n(2), n(3), n(4), n(5)); }
        static Quando Leggi(string v, Dictionary<string, string> par)
        {
            v = v.Trim(); if (v.Length == 8) return new Quando { D = DateTime.ParseExact(v, "yyyyMMdd", CultureInfo.InvariantCulture), Giorno = true }; string z = null; if (par != null) par.TryGetValue("TZID", out z); bool utc = v.EndsWith("Z");
            return new Quando { D = DateTime.ParseExact(utc ? v.Substring(0, v.Length - 1) : v, new[] { "yyyyMMdd'T'HHmmss", "yyyyMMdd'T'HHmm" }, CultureInfo.InvariantCulture, DateTimeStyles.None), F = utc ? TimeZoneInfo.Utc : z != null ? Fuso(z) : null };
        }

        // ---- fusi orari: iPhone e Google scrivono "Europe/Rome", Windows li chiama in un altro modo ----
        [DllImport("icu.dll", CharSet = CharSet.Unicode, CallingConvention = CallingConvention.Cdecl)] static extern int ucal_getWindowsTimeZoneID(string id, int n, StringBuilder w, int c, ref int esito);
        static readonly Dictionary<string, TimeZoneInfo> fusi = new Dictionary<string, TimeZoneInfo>(); static readonly object chiave = new object();
        static TimeZoneInfo Prova(string id) { if (string.IsNullOrEmpty(id)) return null; try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { return null; } }
        static string NomeWindows(string id) { try { var s = new StringBuilder(128); int e = 0, n = ucal_getWindowsTimeZoneID(id, id.Length, s, 128, ref e); return e <= 0 && n > 0 ? s.ToString() : ""; } catch { return ""; } }
        static TimeZoneInfo Fuso(string id)
        {
            lock (chiave) { TimeZoneInfo z; if (fusi.TryGetValue(id, out z)) return z; var p = id.Split('/'); string coda = p.Length > 2 ? p[p.Length - 2] + "/" + p[p.Length - 1] : id; z = Prova(NomeWindows(id)) ?? Prova(id) ?? Prova(NomeWindows(coda)); return fusi[id] = z; }   // sconosciuto: vale l'ora di qui
        }
        static DateTime Utc(DateTime d, TimeZoneInfo f) { if (f == TimeZoneInfo.Utc) return d; if (f == null) f = TimeZoneInfo.Local; if (f.IsInvalidTime(d)) d = d.AddHours(1); return new DateTime(TimeZoneInfo.ConvertTimeToUtc(new DateTime(d.Ticks), f).Ticks); }
        static DateTime Qui(DateTime utc) { return new DateTime(TimeZoneInfo.ConvertTimeFromUtc(new DateTime(utc.Ticks), TimeZoneInfo.Local).Ticks); }
        static long Chiave(Quando q) { return q.Giorno ? -q.D.Ticks : Utc(q.D, q.F).Ticks; }

        // Mette nell'agenda tutto quello che cade nei giorni richiesti.
        public void Versa(Agenda g, RawColor4 colore, string sito)
        {
            DateTime da = Agenda.Data(g.Da).AddDays(-1), a = Agenda.Data(g.A).AddDays(2); var spostati = new Dictionary<string, HashSet<long>>(); foreach (var e in eventi) if (e.Al.HasValue) { HashSet<long> h; if (!spostati.TryGetValue(e.Uid, out h)) spostati[e.Uid] = h = new HashSet<long>(); h.Add(Chiave(e.Al.Value)); h.Add(-e.Al.Value.D.Date.Ticks); }
            foreach (var e in eventi) if (!e.Via) try { Versa(e, g, colore, sito, da, a, spostati); } catch (ArgumentException) { } catch (OverflowException) { }   // un impegno con date impossibili non ferma gli altri
        }
        static void Versa(Evento e, Agenda g, RawColor4 colore, string sito, DateTime da, DateTime a, Dictionary<string, HashSet<long>> spostati)
        {
            bool giorno = e.Da.Giorno; var f = e.Da.F; TimeSpan dura = giorno ? TimeSpan.FromDays(Math.Max(1, e.ConA ? (e.A.D.Date - e.Da.D).Days : Math.Ceiling(e.Dura.TotalDays))) : e.ConA ? Utc(e.A.D, e.A.F) - Utc(e.Da.D, f) : e.Dura; if (dura < TimeSpan.Zero) dura = TimeSpan.Zero;
            bool orari = !giorno && e.ConA && e.A.F == f && e.A.D >= e.Da.D;   // "dalle 22 alle 6" resta tale anche nella notte in cui cambia l'ora
            Action<DateTime> uno = delegate(DateTime d)
            {
                var i = new Impegno { Titolo = e.Titolo == "" ? "Senza titolo" : e.Titolo, Luogo = e.Luogo, Sito = sito, Colore = colore, Intero = giorno, Da = d, A = d + dura }; if (!giorno) { var u = Utc(d, f); i.Da = Qui(u); i.A = Qui(orari ? Utc(d + (e.A.D - e.Da.D), f) : u + dura); if (i.A < i.Da) i.A = i.Da; i.Intero = i.Da.TimeOfDay == TimeSpan.Zero && i.A.TimeOfDay == TimeSpan.Zero && i.A > i.Da; } g.Metti(i);
            };
            if (e.Al.HasValue || e.R == null && e.Piu.Count == 0) { if (e.Da.D <= a && e.Da.D + dura >= da) uno(e.Da.D); return; }
            HashSet<long> tolti; spostati.TryGetValue(e.Uid, out tolti); var senza = new HashSet<long>(e.Meno.Select(q => giorno ? -q.D.Date.Ticks : Chiave(q))); var volte = e.R == null ? (IEnumerable<DateTime>)new[] { e.Da.D } : e.R.Date(e.Da.D, a, d => Utc(d, f));
            if (e.Piu.Count > 0) volte = volte.Concat(e.Piu.Select(q => giorno ? q.D.Date : q.F == f || q.Giorno ? q.D : new DateTime(TimeZoneInfo.ConvertTimeFromUtc(Utc(q.D, q.F), f ?? TimeZoneInfo.Local).Ticks))).Distinct();
            foreach (var d in volte) { if (d + dura < da || d > a) continue; long k = Chiave(new Quando { D = d, Giorno = giorno, F = f }); if (!senza.Contains(k) && !senza.Contains(-d.Date.Ticks) && (tolti == null || !tolti.Contains(k))) uno(d); }
        }
    }

    // Un calendario collegato con il suo link.
    sealed class Fonte
    {
        public string Link = "", Nome = ""; public int Posto; public Ical Letto; public string Guasto = ""; public DateTime Quando; string segno;
        static readonly int[] tinte = { 0x5E9CFF, 0x30D158, 0xFF9F0A, 0xBF5AF2, 0xFF6482, 0x64D2FF };
        public RawColor4 Colore { get { return Chiara(Letto != null && Letto.Colore >= 0 ? Letto.Colore : tinte[Posto % tinte.Length]); } }
        // I colori scuri si schiariscono quanto basta per leggersi sul nero.
        public static RawColor4 Chiara(int c) { var r = Tela.C(c, 1); for (int i = 0; i < 12 && 0.299f * r.R + 0.587f * r.G + 0.114f * r.B < 0.42f; i++) r = Tela.Mix(r, Tela.C(0xFFFFFF, 1), 0.12f); return r; }

        // "webcal://" e' lo stesso indirizzo di "https://"; di Outlook va bene anche il link della pagina.
        public static string Pulito(string s) { s = (s ?? "").Trim().Trim('<', '>', '"'); if (s.StartsWith("webcals://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s.Substring(10); else if (s.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) s = "https://" + s.Substring(9); return Regex.Replace(s, @"^(https://outlook\.[^/]+/.*/calendar)\.html$", "$1.ics", RegexOptions.IgnoreCase); }
        // Vero solo per i link che sono di sicuro un calendario: la finestra li riconosce da sola quando vengono copiati.
        public static bool Riconosce(string s) { s = (s ?? "").Trim(); if (s.Length > 2000 || s.IndexOf('\n') >= 0 || s.IndexOf(' ') >= 0) return false; return Regex.IsMatch(s, @"^webcals?://.", RegexOptions.IgnoreCase) || Regex.IsMatch(Pulito(s), @"^https?://[^/]+/.*\.ics(\?.*)?$", RegexOptions.IgnoreCase) || Regex.IsMatch(s, @"^https?://[^/]*icloud\.com/published/", RegexOptions.IgnoreCase); }
        public string Sito { get { try { string h = new Uri(Pulito(Link)).Host.ToLowerInvariant(); return h.EndsWith("google.com") ? "google" : h.EndsWith("icloud.com") ? "icloud" : h.EndsWith("live.com") ? "outlook" : h.EndsWith("office.com") || h.EndsWith("office365.com") ? "office" : ""; } catch { return ""; } } }
        public static string Pagina(string sito, DateTime d) { string g = d.ToString("yyyy/M/d", CultureInfo.InvariantCulture); return sito == "google" ? "https://calendar.google.com/calendar/r/day/" + g : sito == "icloud" ? "https://www.icloud.com/calendar/" : sito == "outlook" ? "https://outlook.live.com/calendar/0/view/day/" + g : sito == "office" ? "https://outlook.office.com/calendar/view/day/" + g : ""; }

        // Guasto: "" tutto bene, "rete" nessuna risposta (si riprova), "link" il link non porta a un calendario.
        public bool Scarica()
        {
            try
            {
                byte[] b; string segnoNuovo = null; var u = new Uri(Pulito(Link)); if (u.IsFile) b = File.ReadAllBytes(u.LocalPath);
                else
                {
                    if (u.Scheme != "https" && u.Scheme != "http") throw new UriFormatException(); var r = (HttpWebRequest)WebRequest.Create(u); r.UserAgent = "Calendar/1.0"; r.Accept = "text/calendar, */*;q=0.5"; r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate; r.Timeout = r.ReadWriteTimeout = 20000; if (Letto != null && segno != null) r.Headers["If-None-Match"] = segno;
                    using (var q = (HttpWebResponse)r.GetResponse()) using (var s = q.GetResponseStream()) using (var m = new MemoryStream()) { var c = new byte[65536]; int n; while ((n = s.Read(c, 0, c.Length)) > 0) { m.Write(c, 0, n); if (m.Length > 40000000) throw new FormatException(); } b = m.ToArray(); segnoNuovo = q.Headers["ETag"]; }
                }
                if (Encoding.ASCII.GetString(b, 0, Math.Min(b.Length, 600)).IndexOf("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0) throw new FormatException(); int coda = Math.Min(b.Length, 600); if (Encoding.ASCII.GetString(b, b.Length - coda, coda).IndexOf("END:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0) throw new IOException();   // arrivato a meta': si tiene quello di prima
                Letto = new Ical(b); segno = segnoNuovo; if (Letto.Nome != "") Nome = Letto.Nome; Guasto = ""; Quando = DateTime.UtcNow; return true;
            }
            catch (WebException e) { var q = e.Response as HttpWebResponse; if (q != null) { int c = (int)q.StatusCode; q.Close(); if (c == 304) { Guasto = ""; Quando = DateTime.UtcNow; return true; } Guasto = c >= 400 && c < 500 && c != 408 && c != 429 ? "link" : "rete"; } else Guasto = "rete"; }
            catch (UriFormatException) { Guasto = "link"; } catch (FormatException) { Guasto = "link"; } catch (FileNotFoundException) { Guasto = "link"; } catch (IOException) { Guasto = "rete"; } catch (NotSupportedException) { Guasto = "link"; } catch (ArgumentException) { Guasto = "link"; }
            return false;
        }

        // ---- elenco salvato: ogni riga e' cifrata da Windows e si legge solo con questo utente su questo PC ----
        static string File_ { get { return Dati.File_("calendari.txt"); } }
        public static List<Fonte> Tutte()
        {
            var l = new List<Fonte>(); try { if (File.Exists(File_)) foreach (var r in File.ReadAllLines(File_)) try { var p = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(r), null, DataProtectionScope.CurrentUser)).Split('\n'); l.Add(new Fonte { Link = p[0], Nome = p[1], Posto = int.Parse(p[2]) }); } catch { } } catch { } return l;
        }
        public static void Salva(List<Fonte> l) { Directory.CreateDirectory(Dati.Cartella); File.WriteAllLines(File_, l.Select(f => Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(f.Link + "\n" + f.Nome.Replace("\n", " ") + "\n" + f.Posto), null, DataProtectionScope.CurrentUser)))); }
    }

    // Tiene aggiornata l'agenda: ogni quarto d'ora, e quando si apre l'isola se e' passato qualche minuto.
    sealed class Calendario
    {
        public Action<Agenda> Nuova; readonly AutoResetEvent sveglia = new AutoResetEvent(false); volatile int giro, centro; volatile bool cambiate, subito; List<Fonte> fonti = new List<Fonte>(); DateTime letto; bool acceso;
        public void Avvia() { if (acceso) return; acceso = true; cambiate = true; int g = ++giro; var t = new Thread(delegate() { Giro(g); }); t.IsBackground = true; t.Start(); }
        public void Ferma() { if (!acceso) return; acceso = false; giro++; sveglia.Set(); }
        public void Rileggi() { cambiate = true; sveglia.Set(); }
        public void Rinfresca() { if (acceso && (DateTime.UtcNow - letto).TotalMinutes > 4) { subito = true; sveglia.Set(); } }
        public void Copri(int giorno) { centro = giorno; sveglia.Set(); }

        void Giro(int mio)
        {
            bool guaio = false; int male = 0;
            while (mio == giro)
            {
                try
                {
                    bool nuove = cambiate, ora = subito; cambiate = subito = false; TimeZoneInfo.ClearCachedData();
                    if (nuove) { var prima = fonti; fonti = Fonte.Tutte(); foreach (var f in fonti) { var v = prima.Find(q => q.Link == f.Link); if (v != null) { f.Letto = v.Letto; f.Quando = v.Quando; } } if (fonti.Count + prima.Count > 0) Componi(mio, false); }   // si vede subito quello che c'e' gia'
                    if (nuove || ora || (DateTime.UtcNow - letto).TotalMinutes >= 14.5 || male > 0) { bool rotto = false; foreach (var f in fonti) if (!f.Scarica()) rotto = true; male = rotto ? male + 1 : 0; letto = DateTime.UtcNow; }
                    Componi(mio, true); guaio = false;
                }
                catch (Exception e) { if (!guaio) Dati.Errore("calendario", e); guaio = true; }
                sveglia.WaitOne(male == 0 ? 900000 : male < 5 ? 60000 : 300000);
            }
        }
        List<Impegno> diWindows = new List<Impegno>(); bool avvisato;
        void Componi(int mio, bool rileggi)
        {
            int oggi = Agenda.Num(DateTime.Now), c = centro == 0 ? oggi : centro; var a = new Agenda { Da = Math.Min(oggi, c) - 45, A = Math.Max(oggi, c) + 400 };
            foreach (var f in fonti) { if (f.Letto != null) f.Letto.Versa(a, f.Colore, f.Sito); else if (f.Guasto == "") a.Attende = true; if (f.Guasto != "" && (DateTime.UtcNow - f.Quando).TotalHours > 6) a.Ferma = true; if (a.Sito == "") a.Sito = f.Sito; }
            if (rileggi) { bool male = false; try { diWindows = DaWindows(a.Da, a.A); } catch (Exception e) { male = true; if (!avvisato) Dati.Errore("calendario di Windows", e); } avvisato = male; }
            foreach (var i in diWindows) a.Metti(i); if (a.Sito == "" && diWindows.Count > 0) a.Sito = "outlook"; a.Collegata = fonti.Count > 0 || diWindows.Count > 0; a.Ordina(); if (mio == giro && Nuova != null) Nuova(a);
        }
        // Il calendario che Windows tiene gia' sul PC per gli account aggiunti nelle Impostazioni.
        static List<Impegno> DaWindows(int primo, int ultimo)
        {
            var l = new List<Impegno>(); var s = AppointmentManager.RequestStoreAsync(AppointmentStoreAccessType.AllCalendarsReadOnly).X(15000); if (s == null) return l; var tinte = new Dictionary<string, RawColor4>(); foreach (var c in s.FindAppointmentCalendarsAsync().X(15000)) if (!c.IsHidden) tinte[c.LocalId] = Fonte.Chiara(c.DisplayColor.R << 16 | c.DisplayColor.G << 8 | c.DisplayColor.B); if (tinte.Count == 0) return l;
            var o = new FindAppointmentsOptions(); foreach (var p in new[] { AppointmentProperties.Subject, AppointmentProperties.Location, AppointmentProperties.StartTime, AppointmentProperties.Duration, AppointmentProperties.AllDay, AppointmentProperties.IsCanceledMeeting }) o.FetchProperties.Add(p); var da = Agenda.Data(primo);
            foreach (var v in s.FindAppointmentsAsync(new DateTimeOffset(da), Agenda.Data(ultimo + 1) - da, o).X(30000))
            {
                RawColor4 c; if (v.IsCanceledMeeting || !tinte.TryGetValue(v.CalendarId, out c)) continue; string t = Aiuto.Pulisci(v.Subject); var i = new Impegno { Titolo = t == "" ? "Senza titolo" : t, Luogo = Aiuto.Pulisci(v.Location), Sito = "outlook", Colore = c, Intero = v.AllDay };
                if (v.AllDay) { i.Da = v.StartTime.DateTime.Date; i.A = i.Da.AddDays(Math.Max(1, Math.Round(v.Duration.TotalDays))); } else { i.Da = new DateTime(v.StartTime.LocalDateTime.Ticks); i.A = new DateTime((v.StartTime + v.Duration).LocalDateTime.Ticks); } l.Add(i);
            }
            return l;
        }
    }
}
