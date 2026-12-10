using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml;

public class Pt { public double Lat, Lon, Ele, D; public Pt(double a, double o, double e){Lat=a;Lon=o;Ele=e;} }

public static class Gpx {
  public const double LAT0 = -37.15;
  public static double Dist(double la1,double lo1,double la2,double lo2){
    double R=6371000, p1=la1*Math.PI/180, p2=la2*Math.PI/180, dp=p2-p1, dl=(lo2-lo1)*Math.PI/180;
    double a=Math.Sin(dp/2)*Math.Sin(dp/2)+Math.Cos(p1)*Math.Cos(p2)*Math.Sin(dl/2)*Math.Sin(dl/2);
    return 2*R*Math.Asin(Math.Sqrt(a));
  }
  public static List<Pt> Load(string f){
    var x=new XmlDocument(); x.Load(f);
    var ns=new XmlNamespaceManager(x.NameTable); ns.AddNamespace("g", x.DocumentElement.NamespaceURI);
    var l=new List<Pt>();
    foreach(XmlNode n in x.SelectNodes("//g:trkpt",ns)){
      var e=n.SelectSingleNode("g:ele",ns);
      l.Add(new Pt(double.Parse(n.Attributes["lat"].Value,CultureInfo.InvariantCulture), double.Parse(n.Attributes["lon"].Value,CultureInfo.InvariantCulture), e==null?0:double.Parse(e.InnerText,CultureInfo.InvariantCulture)));
    }
    Cum(l); return l;
  }
  public static void Cum(List<Pt> l){ double d=0; for(int i=0;i<l.Count;i++){ if(i>0) d+=Dist(l[i-1].Lat,l[i-1].Lon,l[i].Lat,l[i].Lon); l[i].D=d; } }
  // remove short out-and-back marks (track goes out < maxOut metres and comes straight back)
  // marks whose tip is at a known junction are kept: there the tip is the junction itself
  public static double[][] Keep = new double[0][];
  static bool NearKeep(List<Pt> l, int i, int j){ for (int k = i; k <= j; k++) foreach (var q in Keep) if (Dist(l[k].Lat,l[k].Lon,q[0],q[1]) < 20) return true; return false; }
  public static List<Pt> Despike(List<Pt> l, double maxOut, int window){
    var r = new List<Pt>(); int i = 0;
    while (i < l.Count) {
      r.Add(l[i]); int skipTo = -1;
      for (int j = i + 2; j < Math.Min(l.Count, i + window); j++) {
        if (Dist(l[i].Lat,l[i].Lon,l[j].Lat,l[j].Lon) > 12) continue;
        double mx = 0; for (int k = i + 1; k < j; k++) mx = Math.Max(mx, Dist(l[i].Lat,l[i].Lon,l[k].Lat,l[k].Lon));
        // a mark sits on a through path: well before and well after it the track is far apart.
        // the far end of a genuine out-and-back spur looks the same locally, but there the two legs stay together.
        int a = Math.Max(0, i - 6), b = Math.Min(l.Count - 1, j + 6);
        bool through = Dist(l[a].Lat,l[a].Lon,l[b].Lat,l[b].Lon) > 30;
        if (mx > 8 && mx < maxOut && through && !NearKeep(l, i, j)) skipTo = j;
      }
      i = skipTo > 0 ? skipTo + 1 : i + 1;
    }
    Cum(r); return r;
  }
  public static List<Pt> Densify(List<Pt> l,double step){
    var o=new List<Pt>(); o.Add(l[0]);
    for(int i=1;i<l.Count;i++){
      double seg=l[i].D-l[i-1].D; int n=(int)Math.Ceiling(seg/step);
      for(int k=1;k<=n;k++){ double t=(double)k/n; o.Add(new Pt(l[i-1].Lat+(l[i].Lat-l[i-1].Lat)*t, l[i-1].Lon+(l[i].Lon-l[i-1].Lon)*t, l[i-1].Ele+(l[i].Ele-l[i-1].Ele)*t)); }
    }
    Cum(o); return o;
  }
  // nearest distance from point to any point of track (brute force with bbox prefilter)
  public static double Near(Pt p, List<Pt> t, out int idx){
    double best=1e18; idx=-1;
    for(int i=0;i<t.Count;i++){ double dl=Math.Abs(t[i].Lat-p.Lat); if(dl>0.003) continue; double d=Dist(p.Lat,p.Lon,t[i].Lat,t[i].Lon); if(d<best){best=d;idx=i;} }
    return best;
  }
  public static double Gain(List<Pt> l,int a,int b){ // smoothed climb between indices a..b (forward)
    double g=0; int s=Math.Min(a,b), e=Math.Max(a,b);
    double prev=Smooth(l,s);
    for(int i=s+1;i<=e;i++){ double c=Smooth(l,i); if(c>prev) g+=c-prev; prev=c; }
    return g;
  }
  public static double Loss(List<Pt> l,int a,int b){
    double g=0; int s=Math.Min(a,b), e=Math.Max(a,b);
    double prev=Smooth(l,s);
    for(int i=s+1;i<=e;i++){ double c=Smooth(l,i); if(c<prev) g+=prev-c; prev=c; }
    return g;
  }
  static double Smooth(List<Pt> l,int i){ double s=0; int n=0; for(int k=Math.Max(0,i-3);k<=Math.Min(l.Count-1,i+3);k++){s+=l[k].Ele;n++;} return s/n; }

