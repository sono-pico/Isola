// Isola - molle per i movimenti, diario, scelte salvate e lettura del JSON.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Isola
{
    // Molla smorzata con soluzione esatta: si puo' interrompere e cambiare meta in ogni momento senza scatti.
    // "risposta" in secondi, "smorza" 1 = nessun rimbalzo, piu' basso = piu' elastica (gli stessi due valori che usa Apple).
    sealed class Molla
    {
        public double V, Vel, A; double w, z;
        public Molla(double v, double risposta, double smorza) { V = A = v; Modo(risposta, smorza); }
        public Molla Modo(double risposta, double smorza) { w = 2 * Math.PI / risposta; z = smorza; return this; }
        public void Salta(double v) { V = A = v; Vel = 0; }
        public bool Passo(double dt, double eps)
        {
            double x = V - A; if (Math.Abs(x) < eps && Math.Abs(Vel) < eps * 12) { V = A; Vel = 0; return false; }
            if (z < 0.9995)
            {
                double wd = w * Math.Sqrt(1 - z * z), e = Math.Exp(-z * w * dt), c = Math.Cos(wd * dt), s = Math.Sin(wd * dt), b = (Vel + z * w * x) / wd;
                V = A + e * (x * c + b * s); Vel = e * ((b * wd - z * w * x) * c - (x * wd + z * w * b) * s);
            }
            else { double b = Vel + w * x, e = Math.Exp(-w * dt); V = A + (x + b * dt) * e; Vel = (b - w * (x + b * dt)) * e; }
            return true;
        }
        public bool Passo(double dt) { return Passo(dt, 0.02); }
        public float F { get { return (float)V; } }
    }

    static class Dati
    {
        public static readonly string Cartella = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Isola");
        static readonly object chiave = new object();
        public static string File_(string n) { return Path.Combine(Cartella, n); }
        // I registri di Claude possono avere percorsi oltre il limite classico di Windows (260 caratteri).
        public static string Via(string p) { return string.IsNullOrEmpty(p) || p.StartsWith(@"\\") || p.Length < 3 || p[1] != ':' ? p : @"\\?\" + p.Replace('/', '\\'); }

        // Diario tecnico: solo errori e avvii, mai il testo dei messaggi.
        public static void Scrivi(string s)
        {
            try
            {
                lock (chiave)
                {
                    Directory.CreateDirectory(Cartella); string f = File_("diario.txt"); var i = new FileInfo(f);
                    if (i.Exists && i.Length > 200000) { var t = File.ReadAllText(f, Encoding.UTF8); File.WriteAllText(f, t.Substring(t.Length / 2), Encoding.UTF8); }
                    File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + "\r\n", Encoding.UTF8);
                }
            }
            catch { }
        }
        public static void Errore(string dove, Exception e) { Scrivi("ERRORE " + dove + ": " + e.GetType().Name + " " + e.Message.Replace("\r\n", " ") + " | " + (e.StackTrace ?? "").Split('\n')[0].Trim()); }

        static Dictionary<string, string> scelte;
        public static string Leggi(string k, string predef)
        {
            lock (chiave)
            {
                if (scelte == null) { scelte = new Dictionary<string, string>(); try { foreach (var r in File.ReadAllLines(File_("scelte.txt"), Encoding.UTF8)) { int i = r.IndexOf('='); if (i > 0) scelte[r.Substring(0, i)] = r.Substring(i + 1); } } catch { } }
                string v; return scelte.TryGetValue(k, out v) ? v : predef;
            }
        }
        public static bool Si(string k, bool predef) { return Leggi(k, predef ? "1" : "0") == "1"; }
        public static void Salva(string k, string v)
        {
            Leggi(k, ""); lock (chiave) { scelte[k] = v; var s = new StringBuilder(); foreach (var c in scelte) s.Append(c.Key).Append('=').Append(c.Value).Append("\r\n"); try { Directory.CreateDirectory(Cartella); File.WriteAllText(File_("scelte.txt"), s.ToString(), Encoding.UTF8); } catch { } }
        }
    }

    // Lettore JSON minimo: oggetti -> Dictionary, elenchi -> List, numeri -> double.
    static class Json
    {
        public static object Leggi(string s) { int i = 0; return Valore(s, ref i); }
        static void Spazi(string s, ref int i) { while (i < s.Length && s[i] <= ' ') i++; }
        static object Valore(string s, ref int i)
        {
            Spazi(s, ref i); if (i >= s.Length) return null; char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                while (true)
                {
                    Spazi(s, ref i); if (i >= s.Length) return d; if (s[i] == '}') { i++; return d; } if (s[i] == ',') { i++; continue; }
                    string k = Stringa(s, ref i); Spazi(s, ref i); if (i < s.Length && s[i] == ':') i++; d[k] = Valore(s, ref i);
                }
            }
            if (c == '[') { var l = new List<object>(); i++; while (true) { Spazi(s, ref i); if (i >= s.Length) return l; if (s[i] == ']') { i++; return l; } if (s[i] == ',') { i++; continue; } l.Add(Valore(s, ref i)); } }
            if (c == '"') return Stringa(s, ref i);
            int a = i; while (i < s.Length && ",]} \t\r\n".IndexOf(s[i]) < 0) i++;
            if (i == a) { i++; return null; }
            string p = s.Substring(a, i - a); if (p == "true") return true; if (p == "false") return false; if (p == "null") return null;
            double n; return double.TryParse(p, NumberStyles.Any, CultureInfo.InvariantCulture, out n) ? (object)n : null;
        }
        static string Stringa(string s, ref int i)
        {
            var r = new StringBuilder(); i++;
            while (i < s.Length)
            {
                char c = s[i++]; if (c == '"') break; if (c != '\\') { r.Append(c); continue; } if (i >= s.Length) break; c = s[i++];
                if (c == 'n') r.Append('\n'); else if (c == 't') r.Append('\t'); else if (c == 'r') r.Append('\r'); else if (c == 'b' || c == 'f') r.Append(' ');
                else if (c == 'u' && i + 4 <= s.Length) { int u; if (int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, null, out u)) r.Append((char)u); i += 4; } else r.Append(c);
            }
            return r.ToString();
        }
        public static object Prendi(object o, params string[] via) { foreach (var k in via) { var d = o as Dictionary<string, object>; if (d == null || !d.TryGetValue(k, out o)) return null; } return o; }
        public static string Testo(object o, params string[] via) { return Prendi(o, via) as string ?? ""; }
        public static double Num(object o, params string[] via) { var v = Prendi(o, via); return v is double ? (double)v : 0; }
    }

    static class Aiuto
    {
        // Aspetta la risposta di Windows senza bloccare per sempre.
        public static T X<T>(this Windows.Foundation.IAsyncOperation<T> op, int ms)
        {
            using (var e = new System.Threading.ManualResetEvent(false)) { op.Completed = delegate { try { e.Set(); } catch { } }; if (op.Status == Windows.Foundation.AsyncStatus.Started && !e.WaitOne(ms)) throw new TimeoutException(); return op.GetResults(); }
        }
        public static double Tra(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
        public static double Mix(double a, double b, double t) { return a + (b - a) * t; }
        public static double Dolce(double t) { t = Tra(t, 0, 1); return t * t * (3 - 2 * t); }
        public static string Tempo(double s) { if (s < 0) s = 0; int t = (int)s; return t >= 3600 ? (t / 3600) + ":" + (t / 60 % 60).ToString("00") + ":" + (t % 60).ToString("00") : (t / 60) + ":" + (t % 60).ToString("00"); }
        public static string Pulisci(string s) { if (string.IsNullOrEmpty(s)) return ""; var r = new StringBuilder(s.Length); bool sp = false; foreach (char c in s) { bool b = c <= ' ' || c == '\u200e' || c == '\u200f'; if (b) { if (!sp && r.Length > 0) r.Append(' '); sp = true; } else { r.Append(c); sp = false; } } return r.ToString().Trim(); }
    }
}
