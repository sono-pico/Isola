// Isola - volume, cuffie e casse che si collegano, onde che seguono la musica vera.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Isola
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class ElencoAudio { }
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flusso, int stati, out IMMDeviceCollection c);
        [PreserveSig] int GetDefaultAudioEndpoint(int flusso, int ruolo, out IMMDevice d);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient c);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient c);
    }
    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid i, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [PreserveSig] int OpenPropertyStore(int accesso, out IPropertyStore s);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int s);
    }
    [StructLayout(LayoutKind.Sequential)] struct ChiaveP { public Guid g; public int n; }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct ValoreP { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr p; [FieldOffset(8)] public uint u; }
    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out ChiaveP k); [PreserveSig] int GetValue(ref ChiaveP k, out ValoreP v); }
    [Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMNotificationClient
    {
        [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, int stato);
        [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDefaultDeviceChanged(int flusso, int ruolo, [MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, ChiaveP k);
    }
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IAudioEndpointVolumeCallback c); [PreserveSig] int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback c); [PreserveSig] int GetChannelCount(out int n);
        [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid g); [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid g); [PreserveSig] int GetMasterVolumeLevel(out float db); [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
        [PreserveSig] int SetChannelVolumeLevel(uint c, float db, ref Guid g); [PreserveSig] int SetChannelVolumeLevelScalar(uint c, float v, ref Guid g); [PreserveSig] int GetChannelVolumeLevel(uint c, out float db); [PreserveSig] int GetChannelVolumeLevelScalar(uint c, out float v);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    [Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolumeCallback { [PreserveSig] int OnNotify(IntPtr dati); }
    [Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient
    {
        [PreserveSig] int Initialize(int modo, int flag, long buffer, long periodo, IntPtr formato, IntPtr sessione); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n);
        [PreserveSig] int IsFormatSupported(int modo, IntPtr f, out IntPtr vicino); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h);
        [PreserveSig] int GetService(ref Guid i, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    }
    [Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioCaptureClient { [PreserveSig] int GetBuffer(out IntPtr d, out uint n, out uint flag, out ulong pos, out ulong qpc); [PreserveSig] int ReleaseBuffer(uint n); [PreserveSig] int GetNextPacketSize(out uint n); }

    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IMMDevice d); }
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2 { [PreserveSig] int GetAudioSessionControl(IntPtr g, int f, out IntPtr c); [PreserveSig] int GetSimpleAudioVolume(IntPtr g, int f, out IntPtr v); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e); }
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, out IAudioSessionControl c); }
    [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl { [PreserveSig] int GetState(out int s); }

    // Volume dell'uscita predefinita e avvisi sui dispositivi. Le chiamate di Windows arrivano da altri thread.
    sealed class Audio : IMMNotificationClient, IAudioEndpointVolumeCallback
    {
        public Action<float, bool> Cambiato;                       // volume 0..1, muto
        public Action<float, bool> Uscita;                         // Windows e' passato a un'altra uscita: volume e muto di quella nuova
        public Action<string, bool, bool, int> Dispositivo;        // nome, collegato, e' una cuffia, tipo
        IMMDeviceEnumerator elenco; IAudioEndpointVolume vol; readonly object chiave = new object(); readonly Dictionary<string, DateTime> visti = new Dictionary<string, DateTime>(); static Guid mio = new Guid("7b7c2f0e-55d1-4d2b-9d0e-1501a1501a15");
        public float Volume = 0; public bool Muto; DateTime nato = DateTime.UtcNow;

        public void Avvia() { elenco = (IMMDeviceEnumerator)new ElencoAudio(); elenco.RegisterEndpointNotificationCallback(this); Aggancia(); }
        public void Ferma() { try { lock (chiave) { if (vol != null) vol.UnregisterControlChangeNotify(this); vol = null; } if (elenco != null) elenco.UnregisterEndpointNotificationCallback(this); } catch { } }
        bool Aggancia()
        {
            lock (chiave)
            {
                try
                {
                    if (vol != null) { vol.UnregisterControlChangeNotify(this); vol = null; } IMMDevice d; if (elenco.GetDefaultAudioEndpoint(0, 1, out d) != 0) return false; object o; Guid g = typeof(IAudioEndpointVolume).GUID;
                    if (d.Activate(ref g, 23, IntPtr.Zero, out o) != 0) return false; vol = (IAudioEndpointVolume)o; vol.RegisterControlChangeNotify(this); vol.GetMasterVolumeLevelScalar(out Volume); vol.GetMute(out Muto); return true;
                }
                catch (Exception e) { Dati.Errore("volume", e); return false; }
            }
        }
        public void Regola(float passo) { lock (chiave) { if (vol == null) return; float v; if (vol.GetMasterVolumeLevelScalar(out v) != 0) return; v = (float)Aiuto.Tra(Math.Round((v + passo) * 50) / 50, 0, 1); if (passo > 0 && Muto) vol.SetMute(false, ref mio); vol.SetMasterVolumeLevelScalar(v, ref mio); } }
        public void Imposta(float v) { lock (chiave) { if (vol != null) vol.SetMasterVolumeLevelScalar((float)Aiuto.Tra(v, 0, 1), ref mio); } }
        public void InvertiMuto() { lock (chiave) { if (vol != null) vol.SetMute(!Muto, ref mio); } }

        int IAudioEndpointVolumeCallback.OnNotify(IntPtr d)
        {
            try { bool m = Marshal.ReadInt32(d, 16) != 0; float v = (float)Marshal.PtrToStructure(new IntPtr(d.ToInt64() + 20), typeof(float)); Volume = v; Muto = m; if (Cambiato != null) Cambiato(v, m); } catch { } return 0;
        }
        static ChiaveP nomeK = new ChiaveP { g = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), n = 14 }, soloK = new ChiaveP { g = new Guid("b3f8fa53-0004-438e-9003-51a46e139bfc"), n = 6 }, formaK = new ChiaveP { g = new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"), n = 0 };
        void Avvisa(string id, bool su)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if ((DateTime.UtcNow - nato).TotalSeconds < 6) return; IMMDevice d; if (elenco.GetDevice(id, out d) != 0) return; IPropertyStore s; if (d.OpenPropertyStore(0, out s) != 0) return; ValoreP v; int forma = -1; if (s.GetValue(ref formaK, out v) == 0 && v.vt == 19) forma = (int)v.u;
                    if (forma == 8 || forma == 9 || forma == 4) return;   // uscite digitali, monitor e microfoni: non interessano
                    string n = ""; if (s.GetValue(ref soloK, out v) == 0 && v.vt == 31) n = Marshal.PtrToStringUni(v.p); if (string.IsNullOrEmpty(n) && s.GetValue(ref nomeK, out v) == 0 && v.vt == 31) n = Marshal.PtrToStringUni(v.p);
                    n = (n ?? "").Replace(" Hands-Free", "").Replace(" Stereo", "").Trim(); int q = n.LastIndexOf("(", StringComparison.Ordinal); if (q > 3 && n.EndsWith(")") && n.Length - q <= 6) n = n.Substring(0, q).Trim(); if (n == "") return;
                    lock (visti) { DateTime u; string k = n + su; if (visti.TryGetValue(k, out u) && (DateTime.UtcNow - u).TotalSeconds < 5) return; visti[k] = DateTime.UtcNow; }
                    if (Dispositivo != null) Dispositivo(n, su, forma == 3 || forma == 5, forma);
                }
                catch (Exception e) { Dati.Errore("dispositivo audio", e); }
            });
        }
        int IMMNotificationClient.OnDeviceStateChanged(string id, int stato) { Microfoni.Cambiati = true; if (stato == 1) Avvisa(id, true); else if (stato == 8 || stato == 4) Avvisa(id, false); return 0; }
        int IMMNotificationClient.OnDeviceAdded(string id) { return 0; }
        int IMMNotificationClient.OnDeviceRemoved(string id) { return 0; }
        int IMMNotificationClient.OnDefaultDeviceChanged(int flusso, int ruolo, string id) { if (flusso == 0 && ruolo == 1) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(150); if (Aggancia() && Uscita != null) Uscita(Volume, Muto); Onde.Cambia = true; }); return 0; }
        int IMMNotificationClient.OnPropertyValueChanged(string id, ChiaveP k) { return 0; }
    }

    // Microfono in uso: si chiede al sistema audio se un programma sta registrando. L'isola non apre mai il microfono.
    // Gli orari nel registro di Windows (ConsentStore) non servono piu': da ottobre 2026 non vengono aggiornati.
    static class Microfoni
    {
        public static volatile bool Cambiati = true; static readonly List<IAudioSessionManager2> gestori = new List<IAudioSessionManager2>();
        static void Cerca()
        {
            Cambiati = false; gestori.Clear(); IMMDeviceCollection c; int n; if (((IMMDeviceEnumerator)new ElencoAudio()).EnumAudioEndpoints(1, 1, out c) != 0 || c.GetCount(out n) != 0) return;
            for (int i = 0; i < n; i++) { IMMDevice d; object o; Guid g = typeof(IAudioSessionManager2).GUID; if (c.Item(i, out d) == 0 && d.Activate(ref g, 23, IntPtr.Zero, out o) == 0) gestori.Add((IAudioSessionManager2)o); }
        }
        public static bool InUso()
        {
            if (Cambiati) Cerca(); bool si = false;
            foreach (var g in gestori)
            {
                IAudioSessionEnumerator e; int n; if (g.GetSessionEnumerator(out e) != 0) { Cambiati = true; continue; } e.GetCount(out n);
                for (int i = 0; i < n && !si; i++) { IAudioSessionControl s; int st; if (e.GetSession(i, out s) != 0) continue; if (s.GetState(out st) == 0 && st == 1) si = true; Marshal.ReleaseComObject(s); }
                Marshal.ReleaseComObject(e);
            }
            return si;
        }
    }

    // Ascolta l'uscita audio (non il microfono) e la divide in sei fasce, dai bassi agli acuti.
    static class Onde
    {
        public static readonly float[] Fasce = new float[6]; public static volatile bool Attive, Cambia; static Thread t; static readonly AutoResetEvent sveglia = new AutoResetEvent(false);
        public static void Accendi(bool si) { if (Attive == si) return; Attive = si; if (si) { if (t == null) { t = new Thread(Giro); t.IsBackground = true; t.Priority = ThreadPriority.AboveNormal; t.Start(); } sveglia.Set(); } }
        static void Giro()
        {
            while (true)
            {
                if (!Attive) { Array.Clear(Fasce, 0, 6); sveglia.WaitOne(); continue; }
                try { Ascolta(); } catch (Exception e) { Dati.Errore("onde", e); }
                if (Attive) Thread.Sleep(700);
            }
        }
        const int NF = 1024;
        static void Ascolta()
        {
            Cambia = false; var el = (IMMDeviceEnumerator)new ElencoAudio(); IMMDevice d; if (el.GetDefaultAudioEndpoint(0, 1, out d) != 0) return; object o; Guid g = typeof(IAudioClient).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) != 0) return; var ac = (IAudioClient)o; IntPtr f; ac.GetMixFormat(out f);
            int tag = (ushort)Marshal.ReadInt16(f, 0), can = Marshal.ReadInt16(f, 2), hz = Marshal.ReadInt32(f, 4), blocco = Marshal.ReadInt16(f, 12), bit = Marshal.ReadInt16(f, 14); bool virgola = tag == 3 || (tag == 0xFFFE && Marshal.ReadInt32(f, 24) == 3);
            int r = ac.Initialize(0, 0x00020000, 2000000, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); if (r != 0 || !virgola || bit != 32) return; g = typeof(IAudioCaptureClient).GUID; if (ac.GetService(ref g, out o) != 0) return; var cc = (IAudioCaptureClient)o; ac.Start();
            var anello = new float[NF]; int w = 0; var re = new double[NF]; var im = new double[NF]; var fin = new double[NF]; for (int i = 0; i < NF; i++) fin[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (NF - 1)); double[] lim = { 50, 130, 320, 800, 2000, 5000, 13000 }; var massimi = new double[6]; for (int i = 0; i < 6; i++) massimi[i] = 0.02; float[] buf = null; int vuoti = 0;
            try
            {
                while (Attive && !Cambia)
                {
                    Thread.Sleep(14); uint n; bool nuovi = false; if (cc.GetNextPacketSize(out n) != 0) return;
                    while (n > 0) { IntPtr p; uint q, fl; ulong a, b; if (cc.GetBuffer(out p, out q, out fl, out a, out b) != 0) return; int tot = (int)q * can; if (buf == null || buf.Length < tot) buf = new float[tot]; if ((fl & 2) != 0) Array.Clear(buf, 0, tot); else Marshal.Copy(p, buf, 0, tot); for (int i = 0; i < q; i++) { anello[w] = can > 1 ? (buf[i * can] + buf[i * can + 1]) * 0.5f : buf[i * can]; w = (w + 1) % NF; } cc.ReleaseBuffer(q); nuovi = true; if (cc.GetNextPacketSize(out n) != 0) return; }
                    if (!nuovi) { if (++vuoti > 8) for (int i = 0; i < 6; i++) Fasce[i] *= 0.8f; continue; } vuoti = 0;
                    for (int i = 0; i < NF; i++) { re[i] = anello[(w + i) % NF] * fin[i]; im[i] = 0; } Fft(re, im);
                    for (int k = 0; k < 6; k++) { int a = Math.Max(1, (int)(lim[k] * NF / hz)), b = Math.Max(a + 1, (int)(lim[k + 1] * NF / hz)); double m = 0; for (int i = a; i < b && i < NF / 2; i++) { double q = re[i] * re[i] + im[i] * im[i]; if (q > m) m = q; } m = Math.Sqrt(m) * (0.7 + k * 0.35); massimi[k] = Math.Max(0.8, Math.Max(massimi[k] * 0.9965, m)); double v = Math.Pow(m / massimi[k], 0.75); Fasce[k] = (float)Aiuto.Tra(v, 0, 1); }
                }
            }
            finally { try { ac.Stop(); } catch { } Marshal.ReleaseComObject(cc); Marshal.ReleaseComObject(ac); }
        }
        static void Fft(double[] re, double[] im)
        {
            int n = re.Length; for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double t0 = re[i]; re[i] = re[j]; re[j] = t0; } }
            for (int len = 2; len <= n; len <<= 1) { double a = -2 * Math.PI / len, wr = Math.Cos(a), wi = Math.Sin(a); for (int i = 0; i < n; i += len) { double cr = 1, ci = 0; for (int k = 0; k < len / 2; k++) { int p = i + k, q = p + len / 2; double tr = re[q] * cr - im[q] * ci, ti = re[q] * ci + im[q] * cr; re[q] = re[p] - tr; im[q] = im[p] - ti; re[p] += tr; im[p] += ti; double nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr; } } }
        }
    }
}
