using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

partial class Reader {
 // Exercise the actual layered-window capture path on an owned test surface.
 static void CheckOverlayCapture(Reader reader,Action<bool,string> check){
  var work=Screen.FromControl(reader).WorkingArea;
  using(var overlay=new Form{ShowInTaskbar=false,FormBorderStyle=FormBorderStyle.None,TopMost=true,
   StartPosition=FormStartPosition.Manual,ClientSize=new Size(460,135),BackColor=Color.FromArgb(30,32,44)}){
   var key=Color.FromArgb(255,Color.FromArgb(Follow.Purple));
   overlay.Location=new Point(work.Left+50,work.Top+50);
   overlay.Paint+=(o,e)=>DrawReply(e.Graphics,new Rectangle(25,31,408,68),"JUICE: It works.",key);
   overlay.Opacity=0.99;
   overlay.Show();
   foreach(var location in new[]{new Point(work.Left+40,work.Top+40),new Point(work.Right-510,work.Bottom-170)}){
    overlay.Location=location;overlay.Refresh();Application.DoEvents();
    var bounds=overlay.RectangleToScreen(overlay.ClientRectangle);
    string text="";
    // Give DWM time to present the new frame before accepting its pixels.
    for(int retry=0;retry<15&&text=="";retry++){
     System.Threading.Thread.Sleep(75);Application.DoEvents();
     if(!Native.OnTop(overlay.Handle,bounds))continue;
     using(var capture=Follow.Capture(bounds)){
      Color sample=capture.GetPixel(37,50);
      if(Math.Abs(sample.B-key.B)>20||Math.Abs(sample.R-key.R)>20)continue;
      text=Task.Run(()=>Follow.Read(capture,key,reader.Scan)).GetAwaiter().GetResult().Text;
     }
    }
    check(text=="It works.","Layered desktop overlay at "+location);
   }
   overlay.Close();
  }
 }
 // Uses the same detector, crop, OCR, tag parser, and deduplicator as live mode.
 // The frames below are rendered directly into in-memory bitmaps.
 static void DrawReply(Graphics g,Rectangle rect,string text,Color key){
  using(var b=new SolidBrush(key))g.FillRectangle(b,rect);
  g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
  using(var font=new Font("Segoe UI",23,FontStyle.Regular,GraphicsUnit.Pixel))
   g.DrawString(text,font,Brushes.White,rect.X+16,rect.Y+15);
 }
 static void RunFollowTests(Reader reader,Action<bool,string> check){
  Color key=Color.FromArgb(255,Color.FromArgb(Follow.Purple));
  check(Follow.Parse("JUICE: Perfect.")=="Perfect."&&Follow.Parse("JU1CE: Nice")=="Nice"&&Follow.Parse("Unrelated JUICE: ignored")==""&&Follow.Parse("JUICE:")=="","Tag validation");
  check(reader.p.MovingReplies&&reader.p.Display!=""&&reader.previewBtn.Enabled&&!reader.start.Enabled,"First run display selection");
  if(SpeechEngine.KokoroReady)check(reader.p.Voice=="Edge | en-US-SteffanNeural","Steffan selected with Kokoro installed");
  reader.SwitchCapture(false);check(!reader.p.MovingReplies&&!reader.start.Enabled,"Manual mode requires a crop");
  reader.SwitchCapture(true);
  var tracker=new ReplyTracker();tracker.Reset(false,true);
  var now=DateTime.UtcNow;
  using(var image=new Bitmap(1240,730,PixelFormat.Format32bppRgb)){
   Func<FollowFrame> scan=()=>Task.Run(()=>Follow.Read(image,key,reader.Scan)).GetAwaiter().GetResult();
   using(var g=Graphics.FromImage(image)){
    g.Clear(Color.FromArgb(35,42,52));
    DrawReply(g,new Rectangle(400,200,410,64),"Another window",key);
    DrawReply(g,new Rectangle(400,300,450,64),"JUICE: Wrong color",Color.Teal);
   }
   var idle=scan();
   check(idle.Text==""&&!idle.Ambiguous,"Ignore unrelated text and wrong color");
   tracker.Feed(idle.Text,now,500);
   var first=new Rectangle(40,52,385,66);
   using(var g=Graphics.FromImage(image))DrawReply(g,first,"JUICE: Ready to play.",key);
   var a=scan();
   check(a.Text=="Ready to play."&&a.Box.IntersectsWith(first),"Tagged OCR near top left: "+a.Text);
   tracker.Feed(a.Text,now,500);
   check(tracker.Feed(a.Text,now.AddMilliseconds(600),500)==a.Text,"First reply after empty screen");
   for(int i=0;i<8;i++)tracker.Feed("",now.AddSeconds(i+1),500);
   var second=new Rectangle(704,610,510,68);
   using(var g=Graphics.FromImage(image)){g.Clear(Color.White);DrawReply(g,second,"JUICE: Ready to play.",Color.FromArgb(96,24,180));}
   var b=scan();
   check(b.Text==a.Text&&b.Box.IntersectsWith(second),"Same reply after move and color shift");
   tracker.Feed(b.Text,now.AddSeconds(10),500);
   check(tracker.Feed(b.Text,now.AddSeconds(11),500)=="","No replay after disappearance and move");
   using(var g=Graphics.FromImage(image))DrawReply(g,second,"JUICE: Ready to play. Go again.",key);
   var expanded=scan();
   tracker.Feed(expanded.Text,now.AddSeconds(12),500);
   check(tracker.Feed(expanded.Text,now.AddSeconds(13),500)=="Go again.","Speak just the new continuation");
   using(var g=Graphics.FromImage(image))DrawReply(g,first,"JUICE: Next game.",key);
   var conflict=scan();
   check(conflict.Ambiguous&&conflict.Text=="","Pause on two simultaneous tagged replies");
   using(var g=Graphics.FromImage(image)){g.Clear(Color.Black);DrawReply(g,new Rectangle(213,258,419,106),"JUICE: Next game.\nWe go again.",key);}
   var next=scan();
   check(next.Text=="Next game. We go again.","Multiline relocated reply: "+next.Text);
   tracker.Feed(next.Text,now.AddSeconds(14),500);
   check(tracker.Feed(next.Text,now.AddSeconds(15),500)==next.Text,"Speak a different reply after relocation");
  }
 }
}
