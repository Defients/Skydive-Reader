using System.Drawing.Drawing2D;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Reader {
 Panel autoCard,manualCard;
 Button autoMode,manualMode,standard;
 StepButton swatch,copySetup,areaStep;
 Label colorLabel,setupHelp,playLabel;
 StepButton Step(Control parent,string text,int x,int y,int width,Action action){
  var b=Add(parent,new StepButton{Text=text,BackColor=CARD,Font=new Font("Segoe UI",12,FontStyle.Bold),Cursor=Cursors.Hand},x,y,width,56);
  b.Click+=(o,e)=>Try(action);
  return b;
 }
 sealed class StepButton:Button {
  public bool Lit,PlayIcon;
  bool hover;
  public StepButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;DoubleBuffered=true;}
  public void Light(bool on){Lit=on;Invalidate();}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
  static GraphicsPath Round(Rectangle rect,int d){
   var path=new GraphicsPath();
   path.AddArc(rect.Left,rect.Top,d,d,180,90);
   path.AddArc(rect.Right-d,rect.Top,d,d,270,90);
   path.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);
   path.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);
   path.CloseFigure();return path;
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(BackColor);
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   var rect=Rectangle.Inflate(ClientRectangle,-7,-7);
   if(Lit)for(int i=6;i>0;i--){
    using(var halo=Round(Rectangle.Inflate(rect,i,i),20+2*i))
    using(var pen=new Pen(Color.FromArgb((7-i)*10,MINT),2))g.DrawPath(pen,halo);
   }
   Color left=Lit?(hover?Color.White:Color.FromArgb(212,255,129)):Enabled&&hover?Color.FromArgb(60,74,89):FIELD;
   Color right=Lit?Color.FromArgb(89,239,182):FIELD;
   Color ink=Lit?BG:Enabled?TEXT:SUB;
   using(var shape=Round(rect,20))
   using(var fill=new System.Drawing.Drawing2D.LinearGradientBrush(rect,left,right,16f))
   using(var edge=new Pen(Focused?Color.White:Lit?MINT:Color.FromArgb(65,77,91),Focused?2:1)){
    g.FillPath(fill,shape);g.DrawPath(edge,shape);
   }
   var label=rect;
   if(PlayIcon){
    int x=rect.Left+rect.Width/9,y=rect.Top+rect.Height/2;
    using(var brush=new SolidBrush(ink))g.FillPolygon(brush,new[]{new Point(x,y-8),new Point(x+13,y),new Point(x,y+8)});
    label.X+=23;label.Width-=23;
   }
   TextRenderer.DrawText(g,Text,Font,label,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
  }
 }
 Label liveLabel,privacy,voiceName;
 ComboBox display;
 string[] displays;
 void WireFollow(){
  display.SelectedIndexChanged+=(o,e)=>{
   if(loading||display.SelectedIndex<0)return;
   StopAll("Display changed");
   p.Display=displays[display.SelectedIndex];
   ResetPreview();UpdateCaptureControls();CaptureHint();SaveSettings();
  };
  display.DropDown+=(o,e)=>{loading=true;try{LoadDisplays();}finally{loading=false;}UpdateCaptureControls();};
 }
 void LoadDisplays(){
  var screens=Screen.AllScreens.OrderByDescending(s=>s.Primary).ToArray();
  displays=screens.Select(s=>s.DeviceName).ToArray();
  display.Items.Clear();
  for(int i=0;i<screens.Length;i++){
   var s=screens[i];
   display.Items.Add("Display "+s.DeviceName.Replace(@"\\.\DISPLAY","")+"   /   "+s.Bounds.Width+" × "+s.Bounds.Height+(s.Primary?"   •   Main":""));
  }
  if(string.IsNullOrEmpty(p.Display)&&screens.Length>0)p.Display=displays[0];
  display.SelectedIndex=Array.IndexOf(displays,p.Display);
 }
 Screen SelectedScreen(){return Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==p.Display);}
 void ResetPreview(){lastPreview=preview.Text="";}
 void UpdatePrivacy(){
  bool online=p.Voice.StartsWith("Edge | ");
  privacy.Text=(p.MovingReplies?"Monitors the selected display. ":"Reads visible pixels in your crop. ")+(online?"Edge sends speech text to Microsoft. Preview stays local.":"Voice and preview stay on this PC.");
  privacy.ForeColor=online?PURPLE:SUB;
 }
 void UpdateCaptureControls(){
  bool auto=p.MovingReplies;
  autoCard.Visible=auto;manualCard.Visible=!auto;
  autoMode.BackColor=auto?MINT:FIELD;manualMode.BackColor=auto?FIELD:MINT;
  autoMode.ForeColor=auto?BG:TEXT;manualMode.ForeColor=auto?TEXT:BG;
  autoMode.FlatAppearance.MouseOverBackColor=auto?MINT:Color.FromArgb(54,62,74);
  manualMode.FlatAppearance.MouseOverBackColor=auto?Color.FromArgb(54,62,74):MINT;
  bool screen=SelectedScreen()!=null,confirmed=p.HasColor();
  bool ready=auto?screen&&confirmed:p.Target.Defined;
  bool idle=mode==0||mode==1;
  colorLabel.Text=confirmed?"COLOR   /   #"+p.ReplyColor.ToString("X6"):"01   /   REPLY COLOR";
  colorLabel.ForeColor=confirmed?MINT:SUB;
  swatch.Text=confirmed?"Resample color":"Sample color";
  swatch.Enabled=standard.Enabled=screen;
  swatch.Light(auto&&screen&&!confirmed&&idle);
  areaStep.Light(!auto&&!ready&&idle);
  setupHelp.Text="Paste into Skydive once per session.";
  Panel host=auto?autoCard:manualCard;
  if(start.Parent!=host){start.Parent=host;playLabel.Parent=host;}
  playLabel.ForeColor=ready?MINT:SUB;
  start.Text=mode==2?"Reading":mode==3?"Resume reading":"Start reading";
  start.Enabled=ready&&mode!=2;
  start.Light(start.Enabled);
  pause.Enabled=mode==2||mode==3;
  pause.Text=mode==3?"Resume":"Pause";
  previewBtn.Enabled=mode!=1&&(auto?screen:p.Target.Defined);
  follow.Enabled=guard.Enabled=!auto;
  liveLabel.Text=auto?"REPLY PREVIEW":"AREA PREVIEW";
  UpdatePrivacy();
 }
 void CaptureHint(){
  if(!p.MovingReplies)SetStatus(p.Target.Defined?"Area ready. Start reading or check Silent preview.":"Select the area containing the reply.");
  else if(SelectedScreen()==null)SetStatus("Display unavailable. Choose another display.");
  else SetStatus(p.HasColor()?"Color ready. Start reading to hear new JUICE: replies.":"Sample the purple background of a Skydive reply, or use standard purple.");
 }
 void SwitchCapture(bool auto){
  if(p.MovingReplies==auto)return;
  StopAll("Changing capture mode");ResetPreview();p.MovingReplies=auto;
  Sync();UpdateTarget();CaptureHint();SaveSettings();
 }
 void CopySetup(){
  Clipboard.SetText(Follow.Setup);
  SetStatus("Setup copied. Paste it into Skydive and send it."+(p.HasColor()?"":" Then sample the purple box."));
 }
 void AssignColor(int rgb){
  StopAll("Setting reply color");ResetPreview();
  p.ReplyColor=rgb;p.ColorConfirmed=true;
  UpdateCaptureControls();CaptureHint();SaveSettings();
 }
 void SampleColor(){
  StopAll("Selecting reply color");ResetPreview();
  var screen=SelectedScreen();
  if(screen==null){SetStatus("Choose a connected display first.");return;}
  int chosen=0;
  Hide();
  try{
   using(var frame=Follow.Capture(screen.Bounds))
   using(var picker=new Form{FormBorderStyle=FormBorderStyle.None,StartPosition=FormStartPosition.Manual,
    Bounds=screen.Bounds,AutoScaleMode=AutoScaleMode.None,BackgroundImage=frame,BackgroundImageLayout=ImageLayout.None,
    Cursor=Cursors.Cross,KeyPreview=true,TopMost=true,ShowInTaskbar=false}){
    picker.Shown+=(o,e)=>picker.Bounds=screen.Bounds;
    picker.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Escape)picker.Close();};
    picker.Paint+=(o,e)=>{
     var label="Click the purple background away from the letters.     Esc cancels";
     TextRenderer.DrawText(e.Graphics,label,Font,new Point(18,15),Color.White,BG);
    };
    picker.MouseDown+=(o,e)=>{
     if(e.Button!=MouseButtons.Left){picker.Close();return;}
     if(e.X<0||e.Y<0||e.X>=frame.Width||e.Y>=frame.Height)return;
     Color sample=frame.GetPixel(e.X,e.Y);
     if(Profile.ValidColor(sample.R,sample.G,sample.B)){
      chosen=sample.ToArgb()&0xffffff;picker.DialogResult=DialogResult.OK;
     }else picker.DialogResult=DialogResult.Abort;
     picker.Close();
    };
    var result=picker.ShowDialog();
    if(result==DialogResult.OK)AssignColor(chosen);
    else SetStatus(result==DialogResult.Abort?"Pick a deep purple pixel inside the reply box.":"Color selection canceled.");
    picker.BackgroundImage=null;
   }
  }finally{ShowReader();UpdateCaptureControls();}
 }
 async Task FollowTick(int token){
  var screen=SelectedScreen();
  if(screen==null){StopAll("Display disconnected. Choose a display to resume.");ResetPreview();UpdateCaptureControls();return;}
  var bounds=screen.Bounds;
  var color=Color.FromArgb(255,Color.FromArgb(p.ReplyColor));
  var result=await Task.Run(async ()=>{
   using(var frame=Follow.Capture(bounds)){
    return await Follow.Read(frame,color,Scan).ConfigureAwait(false);
   }
  });
  if(token!=epoch||closing)return;
  var current=SelectedScreen();
  if(current==null||current.Bounds!=bounds){StopAll("Display layout changed. Check the display and restart.");ResetPreview();return;}
  if(result.Text!=lastPreview)lastPreview=preview.Text=result.Text;
  string state=mode==1?"Silent preview":"Reading";
  if(result.Ambiguous){
   if(!blocked){speech.Stop();ClearCaption();blocked=true;}
   tracker.Feed("",DateTime.UtcNow,p.Settle);
   SetStatus(result.Status);return;
  }
  blocked=false;
  SetStatus(state+"   /   "+result.Status);
  if(mode==2){
   string added=tracker.Feed(result.Text,DateTime.UtcNow,p.Settle);
   if(added!=""){Sync();speech.Enqueue(added,p);}
  }
 }
}
