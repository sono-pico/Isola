// Isola - motore grafico: Direct3D per la forma, Direct2D per testi e immagini, DirectComposition per la trasparenza.
using System;
using System.Collections.Generic;
using System.IO;
using SharpDX;
using SharpDX.Direct3D;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;
using D3D = SharpDX.Direct3D11;
using D2D = SharpDX.Direct2D1;
using DW = SharpDX.DirectWrite;
using DC = SharpDX.DirectComposition;
using WIC = SharpDX.WIC;

namespace Isola
{
    enum Peso { Leggero = 350, Normale = 400, Medio = 500, Semi = 600, Grasso = 700 }

    // Forma dell'isola in un fotogramma, in unita' indipendenti dallo schermo: una linguetta appesa al bordo in alto.
    struct Corpo
    {
        public float Cx, Sotto, W, R, Svaso;        // centro, fondo, larghezza, angoli di sotto, curva con cui si apre verso il bordo dello schermo
        public float Bx, Bw, Br, Colla;             // seconda linguetta (stesso fondo) e "colla" che la tiene unita alla prima
        public float Ombra, Filo, Luce; public RawColor4 Colore;
        public float Vetro, Sopra;                  // quanto e' di vetro (0 = tutta nera) e dove comincia in alto
    }

    // Immagine tenuta in memoria, ricreata sulla scheda video quando serve.
    sealed class Immagine
    {
        public byte[] Px; public int W, H; D2D.Bitmap1 b; int gen = -1;
        public Immagine(byte[] px, int w, int h) { Px = px; W = w; H = h; }
        public D2D.Bitmap1 Su(Tela t)
        {
            if (b == null || gen != t.Generazione)
            {
                if (b != null) try { b.Dispose(); } catch { }
                using (var s = DataStream.Create(Px, true, false)) b = new D2D.Bitmap1(t.X, new Size2(W, H), s, W * 4, new D2D.BitmapProperties1(new D2D.PixelFormat(Format.B8G8R8A8_UNorm, D2D.AlphaMode.Premultiplied), 96, 96, D2D.BitmapOptions.None));
                gen = t.Generazione;
            }
            return b;
        }
        // Legge un file immagine, lo ritaglia quadrato e lo riduce con un filtro di qualita'.
        public static Immagine Da(byte[] file, int lato, bool ritaglia)
        {
            using (var f = new WIC.ImagingFactory()) using (var m = new MemoryStream(file)) using (var dec = new WIC.BitmapDecoder(f, m, WIC.DecodeOptions.CacheOnLoad)) using (var fr = dec.GetFrame(0))
            using (var sc = new WIC.BitmapScaler(f)) using (var cl = new WIC.BitmapClipper(f)) using (var cv = new WIC.FormatConverter(f))
            {
                int w = fr.Size.Width, h = fr.Size.Height; double k = ritaglia ? (double)lato / Math.Min(w, h) : (double)lato / Math.Max(w, h); int nw = Math.Max(1, (int)Math.Round(w * k)), nh = Math.Max(1, (int)Math.Round(h * k));
                sc.Initialize(fr, nw, nh, WIC.BitmapInterpolationMode.Fant); int lw = Math.Min(lato, nw), lh = Math.Min(lato, nh);
                cl.Initialize(sc, new RawBox((nw - lw) / 2, (nh - lh) / 2, lw, lh)); cv.Initialize(cl, WIC.PixelFormat.Format32bppPBGRA);
                var px = new byte[lw * lh * 4]; cv.CopyPixels(px, lw * 4); return new Immagine(px, lw, lh);
            }
        }
        // I due colori piu' vivi dell'immagine, schiariti quanto basta per leggersi sul nero.
        public void Tinte(out RawColor4 a, out RawColor4 b2)
        {
            var peso = new double[18]; var sr = new double[18]; var sg = new double[18]; var sb = new double[18]; double lum = 0; int n = 0;
            for (int i = 0; i + 3 < Px.Length; i += 16)
            {
                double B = Px[i], G = Px[i + 1], R = Px[i + 2], mx = Math.Max(R, Math.Max(G, B)), mn = Math.Min(R, Math.Min(G, B)), d = mx - mn; lum += mx; n++; if (mx < 45 || d < 28) continue;
                double hh = mx == R ? ((G - B) / d + 6) % 6 : mx == G ? (B - R) / d + 2 : (R - G) / d + 4; int k = (int)(hh * 3) % 18; double q = d / mx * d; peso[k] += q; sr[k] += R * q; sg[k] += G * q; sb[k] += B * q;
            }
            int m1 = 0; for (int k = 1; k < 18; k++) if (peso[k] > peso[m1]) m1 = k;
            if (n == 0 || peso[m1] / Math.Max(1, n) < 1.2) { a = Tela.C(0xF2EFE8, 1); b2 = Tela.C(0xB9B4AB, 1); return; }
            int m2 = -1; for (int k = 0; k < 18; k++) { int dist = Math.Min(Math.Abs(k - m1), 18 - Math.Abs(k - m1)); if (dist >= 3 && peso[k] > peso[m1] * 0.18 && (m2 < 0 || peso[k] > peso[m2])) m2 = k; }
            a = Vivo(sr[m1] / peso[m1], sg[m1] / peso[m1], sb[m1] / peso[m1]); b2 = m2 < 0 ? Tela.Mix(a, Tela.C(0xFFFFFF, 1), 0.35f) : Vivo(sr[m2] / peso[m2], sg[m2] / peso[m2], sb[m2] / peso[m2]);
        }
        static RawColor4 Vivo(double r, double g, double b)
        {
            double su = 240 / Math.Max(r, Math.Max(g, b)); r *= su; g *= su; b *= su; for (int n = 0; n < 24 && 0.299 * r + 0.587 * g + 0.114 * b < 150; n++) { r += (255 - r) * 0.08; g += (255 - g) * 0.08; b += (255 - b) * 0.08; }
            return new RawColor4((float)(r / 255), (float)(g / 255), (float)(b / 255), 1);
        }
    }

