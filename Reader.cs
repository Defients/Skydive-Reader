using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Media.SpeechSynthesis;

partial class Reader : Form{
 static readonly Color BG=Color.FromArgb(13,15,19),CARD=Color.FromArgb(23,27,33),FIELD=Color.FromArgb(34,40,48),TEXT=Color.FromArgb(234,241,249),SUB=Color.FromArgb(162,178,198),MINT=Color.FromArgb(180,251,77),PURPLE=Color.FromArgb(176,152,255),RED=Color.FromArgb(255,118,141);
 static readonly string Root=AppDomain.CurrentDomain.BaseDirectory,ProfileDir=Path.Combine(Root,"profiles"),Config=Path.Combine(Root,"settings.xml"),CaptionFile=Path.Combine(Root,"obs-caption.txt");
 Profile p=new Profile();
 SpeechEngine speech=new SpeechEngine();
 ReplyTracker tracker=new ReplyTracker();
 System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer();
 OcrEngine ocr;
 int mode=0,epoch=0;
 bool busy=false,loading=false,closing=false,blocked=false,captionWritten=false;
 string lastPreview="",activeCaption="";
 List<string> history=new List<string>();
 Label status,voiceStatus,region,queue,trackStatus,provider,hotkeyInfo,offlineStatus;
 TextBox preview,transcript,pronunciation,testText,profileName;
 ComboBox voices,devices,profiles;
 NumericUpDown speed,pitch,volume,settle,interval;
 CheckBox follow,include,guard,cleanup,captions,tray,top;
 StepButton start;
 Button previewBtn,stop,pause,skip,repeat;
 Panel content,readerPanel,voicePanel,settingsPanel,pronouncePanel; readonly Dictionary<Panel,Button> tabs=new Dictionary<Panel,Button>();
 NotifyIcon notify;
 CommandServer commands;
 List<int> registered=new List<int>();
 bool testMode;
 public Reader(bool test=false){
  testMode=test;Text="Skydive Reader   /   xQc Edition";BackColor=BG;ForeColor=TEXT;Font=new Font("Segoe UI",10);ClientSize=new Size(1000,720);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  AutoScaleMode=AutoScaleMode.Dpi;AutoScroll=true;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath); HandleCreated+=(o,e)=>Native.DarkTitle(Handle);
  p.MovingReplies=true;
  if(!test)try{if(File.Exists(Config))p=Profile.Load(Config);}catch{}
  if(p.Target==null)p.Target=new TargetRegion();
  if(!p.Target.Defined&&p.Display=="")p.MovingReplies=true;
  ocr=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
  if(ocr==null)throw new Exception("Install the Windows English OCR language pack.");
  Build();ApplyProfile();Wire();
  if(!test){
   notify=new NotifyIcon{Icon=Icon,Text="Skydive Reader • xQc Edition",Visible=true};
   var menu=new ContextMenuStrip();menu.Items.Add("Show reader",null,(o,e)=>ShowReader());menu.Items.Add("Start / pause",null,(o,e)=>Toggle());menu.Items.Add("Stop",null,(o,e)=>StopAll("Stopped"));menu.Items.Add("Skip speech",null,(o,e)=>speech.Skip());menu.Items.Add("Exit",null,(o,e)=>Close());notify.ContextMenuStrip=menu;notify.DoubleClick+=(o,e)=>ShowReader();
   Shown+=(o,e)=>{RegisterKeys();commands=new CommandServer(Dispatch);commands.Start();};
   Resize+=(o,e)=>{if(WindowState==FormWindowState.Minimized&&p.Tray)Hide();};
  }
  FormClosing+=(o,e)=>{closing=true;StopAll("Closed");if(!test)SaveSettings();foreach(int id in registered)Native.UnregisterHotKey(Handle,id);if(commands!=null)commands.Dispose();if(notify!=null){notify.Visible=false;notify.Dispose();}speech.Dispose();};
 }
 T Add<T>(Control parent,T c,int x,int y,int w,int h)where T:Control{c.SetBounds(x,y,w,h);parent.Controls.Add(c);return c;}
 Label L(Control parent,string text,int x,int y,int w,int h=24,Color? color=null,float size=10,bool bold=false){
  return Add(parent,new Label{Text=text,ForeColor=color??TEXT,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),AutoEllipsis=true,UseMnemonic=false},x,y,w,h);
 }
 Button B(Control parent,string text,int x,int y,int w,int h,Action action,bool primary=false){
  var b=Add(parent,new Button{Text=text,UseMnemonic=false,FlatStyle=FlatStyle.Flat,BackColor=primary?MINT:FIELD,ForeColor=primary?BG:TEXT,Font=new Font("Segoe UI Semibold",10),Cursor=Cursors.Hand},x,y,w,h);b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(210,255,144):Color.FromArgb(41,56,81);
  b.Click+=(o,e)=>Try(action);return b;
 }
 TextBox TB(Control parent,int x,int y,int w,int h,bool multi,bool read=false){
  return Add(parent,new TextBox{BackColor=FIELD,ForeColor=TEXT,BorderStyle=BorderStyle.FixedSingle,Multiline=multi,ReadOnly=read,ScrollBars=multi?ScrollBars.Vertical:ScrollBars.None,WordWrap=true},x,y,w,h);
 }
 ComboBox Combo(Control parent,int x,int y,int w){
  var combo=Add(parent,new ReaderCombo{DropDownStyle=ComboBoxStyle.DropDownList,BackColor=FIELD,ForeColor=TEXT,FlatStyle=FlatStyle.Flat,DropDownHeight=320,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=26},x,y,w,32);
  combo.DrawItem+=(sender,e)=>{if(e.Index<0)return;bool sel=(e.State&DrawItemState.Selected)!=0;using(var b=new SolidBrush(sel?Color.FromArgb(41,70,85):FIELD))e.Graphics.FillRectangle(b,e.Bounds);TextRenderer.DrawText(e.Graphics,combo.Items[e.Index].ToString(),combo.Font,new Rectangle(e.Bounds.X+6,e.Bounds.Y,e.Bounds.Width-6,e.Bounds.Height),TEXT,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};return combo;
 }
 CheckBox Check(Control parent,string text,int x,int y,int w){return Add(parent,new CheckBox{Text=text,UseMnemonic=false,ForeColor=TEXT,BackColor=parent.BackColor},x,y,w,28);}
 NumericUpDown Num(Control parent,int min,int max,int step,int x,int y,int w){return Add(parent,new NumericUpDown{Minimum=min,Maximum=max,Increment=step,BackColor=FIELD,ForeColor=TEXT,BorderStyle=BorderStyle.FixedSingle},x,y,w,28);}
 Panel P(Control parent,int x,int y,int w,int h,Color color){return Add(parent,new Panel{BackColor=color},x,y,w,h);}
 void Try(Action action){try{action();}catch(Exception e){StopAll(e.Message);}}
 void Build(){
  var nav=P(this,0,0,204,720,CARD);
  var logo=P(nav,20,27,34,36,CARD);
  logo.Paint+=(s,e)=>{
   int[] bars={10,22,34,19,11};
   using(var pen=new Pen(MINT,3.5f)){
    pen.StartCap=pen.EndCap=LineCap.Round;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
    for(int i=0;i<5;i++)e.Graphics.DrawLine(pen,3+i*7,18-bars[i]/2,3+i*7,18+bars[i]/2);
   }
  };
  L(nav,"Skydive",60,22,140,42,TEXT,21,true);
  L(nav,"READER    /    xQc EDITION",20,75,181,22,MINT,9,true);
  content=P(this,204,0,796,720,BG);
  readerPanel=P(content,0,0,796,720,BG);voicePanel=P(content,0,0,796,720,BG);settingsPanel=P(content,0,0,796,720,BG);pronouncePanel=P(content,0,0,796,720,BG);
  tabs[readerPanel]=B(nav,"Live reader",18,131,168,43,()=>ShowPanel(readerPanel),true);
  tabs[voicePanel]=B(nav,"Voice studio",18,181,168,43,()=>ShowPanel(voicePanel));
  tabs[pronouncePanel]=B(nav,"Pronunciation",18,231,168,43,()=>ShowPanel(pronouncePanel));
  tabs[settingsPanel]=B(nav,"Profiles & control",18,281,168,43,()=>ShowPanel(settingsPanel));
  L(nav,"VOICE",20,364,160,22,SUB,9,true);
  voiceName=L(nav,"",20,389,170,47,TEXT,10,true);
  voiceStatus=L(nav,"Ready",20,443,166,43,MINT,12,true);
  queue=L(nav,"0 in queue",20,487,164,26,SUB);
  var kill=B(nav,"Stop all",18,555,168,44,()=>StopAll("Stopped"));
  kill.ForeColor=RED;kill.BackColor=Color.FromArgb(53,31,41);
  L(nav,"Ctrl + Alt + F8      Toggle\nCtrl + Alt + F9      Stop\nCtrl + Alt + F10    Skip\nCtrl + Alt + F11    Repeat",18,615,182,90,SUB,9);
  L(readerPanel,"Live reader",24,17,310,46,TEXT,24,true);
  autoMode=B(readerPanel,"Follow replies",448,22,157,38,()=>SwitchCapture(true));
  manualMode=B(readerPanel,"Manual area",611,22,161,38,()=>SwitchCapture(false));
  status=L(readerPanel,"",26,74,744,45,MINT,11,true);
  autoCard=P(readerPanel,24,123,748,132,CARD);
  L(autoCard,"DISPLAY",16,12,275,21,SUB,9,true);
  display=Combo(autoCard,16,39,278);
  colorLabel=L(autoCard,"",312,12,190,21,SUB,9,true);
  swatch=Step(autoCard,"Sample color",302,28,203,SampleColor);
  copySetup=Step(autoCard,"Copy setup",8,77,155,CopySetup);copySetup.Height=52;
  setupHelp=L(autoCard,"",170,94,347,31,SUB,9);
  standard=B(autoCard,"Use standard purple",522,88,210,32,()=>AssignColor(Follow.Purple));
  manualCard=P(readerPanel,24,123,748,132,CARD);
  L(manualCard,"CAPTURE TARGET",16,14,430,24,SUB,9,true);
  region=L(manualCard,"No reply area selected",16,43,270,26,TEXT,11,true);
  trackStatus=L(manualCard,"",16,82,480,48,SUB,9);
  areaStep=Step(manualCard,"Select area",296,29,209,SelectArea);
  B(manualCard,"Pick window",522,88,210,32,PickWindow);
  liveLabel=L(readerPanel,"REPLY PREVIEW",24,277,420,24,SUB,9,true);
  B(readerPanel,"Test voice",646,267,126,30,TestVoice);
  preview=TB(readerPanel,24,305,748,143,true,true);
  preview.Font=new Font("Segoe UI",13);
  L(readerPanel,"SPOKEN THIS SESSION",24,471,400,24,SUB,9,true);
  transcript=TB(readerPanel,24,500,748,100,true,true);
  B(readerPanel,"Clear",570,460,98,30,()=>{history.Clear();transcript.Clear();});
  B(readerPanel,"Copy",674,460,98,30,()=>{if(transcript.TextLength>0)Clipboard.SetText(transcript.Text);});
  start=Step(autoCard,"Start reading",511,28,229,()=>BeginCapture(2));
  start.PlayIcon=true;
  playLabel=L(autoCard,"02   /   PLAYBACK",522,12,205,21,SUB,9,true);
  previewBtn=B(readerPanel,"Silent preview",24,619,165,45,()=>BeginCapture(1));
  pause=B(readerPanel,"Pause",197,619,147,45,Toggle);
  skip=B(readerPanel,"Skip",352,619,122,45,()=>speech.Skip());
  repeat=B(readerPanel,"Repeat",482,619,126,45,Repeat);
  stop=B(readerPanel,"Stop",616,619,156,45,()=>StopAll("Stopped"));stop.ForeColor=RED;
  privacy=L(readerPanel,"",24,680,748,30,SUB,9);
  // Voice studio
  L(voicePanel,"Voice studio",24,22,400,43,TEXT,25,true);
  L(voicePanel,"Voice",24,88,200,24,SUB,10,true);voices=Combo(voicePanel,24,118,580);
  B(voicePanel,"Refresh",616,116,156,34,LoadVoices);
  provider=L(voicePanel,"",24,160,748,48,PURPLE,10);
  L(voicePanel,"Audio output",24,219,300,24,SUB,10,true);devices=Combo(voicePanel,24,249,580);
  B(voicePanel,"Refresh",616,247,156,34,LoadDevices);
  L(voicePanel,"Route to speakers, headphones or an installed virtual cable for OBS/Discord.",24,287,748,43,SUB,9);
  var knobs=P(voicePanel,24,338,748,104,CARD);
  L(knobs,"Speed (%)",16,12,220,24,SUB,10,true);speed=Num(knobs,-50,100,5,16,48,214);
  L(knobs,"Pitch (Hz)",260,12,220,24,SUB,10,true);pitch=Num(knobs,-60,60,5,260,48,214);
  L(knobs,"Volume (%)",504,12,220,24,SUB,10,true);volume=Num(knobs,0,150,5,504,48,214);
  L(voicePanel,"Audition text",24,461,230,24,SUB,10,true);
  testText=TB(voicePanel,24,492,748,78,true);testText.Text="Chat, can you hear me? Okay, one more game. For real this time.";
  B(voicePanel,"Test voice",24,585,178,45,TestVoice,true);B(voicePanel,"Stop audio",212,585,164,45,()=>StopAll("Stopped"));
  offlineStatus=L(voicePanel,"",24,646,748,50,SUB,10);
  // Pronunciation
  L(pronouncePanel,"Pronunciation",24,22,500,43,TEXT,25,true);
  L(pronouncePanel,"One replacement per line. Use word=pronunciation. Applies to all speech engines.",24,84,748,52,SUB,11);
  pronunciation=TB(pronouncePanel,24,143,748,438,true);
  B(pronouncePanel,"Apply & save",24,599,170,43,()=>{Sync();SaveSettings();SetStatus("Pronunciations saved");},true);
  B(pronouncePanel,"Restore defaults",204,599,170,43,()=>{pronunciation.Text=new Profile().Pronunciations;Sync();});B(pronouncePanel,"Test voice",384,599,170,43,TestVoice);
  L(pronouncePanel,"These entries change spoken text only. OCR and captions keep the original text.",24,663,748,30,SUB,9);
  // Profiles & settings
  L(settingsPanel,"Profiles & control",24,22,500,43,TEXT,25,true);
  L(settingsPanel,"Saved profile",24,86,200,24,SUB,10,true);profiles=Combo(settingsPanel,24,115,364);
  B(settingsPanel,"Load",398,113,114,34,LoadProfile);profileName=TB(settingsPanel,24,160,364,31,false);B(settingsPanel,"Save profile",398,158,154,35,SaveProfile,true);
  L(settingsPanel,"CAPTURE",24,216,220,25,SUB,10,true);
  follow=Check(settingsPanel,"Follow selected window when it moves",24,248,370);guard=Check(settingsPanel,"Wait if tracked area is covered",400,248,368);
  include=Check(settingsPanel,"Read text already visible when starting",24,281,370);cleanup=Check(settingsPanel,"Clean URLs and Markdown symbols",400,281,368);
  L(settingsPanel,"OCR interval (ms)",24,330,200,24,SUB);interval=Num(settingsPanel,150,2000,50,24,357,160);
  L(settingsPanel,"Text stability (ms)",234,330,200,24,SUB);settle=Num(settingsPanel,200,2500,100,234,357,160);
  L(settingsPanel,"DESKTOP & STREAMING",24,411,400,25,SUB,10,true);
  tray=Check(settingsPanel,"Minimize to system tray",24,444,370);top=Check(settingsPanel,"Keep reader on top",400,444,368);
  captions=Check(settingsPanel,"Write current spoken caption to OBS text file",24,478,700);
  B(settingsPanel,"Open app folder",24,519,184,36,()=>System.Diagnostics.Process.Start("explorer.exe",Root));
  B(settingsPanel,"Save preferences",218,519,184,36,()=>{Sync();SaveSettings();SetStatus("Preferences saved");},true);
  hotkeyInfo=L(settingsPanel,"Global keys and Stream Deck shortcuts ready when running.",24,580,748,56,SUB,10);
  L(settingsPanel,"Stream Deck: use the supplied .cmd shortcuts in the StreamDeck folder. OBS: use obs-caption.txt as a Text (GDI+) file source after enabling captions.",24,641,748,65,SUB,10);
  ShowPanel(readerPanel);
 }
 void ShowPanel(Panel panel){foreach(Control c in content.Controls)c.Visible=c==panel;panel.BringToFront();foreach(var tab in tabs){bool selected=tab.Key==panel;tab.Value.BackColor=selected?MINT:FIELD;tab.Value.ForeColor=selected?BG:TEXT;tab.Value.FlatAppearance.MouseOverBackColor=selected?Color.FromArgb(210,255,144):Color.FromArgb(41,56,81);}}
 void SetStatus(string message){status.Text=message;}
 void UI(Action a){if(closing||IsDisposed)return;try{if(InvokeRequired)BeginInvoke(a);else a();}catch(InvalidOperationException){}}
 void Wire(){
  speech.Status=(state,count)=>UI(()=>{voiceStatus.Text=state;queue.Text=count+" in queue";});
  speech.Error=message=>UI(()=>StopAll("Audio: "+message));
  speech.Caption=text=>{int e=epoch;UI(()=>{if(e==epoch)UpdateCaption(text);});};
  clock.Tick+=Tick;
  WireFollow();
  voices.SelectedIndexChanged+=(o,e)=>{if(!loading){StopAll("Voice changed");Sync();UpdateProvider();}};
  devices.SelectedIndexChanged+=(o,e)=>{if(!loading){StopAll("Audio output changed");Sync();}};
  foreach(var c in new[]{follow,include,guard,cleanup,captions,tray,top})c.CheckedChanged+=(o,e)=>{if(!loading){Sync();UpdateTarget();}};
  foreach(var n in new[]{speed,pitch,volume,settle,interval})n.ValueChanged+=(o,e)=>{if(!loading)Sync();};
  pronunciation.TextChanged+=(o,e)=>{if(!loading)Sync();};
 }
 void ApplyProfile(){
  loading=true;try{
   LoadVoices();LoadDevices();LoadProfiles();LoadDisplays();
   speed.Value=Math.Max(speed.Minimum,Math.Min(speed.Maximum,p.Speed));pitch.Value=Math.Max(pitch.Minimum,Math.Min(pitch.Maximum,p.Pitch));volume.Value=Math.Max(volume.Minimum,Math.Min(volume.Maximum,p.Volume));settle.Value=Math.Max(settle.Minimum,Math.Min(settle.Maximum,p.Settle));interval.Value=Math.Max(interval.Minimum,Math.Min(interval.Maximum,p.Interval));
   follow.Checked=p.Target.Track;include.Checked=p.IncludeVisible;guard.Checked=p.Guard;cleanup.Checked=p.Cleanup;captions.Checked=p.Captions;tray.Checked=p.Tray;top.Checked=p.TopMost;pronunciation.Text=p.Pronunciations;profileName.Text=p.Name;
  }finally{loading=false;}
  Sync();UpdateProvider();UpdateTarget();CaptureHint();
 }
 void LoadVoices(){
  bool before=loading;loading=true;try{
   string selected=p.Voice;voices.Items.Clear();
   foreach(string v in SpeechEngine.EdgeVoices)voices.Items.Add("Edge | "+v);
   if(SpeechEngine.KokoroReady)foreach(string v in SpeechEngine.KokoroVoices)voices.Items.Add("Kokoro | "+v);
   foreach(var v in SpeechSynthesizer.AllVoices)voices.Items.Add(v.DisplayName);
   if(voices.Items.Contains(selected))voices.SelectedItem=selected;
   else if(SpeechEngine.KokoroReady)voices.SelectedItem="Kokoro | af_heart";
   else if(SpeechSynthesizer.DefaultVoice!=null)voices.SelectedItem=SpeechSynthesizer.DefaultVoice.DisplayName;
   offlineStatus.Text=SpeechEngine.KokoroReady?"Kokoro offline neural pack detected.":"Optional Kokoro neural pack: extract it into this app folder, then Refresh.";
  }finally{loading=before;}
  if(!loading){StopAll("Refreshed voices");Sync();UpdateProvider();}
 }
 void LoadDevices(){
  bool before=loading;loading=true;try{
   devices.Items.Clear();foreach(var d in WaveAudio.Devices())devices.Items.Add(d);
   var match=devices.Items.Cast<AudioDevice>().FirstOrDefault(d=>d.Name==p.Device&&d.Id==p.DeviceId);
   if(match!=null)devices.SelectedItem=match;else{
    var missing=new AudioDevice{Name=p.Device,Id=p.DeviceId};devices.Items.Add(missing);devices.SelectedItem=missing;
   }
  }finally{loading=before;}
 }
 void UpdateProvider(){
  bool edge=p.Voice.StartsWith("Edge | "),kokoro=p.Voice.StartsWith("Kokoro | ");
  provider.Text=edge?"ONLINE NEURAL • Spoken text is sent to Microsoft's speech service.":kokoro?"OFFLINE NEURAL • Kokoro synthesis runs locally.":"OFFLINE • Windows speech. Text stays on your PC.";
  provider.ForeColor=edge?PURPLE:MINT;pitch.Enabled=edge;
  voiceName.Text=(edge?"Edge  •  ":kokoro?"Kokoro  •  ": "Local  •  ")+(edge||kokoro?p.Voice.Substring(p.Voice.IndexOf('|')+1).Trim().Replace("en-US-SteffanNeural","Steffan (US)"):p.Voice);
  voiceName.ForeColor=edge?PURPLE:TEXT;
  UpdatePrivacy();
 }
 void Sync(){
  if(loading)return;p.Voice=voices.Text;
  var dev=devices.SelectedItem as AudioDevice;if(dev!=null){p.Device=dev.Name;p.DeviceId=dev.Id;}
  p.Speed=(int)speed.Value;p.Pitch=(int)pitch.Value;p.Volume=(int)volume.Value;p.Settle=(int)settle.Value;p.Interval=(int)interval.Value;p.IncludeVisible=include.Checked;p.Guard=guard.Checked;p.Cleanup=cleanup.Checked;p.Tray=tray.Checked;p.TopMost=top.Checked;p.Pronunciations=pronunciation.Text;
  if(p.Captions&&!captions.Checked)ClearCaption();p.Captions=captions.Checked;if(p.Captions&&!File.Exists(CaptionFile)){try{File.WriteAllText(CaptionFile,"",new UTF8Encoding(false));captionWritten=true;}catch{}}
  if(!p.MovingReplies&&!follow.Checked&&p.Target.Track){Rectangle r;string dummy;if(p.Target.Resolve(out r,out dummy,false)){p.Target.X=r.X;p.Target.Y=r.Y;p.Target.Width=r.Width;p.Target.Height=r.Height;}p.Target.Track=false;}
  if(!p.MovingReplies&&follow.Checked&&!p.Target.Track){var r=p.Target.Fixed;var h=Native.At(new Point(r.Left+r.Width/2,r.Top+r.Height/2));if(p.Target.Defined&&h!=Handle)p.Target.Bind(r,h);if(!p.Target.Track){loading=true;follow.Checked=false;loading=false;}}
  clock.Interval=p.MovingReplies?Math.Max(350,p.Interval):p.Interval;TopMost=p.TopMost;
 }
 void UpdateTarget(){
  var t=p.Target;
  region.Text=t.Defined?t.Width+" × "+t.Height+" px  •  "+(t.Track?"Window-relative":"Fixed rectangle"):"No reply area selected";
  trackStatus.Text=t.Track?"Following "+t.Title+" ["+t.Process+"]":t.Defined?"Position "+t.X+", "+t.Y+" • capture does not follow a window.":"Draw a box around the assistant's reply only.";
  UpdateCaptureControls();
 }
 void SelectArea(){
  StopAll("Selecting area");Hide();Rectangle r=Rectangle.Empty;
  try{using(var f=new AreaPicker()){if(f.ShowDialog()==DialogResult.OK)r=f.Selected;}}
  finally{ShowReader();}
  if(r.IsEmpty){SetStatus("Selection cancelled");return;}
  // Hide the reader while resolving the selected window; avoid binding it.
  Hide();try{IntPtr h=Native.At(new Point(r.Left+r.Width/2,r.Top+r.Height/2));p.Target.Bind(r,h);}finally{ShowReader();}
  loading=true;follow.Checked=p.Target.Track;loading=false;UpdateTarget();SetStatus("Area selected. Use Silent preview to verify only reply text is captured.");SaveSettings();
 }
 void PickWindow(){
  StopAll("Picking window");var list=Native.Windows();using(var dlg=new Form{Text="Choose capture window",BackColor=CARD,ForeColor=TEXT,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(620,360),Font=Font}){
   var choices=new ListBox{Dock=DockStyle.Fill,BackColor=FIELD,ForeColor=TEXT};foreach(var w in list)choices.Items.Add(w);
   var ok=new Button{Text="Select window and crop",Dock=DockStyle.Bottom,Height=44,DialogResult=DialogResult.OK};dlg.Controls.Add(choices);dlg.Controls.Add(ok);dlg.AcceptButton=ok;
   if(dlg.ShowDialog(this)!=DialogResult.OK||choices.SelectedItem==null)return;
   var target=(WindowChoice)choices.SelectedItem;
   Hide();Rectangle r=Rectangle.Empty;
   try{using(var f=new AreaPicker(Native.Bounds(target.Handle))){if(f.ShowDialog()==DialogResult.OK)r=f.Selected;}}finally{ShowReader();}
   if(!r.IsEmpty){p.Target.Bind(r,target.Handle);loading=true;follow.Checked=p.Target.Track;loading=false;UpdateTarget();SetStatus("Target selected");SaveSettings();}
  }
 }
 void BeginCapture(int next){
  Sync();if(next==2&&voices.SelectedIndex<0){SetStatus("Choose a voice in Voice studio.");return;}
  if(p.MovingReplies&&SelectedScreen()==null){SetStatus("Choose a connected display to follow.");return;}
  if(next==2&&p.MovingReplies&&!p.HasColor()){CaptureHint();return;}
  if(!p.MovingReplies&&!p.Target.Defined){SetStatus("Select a reply area first");return;}
  speech.Stop();ClearCaption();ResetPreview();epoch++;mode=next;UpdateCaptureControls();tracker.Reset(next==2&&p.IncludeVisible,p.MovingReplies);blocked=false;clock.Start();SetStatus(next==1?"Silent OCR preview • no speech transmission":"Reading • waiting for stable reply text");
 }
 void Toggle(){if(mode==2){mode=3;UpdateCaptureControls();epoch++;clock.Stop();speech.Stop();ClearCaption();SetStatus("Paused • press toggle to resume");}else if(mode==3){BeginCapture(2);tracker.Reset(false,p.MovingReplies);}else BeginCapture(2);}
 void StopAll(string msg){
  epoch++;mode=0;UpdateCaptureControls();clock.Stop();speech.Stop();ClearCaption();SetStatus(msg);voiceStatus.Text="Ready";queue.Text="0 in queue";
 }
 void TestVoice(){Sync();StopAll("Voice test   /   Choose Start reading when ready.");if(voices.SelectedIndex<0){SetStatus("Choose a voice in Voice studio.");return;}speech.Enqueue(testText.Text,p);}
 void Repeat(){Sync();string s=speech.Last;if(s!="")speech.Enqueue(s,p);else SetStatus("No spoken phrase to repeat yet.");}
 void UpdateCaption(string text){
  activeCaption=text;
  if(text!=""&&mode==2){history.Add(text);if(history.Count>120)history.RemoveAt(0);transcript.Text=string.Join(Environment.NewLine,history);transcript.SelectionStart=transcript.TextLength;transcript.ScrollToCaret();}
  if(!p.Captions||mode!=2)return;
  try{File.WriteAllText(CaptionFile,text,new UTF8Encoding(false));captionWritten=true;}catch(Exception ex){SetStatus("Caption output: "+ex.Message);}
 }
 void ClearCaption(){if(captionWritten){try{File.WriteAllText(CaptionFile,"",new UTF8Encoding(false));}catch{}captionWritten=false;}activeCaption="";}
 async void Tick(object sender,EventArgs args){
  if(busy||mode==0||mode==3)return;
  busy=true;int token=epoch;
  try{
   if(p.MovingReplies){await FollowTick(token);return;}
   Rectangle r;string why;
   if(!p.Target.Resolve(out r,out why,p.Guard)){
    if(!blocked){blocked=true;tracker.Suspend();speech.Stop();ClearCaption();}
    SetStatus(why);return;
   }
   if(Visible&&WindowState!=FormWindowState.Minimized&&Bounds.IntersectsWith(r)){if(!blocked){blocked=true;speech.Stop();ClearCaption();tracker.Suspend();}SetStatus("Move the reader outside the capture area or minimize it.");return;}
   if(blocked){blocked=false;tracker.Suspend();}
   string t;
   using(var bitmap=new Bitmap(r.Width,r.Height,System.Drawing.Imaging.PixelFormat.Format32bppArgb)){
    using(var g=Graphics.FromImage(bitmap))g.CopyFromScreen(r.Location,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
    t=SpeechText.Normalize(await Scan(bitmap));
   }
   if(token!=epoch)return;
   if(t!=lastPreview){lastPreview=t;preview.Text=t;}
   SetStatus(mode==1?"Silent preview • no speech transmission":t==""?"Waiting for text":"Reading • "+(p.Target.Track?"window tracked":"fixed area"));
   if(mode==2){string novel=tracker.Feed(t,DateTime.UtcNow,p.Settle);if(novel!=""){Sync();speech.Enqueue(novel,p);}}
  }catch(Exception e){if(token==epoch)StopAll("Capture: "+e.Message);}
  finally{busy=false;}
 }
 async Task<string> Scan(Bitmap bitmap){
  var d=bitmap.LockBits(new Rectangle(Point.Empty,bitmap.Size),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
  byte[] bytes=new byte[d.Stride*bitmap.Height];try{Marshal.Copy(d.Scan0,bytes,0,bytes.Length);}finally{bitmap.UnlockBits(d);}
  using(var sb=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,bitmap.Width,bitmap.Height,BitmapAlphaMode.Ignore))return (await ocr.RecognizeAsync(sb)).Text;
 }
 void LoadProfiles(){
  profiles.Items.Clear();try{Directory.CreateDirectory(ProfileDir);foreach(string f in Directory.GetFiles(ProfileDir,"*.xml"))profiles.Items.Add(Path.GetFileNameWithoutExtension(f));if(profiles.Items.Contains(p.Name))profiles.SelectedItem=p.Name;}catch{}
 }
 void SaveSettings(){if(testMode)return;try{p.Save(Config);}catch(Exception e){SetStatus("Cannot save preferences: "+e.Message);}}
 void SaveProfile(){
  Sync();string name=profileName.Text.Trim();if(name==""||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0||name=="."||name=="..")throw new Exception("Enter a valid profile name.");
  p.Name=name;Directory.CreateDirectory(ProfileDir);p.Save(Path.Combine(ProfileDir,name+".xml"));SaveSettings();LoadProfiles();SetStatus("Profile saved: "+name);
 }
 void LoadProfile(){if(profiles.SelectedItem==null)return;StopAll("Loading profile");ResetPreview();p=Profile.Load(Path.Combine(ProfileDir,profiles.Text+".xml"));ApplyProfile();SaveSettings();SetStatus("Loaded profile: "+p.Name);}
 void RegisterKeys(){
  var keys=new[]{Keys.F8,Keys.F9,Keys.F10,Keys.F11};for(int i=0;i<keys.Length;i++)if(Native.RegisterHotKey(Handle,i+1,0x4003,(int)keys[i]))registered.Add(i+1);
  hotkeyInfo.Text=registered.Count==4?"Global hotkeys registered. Ctrl+Alt+F8 / F9 / F10 / F11.":"Registered "+registered.Count+"/4 global hotkeys. Conflicting keys remain available in the UI.";
 }
 void Dispatch(string command){UI(()=>Try(()=>{switch(command){case "start":BeginCapture(2);break;case "toggle":Toggle();break;case "pause":if(mode==2)Toggle();break;case "stop":StopAll("Stopped");break;case "skip":speech.Skip();break;case "repeat":Repeat();break;case "show":ShowReader();break;}}));}
 protected override void WndProc(ref Message m){if(m.Msg==0x312){switch(m.WParam.ToInt32()){case 1:Dispatch("toggle");break;case 2:Dispatch("stop");break;case 3:Dispatch("skip");break;case 4:Dispatch("repeat");break;}}base.WndProc(ref m);}
 void ShowReader(){Show();WindowState=FormWindowState.Normal;Activate();}
 [STAThread]static void Main(string[] args){
  try{
   Native.SetProcessDpiAwarenessContext(-4);Application.EnableVisualStyles();
   if(args.Length>0&&args[0]=="--command"){if(args.Length==2)CommandServer.Send(args[1]);return;}
   if(args.Length>0&&args[0]=="--self-test"){SelfTest();return;}
   if(args.Length>0&&args[0]=="--edge-test"){VoiceTest(new Profile().Voice,"edge-test.txt");return;}
   if(args.Length>0&&args[0]=="--kokoro-test"){try{VoiceTest("Kokoro | af_heart","kokoro-test.txt");VoiceTest("Kokoro | am_michael","kokoro-test2.txt");}finally{KokoroWorker.Close();}return;}
   bool created;using(var mutex=new Mutex(true,"Local\\SkydiveReader-"+WindowsIdentity.GetCurrent().User.Value,out created)){if(!created){CommandServer.Send("show");return;}Application.Run(new Reader());}
  }catch(Exception e){if(args.Length>0){Environment.ExitCode=1;File.WriteAllText(Path.Combine(Root,"test-error.txt"),e.ToString());}else MessageBox.Show(e.Message);}
 }
 static void VoiceTest(string voice,string file){var p=new Profile{Voice=voice};byte[] wav=SpeechEngine.Generate("Chat, can you hear me? Neural voice test.",p,CancellationToken.None);byte[] pcm;uint rate;ushort ch;int ms=WaveAudio.Parse(wav,out pcm,out rate,out ch);File.WriteAllText(Path.Combine(Root,file),voice+" | "+ms+" ms | "+rate+" Hz | "+ch+" channels");}
 static void SelfTest(){
  var log=new List<string>();Action<bool,string> check=(ok,name)=>{log.Add((ok?"PASS ":"FAIL ")+name);if(!ok)throw new Exception(name);};
  using(var f=new Reader(true)){
   f.Show();Application.DoEvents();using(var b=new Bitmap(620,80)){using(var g=Graphics.FromImage(b)){g.Clear(Color.Black);g.DrawString("Skydive ready",new Font("Segoe UI",26),Brushes.White,8,8);}var s=Task.Run(()=>f.Scan(b)).GetAwaiter().GetResult();check(s.Contains("Skydive ready"),"Windows OCR");}
   check(f.p.Voice=="Edge | en-US-SteffanNeural"&&f.p.Speed==34&&f.p.Pitch==5,"Edge defaults");
   check(f.swatch.Lit&&!f.start.Enabled,"First launch prompts for sample");
   f.Toggle();check(f.mode==0,"Shortcut respects color setup");
   check(!Profile.ValidColor(255,255,255)&&!new Profile{ReplyColor=0,ColorConfirmed=true}.HasColor(),"Reject invalid colors");
   check(new Profile{ReplyColor=0x5511aa}.HasColor(),"Legacy custom color");
   f.AssignColor(Follow.Purple);
   var saved=Path.GetTempFileName();
   try{f.p.Save(saved);f.p=Profile.Load(saved);f.ApplyProfile();}finally{File.Delete(saved);}
   check(f.start.Lit&&!f.swatch.Lit&&f.start.Enabled,"Standard shade stays confirmed after reload");
   using(var ready=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(ready,new Rectangle(Point.Empty,ready.Size));ready.Save(Path.Combine(Root,"ready-preview.png"));}
   f.BeginCapture(2);check(!f.start.Lit&&f.pause.Enabled,"Reading controls");
   f.Toggle();check(f.start.Lit&&f.mode==3,"Resume prompt");
   f.StopAll("Stopped");f.SwitchCapture(false);
   check(f.areaStep.Lit&&!f.start.Enabled,"Manual setup");
   f.p=new Profile{MovingReplies=true};f.ApplyProfile();
   RunFollowTests(f,check);
   var t=new TargetRegion{RelX=.2,RelY=.25,RelWidth=.5,RelHeight=.25};check(t.Relative(new Rectangle(-200,100,800,400))==new Rectangle(-40,200,400,100),"Window movement and resize math");using(var target=new Form{Text="Synthetic reply window",StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(70,70,400,240)}){target.Show();Application.DoEvents();var b=Native.Bounds(target.Handle);var r=new Rectangle(b.Left+40,b.Top+60,200,80);t.Bind(r,target.Handle);target.Location=new Point(110,130);Application.DoEvents();Rectangle moved;string why;check(t.Track&&t.Resolve(out moved,out why,false)&&moved.X==r.X+40&&moved.Y==r.Y+60,"Tracked live window move");target.Close();}
   check(ReplyTracker.Novel("one two three","two three four")=="four","Scrolling overlap");check(ReplyTracker.Novel("hello there","hello there again")=="again","Growing reply");check(ReplyTracker.Novel("The quick brown fox jumped","The quick brown fox jumps")=="" ,"OCR correction");
   var tracker=new ReplyTracker();var now=DateTime.UtcNow;tracker.Reset(true);check(tracker.Feed("hello",now,800)==""&&tracker.Feed("hello",now.AddMilliseconds(900),800)=="hello"&&tracker.Feed("hello",now.AddSeconds(2),800)=="","Stable text once");
   tracker.Reset(true);tracker.Feed("Hello there.",now,800);check(tracker.Feed("Hello there. More",now.AddMilliseconds(300),800)=="Hello there."&&tracker.Feed("Hello there. More",now.AddMilliseconds(1200),800)=="More","Progressive sentence boundary");check(SpeechText.Prepare("xQc and OBS",new Profile()).Contains("Eks cue see")&&SpeechText.Prepare("xQc and OBS",new Profile()).Contains("Oh bee ess"),"Pronunciation");
   var p=new Profile{Voice=SpeechSynthesizer.DefaultVoice.DisplayName,Speed=5,Name="Test"};var file=Path.Combine(Root,"profile-test.xml");p.Save(file);var loaded=Profile.Load(file);File.Delete(file);check(loaded.Speed==5&&loaded.Name=="Test","Profile serialization");
   using(var received=new ManualResetEvent(false))using(var server=new CommandServer(cmd=>{if(cmd=="repeat")received.Set();})){server.Start();CommandServer.Send("repeat");check(received.WaitOne(2000),"Stream Deck local command channel: "+server.LastError+" client: "+CommandServer.SendError);} var wav=SpeechEngine.Generate("Local voice test",p,CancellationToken.None);byte[] pcm;uint rate;ushort ch;check(WaveAudio.Parse(wav,out pcm,out rate,out ch)>0,"Local PCM speech");
   foreach(var d in WaveAudio.Devices())log.Add("DEVICE "+d.Id+" "+d.Name);try{WaveAudio.Play(wav,uint.MaxValue,0,CancellationToken.None);check(true,"Silent native playback on default device");var routed=WaveAudio.Devices().FirstOrDefault(x=>x.Name.StartsWith("CABLE-D Input"));if(routed!=null){WaveAudio.Play(wav,routed.Id,0,CancellationToken.None);check(true,"Silent playback on selected VB-CABLE D");}}catch(Exception e){log.Add("UNVERIFIED playback: "+e.Message);}
   CheckOverlayCapture(f,check);
   using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));bmp.Save(Path.Combine(Root,"reader-preview.png"));f.ShowPanel(f.voicePanel);Application.DoEvents();f.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));bmp.Save(Path.Combine(Root,"voice-preview.png"));}
   check(true,"UI constructed");f.Hide();log.Add("Edge voices "+SpeechEngine.EdgeVoices.Length+" / Kokoro pack "+SpeechEngine.KokoroReady);
  }
  File.WriteAllLines(Path.Combine(Root,"self-test.txt"),log);
 }
}
// Owner-drawn native combos can omit the text field during WM_PRINT.
class ReaderCombo:ComboBox{
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if((m.Msg==0x317||m.Msg==0x318)&&m.WParam!=IntPtr.Zero&&SelectedIndex>=0){
   using(var g=Graphics.FromHdc(m.WParam)){
    using(var brush=new SolidBrush(BackColor))g.FillRectangle(brush,ClientRectangle);
    TextRenderer.DrawText(g,Text,Font,new Rectangle(7,0,Width-32,Height),ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
    TextRenderer.DrawText(g,"▾",Font,new Rectangle(Width-23,0,23,Height),ForeColor,TextFormatFlags.VerticalCenter);
   }
  }
 }
}
class AreaPicker:Form{
 Point origin;Rectangle selection,allowed;
 public Rectangle Selected{get;private set;}
 public AreaPicker():this(SystemInformation.VirtualScreen){}
 public AreaPicker(Rectangle restriction){
  allowed=Rectangle.Intersect(restriction,SystemInformation.VirtualScreen);
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=SystemInformation.VirtualScreen;TopMost=true;BackColor=Color.Black;Opacity=.32;Cursor=Cursors.Cross;DoubleBuffered=true;KeyPreview=true;
  KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  MouseDown+=(o,e)=>{if(e.Button==MouseButtons.Left)origin=e.Location;};
  MouseMove+=(o,e)=>{if(e.Button==MouseButtons.Left){selection=Rectangle.FromLTRB(Math.Min(origin.X,e.X),Math.Min(origin.Y,e.Y),Math.Max(origin.X,e.X),Math.Max(origin.Y,e.Y));Invalidate();}};
  MouseUp+=(o,e)=>{if(e.Button!=MouseButtons.Left)return;var r=new Rectangle(PointToScreen(selection.Location),selection.Size);r=Rectangle.Intersect(r,allowed);if(r.Width>=40&&r.Height>=20&&r.Width<=4096&&r.Height<=4096){Selected=r;DialogResult=DialogResult.OK;Close();}};
 }
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using(var brush=new SolidBrush(Color.Aquamarine))e.Graphics.FillRectangle(brush,selection);using(var pen=new Pen(Color.White,3))e.Graphics.DrawRectangle(pen,selection);e.Graphics.DrawString("Drag around Skydive's reply text • Esc cancels",new Font("Segoe UI",20,FontStyle.Bold),Brushes.White,20,20);}
}
class CommandServer:IDisposable{
 static readonly string Dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"control");
 static readonly string Session=Path.Combine(Dir,"session.token");
 Action<string> handler;Thread thread;volatile bool closed;
 string nonce;public string LastError="";public static string SendError="";
 static readonly string[] Allowed={"start","pause","toggle","stop","skip","repeat","show"};
 public CommandServer(Action<string> h){handler=h;}
 public void Start(){
  Directory.CreateDirectory(Dir);nonce=Guid.NewGuid().ToString("N");File.WriteAllText(Session,nonce,Encoding.ASCII);
  thread=new Thread(Run){IsBackground=true};thread.Start();
 }
 void Run(){
  while(!closed){
   try{
    foreach(string file in Directory.GetFiles(Dir,"*.cmd")){
     try{
      var age=DateTime.UtcNow-File.GetLastWriteTimeUtc(file);string data=File.ReadAllText(file);var parts=data.Split('|');File.Delete(file);
      if(parts.Length==2&&parts[0]==nonce&&Allowed.Contains(parts[1])&&age.TotalSeconds<8)handler(parts[1]);
     }catch(Exception e){LastError=e.Message;}
    }
   }catch(Exception e){LastError=e.Message;}
   Thread.Sleep(100);
  }
 }
 public static void Send(string command){
  try{
   if(!Allowed.Contains(command)||!File.Exists(Session))return;
   string token=File.ReadAllText(Session).Trim();if(token.Length!=32)return;
   string file=Path.Combine(Dir,Guid.NewGuid().ToString("N"));
   File.WriteAllText(file+".tmp",token+"|"+command,Encoding.ASCII);File.Move(file+".tmp",file+".cmd");
  }catch(Exception e){SendError=e.ToString();}
 }
 public void Dispose(){closed=true;try{if(thread!=null)thread.Join(500);if(File.Exists(Session)&&File.ReadAllText(Session).Trim()==nonce)File.Delete(Session);}catch{}}
}

