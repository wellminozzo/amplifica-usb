using NAudio.CoreAudioApi;


record Endpoint(string Id, string Name)
{
    public override string ToString() => Name;
    static public (Endpoint[] list, string? current) Get()
    {
        using var devices = new MMDeviceEnumerator();
        var items = new List<Endpoint>();
        foreach (var d in devices.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            using (d) items.Add(new(d.ID, d.FriendlyName));
        }
        string? current = null;
        if (devices.HasDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
        {
            using var d = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); current = d.ID;
        }
        return (items.ToArray(), current);
    }
}
static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            if (args.Contains("--listar")) { foreach (var d in Endpoint.Get().list) Console.WriteLine($"{d.Name}  {d.Id}"); return 0; }
            if (args.Contains("--test"))
            {
                var (list, current) = Endpoint.Get();
                foreach (var e in list) Console.WriteLine(e);
                foreach (int channels in new[] { 1, 2, 6, 8 })
                {
                    var b = new Boost { Target = 8 }; float[] a = Enumerable.Repeat(.1f, 16000 * channels).ToArray();
                    b.Process(a, channels); if (Math.Abs(a[^1] - .8f) > .001f) throw new Exception("Ganho incorreto");
                    Array.Fill(a, 1f); b.Process(a, channels); if (a.Max() > .971f) throw new Exception("Pico incorreto");
                }
                using (var window = new MainForm()) { window.CreateControl(); }
                var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".wav");
                try
                {
                    using (var wav = new NAudio.Wave.WaveFileWriter(path, new NAudio.Wave.WaveFormat(44100, 16, 2))) wav.Write(new byte[88200], 0, 88200);
                    foreach (var e in list)
                    {
                        using var player = new LocalPlayer(e.Id);
                        player.Start(path);
                        for (int i = 0; i < 100 && !player.Done; i++) { Application.DoEvents(); Thread.Sleep(30); }
                        if (player.Error != null) throw player.Error;
                        if (!player.Done) throw new Exception("Tempo excedido");
                        Console.WriteLine("OK " + e);
                    }
                }
                finally { File.Delete(path); }
                return 0;
            }
            using var mutex = new Mutex(true, "AmplificaUSB-local", out bool first);
            if (!first) { MessageBox.Show("Feche a outra janela do Amplifica antes de abrir esta versão."); return 0; }
            Application.Run(new MainForm()); return 0;
        }
        catch (Exception ex) { if (args.Length > 0) Console.WriteLine(ex); else MessageBox.Show(ex.Message, "Amplifica"); return 1; }
    }
}