    sealed class Tela : IDisposable
    {
        public readonly int Wpx, Hpx; public readonly float S; public readonly float W, H; public readonly int Generazione; static int contatore;
        public D2D.DeviceContext X; public readonly IntPtr Attesa;
        readonly DW.Factory dw = new DW.Factory(); D3D.Device d3d; D3D.DeviceContext im; SharpDX.DXGI.Device1 dxgi; SwapChain1 catena; SwapChain2 catena2; D3D.Texture2D foglio; D3D.RenderTargetView rtv; D3D.VertexShader vs; D3D.PixelShader ps; D3D.Buffer cb; readonly float[] cost = new float[24]; D3D.SamplerState lente;
        public D3D.ShaderResourceView Dietro; public D3D.Device D3 { get { return d3d; } } public D3D.DeviceContext Im { get { return im; } }
        DC.Device comp; DC.Target bersaglio; DC.Visual visuale; D2D.Factory1 f2; D2D.Device d2; D2D.Bitmap1 fondo; D2D.SolidColorBrush pen; D2D.StrokeStyle tondo; readonly List<D2D.Effects.GaussianBlur> sfocature = new List<D2D.Effects.GaussianBlur>(); int usate; D2D.Image attuale;
        public readonly string FPiccoli, FTesto, FTitoli, FIcone;

