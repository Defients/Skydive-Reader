using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Media.SpeechSynthesis;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Text;
using System.Xml.Serialization;

public class Profile{
 public string Name="Default",Voice="Edge | en-US-SteffanNeural",Device="Default Windows output",Pronunciations="xQc=Eks cue see\r\nxQcL=Eks cue see love\r\nGG=Gee gee\r\nOBS=Oh bee ess";
 public bool MovingReplies;
 public string Display="";
 public int ReplyColor=Follow.Purple;
 public bool ColorConfirmed;
 public bool HasColor(){
  int r=(ReplyColor>>16)&255,g=(ReplyColor>>8)&255,b=ReplyColor&255;
  return (ColorConfirmed||ReplyColor!=Follow.Purple)&&ReplyColor>=0&&ReplyColor<=0xffffff&&ValidColor(r,g,b);
 }
 public static bool ValidColor(int r,int g,int b){return b>r+10&&r>g+10&&g<125;}
 public uint DeviceId=uint.MaxValue;
 public int Speed=34,Pitch=5,Volume=85,Settle=650,Interval=300;
 public bool IncludeVisible=false,Cleanup=true,Captions=false,Tray=true,TopMost=false,Guard=true;
 public TargetRegion Target=new TargetRegion();
 public static Profile Load(string file){using(var s=File.OpenRead(file))return (Profile)new XmlSerializer(typeof(Profile)).Deserialize(s);}
 public void Save(string file){using(var s=File.Create(file))new XmlSerializer(typeof(Profile)).Serialize(s,this);}
 public Profile Snapshot(){return (Profile)MemberwiseClone();}
}
static class SpeechText{
 public static string Normalize(string text){return Regex.Replace(text??"",@"\s+"," ").Trim();}
 public static string Prepare(string text,Profile p){
  if(p.Cleanup){text=Regex.Replace(text,@"https?://\S+"," link ");text=Regex.Replace(text,@"[`*#_]+"," ");text=Normalize(text);}
  foreach(string line in (p.Pronunciations??"").Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
   int eq=line.IndexOf('=');if(eq<=0)continue;string key=line.Substring(0,eq).Trim(),value=line.Substring(eq+1).Trim();if(key.Length==0)continue;
   text=Regex.Replace(text,@"(?<![\p{L}\p{N}])"+Regex.Escape(key)+@"(?![\p{L}\p{N}])",m=>value,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  }return Normalize(text);
 }
}
class ReplyTracker{
 string candidate="",committed="";
 bool follow;
 DateTime changed;
 int blank;
 bool baseline;
 public void Reset(bool includeVisible,bool tagged=false){follow=tagged;candidate=committed="";changed=DateTime.UtcNow;blank=0;baseline=!includeVisible;}
 public void Suspend(){candidate="";blank=0;baseline=true;changed=DateTime.UtcNow;}
 static string Key(string s){return Regex.Replace(s.ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
 static bool Eq(string a,string b){return Key(a)==Key(b);}
 public static string Novel(string old,string current){
  if(old.Length==0)return current;
  var a=old.Split(' ');var b=current.Split(' ');int i=0;
  while(i<Math.Min(a.Length,b.Length)&&Eq(a[i],b[i]))i++;
  if(i==a.Length)return string.Join(" ",b,i,b.Length-i);
  if(i==b.Length)return "";
  for(int k=Math.Min(a.Length,b.Length);k>=2;k--){
   int j=0;while(j<k&&Eq(a[a.Length-k+j],b[j]))j++;
   if(j==k)return string.Join(" ",b,k,b.Length-k);
  }
  // OCR may alter a few words inside the same block. Preserve the prefix
  // when most words still match in their original positions.
  int common=Math.Min(a.Length,b.Length);int equal=0;
  for(int j=0;j<common;j++)if(Eq(a[j],b[j]))equal++;
  if(common>=4&&equal>=Math.Ceiling(common*.75))return b.Length>a.Length?string.Join(" ",b,a.Length,b.Length-a.Length):"";
  return current;
 }
 public string Feed(string text,DateTime now,int settle){
  text=SpeechText.Normalize(text);
  if(text.Length==0){
   // A moving overlay can disappear between frames. Keep its spoken prefix,
   // but do not skip the first reply that arrives after an empty baseline.
   if(follow){baseline=false;candidate="";changed=now;return "";}
   if(++blank>=5){committed="";candidate="";baseline=false;}return "";}
  blank=0;
  if(baseline){committed=text;candidate=text;changed=now;baseline=false;return "";}
  if(candidate!=text){
   int common=0;while(common<Math.Min(candidate.Length,text.Length)&&candidate[common]==text[common])common++;
   int boundary=-1;for(int j=0;j<common;j++)if(".!?".IndexOf(text[j])>=0&&(j+1==text.Length||char.IsWhiteSpace(text[j+1])))boundary=j;
   candidate=text;changed=now;
   if(boundary>=0){string prefix=text.Substring(0,boundary+1);string sentence=Novel(committed,prefix);if(sentence.Length>0){committed=prefix;return sentence;}}
   return "";
  }
  if((now-changed).TotalMilliseconds<settle)return "";
  string add=Novel(committed,text);
  if(add=="")return "";
  committed=text;return add;
 }
}
class SpeechJob{public string Text;public Profile Settings;}
class SpeechEngine:IDisposable{
 readonly object gate=new object();
 readonly Queue<SpeechJob> queue=new Queue<SpeechJob>();
 readonly AutoResetEvent signal=new AutoResetEvent(false);
 readonly Thread worker;
 CancellationTokenSource current;
 bool closed;
 string last="";
 public Action<string,int> Status;
 public Action<string> Caption;
 public Action<string> Error;
 public string Last{get{lock(gate)return last;}}
 public int Count{get{lock(gate)return queue.Count+(current!=null?1:0);}}
 public SpeechEngine(){worker=new Thread(Work){IsBackground=true,Name="Klýz speech"};worker.Start();}
 public static string[] EdgeVoices={"en-US-AriaNeural","en-US-JennyNeural","en-US-AvaNeural","en-US-AvaMultilingualNeural","en-US-AndrewNeural","en-US-AndrewMultilingualNeural","en-US-EmmaNeural","en-US-EmmaMultilingualNeural","en-US-BrianNeural","en-US-BrianMultilingualNeural","en-US-GuyNeural","en-US-ChristopherNeural","en-US-EricNeural","en-US-MichelleNeural","en-US-AnaNeural","en-US-RogerNeural","en-US-SteffanNeural","en-GB-HollieNeural","en-GB-OliverNeural","en-AU-NatashaNeural","en-AU-WilliamMultilingualNeural","en-CA-ClaraNeural","en-CA-LiamNeural","en-HK-YanNeural","en-HK-SamNeural","en-IN-NeerjaExpressiveNeural","en-IN-NeerjaNeural","en-IN-PrabhatNeural","en-IE-ConnorNeural","en-IE-EmilyNeural","en-KE-AsiliaNeural","en-KE-ChilembaNeural","en-NZ-MitchellNeural","en-NZ-MollyNeural","en-NG-AbeoNeural","en-NG-EzinneNeural","en-PH-JamesNeural","en-PH-RosaNeural","en-SG-LunaNeural","en-SG-WayneNeural","en-ZA-LeahNeural","en-ZA-LukeNeural","en-TZ-ElimuNeural","en-TZ-ImaniNeural"};
 public static string[] KokoroVoices={"af_heart","af_bella","af_nicole","af_sarah","af_sky","af_jessica","af_aoede","af_kore","af_nova","af_river","af_alloy","am_adam","am_echo","am_eric","am_fenrir","am_liam","am_michael","am_onyx","am_puck","am_santa","bf_alice","bf_emma","bf_isabella","bf_lily","bm_daniel","bm_fable","bm_george","bm_lewis"};
 public static string Root=AppDomain.CurrentDomain.BaseDirectory;
 public static bool KokoroReady{get{return File.Exists(Path.Combine(Root,"offline","python.exe"))&&File.Exists(Path.Combine(Root,"offline","READY"))&&File.Exists(Path.Combine(Root,"offline","kokoro-v1.0.int8.onnx"))&&File.Exists(Path.Combine(Root,"offline","voices-v1.0.bin"));}}
 public void Enqueue(string text,Profile p){
  if(string.IsNullOrWhiteSpace(text))return;
  // Split long replies at sentence boundaries or word boundaries to keep
  // latency and cancellation reasonable.
  foreach(string piece in Split(text,420)){
   lock(gate){if(closed)return;if(queue.Count>=40)throw new Exception("Queue full. Stop or skip queued speech.");queue.Enqueue(new SpeechJob{Text=piece,Settings=p.Snapshot()});}
  }signal.Set();
 }
 public static IEnumerable<string> Split(string text,int limit){
  text=SpeechText.Normalize(text);
  while(text.Length>limit){int cut=text.LastIndexOfAny(new[]{'.','!','?'},limit-1);if(cut<limit/2)cut=text.LastIndexOf(' ',limit-1);if(cut<1)cut=limit-1;yield return text.Substring(0,cut+1).Trim();text=text.Substring(cut+1).Trim();}
  if(text.Length>0)yield return text;
 }
 public void Stop(){lock(gate){queue.Clear();if(current!=null)current.Cancel();}signal.Set();}
 public void Skip(){lock(gate){if(current!=null)current.Cancel();else if(queue.Count>0)queue.Dequeue();}signal.Set();}
 void Work(){
  while(true){
   SpeechJob job=null;CancellationTokenSource cts=null;
   lock(gate){if(closed)return;if(queue.Count>0){job=queue.Dequeue();current=cts=new CancellationTokenSource();}}
   if(job==null){signal.WaitOne();continue;}
   try{
    var token=cts.Token;string spoken=SpeechText.Prepare(job.Text,job.Settings);
    if(spoken=="")continue;Publish("Synthesizing");
    byte[] wav=Generate(spoken,job.Settings,token);token.ThrowIfCancellationRequested();
    var dev=WaveAudio.Resolve(job.Settings.Device,job.Settings.DeviceId);
    lock(gate)last=job.Text;
    if(Caption!=null)Caption(job.Text);Publish("Speaking");
    WaveAudio.Play(wav,dev.Id,job.Settings.Volume,token);
   }catch(OperationCanceledException){}catch(Exception ex){if(!cts.IsCancellationRequested&&Error!=null)Error(ex.Message);}
   finally{lock(gate){current=null;cts.Dispose();}if(Caption!=null)Caption("");Publish("Ready");}
  }
 }
 void Publish(string state){if(Status!=null)Status(state,Count);}
 public void Dispose(){lock(gate){closed=true;queue.Clear();if(current!=null)current.Cancel();}signal.Set();KokoroWorker.Close();}
 static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
 static void RunProcess(string exe,string args,string input,CancellationToken token,int timeout){
  token.ThrowIfCancellationRequested();
  using(var p=new Process()){
   p.StartInfo=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardError=true,WorkingDirectory=Root};
   p.Start();
   using(token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}})){
    var err=p.StandardError.ReadToEndAsync();
    try{
     if(input!=null){byte[] bytes=Encoding.UTF8.GetBytes(input);p.StandardInput.BaseStream.Write(bytes,0,bytes.Length);}
     p.StandardInput.Close();
     if(!p.WaitForExit(timeout)){p.Kill();throw new Exception("Speech provider timed out");}
    }catch{token.ThrowIfCancellationRequested();throw;}
    token.ThrowIfCancellationRequested();
    if(p.ExitCode!=0){string info=err.GetAwaiter().GetResult().Trim();throw new Exception("Speech provider failed. "+(info.Length>220?info.Substring(info.Length-220):info));}
   }
  }
 }
 public static byte[] Generate(string text,Profile p,CancellationToken token){
  if(p.Voice.StartsWith("Edge | ")||p.Voice.StartsWith("Kokoro | ")){
   string root=Path.Combine(Path.GetTempPath(),"SkydiveReader-"+Guid.NewGuid().ToString("N"));string mp3=root+".mp3",wav=root+".wav";
   try{
    if(p.Voice.StartsWith("Edge | ")){
     string bundled=Path.Combine(Root,"offline","python.exe"),python=File.Exists(bundled)?bundled:File.Exists(@"C:\Python315\python.exe")?@"C:\Python315\python.exe":"python.exe";
     RunProcess(python,Quote(Path.Combine(Root,"edge_voice.py"))+" "+Quote(p.Voice.Substring(7))+" "+p.Speed.ToString("+0;-0;+0")+"% "+p.Pitch.ToString("+0;-0;+0")+"Hz "+Quote(mp3),text,token,35000);
     string ffmpeg=File.Exists(Path.Combine(Root,"ffmpeg","ffmpeg.exe"))?Path.Combine(Root,"ffmpeg","ffmpeg.exe"):"ffmpeg.exe";
     RunProcess(ffmpeg,"-hide_banner -loglevel error -y -i "+Quote(mp3)+" -ac 1 -ar 24000 -c:a pcm_s16le "+Quote(wav),null,token,15000);
    }else{
     if(!KokoroReady)throw new Exception("Install the optional offline neural pack first.");
     KokoroWorker.Generate(text,p.Voice.Substring(9),p.Speed,wav,token);
    }
    return File.ReadAllBytes(wav);
   }finally{try{File.Delete(mp3);File.Delete(wav);}catch{}}
  }
  using(var synth=new SpeechSynthesizer()){
   var v=SpeechSynthesizer.AllVoices.FirstOrDefault(x=>x.DisplayName==p.Voice);if(v!=null)synth.Voice=v;
   synth.Options.SpeakingRate=Math.Max(.5,Math.Min(2,1+p.Speed/100.0));
   using(var wave=synth.SynthesizeTextToStreamAsync(text).AsTask().GetAwaiter().GetResult())
   using(var stream=wave.AsStreamForRead())
   using(var ms=new MemoryStream()){stream.CopyTo(ms);token.ThrowIfCancellationRequested();return ms.ToArray();}
  }
 }
}


