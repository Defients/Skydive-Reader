using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows.Forms;

static class Native{
 [DllImport("user32.dll")]public static extern bool SetProcessDpiAwarenessContext(int c);
 [DllImport("user32.dll")]public static extern bool RegisterHotKey(IntPtr h,int id,int mods,int key);
 [DllImport("user32.dll")]public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")]static extern bool EnumWindows(EnumProc p,IntPtr l);
 delegate bool EnumProc(IntPtr h,IntPtr l);
 [DllImport("user32.dll")]public static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]public static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]public static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowText(IntPtr h,StringBuilder t,int n);
 [DllImport("user32.dll")]static extern int GetClassName(IntPtr h,StringBuilder t,int n);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out RECT r);
 [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
 [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,uint f);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int n); public static void DarkTitle(IntPtr h){int dark=1;try{DwmSetWindowAttribute(h,20,ref dark,4);}catch{}} [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int a,out int v,int n);
 [StructLayout(LayoutKind.Sequential)]struct RECT{public int Left,Top,Right,Bottom;}
 public static string Title(IntPtr h){var b=new StringBuilder(512);GetWindowText(h,b,b.Capacity);return b.ToString();}
 public static string Class(IntPtr h){var b=new StringBuilder(256);GetClassName(h,b,b.Capacity);return b.ToString();}
 public static string Proc(IntPtr h){uint pid;GetWindowThreadProcessId(h,out pid);try{using(var p=Process.GetProcessById((int)pid))return p.ProcessName;}catch{return "";}}
 public static Rectangle Bounds(IntPtr h){RECT r;if(!GetWindowRect(h,out r))return Rectangle.Empty;return Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);}
 public static IntPtr At(Point p){return GetAncestor(WindowFromPoint(p),2);}
 public static bool Visible(IntPtr h){int cloak=0;try{DwmGetWindowAttribute(h,14,out cloak,4);}catch{}return IsWindow(h)&&IsWindowVisible(h)&&!IsIconic(h)&&cloak==0;}
 public static List<WindowChoice> Windows(){
  var list=new List<WindowChoice>(); EnumWindows((h,l)=>{try{string t=Title(h),p=Proc(h); if(Visible(h)&&p!=""&&p!=Process.GetCurrentProcess().ProcessName&&Bounds(h).Width>=40&&Bounds(h).Height>=20&&t!="")list.Add(new WindowChoice{Handle=h,Title=t,Process=p,Class=Class(h)});}catch{}return true;},IntPtr.Zero);return list;
 }
 public static bool OnTop(IntPtr hwnd,Rectangle r){
  // Visible pixels only. Require all sampled points to belong to the selected window.
  foreach(var p in new[]{new Point(r.Left+3,r.Top+3),new Point(r.Right-4,r.Top+3),new Point(r.Left+3,r.Bottom-4),new Point(r.Right-4,r.Bottom-4),new Point(r.Left+r.Width/2,r.Top+r.Height/2)})if(At(p)!=hwnd)return false;
  return true;
 }
}
class WindowChoice{public IntPtr Handle;public string Title,Process,Class; public override string ToString(){return Title+"  ["+Process+"]";}}
public class TargetRegion{
 public bool Track; public int X,Y,Width,Height;public string Title="",Process="",Class="";
 public double RelX,RelY,RelWidth,RelHeight;
 [System.Xml.Serialization.XmlIgnore]public IntPtr Handle;
 public Rectangle Fixed{get{return new Rectangle(X,Y,Width,Height);}}
 public bool Defined{get{return Width>=40&&Height>=20;}}
 public void Bind(Rectangle r,IntPtr h){
  X=r.X;Y=r.Y;Width=r.Width;Height=r.Height;Handle=IntPtr.Zero;Track=false;
  if(h==IntPtr.Zero)return;
  Rectangle b=Native.Bounds(h);if(!b.Contains(r)||b.Width<=0||b.Height<=0)return;
  Title=Native.Title(h);Process=Native.Proc(h);Class=Native.Class(h);Handle=h;Track=true;
  RelX=(double)(r.X-b.X)/b.Width;RelY=(double)(r.Y-b.Y)/b.Height;RelWidth=(double)r.Width/b.Width;RelHeight=(double)r.Height/b.Height;
 }
 public Rectangle Relative(Rectangle b){
  return new Rectangle(b.X+(int)Math.Round(RelX*b.Width),b.Y+(int)Math.Round(RelY*b.Height),Math.Max(1,(int)Math.Round(RelWidth*b.Width)),Math.Max(1,(int)Math.Round(RelHeight*b.Height)));
 }
 public bool Resolve(out Rectangle r,out string status,bool guard){
  r=Fixed;status="";if(!Defined){status="Select a reply area";return false;}
  if(Track){
   if(Handle==IntPtr.Zero||!Native.IsWindow(Handle)||Native.Proc(Handle)!=Process||Native.Class(Handle)!=Class){
    var matches=Native.Windows().Where(w=>w.Process==Process&&w.Class==Class).ToList();
    var exact=matches.Where(w=>w.Title==Title).ToList();
    // Reacquire only an unambiguous exact-title window.
    if(exact.Count==1)Handle=exact[0].Handle;else{status="Tracked window unavailable. Re-select area if its title changed.";return false;}
   }
   if(!Native.Visible(Handle)){status="Tracked window hidden or minimized";return false;}
   r=Relative(Native.Bounds(Handle));
   if(guard&&!Native.OnTop(Handle,r)){status="Tracked area is covered. Waiting for it to be visible.";return false;}
  }
  if(!SystemInformation.VirtualScreen.Contains(r)||r.Width<40||r.Height<20||r.Width>4096||r.Height>4096){status="Reply area outside screen or too large";return false;}
  return true;
 }
}
class AudioDevice{
 public uint Id;public string Name;
 public override string ToString(){return Name;}
}
static class WaveAudio{
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct CAPS{public ushort Mid,Pid;public uint Version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;public uint Formats;public ushort Channels,Reserved;public uint Support;}
 [StructLayout(LayoutKind.Sequential,Pack=2)]struct FORMAT{public ushort Tag,Channels;public uint Rate,Avg;public ushort Align,Bits,Extra;}
 [StructLayout(LayoutKind.Sequential)]struct HEADER{public IntPtr Data;public uint Length,Recorded;public UIntPtr User;public uint Flags,Loops;public IntPtr Next;public UIntPtr Reserved;}
 [DllImport("winmm.dll")]static extern uint waveOutGetNumDevs();
 [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern uint waveOutGetDevCaps(UIntPtr id,out CAPS c,uint n);
 [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr h,uint id,ref FORMAT fmt,IntPtr cb,IntPtr inst,uint flags);
 [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr h,IntPtr header,uint n);
 [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr h,IntPtr header,uint n);
 [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr h);
 [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr header,uint n);
 [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr h);
 public static List<AudioDevice> Devices(){
  var d=new List<AudioDevice>{new AudioDevice{Id=uint.MaxValue,Name="Default Windows output"}};
  for(uint i=0;i<waveOutGetNumDevs();i++){CAPS c;if(waveOutGetDevCaps(new UIntPtr(i),out c,(uint)Marshal.SizeOf(typeof(CAPS)))==0)d.Add(new AudioDevice{Id=i,Name=c.Name});}
  return d;
 }
 public static AudioDevice Resolve(string name,uint id){
  var d=Devices();var m=d.FirstOrDefault(v=>v.Id==id&&v.Name==name);if(m!=null)return m;
  var matches=d.Where(v=>v.Name==name).ToList();if(matches.Count==1)return matches[0];throw new Exception("Selected audio device unavailable. Choose an output.");
 }
 static void Check(uint code,string where){if(code!=0)throw new Exception(where+" failed (Windows audio error "+code+")");}
 public static int Parse(byte[] wav,out byte[] pcm,out uint rate,out ushort channels){
  pcm=null;rate=0;channels=0;ushort bits=0,tag=0;
  using(var r=new BinaryReader(new MemoryStream(wav))){
   if(new string(r.ReadChars(4))!="RIFF")throw new Exception("Invalid WAV file");r.ReadUInt32();if(new string(r.ReadChars(4))!="WAVE")throw new Exception("Invalid WAV format");
   while(r.BaseStream.Position+8<=r.BaseStream.Length){
    string chunk=new string(r.ReadChars(4));uint n=r.ReadUInt32();long end=r.BaseStream.Position+n;if(end>r.BaseStream.Length)throw new Exception("Truncated WAV");
    if(chunk=="fmt "&&n>=16){tag=r.ReadUInt16();channels=r.ReadUInt16();rate=r.ReadUInt32();r.ReadUInt32();r.ReadUInt16();bits=r.ReadUInt16();}
    else if(chunk=="data"){pcm=r.ReadBytes((int)n);}
    r.BaseStream.Position=end+(n%2);
   }
  }
  if(tag!=1||bits!=16||channels==0||rate==0||pcm==null||pcm.Length==0)throw new Exception("Speech engine did not produce 16-bit PCM WAV");
  return (int)(1000L*pcm.Length/(rate*channels*2));
 }
 public static void Play(byte[] wav,uint id,int volume,CancellationToken token){
  byte[] pcm;uint rate;ushort ch;int duration=Parse(wav,out pcm,out rate,out ch);
  if(volume!=100)for(int i=0;i+1<pcm.Length;i+=2){short s=(short)(pcm[i]|(pcm[i+1]<<8));int v=Math.Max(short.MinValue,Math.Min(short.MaxValue,s*volume/100));pcm[i]=(byte)v;pcm[i+1]=(byte)(v>>8);}
  token.ThrowIfCancellationRequested();var fmt=new FORMAT{Tag=1,Channels=ch,Rate=rate,Avg=rate*ch*2,Align=(ushort)(ch*2),Bits=16};
  IntPtr dev=IntPtr.Zero,header=IntPtr.Zero;GCHandle pinned=default(GCHandle);bool prepared=false;uint size=(uint)Marshal.SizeOf(typeof(HEADER));
  try{
   Check(waveOutOpen(out dev,id,ref fmt,IntPtr.Zero,IntPtr.Zero,0),"Opening selected output");
   pinned=GCHandle.Alloc(pcm,GCHandleType.Pinned);header=Marshal.AllocHGlobal((int)size);
   Marshal.StructureToPtr(new HEADER{Data=pinned.AddrOfPinnedObject(),Length=(uint)pcm.Length},header,false);
   Check(waveOutPrepareHeader(dev,header,size),"Preparing audio");prepared=true;Check(waveOutWrite(dev,header,size),"Playing audio");
   var clock=Stopwatch.StartNew();
   while((((HEADER)Marshal.PtrToStructure(header,typeof(HEADER))).Flags&1)==0){
    token.ThrowIfCancellationRequested();if(clock.ElapsedMilliseconds>duration+10000)throw new Exception("Audio playback timed out");Thread.Sleep(20);
   }
  }finally{
   if(dev!=IntPtr.Zero){waveOutReset(dev);if(prepared)waveOutUnprepareHeader(dev,header,size);waveOutClose(dev);}
   if(header!=IntPtr.Zero)Marshal.FreeHGlobal(header);if(pinned.IsAllocated)pinned.Free();
  }
 }
}