        // finestra = Zero: disegna fuori schermo, per le foto di controllo.
        public Tela(IntPtr finestra, int wpx, int hpx, float s)
        {
            Wpx = wpx; Hpx = hpx; S = s; W = wpx / s; H = hpx / s; Generazione = ++contatore;
            d3d = new D3D.Device(DriverType.Hardware, D3D.DeviceCreationFlags.BgraSupport | D3D.DeviceCreationFlags.PreventThreadingOptimizations); im = d3d.ImmediateContext; dxgi = d3d.QueryInterface<SharpDX.DXGI.Device1>();
            Surface sup;
            if (finestra != IntPtr.Zero)
            {
                using (var ad = dxgi.Adapter) using (var fab = ad.GetParent<Factory2>())
                {
                    var de = new SwapChainDescription1 { Width = wpx, Height = hpx, Format = Format.B8G8R8A8_UNorm, BufferCount = 2, SwapEffect = SwapEffect.FlipSequential, AlphaMode = AlphaMode.Premultiplied, Usage = Usage.RenderTargetOutput, SampleDescription = new SampleDescription(1, 0), Scaling = Scaling.Stretch, Flags = SwapChainFlags.FrameLatencyWaitAbleObject };
                    catena = new SwapChain1(fab, dxgi, ref de);
                }
                catena2 = catena.QueryInterface<SwapChain2>(); catena2.MaximumFrameLatency = 1; Attesa = catena2.FrameLatencyWaitableObject;
                comp = new DC.Device(dxgi); bersaglio = DC.Target.FromHwnd(comp, finestra, true); visuale = new DC.Visual(comp); visuale.Content = catena; bersaglio.Root = visuale; comp.Commit();
                foglio = catena.GetBackBuffer<D3D.Texture2D>(0); sup = foglio.QueryInterface<Surface>();
            }
            else
            {
                foglio = new D3D.Texture2D(d3d, new D3D.Texture2DDescription { Width = wpx, Height = hpx, MipLevels = 1, ArraySize = 1, Format = Format.B8G8R8A8_UNorm, SampleDescription = new SampleDescription(1, 0), Usage = D3D.ResourceUsage.Default, BindFlags = D3D.BindFlags.RenderTarget | D3D.BindFlags.ShaderResource });
                sup = foglio.QueryInterface<Surface>();
            }
            rtv = new D3D.RenderTargetView(d3d, foglio);
            using (var c1 = SharpDX.D3DCompiler.ShaderBytecode.Compile(Shader, "VS", "vs_4_0")) vs = new D3D.VertexShader(d3d, c1);
            using (var c2 = SharpDX.D3DCompiler.ShaderBytecode.Compile(Shader, "PS", "ps_4_0")) ps = new D3D.PixelShader(d3d, c2);
            cb = new D3D.Buffer(d3d, cost.Length * 4, D3D.ResourceUsage.Default, D3D.BindFlags.ConstantBuffer, D3D.CpuAccessFlags.None, D3D.ResourceOptionFlags.None, 0);
            lente = new D3D.SamplerState(d3d, new D3D.SamplerStateDescription { Filter = D3D.Filter.MinMagMipLinear, AddressU = D3D.TextureAddressMode.Mirror, AddressV = D3D.TextureAddressMode.Mirror, AddressW = D3D.TextureAddressMode.Clamp, ComparisonFunction = D3D.Comparison.Never, MaximumLod = float.MaxValue, MaximumAnisotropy = 1 });
            f2 = new D2D.Factory1(); d2 = new D2D.Device(f2, dxgi); X = new D2D.DeviceContext(d2, D2D.DeviceContextOptions.None); X.DotsPerInch = new Size2F(96 * s, 96 * s); X.TextAntialiasMode = D2D.TextAntialiasMode.Grayscale;
            fondo = new D2D.Bitmap1(X, sup, new D2D.BitmapProperties1(new D2D.PixelFormat(Format.B8G8R8A8_UNorm, D2D.AlphaMode.Premultiplied), 96 * s, 96 * s, D2D.BitmapOptions.Target | D2D.BitmapOptions.CannotDraw)); sup.Dispose();
            pen = new D2D.SolidColorBrush(X, new RawColor4(1, 1, 1, 1)); tondo = new D2D.StrokeStyle(f2, new D2D.StrokeStyleProperties { StartCap = D2D.CapStyle.Round, EndCap = D2D.CapStyle.Round, LineJoin = D2D.LineJoin.Round });
            FTesto = Famiglia("Segoe UI Variable Text", "Segoe UI"); FPiccoli = Famiglia("Segoe UI Variable Small", FTesto); FTitoli = Famiglia("Segoe UI Variable Display", "Segoe UI"); FIcone = Famiglia("Segoe Fluent Icons", "Segoe MDL2 Assets");
        }
        string Famiglia(string n, string riserva) { using (var c = dw.GetSystemFontCollection(false)) { int i; return c.FindFamilyName(n, out i) ? n : riserva; } }