static class KokoroWorker{
 static readonly object gate=new object();
 static Process process;
 static bool ready;
 static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
 static string Encode(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}
 public static void Close(){
  lock(gate){if(process!=null){try{if(!process.HasExited)process.Kill();}catch{}try{process.Dispose();}catch{}process=null;ready=false;}}
 }
 static string Read(Process p,CancellationToken token,int timeout){
  var t=p.StandardOutput.ReadLineAsync();
  if(!t.Wait(timeout,token))throw new Exception("Kokoro timed out");
  var result=t.GetAwaiter().GetResult();if(result==null)throw new Exception("Kokoro stopped unexpectedly");return result;
 }
 public static void Generate(string text,string voice,int speed,string wav,CancellationToken token){
  Process p;
  lock(gate){
   if(process==null||process.HasExited){
    if(process!=null)process.Dispose();
    string root=SpeechEngine.Root;
    process=new Process{StartInfo=new ProcessStartInfo(Path.Combine(root,"offline","python.exe"),Quote(Path.Combine(root,"kokoro_voice.py"))+" --server"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=root}};
    process.ErrorDataReceived+=(o,e)=>{};process.Start();process.BeginErrorReadLine();ready=false;
   }
   p=process;
  }
  try{
   using(token.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}})){
    if(!ready){if(Read(p,token,90000)!="READY")throw new Exception("Kokoro initialization failed");ready=true;}
    token.ThrowIfCancellationRequested();
    p.StandardInput.WriteLine(voice+"\t"+speed+"\t"+Encode(wav)+"\t"+Encode(text));p.StandardInput.Flush();
    string response=Read(p,token,90000);
    if(response!="OK")throw new Exception(response);
   }
  }catch{Close();token.ThrowIfCancellationRequested();throw;}
 }
}

