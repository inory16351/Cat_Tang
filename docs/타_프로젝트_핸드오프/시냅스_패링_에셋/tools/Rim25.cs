using System; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Rim25 {
  static int[] Load(Bitmap b){ var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb); var a=new int[b.Width*b.Height]; Marshal.Copy(d.Scan0,a,0,a.Length); b.UnlockBits(d); return a; }
  static void Store(Bitmap b,int[] a){ var d=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb); Marshal.Copy(a,0,d.Scan0,a.Length); b.UnlockBits(d); }
  static bool Bg(int p){int r=(p>>16)&255,g=(p>>8)&255,b=p&255; return g>r+45&&g>b+25;}
  static bool Cyan(int p){int r=(p>>16)&255,g=(p>>8)&255,b=p&255; return g>150&&b>150&&r<170&&!(r>200&&g>200&&b>200);}
  static bool White(int p){int r=(p>>16)&255,g=(p>>8)&255,b=p&255; return r>210&&g>225&&b>225;}

  // 원화: 배경 가까이 있는 얇은 청록 림라이트를 배경색으로 지운다(칼날 근처는 유지)
  public static void CleanSource(string inP,string outP,int near,int bladeR){
    var src=new Bitmap(inP); var bmp=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppArgb); using(var g=Graphics.FromImage(bmp)) g.DrawImage(src,0,0,src.Width,src.Height); src.Dispose();
    int W=bmp.Width,H=bmp.Height; var a=Load(bmp); var o=(int[])a.Clone(); int bg=unchecked((int)0xFF00B140); int n=0;
    // 칼날 근처 표시
    var blade=new bool[W*H];
    for(int y=0;y<H;y++)for(int x=0;x<W;x++) if(White(a[y*W+x])){
      for(int dy=-bladeR;dy<=bladeR;dy+=2)for(int dx=-bladeR;dx<=bladeR;dx+=2){int X=x+dx,Y=y+dy; if(X>=0&&Y>=0&&X<W&&Y<H) blade[Y*W+X]=true;}
    }
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){ int p=a[y*W+x]; if(!Cyan(p)||blade[y*W+x]) continue;
      bool nb=false; for(int dy=-near;dy<=near&&!nb;dy++)for(int dx=-near;dx<=near;dx++){int X=x+dx,Y=y+dy; if(X>=0&&Y>=0&&X<W&&Y<H&&Bg(a[Y*W+X])){nb=true;break;}}
      if(nb){o[y*W+x]=bg;n++;}
    }
    Store(bmp,o); bmp.Save(outP); bmp.Dispose(); Console.WriteLine("cleaned "+n+" px");
  }

  // 스프라이트: 등쪽(왼쪽) 외곽 안쪽 1점 청록 림, 오른쪽 위 외곽 안쪽 1점 차가운 키라이트
  public static void Rim(string inP,string outP){
    var src=new Bitmap(inP); var bmp=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppArgb); using(var g=Graphics.FromImage(bmp)) g.DrawImage(src,0,0,src.Width,src.Height); src.Dispose();
    int W=bmp.Width,H=bmp.Height; var a=Load(bmp); var o=(int[])a.Clone();
    Func<int,int,bool> op=(x,y)=>x>=0&&y>=0&&x<W&&y<H&&((a[y*W+x]>>24)&255)>128;
    Func<int,int,bool> edge=(x,y)=>op(x,y)&&(!op(x+1,y)||!op(x-1,y)||!op(x,y+1)||!op(x,y-1));
    for(int y=0;y<H;y++)for(int x=0;x<W;x++){
      if(!op(x,y)||edge(x,y)) continue; int p=a[y*W+x]; int r=(p>>16)&255,g=(p>>8)&255,b=p&255; int L=(r*30+g*59+b*11)/100; if(L>120) continue;
      bool back=edge(x-1,y)&&!op(x-2,y);            // 왼쪽(등) 가장자리
      bool top=(edge(x,y-1)&&!op(x,y-2))||(edge(x+1,y)&&!op(x+2,y)); // 위/오른쪽 가장자리
      if(back) o[y*W+x]=unchecked((int)0xFF35D6EC);
      else if(top) o[y*W+x]=unchecked((int)0xFF000000)|(Math.Min(255,r+48)<<16)|(Math.Min(255,g+52)<<8)|Math.Min(255,b+84);
    }
    Store(bmp,o); bmp.Save(outP); bmp.Dispose();
  }
}