        const string Shader = @"
cbuffer C : register(b0) { float4 corpo; float4 ang; float4 bolla; float4 luce; float4 vari; float4 vetro; };
Texture2D dietro : register(t0); SamplerState lente : register(s0);
// corpo: centro x, fondo, mezza larghezza, svaso. ang: raggio, esponente, colla, scala. bolla: centro x, raggio, mezza larghezza, esponente (0 = non c'e').
float4 VS(uint id : SV_VertexID) : SV_Position { float2 t = float2((id << 1) & 2, id & 2); return float4(t * float2(2, -2) + float2(-1, 1), 0, 1); }
float lung(float2 q, float n) { return pow(pow(q.x, n) + pow(q.y, n), 1 / n); }
float scheda(float2 p, float x, float b, float R, float n) { float2 q = float2(abs(p.x - x) - b, p.y - corpo.y) + R; return min(max(q.x, q.y), 0) + lung(max(q, 1e-4), n) - R; }
float unisci(float a, float b, float k) { if (k < .02) return min(a, b); float h = max(k - abs(a - b), 0) / k; return min(a, b) - h * h * k * .25; }
float sagoma(float2 p) { float d = scheda(p, corpo.x, corpo.z, ang.x, ang.y); if (bolla.w > 0) d = unisci(d, scheda(p, bolla.x, bolla.z, bolla.y, bolla.w), ang.z); return d; }
// Il vetro. vetro: quanto, dove comincia, larghezza e altezza del foglio. Vicino al bordo e' una lente: mostra, piegato, quello che sta piu' all'interno.
float3 chiaro(float2 p, float l) { return dietro.SampleLevel(lente, p / vetro.zw, l).rgb; }
// Sfocatura morbida: dodici punti in due giri, gia' ridotti dalle copie piccole dell'immagine.
float3 morbido(float2 p, float g) {
  float l = log2(max(g * .6, 1)); float3 c = chiaro(p, l) * 2;
  [unroll] for (int i = 0; i < 12; i++) { float2 q; sincos(i * .5236 + .26, q.x, q.y); c += chiaro(p + q * g * (i % 2 ? 1 : .55), l); }
  return c / 14;
}
float3 cristallo(float2 p, float b, out float2 n, out float giu) {
  float s = ang.w; float2 e = float2(1, 0);
  n = float2(sagoma(p + e.xy) - sagoma(p - e.xy), sagoma(p + e.yx) - sagoma(p - e.yx)); n /= max(length(n), 1e-3);
  float t = saturate(1 + b / (30 * s)), k = 1 - sqrt(saturate(1 - t * t)); float2 v = -n * k * 44 * s;
  float g = lerp(4.6, 1.6, smoothstep(.15, .7, t)) * s; float3 c = float3(morbido(p + v * .95, g).r, morbido(p + v, g).g, morbido(p + v * 1.05, g).b);
  // Dietro il chiaro il vetro si scurisce da solo, quanto basta per leggere le scritte bianche.
  float3 m = chiaro(p, 5); float lu = dot(m, float3(.3, .59, .11)); c *= lerp(.88, .36, smoothstep(.12, .9, lu));
  float y = (p.y - vetro.y) / max(corpo.y - vetro.y, 1); giu = smoothstep(.34, 1, y); giu = lerp(giu, smoothstep(.2, .75, y), .35);
  return c * giu + pow(t, 5) * .10 * giu;
}
float4 PS(float4 pos : SV_Position) : SV_Target {
  float2 p = pos.xy; float b = sagoma(p), ds = sagoma(p - float2(0, vari.z * .42)), f = corpo.w;
  float d = max(f, min(p.y, b)) - length(max(f - float2(p.y, b), 0));
  float a = saturate(.5 - d);
  float t = max(ds + vari.z * .25, 0) / vari.z; float o = vari.x * exp(-t * t * 1.6);
  float g = luce.w * exp(-max(b, 0) / vari.w);
  float filo = vari.y * saturate(1 - abs(d + .5)) * smoothstep(0, 14 * ang.w, p.y);
  float3 col = luce.rgb * g; float al = saturate(o + g * .3);
  float r = (frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453) - .5) / 255;
  col = max(0, col + r * step(.004, g)); al = saturate(al + r * step(.004, al));
  float3 dentro = filo.xxx;
  [branch] if (vetro.x > .002 && a > 0) {
    float2 n; float giu; float3 c = cristallo(p, min(b, -.01), n, giu);
    float orlo = saturate(1 - abs(d + .8) / 1.1) * giu * (.16 + .5 * pow(abs(dot(n, normalize(float2(.55, .83)))), 3)); dentro += (c + orlo) * vetro.x; dentro = saturate(dentro + r);
  }
  col = lerp(col, dentro, a); al = lerp(al, 1, a);
  return float4(col, al);
}";

        // ---- fotogramma ----
        public void Inizia(Corpo c)
        {
            usate = 0;
            float R, n, R2 = 0, n2 = 0; Angolo(c.R, Math.Min(c.W / 2, c.Sotto), out R, out n); if (c.Bw > 1) Angolo(c.Br, Math.Min(c.Bw / 2, c.Sotto), out R2, out n2);
            cost[0] = c.Cx * S; cost[1] = c.Sotto * S; cost[2] = c.W / 2 * S; cost[3] = Math.Max(0, Math.Min(c.Svaso, c.Sotto)) * S; cost[4] = R * S; cost[5] = n; cost[6] = c.Colla * S; cost[7] = S;
            cost[8] = c.Bx * S; cost[9] = R2 * S; cost[10] = c.Bw / 2 * S; cost[11] = n2; cost[12] = c.Colore.R; cost[13] = c.Colore.G; cost[14] = c.Colore.B; cost[15] = c.Luce; cost[16] = c.Ombra; cost[17] = c.Filo; cost[18] = 26 * S; cost[19] = 11 * S; cost[20] = Dietro == null ? 0 : Math.Max(0, Math.Min(1, c.Vetro)); cost[21] = c.Sopra * S; cost[22] = Wpx; cost[23] = Hpx;
            im.UpdateSubresource(cost, cb); im.ClearRenderTargetView(rtv, new RawColor4(0, 0, 0, 0));
            im.OutputMerger.SetBlendState(null, null, -1); im.OutputMerger.SetDepthStencilState(null, 0); im.OutputMerger.SetRenderTargets(null, rtv); im.Rasterizer.State = null; im.Rasterizer.SetViewport(0, 0, Wpx, Hpx, 0, 1);
            im.InputAssembler.InputLayout = null; im.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleList; im.VertexShader.Set(vs); im.GeometryShader.Set(null); im.PixelShader.Set(ps); im.PixelShader.SetConstantBuffer(0, cb); im.PixelShader.SetSampler(0, lente); im.PixelShader.SetShaderResource(0, Dietro);
            if (c.W > 1 && c.Sotto > -60) im.Draw(3, 0); im.PixelShader.SetShaderResource(0, null);
            im.OutputMerger.SetRenderTargets(null, (D3D.RenderTargetView)null); Punta(fondo); X.BeginDraw(); X.Transform = Id;
        }
        // Angolo continuo come quelli di Apple: la curva parte prima e si chiude piu' dolce di un quarto di cerchio.
        static void Angolo(float r, float limite, out float R, out float n) { r = Math.Max(0.5f, Math.Min(r, limite)); R = Math.Max(r, Math.Min(1.53f * r, limite)); n = R <= r * 1.002f ? 2 : (float)(-1 / Math.Log(1 - 0.2929 * r / R, 2)); }
        public void Finisci(int sync) { X.EndDraw(); if (catena != null) catena.Present(sync, PresentFlags.None); Pota(); }
        void Punta(D2D.Image b) { X.Target = b; attuale = b; }

