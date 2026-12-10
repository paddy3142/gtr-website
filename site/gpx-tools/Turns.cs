using System;
using System.Collections.Generic;
public static class Turns {
  // turnarounds inside a box: point i is farthest from i-K among i-K..i+K, and i-K, i+K are close together
  public static List<string> Find(List<Pt> m, int K, double la0, double la1, double lo0, double lo1, double minOut) {
    var r = new List<string>();
    for (int i = K; i < m.Count - K; i++) {
      var p = m[i];
      if (p.Lat < la0 || p.Lat > la1 || p.Lon < lo0 || p.Lon > lo1) continue;
      double b = Gpx.Dist(m[i-K].Lat, m[i-K].Lon, m[i+K].Lat, m[i+K].Lon);
      double o = Gpx.Dist(p.Lat, p.Lon, m[i-K].Lat, m[i-K].Lon);
      if (b > 12 || o < minOut) continue;
      int best = i; double bd = 0;
      for (int k = i - K; k <= i + K; k++) { double x = Gpx.Dist(m[k].Lat, m[k].Lon, m[i-K].Lat, m[i-K].Lon); if (x > bd) { bd = x; best = k; } }
      if (best != i) continue;
      r.Add(string.Format("turn km {0:F3}  {1:F5},{2:F5}  out {3:F0} m  from {4:F5},{5:F5}", p.D/1000, p.Lat, p.Lon, o, m[i-K].Lat, m[i-K].Lon));
    }
    return r;
  }
  public static List<string> Trace(List<Pt> m, double km0, double km1, double step) {
    var r = new List<string>(); double next = km0;
    foreach (var p in m) { double km = p.D/1000; if (km < km0) continue; if (km > km1) break;
      if (km >= next) { r.Add(string.Format("{0:F2} {1:F5},{2:F5} ele {3:F0}", km, p.Lat, p.Lon, p.Ele)); next = km + step; } }
    return r;
  }
}
