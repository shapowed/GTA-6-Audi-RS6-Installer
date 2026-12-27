// The ABT wheel of HarvinoiiD's car, put into one of the game's own wheel slots (rim 029): the wheel is read from their file, gets an Audi cap,
// and takes the place of the mesh in the game's three wheel files. Everything else in those files stays the game's.
using System; using System.IO; using System.Linq; using System.Collections.Generic;
namespace LckCarMaker {
 static class Wheel {
  class Mesh { public List<double[]> V = new List<double[]>(), N = new List<double[]>(); public List<int[]> T = new List<int[]>(); public List<int> L = new List<int>(); }
  static double[] Sub(double[] a, double[] b) { return new[] { a[0] - b[0], a[1] - b[1], a[2] - b[2] }; }
  static double[] Cross(double[] a, double[] b) { return new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] }; }
  static double Dot(double[] a, double[] b) { return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]; }
  static double[] Unit(double[] a) { double l = Math.Max(Math.Sqrt(Dot(a, a)), 1e-9); return new[] { a[0] / l, a[1] / l, a[2] / l }; }
  static double Rad(double y, double z) { return Math.Sqrt(y * y + z * z); }

  // ---- 1. the maker's wheel (2 black, 3 bright letters and ring, 4 barrel) ----
  static Mesh Read(byte[] file) {
   var r = new Rsc7(file, "the car model"); int dr = r.P(0x30), sg = r.P(dr + 16), ml = r.P(sg + 16); var name = new List<string>();
   for (int i = 0; i < B.U16(r.V, sg + 0x18); i++) { int s = r.P(ml + 8 * i), par = r.P(s), n = r.V[s + 16]; string t = ""; for (int k = 0; k < n && t == ""; k++) if (r.V[par + 16 * k] == 0 && r.P(par + 16 * k + 8) >= 0) { int a = r.P(r.P(par + 16 * k + 8) + 0x28); if (a < 0) continue; int e = a; while (r.V[e] != 0) e++; t = System.Text.Encoding.ASCII.GetString(r.V, a, e - a).ToLowerInvariant(); } name.Add(t); }
   int ch = r.P(r.P(r.P(0xf0) + 0x10) + 0xd0), d = r.P(r.P(ch + 8 * 7) + 0xa0), q = r.P(d + 0x50); var m = new Mesh(); if (q < 0) throw new Oops("the wheel was not found in the car model");
   for (int mi = 0; mi < B.U16(r.V, q + 8); mi++) { int mo = r.P(r.P(q) + 8 * mi), gs = r.P(mo + 8), mp = r.P(mo + 0x20);
    for (int i = 0; i < B.U16(r.V, mo + 16); i++) {
     int g = r.P(gs + 8 * i), vb = r.P(g + 0x18), ib = r.P(g + 0x38), st = B.U16(r.V, vb + 8), n = (int)B.U32(r.V, vb + 0x18), inf = r.P(vb + 0x30), ni = (int)B.U32(r.V, ib + 8), mat = mp >= 0 ? B.U16(r.V, mp + 2 * i) : 0; string tex = name[mat]; if (tex == "1brake_dd" || tex == "tyre1_d" || tex == "tyre2_d") continue;      // the game has its own
     uint fl = B.U32(r.V, inf); ulong ty = B.U64(r.V, inf + 8); int at = 0, no = -1, nt = 0, pt = 0; int[] size = { 0, 4, 4, 8, 4, 8, 12, 16, 4, 4, 4, 0, 0, 0, 8, 8 }; for (int k = 0; k < 16; k++) if ((fl >> k & 1) != 0) { int t = (int)(ty >> (4 * k)) & 15; if (k == 0) pt = t; if (k == 3) { no = at; nt = t; } at += size[t]; }
     if (no < 0) throw new Oops("the wheel has no surface directions"); byte[] vd, id; int va = Data(r, vb + 16, out vd), ia = Data(r, ib + 16, out id), b0 = m.V.Count;
     for (int v = 0; v < n; v++) { int o = va + v * st; m.V.Add(Three(vd, o, pt)); m.N.Add(Three(vd, o + no, nt)); }
     for (int t = 0; t + 2 < ni; t += 3) { m.T.Add(new[] { b0 + B.U16(id, ia + 2 * t), b0 + B.U16(id, ia + 2 * t + 2), b0 + B.U16(id, ia + 2 * t + 4) }); m.L.Add(mat == 75 ? 3 : mat == 76 ? 4 : 2); } } }
   return m; }
  static int Data(Rsc7 r, int o, out byte[] d) { ulong q = B.U64(r.V, o); if (q >= 0x60000000 && q < 0x60000000 + (ulong)r.G.Length) { d = r.G; return (int)(q - 0x60000000); } d = r.V; return (int)(q - 0x50000000); }
  static double[] Three(byte[] d, int o, int type) {
   if (type == 6 || type == 7 || type == 5) return new double[] { BitConverter.ToSingle(d, o), BitConverter.ToSingle(d, o + 4), type == 5 ? 0 : BitConverter.ToSingle(d, o + 8) };
   if (type == 3) return new double[] { Gta5.Half(d, o), Gta5.Half(d, o + 2), Gta5.Half(d, o + 4) };
   int w = BitConverter.ToInt32(d, o); return new double[] { (w << 22 >> 22) / 511f, (w << 12 >> 22) / 511f, (w << 2 >> 22) / 511f }; }

  // ---- 2. an Audi cap instead of the ABT one: black, slightly domed, 61 mm across, chrome edge, the four rings (5 edge ring, 6 cap, 7 rings) ----
  static void Cap(Mesh M) {
   for (int i = M.T.Count - 1; i >= 0; i--) if (M.L[i] == 3 && M.T[i].Max(v => Rad(M.V[v][1], M.V[v][2])) < .034) { M.T.RemoveAt(i); M.L.RemoveAt(i); } int old = M.T.Count;
   const double R = .0305, X = -.0748; Func<double, double> dome = r => X - .0016 * (1 - (r / R) * (r / R)); const int S = 48; var A = Enumerable.Range(0, S).Select(i => i * 2 * Math.PI / S).ToArray();
   var p = new List<double[]>(); var m = new List<double[]>(); var t = new List<int[]>(); Action<int> add = k => { int n = M.V.Count; M.V.AddRange(p); M.N.AddRange(m); foreach (var x in t) { M.T.Add(new[] { x[0] + n, x[1] + n, x[2] + n }); M.L.Add(k); } p.Clear(); m.Clear(); t.Clear(); };
   Action<int, int> band = (b0, s) => { for (int k = 0; k < s; k++) { int j = (k + 1) % s; t.Add(new[] { b0 + k, b0 + s + k, b0 + s + j }); t.Add(new[] { b0 + k, b0 + s + j, b0 + j }); } };
   p.Add(new[] { dome(0), 0, 0 }); m.Add(new double[] { -1, 0, 0 }); double[] rs = { R * .4, R * .75, R };
   for (int i = 0; i < 3; i++) { double r = rs[i]; int b0 = p.Count; foreach (double a in A) { p.Add(new[] { dome(r), r * Math.Cos(a), r * Math.Sin(a) }); var q = new[] { -1, .0032 * r / (R * R) * Math.Cos(a), .0032 * r / (R * R) * Math.Sin(a) }; m.Add(Unit(q)); }
    for (int k = 0; k < S; k++) { int j = (k + 1) % S; if (i == 0) t.Add(new[] { 0, b0 + k, b0 + j }); else { t.Add(new[] { b0 - S + k, b0 + k, b0 + j }); t.Add(new[] { b0 - S + k, b0 + j, b0 - S + j }); } } }
   int b1 = p.Count; foreach (double d in new[] { 0, .012 }) foreach (double a in A) { p.Add(new[] { dome(R) + d, R * Math.Cos(a), R * Math.Sin(a) }); m.Add(new[] { 0, Math.Cos(a), Math.Sin(a) }); } band(b1, S); add(6);
   double[][] E = { new[] { R, 0 }, new[] { R - .0005, .0007 }, new[] { R - .0013, .0009 }, new[] { R - .0021, .0007 }, new[] { R - .0025, 0 } };
   for (int s = 0; s < 4; s++) { double r0 = E[s][0], h0 = E[s][1], r1 = E[s + 1][0], h1 = E[s + 1][1], q = Rad(h1 - h0, r0 - r1), nr = (h1 - h0) / q, nx = (r0 - r1) / q; int b0 = p.Count; foreach (var e in new[] { E[s], E[s + 1] }) foreach (double a in A) { p.Add(new[] { dome(e[0]) - e[1] - .0001, e[0] * Math.Cos(a), e[0] * Math.Sin(a) }); m.Add(new[] { -nx, nr * Math.Cos(a), nr * Math.Sin(a) }); } band(b0, S); } add(5);
   double D = .765 * 2 * R / (1 + 3 * .64), w = .14 * D; const int K = 36; var G = Enumerable.Range(0, K).Select(i => i * 2 * Math.PI / K).ToArray(); double[][] F = { new[] { D / 2, 0 }, new[] { D / 2 - .12 * w, .0011 }, new[] { D / 2 - .5 * w, .0013 }, new[] { D / 2 - .88 * w, .0011 }, new[] { D / 2 - w, 0 } };
   for (int i = 0; i < 4; i++) { double y0 = (i - 1.5) * .64 * D; for (int s = 0; s < 4; s++) { double nr = F[s + 1][1] - F[s][1], nx = F[s][0] - F[s + 1][0], q = Rad(nr, nx); nr /= q; nx /= q; int b0 = p.Count; foreach (var e in new[] { F[s], F[s + 1] }) foreach (double a in G) { double y = y0 + e[0] * Math.Cos(a), z = e[0] * Math.Sin(a); p.Add(new[] { dome(Rad(y, z)) - e[1] - .0001, y, z }); m.Add(new[] { -nx, nr * Math.Cos(a), nr * Math.Sin(a) }); } band(b0, K); } add(7); }
   for (int i = old; i < M.T.Count; i++) { int[] f = M.T[i]; var g = Cross(Sub(M.V[f[1]], M.V[f[0]]), Sub(M.V[f[2]], M.V[f[0]])); var n = new double[3]; foreach (int v in f) for (int k = 0; k < 3; k++) n[k] += M.N[v][k]; if (Dot(g, n) < 0) Array.Reverse(f); } }

  // ---- 3. fitted to the slot; full for close up, folded down for further away ----
  class Soup { public List<double[]> P = new List<double[]>(), N = new List<double[]>(); public List<int> A = new List<int>(); public List<int[]> T = new List<int[]>(); }
  static double[] Fit(double[] x) { x[0] = Math.Max(-.2499, Math.Min(.2499, x[0])); double f = Math.Min(1, .4995 / Math.Max(Rad(x[1], x[2]), 1e-9)); x[1] *= f; x[2] *= f; return x; }
  static int Area(int l) { return l == 7 ? 251 : l == 3 || l == 5 ? 240 : 244; }
  static Soup Full(Mesh M, Func<int, bool> want) {
   var s = new Soup(); var at = new Dictionary<string, int>(); for (int i = 0; i < M.T.Count; i++) { if (!want(M.L[i])) continue; int[] f = M.T[i]; var g = Cross(Sub(M.V[f[1]], M.V[f[0]]), Sub(M.V[f[2]], M.V[f[0]])); double l = Math.Sqrt(Dot(g, g)); if (l <= 1e-10) continue; g = Unit(g); var o = new int[3]; int a = Area(M.L[i]);
    for (int k = 0; k < 3; k++) { double[] p = M.V[f[k]], n = M.N[f[k]]; if (Dot(n, g) < .2) n = g; string key = Math.Round(p[0] * 1e6) + "," + Math.Round(p[1] * 1e6) + "," + Math.Round(p[2] * 1e6) + "," + Math.Round(n[0] * 200) + "," + Math.Round(n[1] * 200) + "," + Math.Round(n[2] * 200) + "," + a; int v; if (!at.TryGetValue(key, out v)) { at[key] = v = s.P.Count; s.P.Add(p); s.N.Add(n); s.A.Add(a); } o[k] = v; } s.T.Add(o); }
   return s; }
  static Soup Less(Mesh M, Func<int, bool> want, int target) {
   var ps = new List<Piece>(); var bone = new Dictionary<Piece, string>(); foreach (int l in M.L.Where(want).Distinct().OrderBy(x => x).ToList()) { var all = new Piece { Part = l.ToString(), M = new Mat(), P = M.V.SelectMany(v => v).Select(v => (float)v).ToArray(), N = M.N.SelectMany(v => v).Select(v => (float)v).ToArray(), T = new int[0] }; Piece p = V3.Pick(all, M.T.Where((t, i) => M.L[i] == l).SelectMany(t => t).ToList()); if (p == null) continue; bone[p] = "w"; ps.Add(p); }
   ps = Slim.Down(ps, bone, target); var P = new List<double[]>(); var T = new List<int[]>(); var A = new List<int>(); var g = new List<double[]>(); var ar = new List<double>(); var place = new Dictionary<string, int>();
   foreach (Piece p in ps) for (int t = 0; t < p.T.Length; t += 3) { var f = new int[3]; for (int k = 0; k < 3; k++) { int v = 3 * p.T[t + k]; string key = p.P[v] + "," + p.P[v + 1] + "," + p.P[v + 2]; if (!place.TryGetValue(key, out f[k])) { place[key] = f[k] = P.Count; P.Add(Fit(new double[] { p.P[v], p.P[v + 1], p.P[v + 2] })); } } var n = Cross(Sub(P[f[1]], P[f[0]]), Sub(P[f[2]], P[f[0]])); double l = Math.Sqrt(Dot(n, n)); if (l <= 1e-9) continue; T.Add(f); A.Add(Area(int.Parse(p.Part))); g.Add(Unit(n)); ar.Add(l); }
   var at = new List<int>[P.Count]; for (int i = 0; i < T.Count; i++) foreach (int v in T[i]) (at[v] ?? (at[v] = new List<int>())).Add(i);
   var s = new Soup(); var ix = new Dictionary<string, int>(); for (int i = 0; i < T.Count; i++) { var o = new int[3]; for (int k = 0; k < 3; k++) { int v = T[i][k]; var n = new double[3]; foreach (int w in at[v]) if (Dot(g[w], g[i]) > .76) for (int c = 0; c < 3; c++) n[c] += g[w][c] * ar[w]; n = Unit(n); string key = v + "," + Math.Round(n[0] * 200) + "," + Math.Round(n[1] * 200) + "," + Math.Round(n[2] * 200) + "," + A[i]; int q; if (!ix.TryGetValue(key, out q)) { ix[key] = q = s.P.Count; s.P.Add(P[v]); s.N.Add(n); s.A.Add(A[i]); } o[k] = q; } s.T.Add(o); }
   return s; }
  static Soup Both(Soup a, Soup b) { int k = a.P.Count; a.P.AddRange(b.P); a.N.AddRange(b.N); a.A.AddRange(b.A); a.T.AddRange(b.T.Select(t => t.Select(v => v + k).ToArray())); return a; }
  /// Neighbouring triangles after each other, so the groups stay compact; points numbered as they come.
  static Soup Order(Soup s) {
   int n = s.T.Count; var adj = new List<int>[s.P.Count]; for (int i = 0; i < n; i++) foreach (int v in s.T[i]) (adj[v] ?? (adj[v] = new List<int>())).Add(i); var done = new bool[n]; var o = new Soup(); var to = new Dictionary<int, int>();
   foreach (int seed in Enumerable.Range(0, n).OrderBy(i => Math.Atan2(s.T[i].Sum(v => s.P[v][1]), s.T[i].Sum(v => s.P[v][2])))) { if (done[seed]) continue; var d = new Queue<int>(); d.Enqueue(seed); done[seed] = true;
    while (d.Count > 0) { int i = d.Dequeue(); o.T.Add(s.T[i].Select(v => { int q; if (!to.TryGetValue(v, out q)) { to[v] = q = to.Count; o.P.Add(s.P[v]); o.N.Add(s.N[v]); o.A.Add(s.A[v]); } return q; }).ToArray()); foreach (int v in s.T[i]) foreach (int j in adj[v]) if (!done[j]) { done[j] = true; d.Enqueue(j); } } }
   return o; }

  // ---- 4. into the game's file ----
  static byte[] Groups(Soup s, out int ng, out int nf, out int nr) {
   var W = new List<uint>(); var R = new List<ushort>(); var G = new List<uint>(); var loc = new Dictionary<int, int>(); int b0 = 0;
   Action<int> close = end => { int st = R.Count - loc.Count; double[] lo = { 9, 9, 9 }, hi = { -9, -9, -9 }; for (int i = st; i < R.Count; i++) for (int k = 0; k < 3; k++) { lo[k] = Math.Min(lo[k], s.P[R[i]][k]); hi[k] = Math.Max(hi[k], s.P[R[i]][k]); }
    var q = new int[3]; var c = new double[3]; for (int k = 0; k < 3; k++) { q[k] = (int)Math.Round((lo[k] + hi[k]) * 4095 / 512 + 2047.5); c[k] = (q[k] - 2047.5) * 256 / 4095; } double rad = 0; for (int i = st; i < R.Count; i++) { var x = Sub(s.P[R[i]], c); rad = Math.Max(rad, Dot(x, x)); } rad = Math.Sqrt(rad) + .075;
    int e = (int)Math.Floor(Math.Log(rad, 2)), h = (e + 14) * 1024 + (int)Math.Ceiling(rad * Math.Pow(2, 10 - e)); G.Add((uint)(loc.Count - 1) | (uint)(end - b0 - 1) << 7 | (uint)h << 16); G.Add((uint)st | (uint)b0 << 16); G.Add((uint)q[0] | (uint)q[1] << 12); G.Add((uint)q[2]); };
   for (int i = 0; i < s.T.Count; i++) { int[] x = s.T[i]; if (i - b0 == 128 || loc.Count + x.Count(v => !loc.ContainsKey(v)) > 128) { close(i); loc.Clear(); b0 = i; } uint o = 0; for (int k = 0; k < 3; k++) { int l; if (!loc.TryGetValue(x[k], out l)) { loc[x[k]] = l = loc.Count; R.Add((ushort)x[k]); } o |= (uint)l << 7 * k; } W.Add(o | (uint)(G.Count / 4) << 21); }
   close(s.T.Count); ng = G.Count / 4; nf = W.Count; nr = R.Count; if (nr >= 65536) throw new Oops("the wheel has too many points"); var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(0x80000000u | (uint)ng); w.Write(nf); w.Write(nr); foreach (uint u in G) w.Write(u); foreach (uint u in W) w.Write(u); foreach (ushort u in R) w.Write(u); while (m.Length % 16 != 0) w.Write((byte)0); return m.ToArray(); }
  static uint Q10(double x) { return (uint)Math.Max(0, Math.Min(1023, Math.Round(511.5 * (x + 1)))); }
  static byte[] I2(double a, double b) { return BitConverter.GetBytes((short)Math.Round(a)).Concat(BitConverter.GetBytes((short)Math.Round(b))).ToArray(); }
  static byte[] Channel(int c, double[] p, double[] n, int area, byte lf, byte plain, byte edge) {
   bool cap = area == 251; n = Unit(n);
   switch (c) {
    case 4: { double l = Math.Abs(n[0]) + Math.Abs(n[1]) + Math.Abs(n[2]), u = n[0] / l, v = n[1] / l; if (n[2] < 0) { double a = (1 - Math.Abs(v)) * (u >= 0 ? 1 : -1), b = (1 - Math.Abs(u)) * (v >= 0 ? 1 : -1); u = a; v = b; } return BitConverter.GetBytes(Q10(u) | Q10(v) << 10 | 511u << 20 | 2u << 30); }
    case 9: { var t = Unit(Cross(Math.Abs(n[0]) < .9 ? new double[] { 1, 0, 0 } : new double[] { 0, 1, 0 }, n)); return BitConverter.GetBytes(Q10(t[0]) | Q10(t[1]) << 10 | Q10(t[2]) << 20 | 3u << 30); }
    case 16: return new byte[] { 255, 0, 0, 0 };
    case 20: { double r = Rad(p[1], p[2]); return new byte[] { p[0] > .1 && r > .4 ? edge : r < .265 ? lf : plain, 0, 0, 0 }; }
    case 24: return new byte[] { 0, 0, 0, (byte)area };
    case 25: return cap ? new byte[] { 128, 128, 128, 252 } : new byte[] { 128, 128, 128, 63 };
    case 26: return cap ? new byte[] { 255, 0, 55, 55 } : new byte[] { 255, 0, 0, 0 };
    case 28: return I2(49, 7981); case 29: return I2((p[1] + .5) * 8191, (p[2] + .5) * 8191); case 30: return cap ? I2(.36 * 8192, .64 * 8192) : I2(0, 8191); case 31: return I2(0, 8191); }
   throw new Oops("the game's wheel file has a part this program does not know (" + c + ")"); }
  static byte[] Put(byte[] F, int virt, List<Soup> mesh, bool big) {
   Func<int, long> q = o => { ulong x = B.U64(F, o); return x < 0x50000000 ? -1 : (long)(x - 0x50000000); }; Func<int, int> P = o => (int)q(o); byte[] d = B.Sub(F, 0, virt); var phys = new List<byte>(); Action<int> pad = a => { while (phys.Count % a != 0) phys.Add(0); }; int al = big ? 65536 : 16;
   int sk = P(24), bones = P(sk + 40), nb = B.U16(F, sk + 108); var names = new List<string>(); for (int i = 0; i < nb; i++) { int a = P(bones + 80 * i + 48), e = a; while (F[e] != 0) e++; names.Add(System.Text.Encoding.ASCII.GetString(F, a, e - a)); }
   Func<string, byte> bone = n => { int i = names.IndexOf(n); if (i < 0) throw new Oops("the game's wheel file is not the expected one"); return (byte)i; }; byte lf = bone("rim_offset_mover_lf"), plain = bone("rim_non_dmg_lf"), edge = bone("rim_inside_edge_lf"); var done = new HashSet<int>(); int k0 = 0;
   for (int level = 0; level < 4; level++) { int lv = P(80 + 8 * level); if (lv < 0) continue; for (int m = 0; m < B.U16(F, lv + 8); m++) { int mo = P(P(lv) + 8 * m); for (int j = 0; j < B.U16(F, mo + 16); j++) {
      if (k0 >= mesh.Count) throw new Oops("the game's wheel file is not the expected one"); Soup s = Order(mesh[k0++]); int ge = P(P(mo + 8) + 8 * j), vb = P(ge + 8), de = P(vb + 64), n = s.P.Count, sat = virt + (int)(B.U64(F, vb + 24) - 0x60000000); pad(al); int vat = phys.Count; byte[] head = B.Sub(F, sat, 128);
      int[][] orders = { new[] { 2, 1, 0 }, new[] { 2, 0, 1 }, new[] { 0, 1, 2 } }; int[] od = orders[B.U32(head, 108)]; double[] top = { (1 << 24) - 1, (1 << 24) - 1, 65535 }; var lo = new double[3]; var step = new double[3]; bool fits = true;
      for (int c = 0; c < 3; c++) { lo[c] = BitConverter.ToSingle(head, 96 + 4 * c); step[c] = BitConverter.ToSingle(head, 112 + 4 * c); foreach (var p in s.P) if (p[od[c]] < lo[c] || p[od[c]] > lo[c] + step[c] * top[c]) fits = false; }
      if (!fits) for (int c = 0; c < 3; c++) { lo[c] = (float)(s.P.Min(p => p[od[c]]) - 1e-4); step[c] = (float)((s.P.Max(p => p[od[c]]) + 1e-4 - lo[c]) / (top[c] - 1)); Buffer.BlockCopy(BitConverter.GetBytes((float)lo[c]), 0, head, 96 + 4 * c, 4); Buffer.BlockCopy(BitConverter.GetBytes((float)step[c]), 0, head, 112 + 4 * c, 4); }
      var h0 = new uint[24]; for (int i = 0; i < 24; i++) h0[i] = B.U32(head, 4 * i); var body = new MemoryStream(); int at = 128, stride = 0;
      for (int c = 0; c < 52; c++) { int w = F[de + 208 + c]; if (w == 0) continue; stride += w; uint off = B.U32(F, de + 4 * c); int hit = -1, hits = 0; for (int i = 0; i < 20; i++) if (h0[i] != 0 && 2 * (h0[i] >> 8) == off) { hit = i; hits++; } if (hits != 1) throw new Oops("the game's wheel file is not the expected one"); B.P32(head, 4 * hit, (uint)(at / 2) << 8 | h0[hit] & 255); B.P32(d, de + 4 * c, (uint)at);
       for (int i = 0; i < n; i++) { if (c == 0) { var v = new long[3]; for (int a = 0; a < 3; a++) v[a] = (long)Math.Round((s.P[i][od[a]] - lo[a]) / step[a]); if (v.Min() < 0 || v[0] >= 1 << 24 || v[1] >= 1 << 24 || v[2] >= 65536) throw new Oops("the wheel does not fit its slot"); body.Write(BitConverter.GetBytes((uint)(v[0] << 8 | v[1] & 255)), 0, 4); body.Write(BitConverter.GetBytes((uint)(v[1] >> 8 | v[2] << 16)), 0, 4); }
        else { byte[] b = Channel(c, s.P[i], s.N[i], s.A[i], lf, plain, edge); for (int g = 0; g < w; g += b.Length) body.Write(b, 0, b.Length); } }
       at += w * n; }
      phys.AddRange(head); phys.AddRange(body.ToArray()); int vlen = 128 + (int)body.Length, ng, nf, nr; if (vlen % 4 != 0) throw new Oops("the wheel's data has an odd length"); byte[] ib = Groups(s, out ng, out nf, out nr); pad(al); int iat = phys.Count; phys.AddRange(ib);
      B.P64(d, de + 312, (ulong)(n * 1024L + 1 + 4 * stride)); B.P32(d, vb + 8, (uint)(vlen / 4)); B.P64(d, vb + 24, 0x60000000ul + (ulong)vat); int me = P(ge + 64), sb = P(me); B.P32(d, sb + 8, (uint)(ib.Length / 4)); B.P64(d, sb + 24, 0x60000000ul + (ulong)iat); B.P32(d, me + 8, (uint)ng | (uint)nf << 16); B.P32(d, me + 12, (uint)nr << 8 | (uint)nf >> 16);
      using (var sha = System.Security.Cryptography.SHA256.Create()) B.P64(d, ge + 48, BitConverter.ToUInt64(sha.ComputeHash(phys.GetRange(vat, vlen).Concat(ib).ToArray()), 0)); done.Add(vb + 24); done.Add(sb + 24); } } }
   if (k0 != mesh.Count) throw new Oops("the game's wheel file is not the expected one"); int kept = 0;
   // a small table of the game's lies between the big blocks: it moves along, or the game stops when the wheel is fitted
   for (int o = 24; o < virt - 7; o += 8) { ulong x = B.U64(F, o); if (done.Contains(o) || x < 0x60000000 || x >= 0x60000000 + (ulong)(F.Length - virt)) continue; int n = (int)B.U32(F, o - 16); if (B.U32(F, o - 12) != 0x80004 || n != 192) throw new Oops("the game's wheel file is not the expected one"); pad(256); B.P64(d, o, 0x60000000ul + (ulong)phys.Count); phys.AddRange(B.Sub(F, virt + (int)(x - 0x60000000), 4 * n)); kept++; }
   if (kept != 1) throw new Oops("the game's wheel file is not the expected one"); pad(phys.Count > 65536 ? 65536 : 256); return Rs6.Wrap(d.Concat(phys).ToArray(), 0x1fb1, (uint)virt | 0xb, (uint)phys.Count | 1); }

  /// `game`: the game's three files of the slot (close, middle, far) and the size of their first part.
  public static byte[][] Make(byte[] model, byte[][] game, int[] virt, Action<string> log) {
   Mesh M = Read(model); Cap(M); double r0 = 0, x0 = 1e9, x1 = -1e9; for (int i = 0; i < M.T.Count; i++) if (M.L[i] != 4) foreach (int v in M.T[i]) r0 = Math.Max(r0, Rad(M.V[v][1], M.V[v][2])); foreach (var v in M.V) x0 = Math.Min(x0, v[0]);
   double K = .4975 / r0, sh = -.2485 - x0 * K; for (int i = 0; i < M.V.Count; i++) { var v = M.V[i]; M.V[i] = new[] { v[0] * K + sh, v[1] * K, v[2] * K }; x1 = Math.Max(x1, M.V[i][0]); M.N[i] = Unit(M.N[i]); }
   foreach (var v in M.V) { if (v[0] > .05) v[0] = .05 + (v[0] - .05) * (.249 - .05) / (x1 - .05); Fit(v); }
   Func<int, bool> all = l => true, fine = l => l == 5 || l == 6 || l == 7, rest = l => !fine(l); int w = M.L.Count(fine); Soup full = Full(M, all); log("wheel: " + full.T.Count + " triangles close up");
   var mid = new List<Soup>(); foreach (int t in new[] { 7000, 3200 }) mid.Add(Both(Full(M, fine), Less(M, rest, t - w)));
   return new[] { Put(game[0], virt[0], new List<Soup> { full }, true), Put(game[1], virt[1], mid, true), Put(game[2], virt[2], new List<Soup> { Both(Less(M, fine, 260), Less(M, rest, 700)) }, false) }; }
 }
}