        public static readonly RawMatrix3x2 Id = new RawMatrix3x2(1, 0, 0, 1, 0, 0);
        public D2D.CommandList Registra(Action disegna) { var prima = attuale; var tr = X.Transform; var cl = new D2D.CommandList(X); Punta(cl); X.Transform = Id; disegna(); Punta(prima); X.Transform = tr; cl.Close(); return cl; }
        // Mostra i comandi registrati dentro un ritaglio arrotondato.
        public void Posa(D2D.CommandList cl, RawRectangleF r, float raggio)
        {
            if (r.Right - r.Left < 1 || r.Bottom - r.Top < 1) return;
            using (var g = new D2D.RoundedRectangleGeometry(f2, new D2D.RoundedRectangle { Rect = r, RadiusX = raggio, RadiusY = raggio }))
            {
                var lp = new D2D.LayerParameters1(r, g, D2D.AntialiasMode.PerPrimitive, Id, 1, null, D2D.LayerOptions1.None); X.PushLayer(ref lp, null); X.DrawImage(cl, D2D.InterpolationMode.Linear, D2D.CompositeMode.SourceOver); X.PopLayer();
            }
        }
        // Contenuto che entra o esce: sfocato, piu' piccolo e trasparente quando "presenza" e' bassa, nitido quando vale 1.
        public void Strato(double presenza, double scala, float cx, float cy, Action disegna)
        {
            float p = (float)Aiuto.Tra(presenza, 0, 1); if (p < 0.01f) return; var tr = X.Transform; float k = (float)scala; bool fermo = Math.Abs(k - 1) < 0.001f;
            if (p > 0.985f) { if (!fermo) X.Transform = Per(Scala(k, cx, cy), tr); disegna(); X.Transform = tr; return; }
            using (var cl = Registra(disegna))
            {
                // Un effetto diverso per ogni strato del fotogramma: gli strati possono stare uno dentro l'altro.
                if (usate == sfocature.Count) sfocature.Add(new D2D.Effects.GaussianBlur(X) { BorderMode = D2D.BorderMode.Soft, Optimization = D2D.GaussianBlurOptimization.Balanced }); var sfoca = sfocature[usate++];
                sfoca.SetInput(0, cl, true); sfoca.StandardDeviation = (1 - p) * 6.5f; X.Transform = Per(Scala(k, cx, cy), tr);
                var lp = new D2D.LayerParameters1(new RawRectangleF(-4000, -4000, 4000, 4000), null, D2D.AntialiasMode.Aliased, Id, p, null, D2D.LayerOptions1.None); X.PushLayer(ref lp, null); X.DrawImage(sfoca, D2D.InterpolationMode.Linear, D2D.CompositeMode.SourceOver); X.PopLayer(); X.Transform = tr;
            }
        }
        public static RawMatrix3x2 Scala(float k, float cx, float cy) { return new RawMatrix3x2(k, 0, 0, k, cx - cx * k, cy - cy * k); }
        public static RawMatrix3x2 Sposta(float x, float y) { return new RawMatrix3x2(1, 0, 0, 1, x, y); }
        public static RawMatrix3x2 Gira(double rad, float cx, float cy) { float c = (float)Math.Cos(rad), s = (float)Math.Sin(rad); return new RawMatrix3x2(c, s, -s, c, cx - cx * c + cy * s, cy - cx * s - cy * c); }
        public static RawMatrix3x2 Per(RawMatrix3x2 a, RawMatrix3x2 b) { return new RawMatrix3x2(a.M11 * b.M11 + a.M12 * b.M21, a.M11 * b.M12 + a.M12 * b.M22, a.M21 * b.M11 + a.M22 * b.M21, a.M21 * b.M12 + a.M22 * b.M22, a.M31 * b.M11 + a.M32 * b.M21 + b.M31, a.M31 * b.M12 + a.M32 * b.M22 + b.M32); }
        public void Con(RawMatrix3x2 m, Action disegna) { var tr = X.Transform; X.Transform = Per(m, tr); disegna(); X.Transform = tr; }

