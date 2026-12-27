using System; using System.IO; using System.Linq; using System.Collections.Generic;
namespace LckCarMaker {
 /// What this one car (Audi RS6-R ABT, HarvinoiiD) needs before it is built. Heights here are the maker's: 0 = the road.
 static class LidLamps { public static readonly HashSet<string> All = new HashSet<string> { "boot", "taillight_m1", "brakelight_m1", "indicator_lm", "indicator_rm", "reversinglight_l", "brakelight_m" }; }
 static class Tidy {
  public static List<Piece> Split(Piece p) { var par = Enumerable.Range(0, p.Points).ToArray(); Func<int, int> r = i => { while (par[i] != i) { par[i] = par[par[i]]; i = par[i]; } return i; }; var at = new Dictionary<string, int>(); for (int i = 0; i < p.Points; i++) { string k = Math.Round(p.P[3*i], 4) + "," + Math.Round(p.P[3*i+1], 4) + "," + Math.Round(p.P[3*i+2], 4); int o; if (at.TryGetValue(k, out o)) par[r(i)] = r(o); else at[k] = i; } for (int i = 0; i < p.T.Length; i += 3) { par[r(p.T[i])] = r(p.T[i+1]); par[r(p.T[i+1])] = r(p.T[i+2]); } return Enumerable.Range(0, p.T.Length / 3).GroupBy(t => r(p.T[3*t])).Select(g => V3.Pick(p, g.SelectMany(t => new[] { p.T[3*t], p.T[3*t+1], p.T[3*t+2] }).ToList())).Where(q => q != null).ToList(); }
  static readonly Dictionary<string, Mat> made = new Dictionary<string, Mat>();
  /// The same material in another job. `look`: the part of the game's own car whose lamp or pane it looks and works like, while it moves with the part it is on.
  static Mat As(Mat m, Role role, int code, bool inside, string look = null, bool cover = false) { string k = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(m) + "|" + role + "|" + code + "|" + inside + "|" + look + "|" + cover; Mat r; if (made.TryGetValue(k, out r)) return r; return made[k] = new Mat { Inside = inside, Name = m.Name, Shader = m.Shader, Role = role, Dif = m.Dif, Bump = m.Bump, Missing = m.Missing, Color = m.Color, Metal = m.Metal, Rough = m.Rough, Code = code, Look = look, Cover = cover }; }
  // GTA V colours these light cloth and leather pictures black by a setting; here the colour goes into the picture. Number: how bright it is afterwards.
  static readonly Dictionary<string, int> Tinted = new Dictionary<string, int> { { "leatherx_white", 34 }, { "alcantara_diff", 32 }, { "perforated_leather", 34 }, { "seatbelt_2_diff", 24 }, { "stitch_x4", 78 } };
  static Pic Tint(Pic p, int to) { byte[] px = Pics.Open(p, 0); if (px == null) throw new Oops("the picture " + p.Name + " cannot be opened"); double sum = 0, n = 0; for (int i = 0; i < px.Length; i += 4) if (px[i + 3] > 40) { sum += px[i] + px[i + 1] + px[i + 2]; n += 3; } double f = to / (sum / n); for (int i = 0; i < px.Length; i++) if (i % 4 != 3) px[i] = (byte)Math.Min(255, px[i] * f); return new Pic { Name = p.Name, W = p.W, H = p.H, Format = 87, Levels = new List<byte[]> { px } }; }
  // Trim codes of the game: 09 black outside, 0a bright, 2c/2d/2e cloth, plastic, leather inside.
  static int Code(string n, bool cabin) { switch (n) {
    case "leatherx_white": case "perforated_leather": return 0x2e; case "alcantara_diff": case "seatbelt_2_diff": return 0x2c; case "alu_satin": return 0x0a;
    case "?black": case "plastic_diff": case "?vehicle_generic_smallspecmap": return cabin ? 0x2d : 9;
    case "chrome": case "carbon": case "carbon_black": case "engine_diff": case "undercarriage_001_diff": case "alu": case "grille7_diff": case "grille300_diff": return 9; } return 0; }
  static bool Inside(float x, float y, float z) { return y > -2.25f && y < 1.02f && z > 0.27f && z < 1.385f && Math.Abs(x) < (z > 0.95f ? 0.80f - 0.44f * (z - 0.95f) : 0.79f) - 0.03f; }
  public static void Go(Scene s, Action<string> log) {
   var o = new List<Piece>(); var count = new SortedDictionary<string, int>(); Action<string, int> note = (k, n) => { int v; count.TryGetValue(k, out v); count[k] = v + n; };
   foreach (var t in Tinted) foreach (var same in s.Near.Select(p => p.M).Distinct().Where(m => m.Dif != null && m.Dif.Name.ToLowerInvariant() == t.Key).GroupBy(m => m.Dif).ToList()) { Pic q = Tint(same.Key, t.Value); q.Name = t.Key; foreach (Mat m in same) m.Dif = q; }
   Pic dash = s.Near.First(p => p.M.Dif != null && p.M.Dif.Name.ToLowerInvariant() == "dash").M.Dif;
   Mat roof = new Mat { Name = "roof glass", Shader = "vehicle_mesh", Role = Role.Solid, Missing = "black", Rough = 0.04f, Metal = 0 };
   // joints: the number plate on its holder (which leans by 13.2 degrees), the four pipes, the front plate out of sight (the car has no place for one)
   s.Pivot["plate_r"] = new[] { 0f, -2.3735f, 0.7690f }; s.Pivot["plate_f"] = new[] { 0f, 2.20f, 0.45f };
   foreach (int q in new[] { -1, 1 }) { s.Pivot["reversinglight_" + (q < 0 ? "l" : "r")] = new[] { q * 0.383f, -2.36f, 0.826f }; s.Pivot["marker_" + (q < 0 ? "l" : "r") + "s3"] = new[] { q * 0.70f, -2.25f, 0.82f }; s.Pivot["marker_" + (q < 0 ? "l" : "r") + "s"] = new[] { q * 0.75f, 2.06f, 0.69f }; } s.Pivot["brakelight_m"] = new[] { 0f, -1.845f, 1.325f };
   s.Pivot["taillight_m1"] = new[] { 0f, -2.34f, 0.82f }; s.Pivot["brakelight_m1"] = new[] { 0f, -2.33f, 0.815f }; s.Pivot["indicator_lm"] = new[] { -0.5f, -2.33f, 0.895f }; s.Pivot["indicator_rm"] = new[] { 0.5f, -2.33f, 0.895f }; s.Pivot["platelight1"] = new[] { 0.14f, -2.38f, 0.86f }; foreach (string w in new[] { "boot_breakin", "boot_latch", "boot_mesh", "mod_spoiler_attach" }) s.Pivot[w] = new[] { 0f, -2.2f, 0.62f };
   float[] e1 = s.Pivot["exhaust"], e2 = s.Pivot["exhaust_2"], e3 = s.Pivot["exhaust_3"], e4 = s.Pivot["exhaust_4"]; s.Pivot["exhaust_3"] = e2; s.Pivot["exhaust_2"] = e3; s.Pivot["exhaust_4"] = e4;
   s.Near = Clear(s.Near, log);   // no sensor cover at the top of the windscreen
   foreach (Piece p0 in s.Near) {
    Piece p = p0; string n = p.M.Dif != null ? p.M.Dif.Name.ToLowerInvariant() : "?" + (p.M.Missing ?? "").ToLowerInvariant(), sh = p.M.Shader, part = p.Part; int tris = p.T.Length / 3; float[] b = Scene.Box(new[] { p }); float x = (b[0] + b[3]) / 2, y = (b[1] + b[4]) / 2, z = (b[2] + b[5]) / 2; string sd = x < 0 ? "l" : "r";
    if (b[5] < 0.02f) { note("signs thrown on the road left out", tris); continue; }
    if (part == "misc_plate" && n == "red1") { note("lettering of the maker's own number plate left out", tris); continue; }
    if (sh == "vehicle_vehglass_inner" && (part == "misc_u" || part == "misc_v")) { p.M = As(roof, Role.Solid, 0x2c, true); p.Part = "bodyshell"; o.Add(p); note("glass roof from inside: blind closed", tris); continue; }
    if (sh == "vehicle_vehglass_inner") { note("inner panes left out (made anew)", tris); continue; }
    if (part == "misc_plate" || part == "misc_e" || part == "wiper_b") p.Part = part = "boot"; if (part == "misc_x") p.Part = part = "bonnet";
    if (part == "door_hatch_l") p.Part = part = "door_dside_f"; if (part == "door_hatch_r") p.Part = part = "door_pside_f";
    bool lid = part == "boot" || y < -1.5f && System.Text.RegularExpressions.Regex.IsMatch(part, "^(taillight|reversinglight|brakelight|indicator)") && Math.Abs(x) < 0.615f;
    if (p.M.Role == Role.Glass) {
     if (part == "window_lm" || part == "window_rm") { p.M = As(p.M, Role.Glass, 0, false, "window_quarter_" + sd + "r"); p.Part = "bodyshell"; o.Add(p); note("rear side panes", tris); continue; }
     if (part == "windscreen_r") { p.M = As(p.M, Role.Glass, 0, false, "windscreen_r"); p.Part = "boot"; o.Add(p); note("rear screen on the tailgate", tris); continue; }
     if (part == "misc_u" || part == "misc_v") { p.M = roof; p.Part = "bodyshell"; o.Add(p); note("glass roof as gloss black", tris); continue; }
     if (part.StartsWith("window_") || part == "windscreen") { o.Add(p); note("panes", tris); continue; }
     if (tris > 300) { bool front = y > 0; p.M = As(p.M, Role.Glass, 0, false, (front ? "headlight_" : "taillight_") + sd + "_glass", true); p.Part = lid ? "boot" : "bodyshell"; o.Add(p); note(front ? "clear headlamp covers" : "rear lamp covers", tris); continue; }
     note("small coloured glass over the lamps left out", tris); continue; }
    if (p.M.Role == Role.Lamp) {
     if (n.StartsWith("?script_rt")) { note("live dials left out (GTA V draws them itself)", tris); continue; }
     if (n == "?vehicle_generic_smallspecmap") { p.M = As(p.M, Role.Solid, 0x2d, true); if (!part.StartsWith("door_")) p.Part = "chassis"; o.Add(p); note("light strips inside as plain trim", tris); continue; }
     if (n == "dash_gauge") { note("warning lamps left out", tris); continue; }
     if (n == "dash_alpha" || n == "dash" || n == "dash_radio_stock") { p.M = As(p.M, Role.Solid, 0, true); if (n == "dash_alpha") p.M.Dif = dash; p.Part = "chassis"; o.Add(p); note("screens", tris); continue; }
     if (n == "interior_emi" || n == "interior2_emi") { p.M = As(p.M, Role.Cutout, 0, true); if (part.StartsWith("misc") || part == "boot") p.Part = "chassis"; o.Add(p); note("button signs", tris); continue; }
     string lamp = null; string at = lid ? "boot" : null;
     if (part.StartsWith("extralight")) lamp = "headlight_hi"; else if (part.StartsWith("headlight")) lamp = b[0] < -0.82f || b[3] > 0.82f ? "drlight" : "headlight";
     else if (part == "brakelight_m") { lamp = z > 1.2f ? "brakelight_m" : "platelight"; }
     else if (p.Lamp != null) lamp = p.Lamp; if (lamp == null) throw new Oops("a lamp without a job: " + part + " " + n);
     if (lamp == "brakelight" && y < -2 && n == "taillight_emi_custom2" && b[5] - b[2] > 0.08f) { lamp = "taillight"; note("outer blade and strip as running light", tris); }
     if (lamp == "platelight") { foreach (Piece q in Halves(p)) { q.Lamp = "platelight"; q.Part = "boot"; o.Add(q); } note("number plate lights", tris); continue; }
     if (lamp == "indicator" && y > 0.4f && y < 0.9f) { p.Part = x < 0 ? "door_dside_f" : "door_pside_f"; p.Lamp = lamp; o.Add(p); note("mirror indicators", tris); continue; }
     // the upper bar of a real RS6 lights with the brakes too: its lower half goes to them, its upper half stays the indicator
     if (lamp == "indicator" && y < -2) { Piece low = Slice(p, true); p = Slice(p, false); foreach (Piece q in new[] { low, p }) { string job = q == low ? "brakelight" : "indicator"; q.Lamp = job; if (lid) { q.M = As(q.M, Role.Lamp, 0, false, job + "_" + sd + (q == low ? "" : "r") + "_glass"); q.Part = q == low ? "brakelight_m1" : sd == "l" ? "indicator_lm" : "indicator_rm"; } else q.Part = "bodyshell"; o.Add(q); } note("upper bar shared by brakes and indicator" + (lid ? " on the tailgate" : ""), tris); continue; }
     p.Lamp = lamp; if (lid) { p.M = As(p.M, Role.Lamp, 0, false, lamp == "brakelight_m" ? "brakelight_m_glass" : lamp == "reversinglight" ? "reversinglight_r_glass" : lamp + "_" + sd + (lamp == "indicator" ? "r" : "") + "_glass"); p.Part = lamp == "taillight" ? "taillight_m1" : lamp == "indicator" ? "indicator_" + sd + "r1" : lamp == "reversinglight" ? "reversinglight_l" : lamp == "brakelight_m" ? "brakelight_m" : "brakelight_m1"; }
     else p.Part = "bodyshell"; o.Add(p); note(lamp + (lid ? " on the tailgate" : ""), tris); continue; }
    if (p.M.Role == Role.Paint) { o.Add(p); continue; }
    bool cabin = part == "chassis" && y < 1.1f && n != "red1" || part == "steeringwheel" || part == "screen_dials"; if (n == "grill1") p.M = As(p.M, Role.Cutout, 0, false);
    if (p.M.Role == Role.Cutout) { p.M = As(p.M, Role.Cutout, 0, part == "steeringwheel" || Inside(x, y, z)); o.Add(p); continue; }
    var ti = new List<int>(); var tx = new List<int>(); for (int t = 0; t < p.T.Length; t += 3) { float a = 0, d = 0, e = 0; for (int k = 0; k < 3; k++) { a += p.P[3 * p.T[t + k]] / 3; d += p.P[3 * p.T[t + k] + 1] / 3; e += p.P[3 * p.T[t + k] + 2] / 3; } float un = 0; for (int k = 0; k < 3; k++) un += p.N[3 * p.T[t + k] + 2] / 3; bool skin = (e > 1.33f || e > 1.27f && d > 0.2f && d < 0.43f) && un > 0.5f && n == "?black";   // the black roof seen from above is outside, whatever its height
     var to = part == "steeringwheel" || Inside(a, d, e) && !skin ? ti : tx; to.Add(p.T[t]); to.Add(p.T[t + 1]); to.Add(p.T[t + 2]); }
    if (ti.Count > 0) { Piece q = V3.Pick(p, ti); if (q != null) { q.M = As(p.M, Role.Solid, Code(n, true), true); o.Add(q); } } if (tx.Count > 0) { Piece q = V3.Pick(p, tx); if (q != null) { q.M = As(p.M, Role.Solid, Code(n, false), false); o.Add(q); } } }
   s.Near = o; foreach (var k in count) log("tidy: " + k.Key + " " + k.Value); }
  /// Takes the camera and rain sensor cover off the top middle of the windscreen (black field on the glass and the box behind it): everything between
  /// the black edge at the top and the foot of the mirror goes, both openings are closed. The mirror keeps its foot on the glass.
  static List<Piece> Clear(List<Piece> all, Action<string> log) {
   const float Y1 = 0.398f, Y2 = 0.551f, Low = 1.245f, Half = 0.16f; Func<float[], float> front = q => (q[1] - 0.398f) * 0.055f - (q[2] - 1.267f) * 0.030f, back = q => Y2 - q[1];   // front: the slope of the roof lining's own front edge; back: just before the mirror's foot
   var pane = new List<float[]>(); Piece glass = all.First(q => q.Part == "windscreen" && q.M.Role == Role.Glass && q.M.Shader != "vehicle_vehglass_inner"); var o = new List<Piece>(); int gone = 0, caps = 0;
   var cut = new Dictionary<int, List<float[]>> { { 0, new List<float[]>() }, { 1, new List<float[]>() } }; Piece last = null; var kept = new List<Piece>();
   foreach (Piece p0 in all) {
    float[] b0 = Scene.Box(new[] { p0 }); if (p0.M.Role != Role.Solid || b0[0] > Half || b0[3] < -Half || b0[4] < Y1 || b0[1] > Y2 || b0[5] < Low || p0.M.Dif != null && p0.M.Dif.Name.ToLowerInvariant() == "alcantara_diff") { o.Add(p0); continue; }
    foreach (Piece p in Split(p0)) {
     float[] b = Scene.Box(new[] { p }); if (b[5] < Low || b[4] < Y1 || b[1] > Y2 || b[0] > Half || b[3] < -Half) { o.Add(p); continue; }
     var P = new List<float>(); var N = new List<float>(); var U = new List<float>(); var T = new List<int>(); bool uv = p.UV != null; int nu = uv ? p.UV.Length / p.Points : 0; bool hit = false;
     for (int t = 0; t < p.T.Length; t += 3) {
      var poly = new List<float[]>(); for (int k = 0; k < 3; k++) { int v = p.T[t + k]; var q = new float[6 + nu]; for (int j = 0; j < 3; j++) { q[j] = p.P[3 * v + j]; q[3 + j] = p.N[3 * v + j]; } for (int j = 0; j < nu; j++) q[6 + j] = p.UV[nu * v + j]; poly.Add(q); }
      float cx = poly.Average(q => q[0]), cz = poly.Average(q => q[2]); float lo = poly.Min(q => q[1]), hi = poly.Max(q => q[1]);
      if (Math.Abs(cx) > Half || cz < Low - 0.06f || hi <= Y1 || lo >= Y2 || poly.All(q => front(q) <= 0)) { Put(poly, P, N, U, T, nu); continue; }
      hit = true; gone++; List<float[]> seg;
      var a = Side(poly, front, out seg); if (a.Count > 2) { Put(a, P, N, U, T, nu); if (seg.Count == 2) { cut[0].Add(seg[0]); cut[0].Add(seg[1]); } }
      var c = Side(poly, back, out seg); if (c.Count > 2) { Put(c, P, N, U, T, nu); if (seg.Count == 2) { cut[1].Add(seg[0]); cut[1].Add(seg[1]); } }
      var mid = Side(Side(poly, q => -front(q), out seg), q => -back(q), out seg); if (mid.Count > 2 && mid.Average(q => q[5]) > 0.7f) for (int k = 1; k + 1 < mid.Count; k++) { pane.Add(mid[0]); pane.Add(mid[k]); pane.Add(mid[k + 1]); } }
     if (!hit) { o.Add(p); continue; } last = p; if (T.Count > 0) { o.Add(new Piece { Part = p.Part, Lamp = p.Lamp, M = p.M, P = P.ToArray(), N = N.ToArray(), UV = uv ? U.ToArray() : null, T = T.ToArray() }); kept.Add(o[o.Count - 1]); } } }
   if (gone == 0) throw new Oops("the sensor cover was not found");
   int nu2 = last.UV != null ? last.UV.Length / last.Points : 0;
   foreach (var side in cut) { var L = side.Value; if (L.Count == 0) continue; float[] n = side.Key == 0 ? new[] { 0f, 0.8779f, -0.4788f } : new[] { 0f, -1f, 0f }; var P = new List<float>(); var N = new List<float>(); var U = new List<float>(); var T = new List<int>(); var m = new float[6 + nu2]; for (int j = 0; j < 3; j++) m[j] = L.Average(q => q[j]);
    for (int i = 0; i < L.Count; i += 2) { var tri = new List<float[]> { m, L[i], L[i + 1] }.Select(q => { var r = (float[])q.Clone(); for (int j = 0; j < 3; j++) r[3 + j] = n[j]; return r; }).ToList(); float d = Turn(tri, n); if (Math.Abs(d) < 1e-9f) continue; if (d < 0) tri.Reverse(); Put(tri, P, N, U, T, nu2); caps++; }
    o.Add(new Piece { Part = last.Part, M = last.M, P = P.ToArray(), N = N.ToArray(), UV = nu2 > 0 ? U.ToArray() : null, T = T.ToArray() }); }
   // the mirror's foot reached up into the hole in the glass and showed in front of it: glass over the foot too, and the foot 11 mm behind it (its lower end, where the arm is, stays)
   { Func<float, float, float, bool> foot = (x, y, z) => Math.Abs(x) < 0.06f && y > Y2 - 1e-4f && y < 0.68f && z > Low - 0.12f; const float Deep = 0.011f; var top = new List<float[]>();
     foreach (Piece q in kept) for (int i = 0; i < q.T.Length; i += 3) { var f = new List<float[]>(); float up = 0; bool all3 = true; for (int k = 0; k < 3; k++) { int v = q.T[i + k]; float[] w = { q.P[3 * v], q.P[3 * v + 1], q.P[3 * v + 2], q.N[3 * v], q.N[3 * v + 1], q.N[3 * v + 2] }; f.Add(w); up += q.N[3 * v + 2] / 3; all3 &= foot(w[0], w[1], w[2]); } if (all3 && up > 0.7f) { top.AddRange(f); pane.AddRange(f); } }
     if (top.Count == 0) throw new Oops("the mirror's foot was not found"); float my = top.Average(q => q[1]), mz = top.Average(q => q[2]), sl = top.Sum(q => (q[1] - my) * (q[2] - mz)) / top.Sum(q => (q[1] - my) * (q[1] - my)), c = 1 / (float)Math.Sqrt(1 + sl * sl);
     var three = new List<Piece>(kept) { o[o.Count - 1] }; float far = 0; Func<Piece, int, float> deep = (q, v) => (mz + sl * (q.P[3 * v + 1] - my) - q.P[3 * v + 2]) * c;
     foreach (Piece q in three) for (int v = 0; v < q.Points; v++) if (foot(q.P[3 * v], q.P[3 * v + 1], q.P[3 * v + 2])) far = Math.Max(far, deep(q, v)); int moved = 0;
     foreach (Piece q in three) for (int v = 0; v < q.Points; v++) if (foot(q.P[3 * v], q.P[3 * v + 1], q.P[3 * v + 2])) { float by = Deep * (1 - Math.Max(0, deep(q, v)) / far); q.P[3 * v + 1] += by * sl * c; q.P[3 * v + 2] -= by * c; moved++; }
     log("tidy: mirror's foot put behind the glass, points " + moved + ", foot " + (far * 1000).ToString("0") + " mm high"); }
   // the maker's glass has a hole behind the black field: glass where the field was
   { var P = new List<float>(); var N = new List<float>(); var U = new List<float>(); var T = new List<int>(); int gu = glass.UV != null ? glass.UV.Length / glass.Points : 0; for (int i = 0; i < pane.Count; i += 3) { var tri = pane.GetRange(i, 3).Select(q => { var r = new float[6 + gu]; Array.Copy(q, r, 6); return r; }).ToList(); if (Turn(tri, new[] { 0f, 0.4f, 0.9f }) < 0) tri.Reverse(); Put(tri, P, N, U, T, gu); }
     if (T.Count == 0) throw new Oops("no glass for the hole"); o.Add(new Piece { Part = glass.Part, Lamp = glass.Lamp, M = glass.M, P = P.ToArray(), N = N.ToArray(), UV = gu > 0 ? U.ToArray() : null, T = T.ToArray() }); log("tidy: glass put into the hole " + T.Count / 3); }
   log("tidy: sensor cover on the windscreen taken off " + gone + ", closed with " + caps); return o; }
  static float Turn(List<float[]> t, float[] n) { var a = new float[3]; var b = new float[3]; for (int j = 0; j < 3; j++) { a[j] = t[1][j] - t[0][j]; b[j] = t[2][j] - t[0][j]; } return (a[1] * b[2] - a[2] * b[1]) * n[0] + (a[2] * b[0] - a[0] * b[2]) * n[1] + (a[0] * b[1] - a[1] * b[0]) * n[2]; }
  static void Put(List<float[]> poly, List<float> P, List<float> N, List<float> U, List<int> T, int nu) { int a = P.Count / 3; foreach (var q in poly) { for (int j = 0; j < 3; j++) { P.Add(q[j]); N.Add(q[3 + j]); } for (int j = 0; j < nu; j++) U.Add(q[6 + j]); } for (int k = 1; k + 1 < poly.Count; k++) { T.Add(a); T.Add(a + k); T.Add(a + k + 1); } }
  /// The part of a face where g is not above 0, and the edge where it was cut.
  static List<float[]> Side(List<float[]> poly, Func<float[], float> g, out List<float[]> seg) { var r = new List<float[]>(); seg = new List<float[]>(); for (int i = 0; i < poly.Count; i++) { var a = poly[i]; var b = poly[(i + 1) % poly.Count]; float ga = g(a), gb = g(b); if (ga <= 0) r.Add(a); if (ga <= 0 != gb <= 0) { float f = ga / (ga - gb); var q = new float[a.Length]; for (int j = 0; j < q.Length; j++) q[j] = a[j] + f * (b[j] - a[j]); r.Add(q); seg.Add(q); } } return r; }
  /// The lower or upper half of a long flat strip, cut along its middle.
  static Piece Slice(Piece p, bool low) {
   int n = p.Points; var f = new double[n]; for (int i = 0; i < n; i++) { double x = p.P[3 * i], a = p.P[3 * i + 2], b = a; for (int t = 0; t < p.T.Length; t += 3) for (int k = 0; k < 3; k++) { int u = p.T[t + k], v = p.T[t + (k + 1) % 3]; double xu = p.P[3 * u], xv = p.P[3 * v]; if (Math.Min(xu, xv) > x || Math.Max(xu, xv) < x) continue; double g = Math.Abs(xv - xu) < 1e-7 ? 0 : (x - xu) / (xv - xu), z = p.P[3 * u + 2] + g * (p.P[3 * v + 2] - p.P[3 * u + 2]); a = Math.Min(a, z); b = Math.Max(b, z); } f[i] = (p.P[3 * i + 2] - (a + b) / 2) * (low ? -1 : 1); }
   var P = new List<float>(); var N = new List<float>(); var U = new List<float>(); var T = new List<int>();
   for (int t = 0; t < p.T.Length; t += 3) { var poly = new List<int>(); for (int k = 0; k < 3; k++) { int u = p.T[t + k], v = p.T[t + (k + 1) % 3]; if (f[u] >= 0) poly.Add(Put(p, u, u, 0, P, N, U)); if (f[u] >= 0 != f[v] >= 0 && Math.Abs(f[u] - f[v]) > 1e-9) poly.Add(Put(p, u, v, (float)(f[u] / (f[u] - f[v])), P, N, U)); } for (int k = 2; k < poly.Count; k++) { T.Add(poly[0]); T.Add(poly[k - 1]); T.Add(poly[k]); } }
   if (T.Count == 0) throw new Oops("the upper bar cannot be cut in two"); return new Piece { Part = p.Part, Lamp = p.Lamp, M = p.M, P = P.ToArray(), N = N.ToArray(), UV = p.UV == null ? null : U.ToArray(), T = T.ToArray() }; }
  static int Put(Piece p, int u, int v, float g, List<float> P, List<float> N, List<float> U) { for (int k = 0; k < 3; k++) { P.Add(p.P[3 * u + k] + g * (p.P[3 * v + k] - p.P[3 * u + k])); N.Add(p.N[3 * u + k] + g * (p.N[3 * v + k] - p.N[3 * u + k])); } if (p.UV != null) for (int k = 0; k < 2; k++) U.Add(p.UV[2 * u + k] + g * (p.UV[2 * v + k] - p.UV[2 * u + k])); return P.Count / 3 - 1; }
  static List<Piece> Halves(Piece p) { var r = new List<Piece>(); foreach (int side in new[] { -1, 1 }) { var t = new List<int>(); for (int i = 0; i < p.T.Length; i += 3) { float x = 0; for (int k = 0; k < 3; k++) x += p.P[3 * p.T[i + k]]; if ((x < 0 ? -1 : 1) == side) for (int k = 0; k < 3; k++) t.Add(p.T[i + k]); } Piece q = V3.Pick(p, t); if (q != null) r.Add(q); } return r; } } }
