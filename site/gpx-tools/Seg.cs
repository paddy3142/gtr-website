using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

public static class Seg {
  public static Dictionary<string,double[]> St = new Dictionary<string,double[]>();
  public static Dictionary<string,string> StSrc = new Dictionary<string,string>();
  static int TI(string n){ return Net.Names.IndexOf(n); }
  public static Pt AtKm(string track,double km){ var t=Net.T[TI(track)]; foreach(var p in t) if(p.D>=km*1000) return p; return t[t.Count-1]; }
  public static int IdxKm(string track,double km){ var t=Net.T[TI(track)]; for(int i=0;i<t.Count;i++) if(t[i].D>=km*1000) return i; return t.Count-1; }
  // farthest point from (la,lo) on track between km range
  public static Pt Far(string track,double k1,double k2,double la,double lo){ var t=Net.T[TI(track)]; Pt b=null; double bd=-1; foreach(var p in t){ if(p.D<k1*1000||p.D>k2*1000) continue; double d=Gpx.Dist(la,lo,p.Lat,p.Lon); if(d>bd){bd=d;b=p;} } return b; }
  public static Pt MaxEle(string track,double k1,double k2){ var t=Net.T[TI(track)]; Pt b=null; foreach(var p in t){ if(p.D<k1*1000||p.D>k2*1000) continue; if(b==null||p.Ele>b.Ele) b=p; } return b; }
  // first index in range where the track later returns within r metres (start of a lollipop)
  public static Pt LoopStart(string track,double k1,double k2,double minGapKm,double r){ var t=Net.T[TI(track)]; int a=IdxKm(track,k1), b=IdxKm(track,k2);
    for(int i=a;i<=b;i++) for(int j=b;j>i;j--){ if(t[j].D-t[i].D<minGapKm*1000) break; if(Gpx.Dist(t[i].Lat,t[i].Lon,t[j].Lat,t[j].Lon)<r) return t[i]; } return null; }
  public static void Set(string id,double la,double lo,string src){ St[id]=new[]{la,lo}; StSrc[id]=src; }

  static List<int> NearIdx(List<Pt> t,double la,double lo,double r){ var l=new List<int>(); for(int i=0;i<t.Count;i++){ if(Math.Abs(t[i].Lat-la)>0.001) continue; if(Gpx.Dist(la,lo,t[i].Lat,t[i].Lon)<r) l.Add(i);} return l; }

  public class Res { public string A,B; public double MapKm,Km,Up,Down; public string Track; public List<double[]> Pts; public double Ratio; }
  public static Res Find(string a,string b,double mapKm){
    var A=St[a]; var B=St[b]; double bestScore=1e9; int bt=-1,bi=-1,bj=-1;
    for(int ti=0;ti<Net.T.Count;ti++){
      var t=Net.T[ti]; var na=NearIdx(t,A[0],A[1],35); var nb=NearIdx(t,B[0],B[1],35); if(na.Count==0||nb.Count==0) continue;
      foreach(int i in na) foreach(int j in nb){
        if(i==j) continue; double len=Math.Abs(t[j].D-t[i].D)/1000; if(len<0.02) continue; double ratio=len/Math.Max(mapKm,0.05);
        if(ratio<0.45||ratio>2.2) continue;
        double score=Math.Abs(Math.Log(ratio)) + (Gpx.Dist(A[0],A[1],t[i].Lat,t[i].Lon)+Gpx.Dist(B[0],B[1],t[j].Lat,t[j].Lon))/400.0;
        if(score<bestScore){ bestScore=score; bt=ti; bi=i; bj=j; }
      }
    }
    if(bt<0) return null;
    // the score favours the right length over closeness, so the chosen ends can sit up to 35 m from the stations:
    // move each end to the nearest track point close by, then end the line exactly on the station
    var tr=Net.T[bt]; int ci=Closest(tr,bi,A), cj=Closest(tr,bj,B);
    // keep the snapped ends only if they do not change which stretch of track is used (a loop track passes its start twice)
    if(ci!=cj && Math.Abs(Math.Abs(tr[cj].D-tr[ci].D)-Math.Abs(tr[bj].D-tr[bi].D))<80 && (ci<cj)==(bi<bj)){ bi=ci; bj=cj; }
    // copies: Cum below must not rewrite the shared track's distances
    var sub=new List<Pt>(); if(bi<bj) for(int k=bi;k<=bj;k++) sub.Add(new Pt(tr[k].Lat,tr[k].Lon,tr[k].Ele)); else for(int k=bi;k>=bj;k--) sub.Add(new Pt(tr[k].Lat,tr[k].Lon,tr[k].Ele));
    sub[0]=new Pt(A[0],A[1],sub[0].Ele); sub[sub.Count-1]=new Pt(B[0],B[1],sub[sub.Count-1].Ele); Gpx.Cum(sub);
    double up=0,dn=0,prev=Sm(sub,0); for(int k=1;k<sub.Count;k++){ double c=Sm(sub,k); if(c>prev) up+=c-prev; else dn+=prev-c; prev=c; }
    double km=sub[sub.Count-1].D/1000;
    return new Res{A=a,B=b,MapKm=mapKm,Km=km,Up=up,Down=dn,Track=Net.Names[bt],Ratio=km/Math.Max(mapKm,0.05),Pts=Rdp(sub,3.0)};
  }
  // nearest track point to station s within 40 points (about 320 m) of index i
  static int Closest(List<Pt> t,int i,double[] s){ int best=i; double bd=1e18;
    for(int k=Math.Max(0,i-40);k<=Math.Min(t.Count-1,i+40);k++){ double d=Gpx.Dist(s[0],s[1],t[k].Lat,t[k].Lon); if(d<bd){bd=d;best=k;} } return best; }
  static double Sm(List<Pt> l,int i){ double s=0;int n=0; for(int k=Math.Max(0,i-4);k<=Math.Min(l.Count-1,i+4);k++){s+=l[k].Ele;n++;} return s/n; }
  static List<double[]> Rdp(List<Pt> l,double tol){
    var keep=new bool[l.Count]; keep[0]=keep[l.Count-1]=true; var st=new Stack<int[]>(); st.Push(new[]{0,l.Count-1});
    double kx=Math.Cos(Gpx.LAT0*Math.PI/180)*111320, ky=110540;
    while(st.Count>0){ var s=st.Pop(); int a=s[0],b=s[1]; if(b<=a+1) continue; double ax=l[a].Lon*kx, ay=l[a].Lat*ky, bx=l[b].Lon*kx, by=l[b].Lat*ky; double dx=bx-ax, dy=by-ay, L=Math.Sqrt(dx*dx+dy*dy); int bi=-1; double bd=0;
      for(int k=a+1;k<b;k++){ double px=l[k].Lon*kx-ax, py=l[k].Lat*ky-ay; double d= L<1e-6? Math.Sqrt(px*px+py*py) : Math.Abs(px*dy-py*dx)/L; if(d>bd){bd=d;bi=k;} }
      if(bd>tol){ keep[bi]=true; st.Push(new[]{a,bi}); st.Push(new[]{bi,b}); } }
    var o=new List<double[]>(); for(int k=0;k<l.Count;k++) if(keep[k]) o.Add(new[]{Math.Round(l[k].Lat,5),Math.Round(l[k].Lon,5),Math.Round(l[k].Ele)}); return o;
  }
  public static string F(double v){ return v.ToString("0.#####",CultureInfo.InvariantCulture); }
}