  public static void Render(string outFile, List<List<Pt>> tracks, Color[] cols, double minLat,double maxLat,double minLon,double maxLon,int W, string[] labels, double[][] pins, string[] pinNames, double kmTick){
    double kx=Math.Cos(LAT0*Math.PI/180);
    double sx=W/((maxLon-minLon)*kx); int H=(int)((maxLat-minLat)*sx);
    Func<double,double,PointF> P=(la,lo)=>new PointF((float)((lo-minLon)*kx*sx),(float)((maxLat-la)*sx));
    using(var bmp=new Bitmap(W,H)) using(var g=Graphics.FromImage(bmp)){
      g.SmoothingMode=SmoothingMode.AntiAlias; g.Clear(Color.White);
      var f=new Font("Segoe UI",11); var fb=new Font("Segoe UI",12,FontStyle.Bold);
      for(int t=0;t<tracks.Count;t++){
        var pen=new Pen(Color.FromArgb(170,cols[t]),t==0&&tracks.Count>6?5:3);
        var pts=tracks[t].Select(p=>P(p.Lat,p.Lon)).ToArray(); if(pts.Length>1) g.DrawLines(pen,pts);
        if(kmTick>0){ double next=kmTick; foreach(var p in tracks[t]){ if(p.D>=next*1000){ var q=P(p.Lat,p.Lon); g.FillEllipse(new SolidBrush(cols[t]),q.X-3,q.Y-3,6,6); g.DrawString(((int)next).ToString(),f,new SolidBrush(cols[t]),q.X+3,q.Y-8); next+=kmTick; } } }
        if(labels!=null){ var q=P(tracks[t][0].Lat,tracks[t][0].Lon); }
      }
      if(pins!=null) for(int i=0;i<pins.Length;i++){ var q=P(pins[i][0],pins[i][1]); g.FillEllipse(Brushes.Black,q.X-4,q.Y-4,8,8); g.DrawString(pinNames[i],fb,Brushes.Black,q.X+5,q.Y+2); }
      if(labels!=null) for(int t=0;t<labels.Length;t++){ g.FillRectangle(new SolidBrush(cols[t]),10,10+t*22,18,14); g.DrawString(labels[t],fb,Brushes.Black,32,6+t*22); }
      bmp.Save(outFile, System.Drawing.Imaging.ImageFormat.Png);
    }
  }
}
