using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

// A visible, tagged overlay is the only speech source in Follow mode.
// No desktop-wide OCR, UI-tree scraping, or fallback to unmarked content.
internal sealed class FollowFrame {
 public string Text = "", Status = "";
 public Rectangle Box;
 public bool Ambiguous;
}

internal static class Follow {
 public const int Purple = 0x5712AF;
 public const string Setup = "For this Skydive session, show each on-screen reply in one solid, opaque purple (#5712AF) rectangle with white text. Use large text (at least 22 px) and generous padding. Always begin the text in that same box with JUICE: followed by the reply. Use this style only for your replies. Keep each box on screen for at least 5 seconds. Clear the previous box before showing a new one. Start with a box saying JUICE: Chat, can you hear me?";
 static readonly Regex Tag = new Regex(@"^\s*J\s*U\s*[I1l]\s*C\s*E(?:\s*[:：;.\-–—]\s*|\s+)(.+)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 public static string Parse(string text){
  var m=Tag.Match(SpeechText.Normalize(text));
  return m.Success ? m.Groups[1].Value.Trim() : "";
 }

 [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
 [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
 [DllImport("gdi32.dll",SetLastError=true)] static extern bool BitBlt(IntPtr dst,int x,int y,int width,int height,IntPtr src,int sx,int sy,uint op);

 // CAPTUREBLT includes layered windows. Keep the desktop bitmap in memory only.
 public static Bitmap Capture(Rectangle area){
  if(area.Width<=0||area.Height<=0||(long)area.Width*area.Height>36000000)throw new Exception("Choose a smaller display or use Manual area.");
  var result=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppRgb);
  try{
   using(var g=Graphics.FromImage(result)){
    var source=GetDC(IntPtr.Zero);
    if(source==IntPtr.Zero)throw new Exception("Display capture unavailable.");
    try{
     IntPtr dst=g.GetHdc();
     try{
      if(!BitBlt(dst,0,0,area.Width,area.Height,source,area.X,area.Y,0x40CC0020))throw new Win32Exception(Marshal.GetLastWin32Error());
     }finally{g.ReleaseHdc(dst);}
    }finally{ReleaseDC(IntPtr.Zero,source);}
   }
   return result;
  }catch{result.Dispose();throw;}
 }

 const int Step=4, MaxBoxes=5;
 // Sample a 4-pixel grid, then flood-fill matching connected regions. Keeping
 // components separate prevents two distant boxes from enclosing other text.
 static unsafe List<Rectangle> Locate(Bitmap frame,Color key){
  int w=frame.Width/Step,h=frame.Height/Step;
  var grid=new byte[(w+2)*(h+2)];
  int stride=w+2, matches=0;
  var data=frame.LockBits(new Rectangle(Point.Empty,frame.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
  try{
   for(int y=0;y<h;y++){
    byte* row=(byte*)data.Scan0+(y*Step+2)*data.Stride;
    int i=(y+1)*stride+1;
    for(int x=0;x<w;x++,i++){
     byte* px=row+(x*Step+2)*4;
     if(Math.Abs(px[0]-key.B)<=20 && Math.Abs(px[1]-key.G)<=20 && Math.Abs(px[2]-key.R)<=20){
      grid[i]=1;matches++;
     }
    }
   }
  }finally{frame.UnlockBits(data);}
  var boxes=new List<Rectangle>();
  if(matches<40)return boxes;
  int[] queue=new int[matches], neighbors={-1,1,-stride,stride,-stride-1,-stride+1,stride-1,stride+1};
  for(int i=stride+1;i<grid.Length-stride;i++){
   if(grid[i]!=1)continue;
   grid[i]=0;queue[0]=i;
   int left=w,right=0,top=h,bottom=0,end=1;
   for(int j=0;j<end;j++){
    int index=queue[j],x=index%stride-1,y=index/stride-1;
    left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
    foreach(int offset in neighbors){
     int n=index+offset;
     if(grid[n]==1){grid[n]=0;queue[end++]=n;}
    }
   }
   int width=right-left+1,height=bottom-top+1;
   if(width<15||height<6||end*100<width*height*48)continue;
   var rect=new Rectangle(left*Step,top*Step,width*Step,height*Step);
   if(rect.Width>3400||rect.Height>2200||rect.Width*rect.Height>3200000)continue;
   boxes.Add(rect);
   if(boxes.Count>MaxBoxes)break;
  }
  return boxes;
 }

 // Normalize to black type on white. Reject pixels outside the sampled
 // background on each row so an adjacent label cannot enter the crop.
 static unsafe Bitmap Prepare(Bitmap frame,Rectangle box,Color key){
  var crop=frame.Clone(box,PixelFormat.Format32bppArgb);
  try{
   var data=crop.LockBits(new Rectangle(Point.Empty,box.Size),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
   try{
    for(int y=0;y<box.Height;y++){
     byte* row=(byte*)data.Scan0+y*data.Stride;
     int first=box.Width,last=-1;
     for(int x=0;x<box.Width;x++){
      byte* px=row+4*x;
      if(Math.Abs(px[0]-key.B)<=20&&Math.Abs(px[1]-key.G)<=20&&Math.Abs(px[2]-key.R)<=20){
       first=Math.Min(first,x);last=x;
      }
     }
     for(int x=0;x<box.Width;x++){
      byte* px=row+4*x;
      int light=(px[0]+px[1]*2+px[2])/4;
      byte shade=(byte)(x>first&&x<last ? Math.Max(0,Math.Min(255,(208-light)*3)) : 255);
      px[0]=px[1]=px[2]=shade;px[3]=255;
     }
    }
   }finally{crop.UnlockBits(data);}
   return crop;
  }catch{crop.Dispose();throw;}
 }
 public static async Task<FollowFrame> Read(Bitmap frame, Color key, Func<Bitmap,Task<string>> ocr){
  var boxes=Locate(frame,key);
  var result=new FollowFrame{Status="Waiting for a purple reply on this display."};
  if(boxes.Count>MaxBoxes) return new FollowFrame{Ambiguous=true,Status="Too many matching panels. Clear the display or use Manual area."};
  foreach(var box in boxes){
   using(var crop=Prepare(frame,box,key)){
    string answer=Parse(await ocr(crop).ConfigureAwait(false));
    if(answer==""){
     if(result.Text=="")result.Status="Color found. Waiting for a clear JUICE: tag and reply.";
     continue;
    }
    if(result.Text!="")return new FollowFrame{Ambiguous=true,Status="Two tagged replies visible. Waiting for just one."};
    result.Text=answer;result.Box=box;result.Status="Following tagged replies";
   }
  }
  return result;
 }
}
