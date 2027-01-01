using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Runtime.InteropServices;
[ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class Policy { }
[ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicy
{
    void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J();
    void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, Role role);
}
class Tap(MMDevice device) : WasapiCapture(device, false, 30)
{
    protected override AudioClientStreamFlags GetAudioClientStreamFlags() => base.GetAudioClientStreamFlags() | AudioClientStreamFlags.Loopback;
}
class Boost
{
    public volatile float Target = 1;
    float gain = 1, limit = 1;
    public volatile float Peak;
    public void Process(Span<float> data, int channels)
    {
        float peak = 0;
        for (int i = 0; i < data.Length; i += channels)
        {
            gain += (Target - gain) * .002f;
            float p = 0; for (int c = 0; c < channels; c++) p = Math.Max(p, Math.Abs(data[i + c]) * gain);
            limit = Math.Min(limit + (1 - limit) * .00015f, .97f / Math.Max(.97f, p));
            for (int c = 0; c < channels; c++) data[i + c] *= gain * limit;
            peak = Math.Max(peak, p * limit);
        }
        Peak = peak;
    }
}

class Bridge : IDisposable
{
    readonly IPolicy policy = (IPolicy)new Policy();
    readonly MMDeviceEnumerator devices = new();
    readonly Dictionary<Role, string> original = new();
    readonly MMDevice source, destination;
    Tap? tap;
    WasapiOut? output;
    public readonly Boost Dsp = new();
    public volatile string? Error;
    bool closed;
    public Bridge(string from, string to)
    {
        if (from == to) throw new Exception("Escolha duas saídas diferentes.");
        source = devices.GetDevice(from);
        destination = devices.GetDevice(to);
    }
    string Current(Role role) { using var d = devices.GetDefaultAudioEndpoint(DataFlow.Render, role); return d.ID; }
    public void Start(bool route)
    {
        tap = new Tap(source);
        var f = tap.WaveFormat;
        if (f.BitsPerSample != 32 || f.Encoding != WaveFormatEncoding.IeeeFloat)
            throw new Exception("A ponte precisa permitir captura WASAPI em ponto flutuante.");
        var buffer = new BufferedWaveProvider(f) { BufferDuration = TimeSpan.FromMilliseconds(250), DiscardOnBufferOverflow = true };
        output = new WasapiOut(destination, AudioClientShareMode.Shared, true, 50);
        output.Init(buffer);
        tap.DataAvailable += (_, a) =>
        {
            Dsp.Process(MemoryMarshal.Cast<byte, float>(a.Buffer.AsSpan(0, a.BytesRecorded)), f.Channels);
            if (buffer.BufferedDuration.TotalMilliseconds > 120) buffer.ClearBuffer();
            buffer.AddSamples(a.Buffer, 0, a.BytesRecorded);
        };
        tap.RecordingStopped += (_, a) => Error = a.Exception?.Message ?? "Captura interrompida.";
        output.PlaybackStopped += (_, a) => Error = a.Exception?.Message ?? "Reprodução interrompida.";
        tap.StartRecording(); output.Play();
        if (!route) return;
        foreach (var role in new[] { Role.Console, Role.Multimedia }) original.Add(role, Current(role));
        foreach (var role in original.Keys) policy.SetDefaultEndpoint(source.ID, role);
    }
    public void Check()
    {
        if (Error != null) throw new Exception(Error);
        if (source.State != DeviceState.Active || destination.State != DeviceState.Active || original.Keys.Any(r => Current(r) != source.ID)) throw new Exception("A saída de áudio mudou.");
    }
    public void Dispose()
    {
        if (closed) return;
        closed = true;
        bool failed = false;
        foreach (var (role, id) in original)
        {
            try { if (source.State != DeviceState.Active || Current(role) == source.ID) policy.SetDefaultEndpoint(id, role); } catch { failed = true; }
        }
        try { tap?.Dispose(); } finally { output?.Dispose(); source.Dispose(); destination.Dispose(); devices.Dispose(); }
        if (failed) throw new Exception("Confira a saída padrão nas configurações de som do Windows.");
    }
}

class GainStream(ISampleProvider samples, Boost dsp) : ISampleProvider
{
    public WaveFormat WaveFormat => samples.WaveFormat;
    public int Read(float[] buffer, int offset, int count)
    {
        int n = samples.Read(buffer, offset, count);
        dsp.Process(buffer.AsSpan(offset, n), WaveFormat.Channels);
        return n;
    }
}
class LocalPlayer : IDisposable
{
    readonly MMDeviceEnumerator devices = new();
    readonly MMDevice destination;
    readonly WasapiOut player;
    MediaFoundationReader? file;
    public readonly Boost Dsp = new();
    public volatile bool Done;
    public volatile Exception? Error;
    public LocalPlayer(string id)
    {
        destination = devices.GetDevice(id);
        player = new WasapiOut(destination, AudioClientShareMode.Shared, true, 80);
    }
    public void Start(string path)
    {
        file = new MediaFoundationReader(path);
        player.Init(new GainStream(file.ToSampleProvider(), Dsp).ToWaveProvider());
        player.PlaybackStopped += (_, a) => { Error = a.Exception; Done = true; };
        player.Play();
    }
    public void Dispose() { player.Dispose(); file?.Dispose(); destination.Dispose(); devices.Dispose(); }
}