        // ---- colori e forme ----
        public static RawColor4 C(int rgb, double a) { return new RawColor4(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, (float)a); }
        public static RawColor4 A(RawColor4 c, double a) { return new RawColor4(c.R, c.G, c.B, c.A * (float)a); }
        public static RawColor4 Mix(RawColor4 a, RawColor4 b, float t) { return new RawColor4(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t); }
        D2D.SolidColorBrush P(RawColor4 c) { pen.Color = c; return pen; }
        public static RawRectangleF Q(float x, float y, float w, float h) { return new RawRectangleF(x, y, x + w, y + h); }
        public void Riempi(float x, float y, float w, float h, float r, RawColor4 c) { if (w <= 0 || h <= 0) return; r = Math.Min(r, Math.Min(w, h) / 2); if (r < 0.3f) X.FillRectangle(Q(x, y, w, h), P(c)); else X.FillRoundedRectangle(new D2D.RoundedRectangle { Rect = Q(x, y, w, h), RadiusX = r, RadiusY = r }, P(c)); }
        // Filo sottile dentro il bordo: stacca dal nero le copertine scure.
        public void Bordo(float x, float y, float w, float h, float r, RawColor4 c) { float k = 0.5f / S; X.DrawRoundedRectangle(new D2D.RoundedRectangle { Rect = Q(x + k, y + k, w - 2 * k, h - 2 * k), RadiusX = r - k, RadiusY = r - k }, P(c), 1 / S); }
        public void Cerchio(float x, float y, float r, RawColor4 c) { if (r > 0) X.FillEllipse(new D2D.Ellipse(new RawVector2(x, y), r, r), P(c)); }
        public void Linea(float x1, float y1, float x2, float y2, float sp, RawColor4 c) { X.DrawLine(new RawVector2(x1, y1), new RawVector2(x2, y2), P(c), sp, tondo); }
        public void Anello(float x, float y, float r, float sp, double parte, RawColor4 c)
        {
            if (parte <= 0.0005) return; if (parte >= 0.9995) { X.DrawEllipse(new D2D.Ellipse(new RawVector2(x, y), r, r), P(c), sp); return; }
            double a = parte * Math.PI * 2; using (var g = new D2D.PathGeometry(f2)) { using (var s = g.Open()) { s.BeginFigure(new RawVector2(x, y - r), D2D.FigureBegin.Hollow); s.AddArc(new D2D.ArcSegment { Point = new RawVector2(x + r * (float)Math.Sin(a), y - r * (float)Math.Cos(a)), Size = new Size2F(r, r), SweepDirection = D2D.SweepDirection.Clockwise, ArcSize = parte > 0.5 ? D2D.ArcSize.Large : D2D.ArcSize.Small }); s.EndFigure(D2D.FigureEnd.Open); s.Close(); } X.DrawGeometry(g, P(c), sp, tondo); }
        }
        // Poligono con gli spigoli arrotondati (triangoli di play, spunte...).
        public void Forma(float[] xy, float tondezza, RawColor4 c, bool chiusa)
        {
            using (var g = new D2D.PathGeometry(f2)) { using (var s = g.Open()) { s.BeginFigure(new RawVector2(xy[0], xy[1]), chiusa ? D2D.FigureBegin.Filled : D2D.FigureBegin.Hollow); for (int i = 2; i < xy.Length; i += 2) s.AddLine(new RawVector2(xy[i], xy[i + 1])); s.EndFigure(chiusa ? D2D.FigureEnd.Closed : D2D.FigureEnd.Open); s.Close(); } if (chiusa) X.FillGeometry(g, P(c)); if (tondezza > 0) X.DrawGeometry(g, P(c), tondezza, tondo); }
        }
        public void Foto(Immagine im2, float x, float y, float lato, float r, double alfa) { Foto(im2, x, y, lato, lato, r, alfa); }
        public void Foto(Immagine im2, float x, float y, float w, float h, float r, double alfa)
        {
            if (im2 == null || w <= 0 || h <= 0 || alfa <= 0.003) return; float k = Math.Max(w / im2.W, h / im2.H);
            using (var br = new D2D.BitmapBrush1(X, im2.Su(this), new D2D.BitmapBrushProperties1 { ExtendModeX = D2D.ExtendMode.Clamp, ExtendModeY = D2D.ExtendMode.Clamp, InterpolationMode = D2D.InterpolationMode.MultiSampleLinear }))
            { br.Transform = new RawMatrix3x2(k, 0, 0, k, x + (w - im2.W * k) / 2, y + (h - im2.H * k) / 2); br.Opacity = (float)alfa; X.FillRoundedRectangle(new D2D.RoundedRectangle { Rect = Q(x, y, w, h), RadiusX = r, RadiusY = r }, br); }
        }
        // Sfumatura orizzontale tra due colori in un rettangolo arrotondato.
        public void Sfuma(float x, float y, float w, float h, float r, RawColor4 a, RawColor4 b)
        {
            if (w <= 0 || h <= 0) return; using (var st = new D2D.GradientStopCollection(X, new[] { new D2D.GradientStop { Color = a, Position = 0 }, new D2D.GradientStop { Color = b, Position = 1 } })) using (var br = new D2D.LinearGradientBrush(X, new D2D.LinearGradientBrushProperties { StartPoint = new RawVector2(x, 0), EndPoint = new RawVector2(x + w, 0) }, st)) X.FillRoundedRectangle(new D2D.RoundedRectangle { Rect = Q(x, y, w, h), RadiusX = Math.Min(r, Math.Min(w, h) / 2), RadiusY = Math.Min(r, Math.Min(w, h) / 2) }, br);
        }

