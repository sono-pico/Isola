// Isola - Claude Code e Codex: chi sta lavorando, chi ha finito, chi aspetta una risposta.
// Claude avvisa da solo (hook in settings.json -> "Isola.exe --claude"); di Codex si guarda il registro, senza toccarne le impostazioni.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Isola
{
    sealed class Lavoro
    {
        public string Id = "", Titolo = "", Attivita = "", Domanda = "", Registro = "", Padri = "", Dir = ""; public bool Codex, Figlia; public Umore Stato = Umore.Riposo; public int Pid;
        public double Inizio, Cambio, Durata, AvvisaDopo; public long Letto = -1;
        public Lavoro Copia() { return (Lavoro)MemberwiseClone(); }
        public bool Vivo { get { return Stato == Umore.Lavora || Stato == Umore.Aspetta; } }
    }
    sealed class Limite { public string Nome = ""; public double Usato; public DateTime Azzera; }

    // Parte che viene lanciata da Claude Code: legge l'evento, lo passa all'isola accesa e si chiude subito.
    static class Messaggero
    {
        public const string Finestra = "IsolaTocco"; const string Sep = "\u0001";
        public static void Manda()
        {
            IntPtr h = N.FindWindow(Finestra, null); if (h == IntPtr.Zero) return;
            string s; using (var r = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false))) s = r.ReadToEnd(); var j = Json.Leggi(s); string ev = Json.Testo(j, "hook_event_name"), id = Json.Testo(j, "session_id"); if (ev == "" || id == "") return;
            if ((Environment.GetEnvironmentVariable("CLAUDE_CODE_ENTRYPOINT") ?? "").StartsWith("sdk-")) return;   // lavori automatici senza nessuno davanti
            if (Json.Testo(j, "agent_id") != "" && ev != "PermissionRequest" && ev != "Notification") return;
            string testo = "", extra = "", arnese = Json.Testo(j, "tool_name");
            if (ev == "PreToolUse")
            {
                if (arnese == "ExitPlanMode") testo = "Il piano \u00e8 pronto: lo approvi?";
                else { var q = Json.Prendi(j, "tool_input", "questions") as List<object>; if (q != null && q.Count > 0) { testo = Json.Testo(q[0], "question"); if (q.Count > 1) extra = q.Count.ToString(); } }
            }
            else if (ev == "PermissionRequest") { if (arnese == "AskUserQuestion" || arnese == "ExitPlanMode") return; testo = Assistenti.Frase(arnese, Json.Prendi(j, "tool_input")); }
            else if (ev == "Notification") { testo = Json.Testo(j, "message"); extra = Json.Testo(j, "notification_type"); }
            else if (ev == "StopFailure") testo = Json.Testo(j, "error");
            else if (ev == "Stop") { var b = Json.Prendi(j, "background_tasks") as List<object>; if (b != null) foreach (var x in b) { string t = Json.Testo(x, "type"); if (t == "subagent" || t == "workflow" || t == "teammate") { extra = "sotto"; testo = Json.Testo(x, "description"); break; } } }
            string padri = N.Antenati(Process.GetCurrentProcess().Id), pid = Environment.GetEnvironmentVariable("CLAUDE_PID") ?? "";
            var m = Encoding.Unicode.GetBytes(string.Join(Sep, new[] { ev, id, Json.Testo(j, "cwd"), Json.Testo(j, "transcript_path"), padri, pid, testo.Length > 400 ? testo.Substring(0, 400) : testo, extra }));
            IntPtr p = Marshal.AllocHGlobal(m.Length); Marshal.Copy(m, 0, p, m.Length); var c = new N.COPYDATA { tipo = new IntPtr(77), cb = m.Length, dati = p }; IntPtr esito; N.SendMessageTimeout(h, N.WM_COPYDATA, IntPtr.Zero, ref c, 2, 3000, out esito); Marshal.FreeHGlobal(p);
        }
        public static string Ricevi(IntPtr l) { var c = (N.COPYDATA)Marshal.PtrToStructure(l, typeof(N.COPYDATA)); if (c.tipo.ToInt64() != 77 || c.cb <= 0 || c.cb > 20000) return null; var b = new byte[c.cb]; Marshal.Copy(c.dati, b, 0, c.cb); return Encoding.Unicode.GetString(b); }
    }

    sealed class Assistenti
    {
        public Action<List<Lavoro>, List<Limite>> Cambiati; public Action<Lavoro> Avviso;   // arrivano da un altro thread
        readonly ConcurrentQueue<string> posta = new ConcurrentQueue<string>(); readonly AutoResetEvent sveglia = new AutoResetEvent(false); volatile bool acceso; readonly Dictionary<string, Lavoro> chat = new Dictionary<string, Lavoro>(); List<Limite> limiti = new List<Limite>(); DateTime limitiDel;
        static readonly string Casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        public void Avvia() { if (acceso) return; acceso = true; var t = new Thread(Giro); t.IsBackground = true; t.Start(); }
        public void Ferma() { acceso = false; sveglia.Set(); }
        public void Messaggio(string m) { posta.Enqueue(m); sveglia.Set(); }

        void Giro()
        {
            double codex = 0, quote = 0, morti = 0; bool primo = true, errore = false;
            while (acceso)
            {
                bool cambiato = false; double ora = Musica.Adesso;
                try
                {
                    if (primo) { primo = false; cambiato = true; TrovaClaude(); }
                    string m; while (posta.TryDequeue(out m)) cambiato |= Arriva(m);
                    foreach (var l in chat.Values.ToList()) if (!l.Codex && l.Vivo) cambiato |= Segui(l);
                    foreach (var l in chat.Values.ToList()) if (l.AvvisaDopo > 0 && ora >= l.AvvisaDopo) { l.AvvisaDopo = 0; if (l.Stato == Umore.Aspetta) Avvisa(l); }
                    if (ora >= codex) { codex = ora + 2; cambiato |= GuardaCodex(); }
                    if (ora >= quote) { quote = ora + 6; cambiato |= LeggiLimiti(); }
                    if (ora >= morti) { morti = ora + 8; cambiato |= TogliMorti(ora); }
                    errore = false;
                }
                catch (Exception e) { if (!errore) Dati.Errore("assistenti", e); errore = true; }
                if (cambiato && acceso && Cambiati != null) Cambiati(chat.Values.Where(l => l.Stato != Umore.Riposo && !l.Figlia).OrderBy(l => l.Stato == Umore.Aspetta ? 0 : l.Stato == Umore.Lavora ? 1 : 2).ThenByDescending(l => l.Cambio).Select(l => l.Copia()).ToList(), limiti);
                sveglia.WaitOne(chat.Values.Any(l => l.Vivo) ? 600 : 1500);
            }
        }
        void Avvisa(Lavoro l) { if (acceso && Avviso != null) Avviso(l.Copia()); }
        static void Passa(Lavoro l, Umore u) { l.Stato = u; l.Cambio = Musica.Adesso; }

        // ---- Claude Code ----
        readonly HashSet<string> sentiti = new HashSet<string>();   // nel diario va solo il nome del primo avviso di ogni tipo, mai il contenuto
        bool Arriva(string m)
        {
            var p = m.Split('\u0001'); if (p.Length < 8) return false; string ev = p[0], id = p[1]; if (sentiti.Add(ev)) Dati.Scrivi("Claude ha mandato il primo avviso " + ev); if (ev == "SessionEnd") return chat.Remove(id); Lavoro l; double ora = Musica.Adesso;
            if (!chat.TryGetValue(id, out l)) { l = new Lavoro { Id = id }; chat[id] = l; } if (p[2] != "") l.Dir = p[2]; if (p[3] != "" && l.Registro != p[3]) { l.Registro = p[3]; l.Letto = -1; } if (p[4] != "") l.Padri = p[4]; int pid; if (int.TryParse(p[5], out pid)) l.Pid = pid; if (l.Letto < 0) Segui(l);
            switch (ev)
            {
                case "UserPromptSubmit": Passa(l, Umore.Lavora); l.Inizio = ora; l.Domanda = ""; l.Attivita = "Sta pensando"; return true;
                case "PreToolUse": Passa(l, Umore.Aspetta); if (l.Inizio == 0) l.Inizio = ora; l.Domanda = p[6] == "" ? "Ha una domanda per te" : Aiuto.Pulisci(p[6]); l.AvvisaDopo = 0; Avvisa(l); return true;
                case "PermissionRequest": if (l.Stato == Umore.Aspetta) return false; Passa(l, Umore.Aspetta); if (l.Inizio == 0) l.Inizio = ora; l.Domanda = "Chiede il permesso: " + Minuscola(p[6]); l.AvvisaDopo = ora + 1.1; return true;
                case "Notification": if (l.Stato == Umore.Aspetta) return false; Passa(l, Umore.Aspetta); if (l.Inizio == 0) l.Inizio = ora; l.Domanda = p[7] == "permission_prompt" ? "Ha bisogno del tuo permesso" : p[6] == "" ? "Ha bisogno di te" : Aiuto.Pulisci(p[6]); l.AvvisaDopo = ora + 0.7; return true;
                case "PostToolUse": if (l.Stato != Umore.Aspetta) return false; Passa(l, Umore.Lavora); l.Domanda = ""; l.AvvisaDopo = 0; l.Attivita = "Ha letto la tua risposta"; return true;
                case "Interrupt": Passa(l, Umore.Riposo); l.AvvisaDopo = 0; return true;
                case "StopFailure": l.Durata = l.Inizio > 0 ? ora - l.Inizio : 0; Passa(l, Umore.Errore); l.Domanda = p[6] == "rate_limit" ? "Limite di utilizzo raggiunto" : p[6] == "server_error" ? "Il server di Claude non risponde" : p[6] == "authentication_failed" ? "Bisogna rifare l'accesso" : "Si \u00e8 fermato per un errore"; Avvisa(l); return true;
                case "Stop":
                    if (p[7] == "sotto") { if (l.Stato != Umore.Lavora) Passa(l, Umore.Lavora); l.Attivita = p[6] == "" ? "Aspetta un lavoro in sottofondo" : Aiuto.Pulisci(p[6]); return true; }
                    l.Durata = l.Inizio > 0 ? ora - l.Inizio : 0; Segui(l); Passa(l, Umore.Finito); l.Domanda = ""; l.AvvisaDopo = 0; Avvisa(l); return true;
            }
            return false;
        }
        static string Minuscola(string s) { s = Aiuto.Pulisci(s); return s.Length > 1 && char.IsUpper(s[0]) && !char.IsUpper(s[1]) ? char.ToLower(s[0]) + s.Substring(1) : s; }

        // Legge le righe nuove di un registro che un altro programma sta scrivendo.
        static List<string> Nuove(string via, ref long letto, int coda)
        {
            var r = new List<string>(); via = Dati.Via(via); if (string.IsNullOrEmpty(via) || !File.Exists(via)) return r;
            using (var f = new FileStream(via, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096))
            {
                long tot = f.Length; bool salta = false; if (letto < 0) { letto = Math.Max(0, tot - coda); salta = letto > 0; } if (tot < letto) letto = 0; if (tot == letto) return r;
                f.Position = letto; int n = (int)Math.Min(tot - letto, 6000000), q = 0, k; var b = new byte[n]; while (q < n && (k = f.Read(b, q, n - q)) > 0) q += k; if (q == 0) return r; int fine = Array.LastIndexOf(b, (byte)10, q - 1, q); if (fine < 0) { if (q >= 6000000) letto += q; return r; }
                int da = salta ? Array.IndexOf(b, (byte)10, 0, q) + 1 : 0; while (da <= fine) { int a = Array.IndexOf(b, (byte)10, da, fine - da + 1); if (a < 0) break; if (a - da > 2 && a - da < 3000000) r.Add(Encoding.UTF8.GetString(b, da, a - da)); da = a + 1; } letto += fine + 1;
            }
            return r;
        }
        bool Segui(Lavoro l)
        {
            bool primo = l.Letto < 0, c = false; List<string> righe; try { righe = Nuove(l.Registro, ref l.Letto, 700000); } catch { return false; } string prova = "";
            foreach (var r in righe)
            {
                if (r.IndexOf("\"isSidechain\":true", StringComparison.Ordinal) >= 0) continue;
                if (r.StartsWith("{\"type\":\"ai-title\"", StringComparison.Ordinal)) { string t = Aiuto.Pulisci(Json.Testo(Json.Leggi(r), "aiTitle")); if (t != "" && t != l.Titolo) { l.Titolo = t; c = true; } continue; }
                if (r.StartsWith("{\"type\":\"last-prompt\"", StringComparison.Ordinal)) { prova = Aiuto.Pulisci(Json.Testo(Json.Leggi(r), "lastPrompt")); continue; }
                if (r.IndexOf("\"type\":\"assistant\"", StringComparison.Ordinal) >= 0) { if (r.IndexOf("\"type\":\"tool_use\"", StringComparison.Ordinal) >= 0) { var o = Json.Prendi(Json.Leggi(r), "message", "content") as List<object>; if (o != null) foreach (var x in o) if (Json.Testo(x, "type") == "tool_use") { string f = Frase(Json.Testo(x, "name"), Json.Prendi(x, "input")); if (f != l.Attivita) { l.Attivita = f; c = true; } } } }
                else if (!primo && l.Stato == Umore.Aspetta && r.IndexOf("\"type\":\"tool_result\"", StringComparison.Ordinal) >= 0) { Passa(l, Umore.Lavora); l.Domanda = ""; l.AvvisaDopo = 0; c = true; }
            }
            if (primo && l.Titolo == "") { l.Titolo = prova != "" ? prova : l.Dir != "" ? Path.GetFileName(l.Dir.TrimEnd('\\', '/')) : "Claude Code"; c = true; }
            return c;
        }
        // Che cosa sta facendo, detto in parole semplici.
        public static string Frase(string nome, object i)
        {
            string f = Json.Testo(i, "file_path"); if (f != "") try { f = Path.GetFileName(f); } catch { } string d = Aiuto.Pulisci(Json.Testo(i, "description"));
            switch (nome)
            {
                case "Bash": case "PowerShell": return d != "" ? d : "Esegue un comando";
                case "Read": return f == "" ? "Legge un file" : "Legge " + f;
                case "Edit": case "MultiEdit": case "NotebookEdit": return f == "" ? "Modifica un file" : "Modifica " + f;
                case "Write": return f == "" ? "Scrive un file" : "Scrive " + f;
                case "Grep": case "Glob": return "Cerca nei file";
                case "WebSearch": return "Cerca sul web";
                case "WebFetch": return "Legge una pagina web";
                case "Agent": case "Task": return d != "" ? "Aiutante: " + d : "Usa un aiutante";
                case "Skill": return "Usa la skill " + Json.Testo(i, "skill");
                case "ToolSearch": return "Prepara gli strumenti";
                case "AskUserQuestion": return "Ti fa una domanda";
                case "ExitPlanMode": return "Ha preparato un piano";
                case "TodoWrite": case "TaskCreate": case "TaskUpdate": return "Aggiorna il piano";
            }
            if (nome.StartsWith("mcp__")) { var p = nome.Split(new[] { "__" }, StringSplitOptions.None); if (p.Length > 1) return "Usa " + p[1].Replace("claude_ai_", "").Replace("plugin_", "").Replace('_', ' ').Replace('-', ' '); }
            return "Al lavoro";
        }
        // All'avvio cerca le chat che stanno gia' lavorando: registro appena scritto e ultimo turno non concluso.
        void TrovaClaude()
        {
            string dir = Path.Combine(Casa, @".claude\projects"); if (!Directory.Exists(dir)) return;
            foreach (var d in Directory.GetDirectories(Dati.Via(dir))) foreach (var f in Directory.GetFiles(d, "*.jsonl"))
            {
                if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalSeconds > 150) continue; long da = -1; var righe = Nuove(f, ref da, 2500000); string fine = ""; DateTime chiesto = DateTime.MinValue; bool aperto = false, dom = false;
                foreach (var r in righe)
                {
                    if (r.IndexOf("\"isSidechain\":true", StringComparison.Ordinal) >= 0) continue; if (r.IndexOf("\"entrypoint\":\"sdk-", StringComparison.Ordinal) >= 0) { aperto = false; break; }
                    if (r.IndexOf("\"type\":\"assistant\"", StringComparison.Ordinal) >= 0 && r.IndexOf("\"stop_reason\"", StringComparison.Ordinal) >= 0) { var q = Regex.Match(r, "\"stop_reason\":\"([a-z_]+)\""); if (q.Success) fine = q.Groups[1].Value; aperto = fine != "end_turn" && fine != "stop_sequence"; dom = r.IndexOf("\"name\":\"AskUserQuestion\"", StringComparison.Ordinal) >= 0; }
                    else if (r.IndexOf("\"type\":\"user\"", StringComparison.Ordinal) >= 0 && r.IndexOf("\"type\":\"message\"", StringComparison.Ordinal) < 0) { bool risposta = r.IndexOf("\"type\":\"tool_result\"", StringComparison.Ordinal) >= 0; if (risposta) dom = false; else if (r.IndexOf("[Request interrupted", StringComparison.Ordinal) >= 0) aperto = false; else { aperto = true; var q = Regex.Match(r, "\"timestamp\":\"([^\"]+)\""); DateTime t; if (q.Success && DateTime.TryParse(q.Groups[1].Value, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out t)) chiesto = t; } }
                }
                if (!aperto) continue; var l = new Lavoro { Id = Path.GetFileNameWithoutExtension(f), Registro = f, Stato = dom ? Umore.Aspetta : Umore.Lavora, Domanda = dom ? "Ha una domanda per te" : "", Attivita = "Al lavoro" }; l.Cambio = Musica.Adesso; l.Inizio = Musica.Adesso - (chiesto == DateTime.MinValue ? 0 : Math.Max(0, (DateTime.UtcNow - chiesto).TotalSeconds)); Segui(l); chat[l.Id] = l;
            }
        }
        bool TogliMorti(double ora)
        {
            bool c = false; foreach (var l in chat.Values.ToList())
            {
                if (l.Codex) continue; bool morto = l.Vivo && l.Pid > 0 && !Esiste(l.Pid), vecchio = !l.Vivo && ora - l.Cambio > 3 * 3600; if (l.Vivo && l.Pid == 0 && ora - l.Cambio > 900 && l.Registro != "" && (DateTime.UtcNow - File.GetLastWriteTimeUtc(Dati.Via(l.Registro))).TotalMinutes > 15) morto = true;
                if (morto || vecchio || l.Stato == Umore.Riposo && ora - l.Cambio > 600) { chat.Remove(l.Id); c = true; }
            }
            return c;
        }
        static bool Esiste(int pid) { try { using (var p = Process.GetProcessById(pid)) return !p.HasExited; } catch (ArgumentException) { return false; } catch { return true; } }

        // ---- limiti d'uso di Claude: li scrive gia' il widget "Uso delle AI" ----
        bool LeggiLimiti()
        {
            string f = Path.Combine(Casa, @".claude\usage-limits.json"); if (!File.Exists(f)) return false; var d = File.GetLastWriteTimeUtc(f); if (d == limitiDel) return false; string s; using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var sr = new StreamReader(fs, Encoding.UTF8)) s = sr.ReadToEnd();
            var l = Json.Prendi(Json.Leggi(s), "claude", "limits") as List<object>; if (l == null) return false; limitiDel = d; var r = new List<Limite>();
            foreach (var x in l) { string n = Json.Testo(x, "label"); r.Add(new Limite { Nome = n, Usato = Json.Num(x, "percent") / 100, Azzera = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(Json.Num(x, "resetsAt")).ToLocalTime() }); } limiti = r; return true;
        }

        // ---- Codex: si legge la coda dei suoi registri ----
        readonly Dictionary<string, Lavoro> reg = new Dictionary<string, Lavoro>(StringComparer.OrdinalIgnoreCase); double elencoCodex; long indiceLungo = -1; readonly Dictionary<string, string> nomi = new Dictionary<string, string>();
        static long Lunga(string f) { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1)) return s.Length; }
        bool GuardaCodex()
        {
            string dir = Path.Combine(Casa, @".codex\sessions"); if (!Directory.Exists(dir)) return false; bool c = false, acceso = false; double ora = Musica.Adesso;
            if (ora >= elencoCodex)
            {
                elencoCodex = ora + 10; foreach (var p in Process.GetProcessesByName("codex")) { acceso = true; p.Dispose(); }
                foreach (var f in Directory.GetFiles(dir, "rollout-*.jsonl", SearchOption.AllDirectories)) if (!reg.ContainsKey(f)) { string testa = Testa(f); reg[f] = new Lavoro { Codex = true, Registro = f, Id = Path.GetFileNameWithoutExtension(f), Figlia = Regex.IsMatch(testa, "\"parent_thread_id\":\"[^\"]|\"source\":\\{\"subagent\""), Dir = testa.Contains("\"originator\":\"codex_vscode\"") ? "ide" : "", Titolo = "Codex" }; }
                foreach (var l in reg.Values) if (l.Vivo && !acceso) { Passa(l, Umore.Riposo); c = true; }
                foreach (var l in reg.Values) if (l.Stato == Umore.Finito && ora - l.Cambio > 3 * 3600) { Passa(l, Umore.Riposo); c = true; }
            }
            foreach (var l in reg.Values)
            {
                if (l.Figlia) continue; bool primo = l.Letto < 0; long n; try { n = Lunga(l.Registro); } catch { continue; } if (n == l.Letto) continue; List<string> righe; try { righe = Nuove(l.Registro, ref l.Letto, 400000); } catch { continue; }
                foreach (var r in righe)
                {
                    int k = r.IndexOf("\"type\":\"event_msg\"", StringComparison.Ordinal); if (k < 0 || k > 200) { if (l.Stato == Umore.Lavora && k < 0 && r.IndexOf("\"type\":\"custom_tool_call\"", StringComparison.Ordinal) > 0) l.Attivita = "Esegue un comando"; continue; }
                    int fino = Math.Min(r.Length - k, 120); string t = r.Substring(k, fino); Umore u; if (t.Contains("\"task_started\"")) u = Umore.Lavora; else if (t.Contains("\"task_complete\"")) u = Umore.Finito; else if (t.Contains("\"turn_aborted\"")) u = Umore.Riposo; else continue;
                    if (u == Umore.Lavora) { l.Inizio = ora - Eta(r); l.Attivita = "Sta pensando"; } else if (u == Umore.Finito) l.Durata = Json.Num(Json.Leggi(r), "payload", "duration_ms") / 1000;
                    if (primo) { l.Stato = u; continue; } Passa(l, u); Nome(l); c = true; if (u == Umore.Finito && Eta(r) < 30) Avvisa(l);
                }
                if (primo)
                {
                    // Alla prima lettura non si avvisa: conta solo se sta lavorando adesso.
                    bool adesso = l.Stato == Umore.Lavora && acceso && (DateTime.UtcNow - File.GetLastWriteTimeUtc(l.Registro)).TotalMinutes < 5; if (!adesso) l.Stato = Umore.Riposo; else { Passa(l, Umore.Lavora); Nome(l); c = true; }
                }
                string id = "cx:" + l.Id; if (l.Stato != Umore.Riposo) chat[id] = l; else chat.Remove(id);
            }
            return c;
        }
        static double Eta(string r) { var q = Regex.Match(r.Substring(0, Math.Min(80, r.Length)), "\"timestamp\":\"([^\"]+)\""); DateTime t; return q.Success && DateTime.TryParse(q.Groups[1].Value, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out t) ? Math.Max(0, (DateTime.UtcNow - t).TotalSeconds) : 0; }
        // Le prime righe dicono da dove viene la chat (IDE o app) e se e' un aiutante aperto da un'altra chat.
        static string Testa(string f) { try { using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { var b = new byte[6000]; int n = s.Read(b, 0, b.Length); return Encoding.UTF8.GetString(b, 0, n); } } catch { return ""; } }
        void Nome(Lavoro l)
        {
            string f = Path.Combine(Casa, @".codex\session_index.jsonl"); if (!File.Exists(f)) return; try { long n = Lunga(f); if (n != indiceLungo) { indiceLungo = n; long da = 0; foreach (var r in Nuove(f, ref da, 0)) { var j = Json.Leggi(r); nomi[Json.Testo(j, "id")] = Aiuto.Pulisci(Json.Testo(j, "thread_name")); } } } catch { return; }
            foreach (var k in nomi) if (k.Key.Length > 20 && l.Id.EndsWith(k.Key, StringComparison.OrdinalIgnoreCase) && k.Value != "") l.Titolo = k.Value;
        }
    }
}
