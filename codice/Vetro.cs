// Isola - il vetro: tiene sulla scheda video una copia dello schermo dietro l'isola, che lo shader di Tela piega ai bordi.
// L'immagine resta sulla scheda video: non viene letta, salvata ne' mandata da nessuna parte. Si aggiorna solo mentre il vetro si vede.
using System;
using System.Threading;
using SharpDX;
using SharpDX.DXGI;
using D3D = SharpDX.Direct3D11;

namespace Isola
{
    sealed class Vetro : IDisposable
    {
        readonly Tela tela; readonly N.RECT mon; readonly int x, y; OutputDuplication copia; D3D.Texture2D foglio; D3D.ShaderResourceView vista; bool nasce, morto; double riprova; int guasti; readonly object chiave = new object();
        public bool Pronto { get { return vista != null; } } public bool Rotto { get { return guasti > 5; } }
        public Vetro(Tela t, N.RECT monitor, int px, int py) { tela = t; mon = monitor; x = px; y = py; }

        // Aprire la copia dello schermo richiede qualche decina di millesimi: si fa da parte, cosi' l'isola non scatta.
        void Nasci(double t)
        {
            if (nasce || t < riprova || guasti > 5) return; nasce = true; var dev = tela.D3.QueryInterface<D3D.Device>();
            ThreadPool.QueueUserWorkItem(delegate
            {
                OutputDuplication c = null; string perche = "monitor non trovato";
                try
                {
                    using (var dx = dev.QueryInterface<SharpDX.DXGI.Device>()) using (var ad = dx.Adapter) foreach (var u in ad.Outputs) using (u)
                    {
                        var d = u.Description; if (c != null || d.DesktopBounds.Left != mon.l || d.DesktopBounds.Top != mon.t) continue; if (d.Rotation != DisplayModeRotation.Identity && d.Rotation != DisplayModeRotation.Unspecified) { perche = "monitor ruotato"; guasti = 5; continue; }
                        using (var u1 = u.QueryInterface<Output1>()) c = u1.DuplicateOutput(dev);
                    }
                }
                catch (Exception e) { perche = e.Message.Split('\r', '\n')[0]; } finally { dev.Dispose(); }
                lock (chiave) { if (morto) { if (c != null) c.Dispose(); } else { copia = c; if (c == null && ++guasti == 6) Dati.Scrivi("Vetro non disponibile, l'isola resta nera: " + perche); riprova = Musica.Adesso + 0.7; } nasce = false; }
            });
        }
        // Vero se dietro l'isola e' cambiato qualcosa.
        public bool Aggiorna(double t)
        {
            lock (chiave)
            {
                if (morto) return false; if (copia == null) { Nasci(t); return false; }
                OutputDuplicateFrameInformation info; SharpDX.DXGI.Resource r = null; var esito = copia.TryAcquireNextFrame(0, out info, out r); if (esito.Code == SharpDX.DXGI.ResultCode.WaitTimeout.Result.Code) return false;
                if (esito.Failure) { copia.Dispose(); copia = null; riprova = t + 0.3; return false; }
                bool nuova = false;
                try
                {
                    if (info.LastPresentTime != 0 || foglio == null) using (var s = r.QueryInterface<D3D.Texture2D>())
                    {
                        var d = s.Description;
                        if (foglio == null) { var n = new D3D.Texture2DDescription { Width = tela.Wpx, Height = tela.Hpx, MipLevels = 0, ArraySize = 1, Format = d.Format, SampleDescription = new SampleDescription(1, 0), Usage = D3D.ResourceUsage.Default, BindFlags = D3D.BindFlags.RenderTarget | D3D.BindFlags.ShaderResource, OptionFlags = D3D.ResourceOptionFlags.GenerateMipMaps }; foglio = new D3D.Texture2D(tela.D3, n); vista = new D3D.ShaderResourceView(tela.D3, foglio); }
                        int l = Math.Max(0, x), a = Math.Max(0, y), rr = Math.Min(d.Width, x + tela.Wpx), b = Math.Min(d.Height, y + tela.Hpx);
                        if (rr > l && b > a) { tela.Im.CopySubresourceRegion(s, 0, new D3D.ResourceRegion(l, a, 0, rr, b, 1), foglio, 0, l - x, a - y, 0); tela.Im.GenerateMips(vista); tela.Dietro = vista; nuova = true; guasti = 0; }
                    }
                }
                finally { if (r != null) r.Dispose(); try { copia.ReleaseFrame(); } catch (SharpDXException) { } }
                return nuova;
            }
        }
        public void Dispose() { lock (chiave) { if (morto) return; morto = true; tela.Dietro = null; if (copia != null) copia.Dispose(); if (vista != null) vista.Dispose(); if (foglio != null) foglio.Dispose(); copia = null; vista = null; foglio = null; } }
    }
}