        // ---- testi ----
        sealed class Voce { public DW.TextLayout L; public int Uso; public float Base; }
        readonly Dictionary<string, Voce> testi = new Dictionary<string, Voce>(); int giro; DW.Typography cifreFisse;
        Voce Impagina(string s, float w, float h, float corpo, Peso peso, int all, bool cifre, int righe, bool icona)
        {
            string k = s + "\u0001" + w.ToString("0.0") + "|" + h.ToString("0.0") + "|" + corpo.ToString("0.0") + "|" + (int)peso + "|" + all + "|" + cifre + "|" + righe + "|" + icona; Voce v; if (testi.TryGetValue(k, out v)) { v.Uso = giro; return v; }
            using (var f = new DW.TextFormat(dw, icona ? FIcone : corpo * Scena.SCALA > 19 ? FTitoli : corpo * Scena.SCALA > 12.6f ? FTesto : FPiccoli, null, (DW.FontWeight)(int)peso, DW.FontStyle.Normal, DW.FontStretch.Normal, corpo, "it-it"))
            {
                f.TextAlignment = all < 0 ? DW.TextAlignment.Leading : all > 0 ? DW.TextAlignment.Trailing : DW.TextAlignment.Center; f.ParagraphAlignment = righe > 1 ? DW.ParagraphAlignment.Near : DW.ParagraphAlignment.Center; f.WordWrapping = righe > 1 ? DW.WordWrapping.Wrap : DW.WordWrapping.NoWrap;
                var l = new DW.TextLayout(dw, s, f, Math.Max(1, w), Math.Max(1, h));
                if (!icona) using (var el = new DW.EllipsisTrimming(dw, f)) l.SetTrimming(new DW.Trimming { Granularity = DW.TrimmingGranularity.Character }, el);
                var tutto = new DW.TextRange(0, s.Length); if (cifre) { if (cifreFisse == null) { cifreFisse = new DW.Typography(dw); cifreFisse.AddFontFeature(new DW.FontFeature(DW.FontFeatureTag.TabularFigures, 1)); } l.SetTypography(cifreFisse, tutto); }
                if (!icona && corpo * Scena.SCALA > 12.6f) using (var l1 = l.QueryInterface<DW.TextLayout1>()) l1.SetCharacterSpacing(0, corpo * -0.012f, 0, tutto);
                v = new Voce { L = l, Uso = giro }; if (!icona) { var m = l.GetLineMetrics(); v.Base = l.Metrics.Top + (m.Length > 0 ? m[0].Baseline : 0); } testi[k] = v; return v;
            }
        }
        void Pota() { giro++; if (testi.Count < 260) return; var via = new List<string>(); foreach (var t in testi) if (t.Value.Uso < giro - 400) via.Add(t.Key); foreach (var k in via) { testi[k].L.Dispose(); testi.Remove(k); } }
        const D2D.DrawTextOptions Opz = D2D.DrawTextOptions.NoSnap | D2D.DrawTextOptions.EnableColorFont;
        // all: -1 a sinistra, 0 al centro, 1 a destra. Con una riga il testo e' centrato in altezza e si accorcia con i puntini.
        // La riga su cui poggiano le lettere cade su un pixel intero: cosi' anche i testi piccoli, da fermi, sono nitidi.
        public void Testo(string s, float x, float y, float w, float h, float corpo, Peso peso, RawColor4 c, int all, bool cifre, int righe) { if (string.IsNullOrEmpty(s) || c.A <= 0.003f) return; var v = Impagina(s, w, h, corpo, peso, all, cifre, righe, false); X.DrawTextLayout(new RawVector2(x, (float)Math.Round((y + v.Base) * S) / S - v.Base), v.L, P(c), Opz); }
        public void Testo(string s, float x, float y, float w, float h, float corpo, Peso peso, RawColor4 c, int all) { Testo(s, x, y, w, h, corpo, peso, c, all, false, 1); }
        public float Larghezza(string s, float corpo, Peso peso, bool cifre) { return string.IsNullOrEmpty(s) ? 0 : Impagina(s, 4000, 60, corpo, peso, -1, cifre, 1, false).L.Metrics.WidthIncludingTrailingWhitespace; }
        public int Righe(string s, float w, float corpo, Peso peso) { return string.IsNullOrEmpty(s) ? 0 : Impagina(s, w, 400, corpo, peso, -1, false, 9, false).L.Metrics.LineCount; }
        public void Icona(int codice, float cx, float cy, float corpo, RawColor4 c) { X.DrawTextLayout(new RawVector2(cx - corpo, cy - corpo), Impagina(char.ConvertFromUtf32(codice), corpo * 2, corpo * 2, corpo, Peso.Normale, 0, false, 1, true).L, P(c), D2D.DrawTextOptions.NoSnap); }
        // Titolo che scorre se non ci sta, con i bordi sfumati. Restituisce true se sta scorrendo.
        public bool Scorre(string s, float x, float y, float w, float h, float corpo, Peso peso, RawColor4 c, double tempo)
        {
            float tot = Larghezza(s, corpo, peso, false); if (tot <= w + 1) { Testo(s, x, y, w + 2, h, corpo, peso, c, -1); return false; }
            float passo = tot + 44; double giroS = 2.4 + passo / 30, t = tempo % giroS; float dx = t < 2.4 ? 0 : (float)((t - 2.4) * 30); float s0 = dx < 1 ? 0 : 12 / w;
            using (var st = new D2D.GradientStopCollection(X, new[] { new D2D.GradientStop { Color = C(0, dx < 1 ? 1 : 0), Position = 0 }, new D2D.GradientStop { Color = C(0, 1), Position = Math.Max(0.001f, s0) }, new D2D.GradientStop { Color = C(0, 1), Position = 1 - 16 / w }, new D2D.GradientStop { Color = C(0, 0), Position = 1 } }))
            using (var br = new D2D.LinearGradientBrush(X, new D2D.LinearGradientBrushProperties { StartPoint = new RawVector2(x, 0), EndPoint = new RawVector2(x + w, 0) }, st))
            { var lp = new D2D.LayerParameters1(Q(x, y - 4, w, h + 8), null, D2D.AntialiasMode.Aliased, Id, 1, br, D2D.LayerOptions1.None); X.PushLayer(ref lp, null); Testo(s, x - dx, y, tot + 8, h, corpo, peso, c, -1); Testo(s, x - dx + passo, y, tot + 8, h, corpo, peso, c, -1); X.PopLayer(); }
            return true;
        }

