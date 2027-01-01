using NAudio.CoreAudioApi;
using NAudio.Wave;
using System.Runtime.InteropServices;

static class Program {
 [STAThread] static void Main(string[] args){
  ApplicationConfiguration.Initialize();
  using var mutex=new Mutex(true,"AmplificaUSB-local",out bool first);
  if(!first)return;
  try {
   using var app=new PanelUSB();
   if(args.Contains("--test"))app.Test();
   else Application.Run(app);
  } catch(Exception ex){if(args.Length>0)Console.WriteLine(ex);else MessageBox.Show(ex.Message,"Amplifica");}
 }
}
[ComImport,Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class Policy {}
[ComImport,Guid("f8679f50-850a-41cf-9c72-430f290290c8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPolicy {
 void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();
 void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id,Role role);
}
class Tap(MMDevice device):WasapiCapture(device,false,30){
 protected override AudioClientStreamFlags GetAudioClientStreamFlags()=>base.GetAudioClientStreamFlags()|AudioClientStreamFlags.Loopback;
}
class Boost {
 public volatile float Target=1;
 float gain=1,limit=1;
 public volatile float Peak;
 public void Process(Span<float> data){
  float peak=0;
  for(int i=0;i<data.Length;i+=2){
   gain+=(Target-gain)*.002f;
   float p=Math.Max(Math.Abs(data[i]),Math.Abs(data[i+1]))*gain;
   limit=Math.Min(limit+(1-limit)*.00015f,.97f/Math.Max(.97f,p));
   data[i]*=gain*limit; data[i+1]*=gain*limit;
   peak=Math.Max(peak,p*limit);
  }
  Peak=peak;
 }
}
class PanelUSB:Form {
 readonly MMDeviceEnumerator devices=new();
 readonly MMDevice usb,bridge;
 readonly IPolicy policy=(IPolicy)new Policy();
 readonly Role[] roles=[Role.Console,Role.Multimedia];
 Tap? tap;
 WasapiOut? output;
 Boost dsp=new();
 volatile string? error;
 readonly Label value=new(),status=new();
 readonly Button toggle=new();
 readonly TrackBar slider=new(){Minimum=0,Maximum=18,TickFrequency=3};
 readonly ProgressBar meter=new();
 readonly System.Windows.Forms.Timer timer=new(){Interval=150};
 string Current(Role role){using var d=devices.GetDefaultAudioEndpoint(DataFlow.Render,role);return d.ID;}
 public PanelUSB(){
  var all=devices.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active);
  usb=all.FirstOrDefault(d=>d.FriendlyName.Contains("USB PnP Audio Device",StringComparison.OrdinalIgnoreCase))??throw new Exception("Conecte a placa USB PnP Audio Device e abra novamente.");
  bridge=all.FirstOrDefault(d=>d.FriendlyName.Contains("S/PDIF"))??throw new Exception("Ative a saída digital S/PDIF no Windows.");
  Text="Amplifica • USB";ClientSize=new(430,380);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(24,29,39);ForeColor=Color.White;
  void Add(Control c,int y,int h,int x=22,int w=386){c.SetBounds(x,y,w,h);Controls.Add(c);}
  Add(new Label{Text="USB PnP Audio Device",Font=new Font(Font,FontStyle.Bold)},20,26);
  value.Font=new Font("Segoe UI",22,FontStyle.Bold);value.ForeColor=Color.Turquoise;Add(value,49,48);
  Add(slider,103,45);Add(meter,153,7);
  Add(status,175,45);
  toggle.BackColor=Color.Turquoise;toggle.ForeColor=BackColor;toggle.FlatStyle=FlatStyle.Flat;Add(toggle,225,44,22,246);
  var reset=new Button{Text="Zerar",FlatStyle=FlatStyle.Flat};Add(reset,225,44,280,128);
  Add(new Label{Text="Comece com +3 dB. Reduza se ouvir distorção.\nAo ativar, a saída digital S/PDIF também recebe som. Use com a porta digital livre. Feche para restaurar a USB.",ForeColor=Color.LightGray},286,90);
  slider.ValueChanged+=(_,_)=>UpdateGain();reset.Click+=(_,_)=>slider.Value=0;
  toggle.Click+=(_,_)=>{if(tap!=null)Stop();else try{Start(true);}catch(Exception ex){Stop();MessageBox.Show(ex.Message,Text);}};
  FormClosing+=(_,_)=>Stop();
  timer.Tick+=(_,_)=>{
   if(tap==null)return;
   try{
    if(error!=null)throw new Exception(error);
    if(usb.State!=DeviceState.Active||bridge.State!=DeviceState.Active||roles.Any(r=>Current(r)!=bridge.ID))throw new Exception("A saída de áudio mudou.");
    meter.Value=Math.Clamp((int)(100*dsp.Peak),0,100);dsp.Peak=0;
   }catch(Exception ex){Stop();MessageBox.Show(ex.Message,Text);}
  };
  Idle();UpdateGain();
 }
 void UpdateGain(){dsp.Target=MathF.Pow(10,slider.Value/20f);value.Text=$"+{slider.Value} dB    {dsp.Target:F1}×";}
 void Idle(){toggle.Text="Ativar amplificação";status.Text="Desligado   •   Áudio direto do Windows";meter.Value=0;}
 void Start(bool route){
  if(roles.Any(r=>Current(r)!=usb.ID&&Current(r)!=bridge.ID))throw new Exception("Selecione USB PnP Audio Device como saída padrão.");
  error=null;dsp=new();UpdateGain();
  var source=tap=new Tap(bridge);
  var f=source.WaveFormat;
  if(f.Channels!=2||f.BitsPerSample!=32||f.SampleRate!=usb.AudioClient.MixFormat.SampleRate)throw new Exception("Configure as duas saídas em estéreo e 48000 Hz.");
  var buffer=new BufferedWaveProvider(f){BufferDuration=TimeSpan.FromMilliseconds(250),DiscardOnBufferOverflow=true};
  buffer.AddSamples(new byte[f.AverageBytesPerSecond/25],0,f.AverageBytesPerSecond/25);
  var player=output=new WasapiOut(usb,AudioClientShareMode.Shared,true,40);
  player.Init(buffer);
  source.DataAvailable+=(_,a)=>{
   dsp.Process(MemoryMarshal.Cast<byte,float>(a.Buffer.AsSpan(0,a.BytesRecorded)));
   if(buffer.BufferedDuration.TotalMilliseconds>110)buffer.ClearBuffer();
   buffer.AddSamples(a.Buffer,0,a.BytesRecorded);
  };
  source.RecordingStopped+=(_,a)=>{if(tap==source)error=a.Exception?.Message??"Captura interrompida.";};
  player.PlaybackStopped+=(_,a)=>{if(output==player)error=a.Exception?.Message??"Reprodução interrompida.";};
  source.StartRecording();player.Play();
  if(route)foreach(var r in roles)policy.SetDefaultEndpoint(bridge.ID,r);
  toggle.Text="Desligar";status.Text="Ativo   •   S/PDIF → USB   •   Limitador ligado";timer.Start();
 }
 void Stop(bool restore=true){
  timer.Stop();Idle();
  if(restore&&tap!=null)foreach(var r in roles)try{if(Current(r)==bridge.ID)policy.SetDefaultEndpoint(usb.ID,r);}catch{status.Text="Restaure a saída USB no Windows.";}
  var s=tap;tap=null;var p=output;output=null;
  s?.Dispose();p?.Dispose();
 }
 public void Test(){
  var b=new Boost{Target=8};float[] a=Enumerable.Repeat(.1f,16000).ToArray();b.Process(a);Console.WriteLine(a[^1]);Array.Fill(a,1f);b.Process(a);Console.WriteLine(a.Max());
  try{Start(true);Thread.Sleep(600);Console.WriteLine(Current(Role.Console)==bridge.ID);Console.WriteLine(output?.PlaybackState+" "+(error??"OK"));}finally{Stop();Thread.Sleep(400);Console.WriteLine(roles.All(r=>Current(r)==usb.ID));Console.WriteLine(Current(Role.Communications));}
 }
}

