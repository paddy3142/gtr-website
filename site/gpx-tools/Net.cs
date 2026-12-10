using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;

public class Cand { public int Id; public double Lat, Lon; public List<string> Hits=new List<string>(); public string Kind=""; }

public static class Net {
  public static List<List<Pt>> T = new List<List<Pt>>();
  public static List<string> Names = new List<string>();
  // grid index of all points by track
  static Dictionary<long,List<int[]>> grid = new Dictionary<long,List<int[]>>();
  const double CELL=0.0004;
  static long Key(double la,double lo){ return ((long)Math.Floor(la/CELL))*1000003L + (long)Math.Floor(lo/CELL); }
  public static void Build(){
    grid.Clear();
    for(int t=0;t<T.Count;t++) for(int i=0;i<T[t].Count;i++){ var k=Key(T[t][i].Lat,T[t][i].Lon); List<int[]> l; if(!grid.TryGetValue(k,out l)){l=new List<int[]>();grid[k]=l;} l.Add(new[]{t,i}); }
  }
  // which other tracks are within r metres of point
  public static HashSet<int> Cover(int t,int i,double r){
    var p=T[t][i]; var s=new HashSet<int>();
    long a=(long)Math.Floor(p.Lat/CELL), b=(long)Math.Floor(p.Lon/CELL);
    for(long da=-1;da<=1;da++) for(long db=-1;db<=1;db++){ List<int[]> l; if(!grid.TryGetValue((a+da)*1000003L+(b+db),out l)) continue;
      foreach(var q in l){ if(q[0]==t) continue; if(s.Contains(q[0])) continue; var o=T[q[0]][q[1]]; if(Gpx.Dist(p.Lat,p.Lon,o.Lat,o.Lon)<r) s.Add(q[0]); } }
    return s;
  }
  // nearest point on track t to (lat,lon), searching all
  public static int NearestIdx(int t,double la,double lo,out double dist){ dist=1e18; int bi=-1; for(int i=0;i<T[t].Count;i++){ double d=Gpx.Dist(la,lo,T[t][i].Lat,T[t][i].Lon); if(d<dist){dist=d;bi=i;} } return bi; }

  public static List<Cand> Candidates(double r){
    var raw=new List<Cand>();
    for(int t=0;t<T.Count;t++){
      var tr=T[t];
      // smoothed coverage: require 3 consecutive same to switch
      var cov=new string[tr.Count];
      for(int i=0;i<tr.Count;i++){ var s=Cover(t,i,r).ToList(); s.Sort(); cov[i]=string.Join(",",s); }
      string cur=cov[0];
      for(int i=1;i<tr.Count;i++){
        if(cov[i]!=cur){ int j=i; bool ok=true; for(int k=i;k<Math.Min(tr.Count,i+4);k++) if(cov[k]!=cov[i]) ok=false; if(ok){
            // junction point: if gaining coverage, junction at i ; if losing, at i-1
            var c=new Cand{Lat=tr[i].Lat,Lon=tr[i].Lon,Kind="j"}; c.Hits.Add(Names[t]+"@"+(tr[i].D/1000).ToString("0.00")+" ["+cur+"]->["+cov[i]+"]"); raw.Add(c); cur=cov[i]; } }
      }
      // turnarounds
      int K=8;
      for(int i=K;i<tr.Count-K;i++){
        double back=Gpx.Dist(tr[i-K].Lat,tr[i-K].Lon,tr[i+K].Lat,tr[i+K].Lon), out_=Gpx.Dist(tr[i].Lat,tr[i].Lon,tr[i-K].Lat,tr[i-K].Lon);
        if(back<12 && out_>50){ // local max of out_
          
          // find farthest point from i-K within window
          int best=i; double bd=0; for(int k=i-K;k<=i+K;k++){ double dd=Gpx.Dist(tr[k].Lat,tr[k].Lon,tr[i-K].Lat,tr[i-K].Lon); if(dd>bd){bd=dd;best=k;} }
          if(best==i){ var c=new Cand{Lat=tr[i].Lat,Lon=tr[i].Lon,Kind="tip"}; c.Hits.Add(Names[t]+"@"+(tr[i].D/1000).ToString("0.00")+" turn"); raw.Add(c); }
        }
      }
      var e=new Cand{Lat=tr[tr.Count-1].Lat,Lon=tr[tr.Count-1].Lon,Kind="end"}; e.Hits.Add(Names[t]+" end"); raw.Add(e);
      var s0=new Cand{Lat=tr[0].Lat,Lon=tr[0].Lon,Kind="start"}; s0.Hits.Add(Names[t]+" start"); raw.Add(s0);
    }
    // cluster within 45 m
    var cl=new List<Cand>();
    foreach(var c in raw){ Cand m=null; foreach(var x in cl) if(Gpx.Dist(x.Lat,x.Lon,c.Lat,c.Lon)<45){m=x;break;}
      if(m==null){ c.Id=cl.Count+1; cl.Add(c);} else { m.Hits.AddRange(c.Hits); if(c.Kind=="tip"||m.Kind=="j") m.Kind = (m.Kind=="tip"||c.Kind=="tip")?"tip":m.Kind; } }
    return cl;
  }

  public static void Render(string outFile,List<Cand> cands,double minLat,double maxLat,double minLon,double maxLon,int W,Color[] cols){
    double kx=Math.Cos(Gpx.LAT0*Math.PI/180); double sx=W/((maxLon-minLon)*kx); int H=(int)((maxLat-minLat)*sx);
    Func<double,double,PointF> P=(la,lo)=>new PointF((float)((lo-minLon)*kx*sx),(float)((maxLat-la)*sx));
    using(var bmp=new Bitmap(W,H)) using(var g=Graphics.FromImage(bmp)){
      g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(Color.White);
      for(int t=0;t<T.Count;t++){ var pen=new Pen(Color.FromArgb(150,cols[t]),t==T.Count-1?6:3); var pts=T[t].Select(p=>P(p.Lat,p.Lon)).ToArray(); g.DrawLines(pen,pts); }
      var f=new Font("Segoe UI",10,FontStyle.Bold);
      foreach(var c in cands){ var q=P(c.Lat,c.Lon); if(q.X<0||q.Y<0||q.X>W||q.Y>H) continue; var b=c.Kind=="tip"?Brushes.Red:Brushes.Black; g.FillEllipse(b,q.X-4,q.Y-4,8,8); var sz=g.MeasureString(c.Id.ToString(),f); g.FillRectangle(new SolidBrush(Color.FromArgb(210,255,255,255)),q.X+4,q.Y-15,sz.Width,sz.Height-2); g.DrawString(c.Id.ToString(),f,b,q.X+4,q.Y-15); }
      // scale bar 1 km
      double px1k=1000/ (111320*kx) *kx*sx; g.DrawLine(new Pen(Color.Black,3),10,H-20,(float)(10+px1k),H-20); g.DrawString("1 km",f,Brushes.Black,10,H-40);
      bmp.Save(outFile,System.Drawing.Imaging.ImageFormat.Png);
    }
  }
}