        // ---- foto di controllo ----
        // Sfondo finto dietro il vetro, grande quanto il foglio.
        public void Sfondo(byte[] px)
        {
            var t = new D3D.Texture2D(d3d, new D3D.Texture2DDescription { Width = Wpx, Height = Hpx, MipLevels = 0, ArraySize = 1, Format = Format.B8G8R8A8_UNorm, SampleDescription = new SampleDescription(1, 0), Usage = D3D.ResourceUsage.Default, BindFlags = D3D.BindFlags.RenderTarget | D3D.BindFlags.ShaderResource, OptionFlags = D3D.ResourceOptionFlags.GenerateMipMaps });
            using (var s = DataStream.Create(px, true, false)) im.UpdateSubresource(new DataBox(s.DataPointer, Wpx * 4, 0), t, 0); Dietro = new D3D.ShaderResourceView(d3d, t); im.GenerateMips(Dietro);
        }
        public byte[] Pixel()
        {
            var d = foglio.Description; d.Usage = D3D.ResourceUsage.Staging; d.BindFlags = D3D.BindFlags.None; d.CpuAccessFlags = D3D.CpuAccessFlags.Read; d.OptionFlags = D3D.ResourceOptionFlags.None;
            using (var st = new D3D.Texture2D(d3d, d)) { im.CopyResource(foglio, st); var b = im.MapSubresource(st, 0, D3D.MapMode.Read, D3D.MapFlags.None); var r = new byte[Wpx * Hpx * 4]; for (int y = 0; y < Hpx; y++) System.Runtime.InteropServices.Marshal.Copy(b.DataPointer + y * b.RowPitch, r, y * Wpx * 4, Wpx * 4); im.UnmapSubresource(st, 0); return r; }
        }
        public void Dispose()
        {
            foreach (var t in testi.Values) t.L.Dispose(); testi.Clear(); if (cifreFisse != null) cifreFisse.Dispose();
            foreach (var s in sfocature) try { s.Dispose(); } catch { }
            foreach (var o in new IDisposable[] { pen, tondo, fondo, X, d2, f2, lente, cb, vs, ps, rtv, foglio, visuale, bersaglio, comp, catena2, catena, dxgi, im, d3d, dw }) if (o != null) try { o.Dispose(); } catch { }
            if (Attesa != IntPtr.Zero) N.CloseHandle(Attesa);
        }
    }
}
