// Isola - brano in ascolto. Usa i dati che Spotify passa a Windows: nessun accesso all'account.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;
using SharpDX.Mathematics.Interop;
using Windows.Media;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace Isola
{
    sealed class StatoMusica
    {
        public bool Presente, Suona, Casuale, Pubblicita, Spotify; public int Ripeti; public double Durata, Pos, Letto; public string Titolo = "", Artista = "", Chiave = "", App = ""; public Immagine Grande, Piccola; public RawColor4 T1 = Tinta.Verde, T2 = Tinta.Bianco;
        public double Ora(double adesso) { double p = Pos + (Suona ? adesso - Letto : 0); return Durata > 0 ? Aiuto.Tra(p, 0, Durata) : Math.Max(0, p); }
    }

    sealed class Musica
    {
        public Action<StatoMusica> Nuovo; public static readonly Stopwatch Orologio = Stopwatch.StartNew(); public static double Finta = -1; public static double Adesso { get { return Finta >= 0 ? Finta : Orologio.Elapsed.TotalSeconds; } }
        GlobalSystemMediaTransportControlsSessionManager gestore; GlobalSystemMediaTransportControlsSession sessione; readonly AutoResetEvent sveglia = new AutoResetEvent(false); volatile bool acceso;
        string chiave = "", impronta = "", improntaPrima = ""; Immagine grande, piccola; RawColor4 t1 = Tinta.Verde, t2 = Tinta.Bianco; int tentativi; bool conCopertina;

        public void Avvia() { if (acceso) return; acceso = true; var t = new Thread(Giro); t.IsBackground = true; t.Start(); }
        public void Ferma() { acceso = false; sveglia.Set(); }
        public void Rileggi() { sveglia.Set(); }

        void Giro()
        {
            bool errore = false;
            while (acceso)
            {
                try
                {
                    if (gestore == null) { gestore = GlobalSystemMediaTransportControlsSessionManager.RequestAsync().X(4000); gestore.SessionsChanged += delegate { sveglia.Set(); }; }
                    Scegli(); Leggi(); errore = false;
                }
                catch (Exception e) { if (!errore) Dati.Errore("musica", e); errore = true; gestore = null; sessione = null; }
                sveglia.WaitOne(sessione != null && !conCopertina && tentativi < 9 ? 220 : 2500);
            }
        }
        void Scegli()
        {
            GlobalSystemMediaTransportControlsSession s = null, altra = null; bool altri = Dati.Si("altri", false);
            foreach (var x in gestore.GetSessions()) { bool sp = x.SourceAppUserModelId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0; if (sp && s == null) s = x; else if (altri && altra == null && x.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) altra = x; }
            if (altra != null && (s == null || s.GetPlaybackInfo().PlaybackStatus != GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)) s = altra;
            if (s != null && sessione != null && s.SourceAppUserModelId == sessione.SourceAppUserModelId) { sessione = s; return; }
            sessione = s; chiave = ""; if (s == null) return;
            try { s.MediaPropertiesChanged += delegate { sveglia.Set(); }; s.PlaybackInfoChanged += delegate { sveglia.Set(); }; s.TimelinePropertiesChanged += delegate { sveglia.Set(); }; } catch (Exception e) { Dati.Errore("eventi musica", e); }
        }
        void Leggi()
        {
            var s = sessione; if (s == null) { chiave = ""; Manda(new StatoMusica()); return; }
            var i = s.GetPlaybackInfo(); var t = s.GetTimelineProperties(); var b = s.TryGetMediaPropertiesAsync().X(2000); if (b == null || string.IsNullOrEmpty(b.Title)) { Manda(new StatoMusica()); return; }
            var r = new StatoMusica { Presente = true, Titolo = Aiuto.Pulisci(b.Title), Artista = Aiuto.Pulisci(b.Artist), App = s.SourceAppUserModelId, Spotify = s.SourceAppUserModelId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0 };
            r.Pubblicita = r.Spotify && (r.Artista == "" || Regex.IsMatch(r.Titolo, "^(\\W|Spotify|Advertisement|Pubblicit\u00e0)$")); if (r.Pubblicita) { r.Titolo = "Pubblicit\u00e0"; r.Artista = "La musica torna tra poco"; }
            r.Chiave = r.Titolo + "|" + r.Artista; if (r.Chiave != chiave) { chiave = r.Chiave; tentativi = 0; conCopertina = false; improntaPrima = impronta; }
            if (!conCopertina && tentativi < 9)
            {
                // La copertina arriva un attimo dopo il titolo: finche' e' quella di prima si riprova, poi la si accetta (stesso album).
                tentativi++; try { var by = b.Thumbnail == null ? null : Byte(b.Thumbnail); if (by != null && by.Length > 400) { string im = Impronta(by); if (im != improntaPrima || tentativi >= 6) { if (im != impronta || grande == null) { grande = Immagine.Da(by, 160, true); piccola = Immagine.Da(by, 56, true); grande.Tinte(out t1, out t2); impronta = im; } conCopertina = true; } } } catch (Exception e) { if (tentativi == 8) Dati.Errore("copertina", e); }
                if (tentativi >= 9 && !conCopertina) { grande = piccola = null; impronta = ""; t1 = Tinta.Verde; t2 = Tinta.Bianco; }
            }
            r.Grande = grande; r.Piccola = piccola; r.T1 = t1; r.T2 = t2; r.Suona = i.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; r.Casuale = i.IsShuffleActive == true; r.Ripeti = i.AutoRepeatMode == MediaPlaybackAutoRepeatMode.Track ? 2 : i.AutoRepeatMode == MediaPlaybackAutoRepeatMode.List ? 1 : 0;
            r.Durata = (t.EndTime - t.StartTime).TotalSeconds; double p = t.Position.TotalSeconds; if (r.Suona) { double q = (DateTimeOffset.UtcNow - t.LastUpdatedTime).TotalSeconds; if (q > 0 && q < 36000) p += q; } r.Pos = r.Durata > 0 ? Math.Min(p, r.Durata) : p; r.Letto = Adesso; Manda(r);
        }
        void Manda(StatoMusica r) { if (acceso && Nuovo != null) Nuovo(r); }
        static string Impronta(byte[] b) { using (var m = System.Security.Cryptography.MD5.Create()) return Convert.ToBase64String(m.ComputeHash(b)); }
        public static byte[] Byte(IRandomAccessStreamReference rif) { using (var st = rif.OpenReadAsync().X(2500)) { uint n = (uint)st.Size; if (n == 0 || n > 12000000) return null; using (var r = new DataReader(st.GetInputStreamAt(0))) { ((Windows.Foundation.IAsyncOperation<uint>)r.LoadAsync(n)).X(2500); var b = new byte[n]; r.ReadBytes(b); return b; } } }

        public void Fai(Action<GlobalSystemMediaTransportControlsSession> a) { var s = sessione; if (s == null) return; ThreadPool.QueueUserWorkItem(delegate { try { a(s); } catch (Exception e) { Dati.Errore("comando musica", e); } Thread.Sleep(180); sveglia.Set(); }); }
        public void SuonaPausa() { Fai(delegate(GlobalSystemMediaTransportControlsSession s) { s.TryTogglePlayPauseAsync().X(2000); }); }
        public void Avanti() { Fai(delegate(GlobalSystemMediaTransportControlsSession s) { s.TrySkipNextAsync().X(2000); }); }
        public void Indietro() { Fai(delegate(GlobalSystemMediaTransportControlsSession s) { s.TrySkipPreviousAsync().X(2000); }); }
        public void Casuale() { Fai(delegate(GlobalSystemMediaTransportControlsSession s) { s.TryChangeShuffleActiveAsync(s.GetPlaybackInfo().IsShuffleActive != true).X(2000); }); }
        public void Ripeti() { Fai(delegate(GlobalSystemMediaTransportControlsSession s) { var m = s.GetPlaybackInfo().AutoRepeatMode; s.TryChangeAutoRepeatModeAsync(m == MediaPlaybackAutoRepeatMode.List ? MediaPlaybackAutoRepeatMode.Track : m == MediaPlaybackAutoRepeatMode.Track ? MediaPlaybackAutoRepeatMode.None : MediaPlaybackAutoRepeatMode.List).X(2000); }); }
        public void Vai(double sec) { Fai(delegate(GlobalSystemMediaTransportControlsSession s) { s.TryChangePlaybackPositionAsync((long)(sec * 1e7)).X(2000); }); }
    }
}
