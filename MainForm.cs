class MainForm : Form
{
    static ComboBox ListBox() => new() { DropDownStyle = ComboBoxStyle.DropDownList, DropDownWidth = 560 };
    readonly ComboBox mode = ListBox(), target = ListBox(), source = ListBox();
    readonly Label value = new(), status = new(), hint = new(), from = new();
    readonly Button toggle = new(), refresh = new(), browse = new();
    readonly TrackBar slider = new() { Minimum = 0, Maximum = 18, TickFrequency = 3 };
    readonly ProgressBar meter = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 150 };
    Bridge? bridge;
    LocalPlayer? player;
    Boost? Dsp => bridge?.Dsp ?? player?.Dsp;
    string? path;
    bool SystemMode => mode.SelectedIndex == 0;
    readonly string arquivo;
    Ajustes ajustes;
    bool carregando, avisou;
    public MainForm(string? caminho = null)
    {
        arquivo = caminho ?? Ajustes.Caminho;
        ajustes = Ajustes.Ler(arquivo);
        Text = "Amplifica  2.1"; Font = new Font("Segoe UI", 10);
        ClientSize = new(500, 500); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 29, 39); ForeColor = Color.White;
        void Add(Control c, int y, int h, int x = 22, int w = 456) { c.SetBounds(x, y, w, h); Controls.Add(c); }
        Add(new Label { Text = "O que amplificar?" }, 16, 23);
        mode.Items.AddRange(["Som do Windows • duas saídas", "Arquivo local • uma saída"]);
        Add(mode, 41, 30, 22, 337); refresh.Text = "Atualizar"; Add(refresh, 39, 32, 368, 110);
        Add(new Label { Text = "Ouvir em" }, 82, 23); Add(target, 106, 30);
        Add(from, 145, 23); Add(source, 169, 30); Add(browse, 168, 34);
        browse.AutoEllipsis = true;
        value.Font = new Font("Segoe UI", 20, FontStyle.Bold); value.ForeColor = Color.Turquoise; Add(value, 210, 44);
        Add(slider, 258, 45); Add(meter, 304, 7); Add(status, 323, 31);
        toggle.BackColor = Color.Turquoise; toggle.ForeColor = BackColor; toggle.FlatStyle = FlatStyle.Flat; Add(toggle, 360, 44, 22, 304);
        var reset = new Button { Text = "Zerar" }; Add(reset, 360, 44, 338, 140);
        foreach (var b in new[] { refresh, browse, reset }) b.FlatStyle = FlatStyle.Flat;
        hint.ForeColor = Color.LightGray; Add(hint, 418, 79);
        slider.ValueChanged += (_, _) => { UpdateGain(); Salvar(); }; reset.Click += (_, _) => slider.Value = 0;
        refresh.Click += (_, _) => Reload();
        target.SelectedIndexChanged += (_, _) =>
        {
            if (carregando) return;
            carregando = true;
            slider.Value = 0;
            Sources();
            carregando = false;
            Salvar();
        };
        source.SelectedIndexChanged += (_, _) => Salvar();
        mode.SelectedIndexChanged += (_, _) => { Idle(); Salvar(); };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Áudio|*.wav;*.mp3;*.wma;*.m4a;*.flac;*.aac|Todos|*.*" };
            if (dialog.ShowDialog() == DialogResult.OK) { path = dialog.FileName; browse.Text = Path.GetFileName(path); }
        };
        toggle.Click += (_, _) =>
        {
            if (Dsp != null) { Stop(); return; }
            try
            {
                if (target.SelectedItem is not Endpoint to) throw new Exception("Conecte uma saída e clique em Atualizar.");
                if (SystemMode)
                {
                    if (source.SelectedItem is not Endpoint via) throw new Exception("Escolha outra saída para a ponte ou use Arquivo local.");
                    bridge = new Bridge(via.Id, to.Id); bridge.Start(true);
                }
                else
                {
                    if (path == null) throw new Exception("Escolha um arquivo de áudio.");
                    player = new LocalPlayer(to.Id); player.Start(path);
                }
                UpdateGain(); LockControls(true); toggle.Text = "Parar"; status.Text = "Ativo   •   Limitador ligado"; timer.Start();
            }
            catch (Exception ex) { Stop(); MessageBox.Show(ex.Message, Text); }
        };
        FormClosing += (_, _) => Stop();
        timer.Tick += (_, _) =>
        {
            try
            {
                bridge?.Check();
                if (player?.Error is Exception ex) throw ex;
                if (player?.Done == true) { Stop(); return; }
                if (Dsp is Boost dsp) { meter.Value = Math.Clamp((int)(100 * dsp.Peak), 0, 100); dsp.Peak = 0; }
            }
            catch (Exception ex) { Stop(); MessageBox.Show(ex.Message, Text); }
        };
        Reload();
        UpdateGain();
    }
    void Salvar()
    {
        if (carregando || target.SelectedItem is not Endpoint destino) return;
        ajustes = new(destino.Id, (source.SelectedItem as Endpoint)?.Id ?? ajustes.Ponte,
            slider.Value, !SystemMode);
        try { ajustes.Salvar(arquivo); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!avisou) MessageBox.Show("Não foi possível salvar as preferências. " + ex.Message, Text);
            avisou = true;
        }
    }
    void Reload()
    {
        var (items, current) = Endpoint.Get();
        carregando = true;
        target.Items.Clear();
        target.Items.AddRange(items);
        var saved = items.FirstOrDefault(x => x.Id == ajustes.Saida);
        target.SelectedItem = saved ?? Preferencias.Encontrar(items, Preferencias.Saida)
            ?? items.FirstOrDefault(x => x.Id == current) ?? items.FirstOrDefault();
        Sources();
        mode.SelectedIndex = (ajustes.Arquivo ?? (items.Length < 2)) ? 1 : 0;
        slider.Value = saved == null ? 0 : ajustes.Ganho;
        carregando = false;
        if (saved == null && ajustes.Saida != null) status.Text = "Saída salva ausente. Confira a seleção.";
        else if (SystemMode && ajustes.Ponte != null && source.SelectedItem == null)
            status.Text = "Ponte salva indisponível. Selecione outra ou atualize.";
    }
    void Sources()
    {
        source.Items.Clear();
        foreach (Endpoint item in target.Items) if (!item.Equals(target.SelectedItem)) source.Items.Add(item);
        source.SelectedItem = Preferencias.Encontrar(source.Items.Cast<Endpoint>(), ajustes.Ponte ?? Preferencias.Ponte);
    }
    void UpdateGain() { float gain = MathF.Pow(10, slider.Value / 20f); if (Dsp != null) Dsp.Target = gain; value.Text = $"+{slider.Value} dB    {gain:F1}×"; }
    void LockControls(bool locked) { foreach (Control c in new Control[] { refresh, browse, target, source, mode }) c.Enabled = !locked; }
    void Idle()
    {
        LockControls(false); toggle.Text = SystemMode ? "Ativar amplificação" : "Reproduzir"; status.Text = "Parado"; meter.Value = 0;
        from.Text = SystemMode ? "Ponte temporária (outra saída)" : "Arquivo de áudio";
        source.Visible = SystemMode; browse.Visible = !SystemMode; browse.Text = path == null ? "Escolher arquivo…" : Path.GetFileName(path);
        hint.Text = SystemMode ? "A ponte também recebe o som. Use uma saída livre, sem caixas ou transmissão ativa. Parar restaura a saída padrão. Comece com +3 dB." : "Só o arquivo escolhido será amplificado. O som dos outros aplicativos continua igual. Comece com +3 dB.";
    }
    void Stop()
    {
        timer.Stop();
        try { bridge?.Dispose(); player?.Dispose(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, Text); }
        finally { bridge = null; player = null; Idle(); }
    }
}


