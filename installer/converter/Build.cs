// LCK Car Maker - puts a car model onto one of the game's own cars: its skeleton, wheels, suspension and driving stay, the body becomes the new one.
// The steps and the packed formats follow Vehicle Forge's compiler (zexrox, GPL-3.0; its triangle groups from OpenRage, MIT), written anew here in C#
// and checked against cars that already look right in the game.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LckCarMaker
{
    /// One of the game's three model files, opened to be rebuilt.
    class Shell
    {
        public List<byte> V; public byte[] D, G; public MemoryStream Out = new MemoryStream(); public int Virt;
        public string[] Bone; public int[] Parent; public Dictionary<string, int> Id = new Dictionary<string, int>(); public int Dr, Sk, Group; public List<Sec>[] Level = new List<Sec>[4]; public List<int>[] Groups = new List<int>[4];
        public class Sec { public int Mat, Geo, Vb, Decl, Count, At; public uint Family; public byte Bucket; public int[] Chan = new int[52]; public uint[] Head = new uint[20]; public int[] Bones; public float[] Pos; }

        public Shell(byte[] raw)
        {
            D = raw; Virt = FindVirt(raw); if (Virt < 0) throw new Oops("this car's own model is laid out in a way this program does not know: pick another donor"); G = B.Sub(raw, Virt, raw.Length - Virt); D = B.Sub(raw, 0, Virt); V = new List<byte>(D);
            Dr = P(24); Sk = P(Dr + 24); Group = P(Dr + 16); int n = B.U16(D, Sk + 108), b = P(Sk + 40); Bone = new string[n]; Parent = new int[n]; for (int i = 0; i < n; i++) { Bone[i] = Text(P(b + 80 * i + 48)); Parent[i] = B.U16(D, b + 80 * i + 70); if (Parent[i] == 65535) Parent[i] = -1; Id[Bone[i]] = i; }
            for (int l = 0; l < 4; l++) { int lv = P(Dr + 80 + 8 * l); if (lv < 0) continue; Level[l] = new List<Sec>(); Groups[l] = new List<int>(); for (int m = 0; m < B.U16(D, lv + 8); m++) { int mo = P(P(lv) + 8 * m), c = B.U16(D, mo + 16); Groups[l].Add(c); for (int i = 0; i < c; i++) Level[l].Add(Read(P(P(mo + 8) + 8 * i), B.U16(D, P(mo + 32) + 2 * i))); } }
        }
        public int P(int o) { if (o < 0 || o + 8 > D.Length) return -1; ulong q = B.U64(D, o); return q < 0x50000000 || q - 0x50000000 >= (ulong)D.Length ? -1 : (int)(q - 0x50000000); }
        string Text(int a) { if (a < 0) return "?"; int e = a; while (e < D.Length && D[e] != 0) e++; return Encoding.ASCII.GetString(D, a, e - a); }
        /// The size of the first part is not in the file: it is where the first vertex data shows the header its description promises.
        static int FindVirt(byte[] v)
        {
            Func<int, int> p = o => { if (o < 0 || o + 8 > v.Length) return -1; ulong q = B.U64(v, o); return q < 0x50000000 || q - 0x50000000 >= (ulong)v.Length ? -1 : (int)(q - 0x50000000); };
            var at = new List<long>(); var want = new List<uint[]>(); int dr = p(24), far = 0;
            for (int l = 0; l < 4; l++) { int lv = p(dr + 80 + 8 * l); if (lv < 0) continue; for (int m = 0; m < B.U16(v, lv + 8); m++) { int mo = p(p(lv) + 8 * m); for (int i = 0; i < B.U16(v, mo + 16); i++) { int vb = p(p(p(mo + 8) + 8 * i) + 8), de = p(vb + 64); if (de < 0) return -1; far = Math.Max(far, de + 320); var w = new List<uint>(); for (int c = 0; c < 52; c++) if (v[de + 208 + c] != 0) w.Add(B.U32(v, de + 4 * c)); at.Add((long)B.U64(v, vb + 24) - 0x60000000); want.Add(w.ToArray()); } } }
            if (at.Count == 0) return -1; long top = at.Max(); for (long x = (far + 15) & ~15; x + top + 128 <= v.Length; x += 16) { bool all = true; for (int s = 0; s < at.Count && all; s++) foreach (uint o in want[s]) { bool one = false; for (int k = 0; k < 20 && !one; k++) one = (B.U32(v, (int)(x + at[s]) + 4 * k) >> 8) * 2 == o; if (!one) { all = false; break; } } if (all) return (int)x; } return -1;
        }
        Sec Read(int g, int mat)
        {
            var s = new Sec { Geo = g, Mat = mat, Vb = P(g + 8) }; s.Decl = P(s.Vb + 64); s.At = (int)((long)B.U64(D, s.Vb + 24) - 0x60000000); s.Count = (int)(B.U64(D, s.Decl + 312) >> 10); int r = Record(mat); s.Family = B.U32(D, r); s.Bucket = D[r + 57];
            for (int k = 0; k < 20; k++) s.Head[k] = B.U32(G, s.At + 4 * k); for (int c = 0; c < 52; c++) { s.Chan[c] = -1; if (D[s.Decl + 208 + c] == 0) continue; uint o = B.U32(D, s.Decl + 4 * c); for (int k = 0; k < 20; k++) if (s.Head[k] != 0 && (s.Head[k] >> 8) * 2 == o) s.Chan[c] = k; } return s;
        }
        public int Record(int mat) { return P(P(Group + 16) + 8 * mat); }
        public int Materials { get { return B.U16(D, Group + 24); } }
        public int Width(Sec s, int c) { return D[s.Decl + 208 + c]; }
        public int Where(Sec s, int c, int i) { return s.At + (int)B.U32(D, s.Decl + 4 * c) + i * Width(s, c); }

        /// The strongest bone of each point.
        public int[] BonesOf(Sec s)
        {
            if (s.Bones != null) return s.Bones; var r = new int[s.Count]; int w = Width(s, 20); if (w == 0) return s.Bones = r;
            for (int i = 0; i < s.Count; i++) { int a = Where(s, 20, i); if (w == 1) r[i] = G[a]; else if (w == 2) r[i] = B.U16(G, a); else { int best = 0, q = Width(s, 16) == 4 ? Where(s, 16, i) : -1; if (q >= 0) for (int k = 1; k < 4; k++) if (G[q + k] > G[q + best]) best = k; r[i] = w == 4 ? G[a + best] : B.U16(G, a + 2 * best); } } return s.Bones = r;
        }
        static readonly int[][] Axes = { new[] { 2, 1, 0 }, new[] { 2, 0, 1 }, new[] { 0, 1, 2 } };
        public float[] PointsOf(Sec s)
        {
            if (s.Pos != null) return s.Pos; var r = new float[3 * s.Count]; int q = s.At + 96; if (Width(s, 0) == 12) { for (int i = 0; i < r.Length; i++) r[i] = BitConverter.ToSingle(G, Where(s, 0, i / 3) + 4 * (i % 3)); return s.Pos = r; } if (Width(s, 0) != 8 || B.U32(G, q + 12) > 2) return s.Pos = r; int[] ax = Axes[B.U32(G, q + 12)]; float[] o = new float[3], st = new float[3]; for (int k = 0; k < 3; k++) { o[k] = BitConverter.ToSingle(G, q + 4 * k); st[k] = BitConverter.ToSingle(G, q + 16 + 4 * k); }
            for (int i = 0; i < s.Count; i++) { int a = Where(s, 0, i); uint x = B.U32(G, a), y = B.U32(G, a + 4); r[3 * i + ax[0]] = o[0] + (x >> 8) * st[0]; r[3 * i + ax[1]] = o[1] + ((y & 65535) << 8 | x & 255) * st[1]; r[3 * i + ax[2]] = o[2] + (y >> 16) * st[2]; } return s.Pos = r;
        }
        public int[] TrisOf(Sec s)
        {
            int h = P(s.Geo + 64), ib = P(h), a = (int)((long)B.U64(D, ib + 24) - 0x60000000), n = B.U16(G, a), f = (int)B.U32(G, a + 4), t = a + 12 + 16 * n, v = t + 4 * f; var r = new int[3 * f];
            for (int i = 0; i < f; i++) { uint x = B.U32(G, t + 4 * i); int g = (int)(x >> 21) & 0x7ff, e = B.U16(G, a + 12 + 16 * g + 4); r[3 * i] = B.U16(G, v + 2 * (e + (int)(x & 127))); r[3 * i + 1] = B.U16(G, v + 2 * (e + (int)(x >> 7 & 127))); r[3 * i + 2] = B.U16(G, v + 2 * (e + (int)(x >> 14 & 127))); } return r;
        }

        // ---- writing ----
        public int Add(byte[] b) { return Add(b, 16); }
        public int Add(byte[] b, int align) { while (V.Count % align != 0) V.Add(0); int a = V.Count; V.AddRange(b); return a; }
        public int Clone(int o, int n) { var b = new byte[n]; for (int i = 0; i < n; i++) b[i] = V[o + i]; return Add(b); }
        public void Link(int at, int to) { B.P64(V, at, 0x50000000UL + (uint)to); }
        public uint AddG(byte[] b, int align) { while (Out.Length % align != 0) Out.WriteByte(0); uint a = (uint)Out.Length; Out.Write(b, 0, b.Length); return a; }

        // ---- the skeleton ----
        float F(int o) { return BitConverter.ToSingle(D, o); }
        public float[] Inv(int bone) { int a = P(Sk + 48) + 64 * bone; var r = new float[12]; for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) r[3 * i + k] = F(a + 16 * i + 4 * k); return r; }
        public float[] World(int bone)
        {
            float[] m = Inv(bone); float a = m[0], b = m[1], c = m[2], d = m[3], e = m[4], f = m[5], g = m[6], h = m[7], i = m[8], t = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g); if (Math.Abs(t) < 1e-9) return new float[3];
            float[] n = { (e * i - f * h) / t, (c * h - b * i) / t, (b * f - c * e) / t, (f * g - d * i) / t, (a * i - c * g) / t, (c * d - a * f) / t, (d * h - e * g) / t, (b * g - a * h) / t, (a * e - b * d) / t };
            return new[] { -(m[9] * n[0] + m[10] * n[3] + m[11] * n[6]), -(m[9] * n[1] + m[10] * n[4] + m[11] * n[7]), -(m[9] * n[2] + m[10] * n[5] + m[11] * n[8]) };
        }
        void Shift(int at, float[] by) { for (int k = 0; k < 3; k++) B.P32(V, at + 4 * k, BitConverter.ToUInt32(BitConverter.GetBytes(Now(at + 4 * k) + by[k]), 0)); }
        float Now(int o) { return BitConverter.ToSingle(new[] { V[o], V[o + 1], V[o + 2], V[o + 3] }, 0); }
        static float[] Row(float[] d, float[] m) { return new[] { d[0] * m[0] + d[1] * m[3] + d[2] * m[6], d[0] * m[1] + d[1] * m[4] + d[2] * m[7], d[0] * m[2] + d[1] * m[5] + d[2] * m[8] }; }
        /// Leans a plate joint (nothing hangs on it, its parent is not turned) by so many degrees from upright.
        public void Lean(int bone, double deg)
        {
            for (int i = 0; i < Bone.Length; i++) if (Parent[i] == bone) throw new Oops("something hangs on the plate joint");
            float[] w = Rest(Parent[bone]); double t = deg * Math.PI / 180; float c = (float)Math.Cos(t), n = (float)Math.Sin(t); int de = P(Sk + 40) + 80 * bone, inv = P(Sk + 48) + 64 * bone, loc = P(Sk + 56) + 64 * bone;
            Action<int, float> F = (o, v) => B.P32(V, o, BitConverter.ToUInt32(BitConverter.GetBytes(v), 0));
            if (Math.Abs(Now(de)) > 1e-3 || Math.Abs(Now(de + 8)) < .97 || Math.Abs(Now(inv + 20) - Now(loc + 20)) > 1e-3) throw new Oops("the plate joint is not turned as expected");
            float[] p = { w[0] + Now(de + 16), w[1] + Now(de + 20), w[2] + Now(de + 24) }; F(de, 0); F(de + 4, -(float)Math.Sin(t / 2)); F(de + 8, -(float)Math.Cos(t / 2)); F(de + 12, 0);
            foreach (int m in new[] { inv, loc }) { F(m + 20, -c); F(m + 24, n); F(m + 36, n); F(m + 40, c); }
            F(inv + 52, -(p[1] * -c + p[2] * n)); F(inv + 56, -(p[1] * n + p[2] * c));
        }
        /// The number plates are parts of their own, and the game places them by a second table (one 4 x 4 frame per part), not by the joint. Finds the frame that stands at `at`.
        /// Where a joint stands now (after moves), from the rewritten table; joints up to it are not turned.
        public float[] Rest(int bone) { int inv = P(Sk + 48) + 64 * bone; if (Math.Abs(Now(inv) - 1) > 1e-3 || Math.Abs(Now(inv + 20) - 1) > 1e-3) throw new Oops("a turned parent joint"); return new[] { -Now(inv + 48), -Now(inv + 52), -Now(inv + 56) }; }
        public int PartFrame(float[] at)
        {
            int hit = -1, n = 0; int skFrom = P(Sk + 40);
            for (int o = 0; o + 64 <= V.Count; o += 16)
            {
                if (Math.Abs(Now(o + 52) - at[1]) > 1e-4f || Math.Abs(Now(o + 56) - at[2]) > 1e-4f || Math.Abs(Now(o + 48) - at[0]) > 1e-4f) continue;
                bool turn = true; for (int r = 0; r < 3; r++) { float l = Now(o + 16 * r) * Now(o + 16 * r) + Now(o + 16 * r + 4) * Now(o + 16 * r + 4) + Now(o + 16 * r + 8) * Now(o + 16 * r + 8); if (!(Math.Abs(l - 1) < 1e-3f)) turn = false; }
                if (turn) { hit = o; n++; }
            }
            if (n != 1) throw new Oops("the part frame of a number plate was found " + n + " times"); return hit;
        }
        /// Where a joint stands now, turned parents or not.
        float[] Stands(int bone) { int m = P(Sk + 48) + 64 * bone; var o = new float[3]; for (int k = 0; k < 3; k++) for (int j = 0; j < 3; j++) o[k] -= Now(m + 48 + 4 * j) * Now(m + 16 * k + 4 * j); return o; }
        int Depth(int b) { int n = 0; while (Parent[b] >= 0) { b = Parent[b]; n++; } return n; }
        /// All frames of that second table with the joint each belongs to: the topmost one that stands there. To be read before anything is moved.
        public Dictionary<int, int> PartFrames(int one)
        {
            Func<int, bool> real = o => { if (o < 0 || o + 64 > V.Count) return false; for (int r = 0; r < 3; r++) { float l = Now(o + 16 * r) * Now(o + 16 * r) + Now(o + 16 * r + 4) * Now(o + 16 * r + 4) + Now(o + 16 * r + 8) * Now(o + 16 * r + 8); if (!(Math.Abs(l - 1) < 1e-2f)) return false; } return Math.Abs(Now(o + 48)) < 5 && Math.Abs(Now(o + 52)) < 9 && Math.Abs(Now(o + 56)) < 5; };
            int from = one, to = one; while (real(from - 64)) from -= 64; while (real(to + 64)) to += 64; var r1 = new Dictionary<int, int>();
            for (int o = from; o <= to; o += 64) { int best = -1; for (int b = 0; b < Bone.Length; b++) { var w = Stands(b); if (Math.Abs(w[0] - Now(o + 48)) > 2e-4f || Math.Abs(w[1] - Now(o + 52)) > 2e-4f || Math.Abs(w[2] - Now(o + 56)) > 2e-4f) continue; if (best < 0 || Depth(b) < Depth(best)) best = b; } if (best >= 0) r1[o] = best; } return r1;
        }
        public void FramesFollow(Dictionary<int, int> frames, Action<string> log) { int n = 0; foreach (var f in frames) { var w = Stands(f.Value); bool moved = false; for (int k = 0; k < 3; k++) { if (Math.Abs(w[k] - Now(f.Key + 48 + 4 * k)) > 1e-4f) moved = true; B.P32(V, f.Key + 48 + 4 * k, BitConverter.ToUInt32(BitConverter.GetBytes(w[k]), 0)); } if (moved) n++; } log("  part frames: " + frames.Count + ", " + n + " follow their joints"); }
        /// Moves such a frame as its joint was moved, and turns it like the joint.
        public void FollowJoint(int frame, int bone, float[] by)
        {
            Action<int, float> F = (o, v) => B.P32(V, o, BitConverter.ToUInt32(BitConverter.GetBytes(v), 0)); int loc = P(Sk + 56) + 64 * bone;
            foreach (int k in new[] { 0, 4, 8, 16, 20, 24, 32, 36, 40 }) F(frame + k, Now(loc + k)); for (int k = 0; k < 3; k++) F(frame + 48 + 4 * k, Now(frame + 48 + 4 * k) + by[k]);
        }
        /// Moves a bone, and all that hangs on it, to another place at rest.
        public void Move(int bone, float[] by)
        {
            int de = P(Sk + 40), inv = P(Sk + 48), loc = P(Sk + 56), w = P(160); w = w < 0 ? -1 : P(w + 32); float[] l = Parent[bone] < 0 ? by : Row(by, Inv(Parent[bone])); Shift(de + 80 * bone + 16, l); Shift(loc + 64 * bone + 48, l);
            for (int i = bone; i < Bone.Length; i++) { int q = i; while (q > bone) q = Parent[q]; if (q != bone) continue; float[] m = Inv(i), d = Row(by, m); for (int k = 0; k < 3; k++) d[k] = -d[k]; Shift(inv + 64 * i + 48, d); if (w >= 0) Shift(w + 48 * i + 16, by); }
        }
        public bool Under(int i, int top) { for (int k = 0; i >= 0 && k < 200; k++) { if (i == top) return true; i = Parent[i]; } return false; }
    }

 // Select M2 textures after simplification so the v7 panel topology stays fixed.
 static class Finish {
  static readonly HashSet<string> surfaces = new HashSet<string> { "leatherx_white","alcantara_diff","perforated_leather","seatbelt_2_diff","chrome","carbon","carbon_black","plastic_diff","engine_diff","undercarriage_001_diff","alu","grille7_diff","grille300_diff"
  };
  public static bool Restore(Mat m,Piece p) {
   return m.Role==Role.Solid && p.UV!=null && (m.Dif!=null ? surfaces.Contains(m.Dif.Name.ToLowerInvariant()) : m.Missing=="black" && m.Bump!=null);
  }
  /// Red lamp insides stay red further away.
  public static bool KeepFar(Mat m) { return m.Role == Role.Solid && m.Dif != null && (m.Dif.Name == "red1" || m.Dif.Name == "light_emi"); }
  public static bool Cutout(Mat m) {
   if(m.Role==Role.Cutout)return true;
   if(m.Dif==null)return false;
   switch(m.Dif.Name) {
    case "stitch_x4":return true;
    default:return false;
   }
  }
  // Values are the converter's linear G and R inputs to SpecTex respectively.
  public static void Spec(string name,ref byte rough,ref byte metal) {
 switch(name) {
    case "leatherx_white":case "perforated_leather":rough=151;break;
    case "alcantara_diff":case "stitch_x4":rough=215;break;
    case "seatbelt_2_diff":rough=205;break;
    case "chrome":rough=45;metal=255;break;
    case "alu":case "alu_satin":rough=90;metal=220;break;
    case "carbon":case "carbon_black":rough=70;break;
    case "plastic_diff":case "engine_diff":case "undercarriage_001_diff":rough=160;break;
    case "dash":case "dash_radio_stock":rough=70;break;
    case "red1":rough=90;break;
   }
  }
 }

    static class Builder
    {
        const uint Body = 0x4aa38282, FarBody = 0x476ac73a, Picture = 0x5a693bbe, Cut = 0x412da645, Pane = 0xfa9cc069, Lens = 0x389206d1, Bulbs = 0x03b27476, DiffuseTex = 0xc8e8c282, SpecTex = 0xc6f46e79, BumpTex = 0x1e77bf4c, GlowTex = 0x8e0d63ee;

        public class Fit { public float[] Scale, Move; public float Tilt; public float[] At(float x, float y, float z) { float v = y * Scale[1] + Move[1]; return new[] { x * Scale[0] + Move[0], v, z * Scale[2] + Move[2] + Tilt * v }; } }

        /// Set for the car at hand: its width (0 = as the wheels ask), and how much it is raised over the front and the back wheels.
        public static float Width = 0, LiftFront = 0, LiftRear = 0;
        /// How the car has to be sized and placed so its axles sit on the donor's.
        public static Fit Place(Scene s, float[][] to, float[] donorBox)
        {
            float[][] w = s.Wheels(); var f = new Fit(); if (w == null) { float[] b = Scene.Box(s.Near.Where(p => p.M.Role == Role.Paint).DefaultIfEmpty(s.Near[0])); b = Scene.Box(s.Near); float k = (donorBox[4] - donorBox[1]) / Math.Max(1e-6f, b[4] - b[1]); f.Scale = new[] { k, k, k }; f.Move = new[] { -k * (b[0] + b[3]) / 2, (donorBox[1] + donorBox[4]) / 2 - k * (b[1] + b[4]) / 2, donorBox[2] - k * b[2] }; return f; }
            float bs = (w[0][1] + w[1][1] - w[2][1] - w[3][1]) / 2, bt = (to[0][1] + to[1][1] - to[2][1] - to[3][1]) / 2, ts = (w[1][0] + w[3][0] - w[0][0] - w[2][0]) / 2, tt = (to[1][0] + to[3][0] - to[0][0] - to[2][0]) / 2; if (bs < 1e-4 || ts < 1e-4) throw new Oops("the wheels of this model are not where a car's wheels are. Is it turned the wrong way?");
            float sy = bt / bs, sx = Math.Max(sy * 0.92f, Math.Min(sy * 1.08f, tt / ts)); if (Width > 0) sx = Width; f.Scale = new[] { sx, sy, sy }; f.Move = new float[3]; for (int k = 0; k < 3; k++) f.Move[k] = to.Average(p => p[k]) - w.Average(p => p[k]) * f.Scale[k]; float yf = (to[0][1] + to[1][1]) / 2, yr = (to[2][1] + to[3][1]) / 2; f.Tilt = (LiftFront - LiftRear) / (yf - yr); f.Move[2] += LiftFront - f.Tilt * yf; return f;
        }

        public static float[][] WheelsOf(Shell d) { var r = new float[4][]; string[] n = { "wheel_lf", "wheel_rf", "wheel_lr", "wheel_rr" }; for (int i = 0; i < 4; i++) { int b; if (!d.Id.TryGetValue(n[i], out b)) throw new Oops("this donor has no four ordinary wheels: pick another donor"); r[i] = d.World(b); } return r; }

        class Out { public int Mat; public Shell.Sec Like; public byte[][] Fix = new byte[52][]; public List<Piece> P = new List<Piece>(); public List<int> Bone = new List<int>(); public bool Pictured, Cover; public float[] Uv; public string Look; }

        // ---- the whole job ----
        public static Dictionary<string, Model> Make(Scene s, Dictionary<string, byte[]> donor, Action<string> log)
        {
            var r = new Dictionary<string, Model>(); Plan plan = null; var pics = new Dictionary<string, Pic>();
            foreach (string suf in Maker.Suffixes)
            {
                var d = new Shell(donor[suf]); if (plan == null) plan = new Plan(s, d, log); log("building the " + (suf == "_hi" ? "close-up" : suf == "_mid" ? "middle" : "far") + " model..."); r[suf] = new One(s, d, plan, suf, log).Go(); Loads(r[suf]);
            }
            return r;
        }

        /// Goes through the finished model's pictures and materials the way the game does when it loads it: every address is turned once, and only once.
        public static void Loads(Model m)
        {
            byte[] b = m.Bytes; int v = m.Virt; var done = new HashSet<int>();
            Func<int, int> to = o => { ulong q = B.U64(b, o) & ~7UL; if (q == 0) return -1; if (q < 0x50000000 || q - 0x50000000 >= (ulong)v) throw new Oops("the finished model has a bad address in it (" + o.ToString("x") + "). The game would crash, so it was not installed."); return (int)(q - 0x50000000); };
            Func<int, int> turn = o => { int q = to(o); if (q >= 0 && !done.Add(o)) throw new Oops("the finished model uses one record twice (" + o.ToString("x") + "). The game would crash, so it was not installed."); return q; };
            int pages = to(8); if (v % 65536 != 0 || (b.Length - v) % 65536 != 0 || pages < 0 || b[pages + 8] != 1 || b[pages + 9] != 1) throw new Oops("the finished model is not in whole blocks. The game would crash, so it was not installed.");
            int g = to(to(24) + 16), td = to(g + 8);
            if (td >= 0) { int ts = to(td + 48); for (int i = 0; i < B.U16(b, td + 56); i++) for (int q = turn(to(ts + 8 * i) + 48); q >= 0; q = turn(q)) { } }
            int ms = to(g + 16); for (int i = 0; i < B.U16(b, g + 24); i++)
            {
                int r = to(ms + 8 * i), sl = to(r + 16), inf = to(r + 32); if (sl < 0) continue;
                for (int k = 0; k < b[inf + 1]; k++)
                {
                    int t = turn(sl + 8 * k); if (t < 0 || (B.U16(b, t + 16) & 0x1f80) != 0x980 || B.U32(b, t + 8) != 0) continue;
                    for (int q = to(t + 48); q >= 0; q = to(q)) if (done.Contains(q)) throw new Oops("a material and its picture share a name record (" + q.ToString("x") + "). The game would crash, so it was not installed.");
                }
            }
        }

        /// What goes where: worked out once, from the close-up model, and the same for all three.
        public class Plan
        {
            public float Wider; public Fit F; public Dictionary<string, float[]> Moves = new Dictionary<string, float[]>(); public Dictionary<Piece, string> Bone = new Dictionary<Piece, string>(); public List<Piece> Near;
            readonly Shell d; readonly Scene s; bool swap;
            static string Side(float x) { return x < 0 ? "l" : "r"; }

            /// Middle of a steering wheel's rim: the middle of the box around the points of the leather ring (the largest part).
            static float[] Rim(List<Piece> st) { float[] b = Scene.Box(st.Where(p => p.M.Dif != null && (p.M.Dif.Name == "leatherx_white" || p.M.Dif.Name == "carbon"))); return new[] { (b[0] + b[3]) / 2, (b[1] + b[4]) / 2, (b[2] + b[5]) / 2 }; }

            public Plan(Scene sc, Shell shell, Action<string> log)
            {
                d = shell; s = sc; float[] box = { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (var q in d.Level[0]) { float[] p = d.PointsOf(q); for (int i = 0; i < p.Length; i++) { box[i % 3] = Math.Min(box[i % 3], p[i]); box[i % 3 + 3] = Math.Max(box[i % 3 + 3], p[i]); } }
                F = Place(s, WheelsOf(d), box); Wider = (s.Pivot["wheel_rf"][0] - s.Pivot["wheel_lf"][0]) / 2 * F.Scale[0] - (WheelsOf(d)[1][0] - WheelsOf(d)[0][0]) / 2; log("wheels " + Wider.ToString("0.000") + " m further out on each side"); log("size: " + F.Scale[1].ToString("0.000") + " along, " + F.Scale[0].ToString("0.000") + " across, to sit on the donor's wheels");
                Func<Piece, string> pic = p => p.M.Dif == null ? "" : p.M.Dif.Name.ToLowerInvariant(); Near = Skin.Cut(Fitted(s.Near), p => p.M.Role == Role.Solid && !p.M.Inside && p.M.Code == 9 && false, p => p.M.Role == Role.Paint || pic(p) == "carbon", 0.004f, log);
                /* Room.Clear: see checks/room.py */
                // the front lid and the back lid: by place, not by name (on a mid-engined car the names are the other way round)
                float bs = Mid(Near.Where(p => Up(p.Part, "bonnet") == "bonnet"), 1), bd = MidOf("bonnet"), ts = Mid(Near.Where(p => Up(p.Part, "boot") == "boot"), 1), td = MidOf("boot"); swap = !float.IsNaN(bs) && !float.IsNaN(bd) && bs * bd < 0 || float.IsNaN(bs) && !float.IsNaN(ts) && !float.IsNaN(td) && ts * td < 0; if (swap) log("bonnet and boot change places (the donor has its engine at the other end)");
                foreach (Piece p in Near) Bone[p] = Target(p);
                if (Dump != null) using (var bw = new System.IO.BinaryWriter(System.IO.File.Create(Dump))) using (var tw = new System.IO.StreamWriter(Dump + ".txt")) for (int g = 0; g < Near.Count; g++) { Piece p = Near[g]; tw.WriteLine(g + "\t" + p.Part + "\t" + p.M.Role + "\t" + p.M.Code + "\t" + (p.M.Dif == null ? p.M.Name : p.M.Dif.Name) + "\t" + p.T.Length / 3); foreach (int i in p.T) { bw.Write((float)g); for (int k = 0; k < 3; k++) bw.Write(p.P[3 * i + k]); } }
                foreach (string k in new[] { "exhaust", "exhaust_2", "exhaust_3", "exhaust_4", "plate_f", "plate_r", "bonnet", "boot", "handle_dside_f", "handle_pside_f", "handle_dside_r", "handle_pside_r", "reversinglight_l", "reversinglight_r", "marker_ls", "marker_rs", "marker_ls3", "marker_rs3", "brakelight_m", "taillight_m1", "brakelight_m1", "indicator_lm", "indicator_rm", "platelight1", "boot_breakin", "boot_latch", "boot_mesh", "mod_spoiler_attach" }) { float[] v; if (s.Pivot.TryGetValue(k, out v)) Shift(k, F.At(v[0], v[1], v[2]), 1.2f); }
                foreach (string k in new[] { "dside_f", "pside_f", "dside_r", "pside_r" }) { float[] v = s.Pivot["door_" + k]; Shift("door_droop_" + k, F.At(v[0], v[1], v[2]), 0.8f); }
                foreach (var k in new Dictionary<string, float[]> { { "seat_base_lf_mover", new[] { 0.025f, 0.2439f, -0.04f } }, { "seat_base_rf_mover", new[] { -0.025f, 0.2335f, -0.04f } }, { "brake_mover", new[] { 0.025f, 0.155f, 0f } }, { "gas_mover", new[] { 0.025f, 0.155f, 0f } }, { "seat_dside_r", new[] { 0f, 0.04f, -0.08f } }, { "seat_pside_r", new[] { 0f, 0.04f, -0.08f } } }) if (d.Id.ContainsKey(k.Key)) Moves[k.Key] = k.Value; else throw new Oops("no joint " + k.Key);
                // the lamps shine from where the new car has them
                // (not the mirror indicators: the game puts a lamp joint with a "_parent" back on its old place, and the strip would stick out by the difference)
                foreach (var g in Near.Where(p => (Bone[p].Contains("_glass") || Bone[p].StartsWith("platelight")) && !d.Id.ContainsKey(Bone[p].Replace("_glass", "") + "_parent")).GroupBy(p => Bone[p].Replace("_glass", ""))) { float[] b = Scene.Box(g); Shift(g.Key, new[] { (b[0] + b[3]) / 2, (b[1] + b[4]) / 2, (b[2] + b[5]) / 2 }, 0.7f); } Hold();
                // the steering wheel turns around the donor's column
                var st = Near.Where(p => Bone[p] == "steeringwheel").ToList(); float[] pv; if (st.Count > 0 && s.Pivot.TryGetValue("steeringwheel", out pv)) { float[] a = F.At(pv[0], pv[1], pv[2]), rim = Rim(st), b = d.World(d.Id["steeringwheel"]); log("steering wheel: hub " + string.Join(" ", a.Select(v => v.ToString("0.000"))) + ", middle of the rim " + string.Join(" ", rim.Select(v => v.ToString("0.000"))) + ", joint " + string.Join(" ", b.Select(v => v.ToString("0.000")))); a = rim; float[] m = { b[0] - a[0], b[1] - a[1], b[2] - a[2] }; if (V3.Len(m) > 0.35f) throw new Oops("the steering wheel is too far from the joint"); for (int k = 0; k < 3; k++) m[k] = -m[k]; Moves["steer_parent"] = m; }
                log("parts that move: " + string.Join(", ", Near.Select(p => Bone[p]).Distinct().Where(b => b != Base()).OrderBy(b => b).ToArray()));
            }
            public static string Dump;
            public static int[] Most = { 400000, 115000, 24000, 11000 };
            readonly List<Piece>[] step = new List<Piece>[4];
            // from a distance: the lamps and the glass get a share of their own, or finely made lamps leave nothing for the body
            List<Piece> Shared(List<Piece> p, int most) { Func<Piece, int> kind = q => q.M.Cover ? 1 : q.M.Role == Role.Lamp || (q.M.Look ?? "").Contains("_glass") ? 0 : q.M.Role == Role.Glass ? 2 : 3; var r = new List<Piece>(); int[] part = { most / 10, most / 16, most / 25 }; int left = most; for (int k = 0; k < 3; k++) { var g = Slim.Down(p.Where(q => kind(q) == k).ToList(), Bone, part[k]); left -= Slim.Count(g); r.AddRange(g); } r.AddRange(Slim.Down(p.Where(q => kind(q) == 3).ToList(), Bone, left)); return r; }
            /// 0 close-up, 1 middle, 2 middle further off, 3 far: each made from the one before.
            public List<Piece> At(int i) { if (step[i] != null) return step[i]; List<Piece> p = i == 0 ? Near : At(i - 1); if (i >= 2) { if (i == 2) p = Slim.Seen(p, Bone); return step[i] = Shared(p, Most[i]); } var lamps = p.Where(q => q.M.Role == Role.Lamp || q.M.Role == Role.Glass || q.M.Dif != null && (q.M.Dif.Name.ToLowerInvariant().Contains("logo") || q.M.Dif.Name.ToLowerInvariant().Contains("sign"))).ToList(); var rest = p.Where(q => !lamps.Contains(q)).ToList(); rest = Slim.Down(rest, Bone, Most[i] - Slim.Count(lamps)); rest.AddRange(lamps); return step[i] = rest; }

            string Base() { return d.Id.ContainsKey("bodyshell") ? "bodyshell" : "chassis"; }
            // joints no part of the RS6 hangs on and that the game's damage grid cannot hold anywhere else: they stay where the stock car has them
            void Hold() { foreach (string k in new[] { "bonnet_catch_l_pos1_attach", "bonnet_catch_r_pos1_attach", "bonnet_latch", "bonnet_mesh", "strut_female_lf", "strut_female_rf", "strut_male_target_lf", "strut_male_target_rf", "boot_breakin", "boot_latch", "boot_mesh", "mod_spoiler_attach", "spoiler", "indicator_lm_parent", "indicator_rm_parent", "mirror_cable_l_lwr", "mirror_cable_r_lwr", "mirror_glass_l", "mirror_glass_r" }) if (d.Id.ContainsKey(k)) Moves[k] = new float[3]; }
            void Shift(string bone, float[] to, float most) { int b; if (!d.Id.TryGetValue(bone, out b)) return; float[] a = d.World(b), m = { to[0] - a[0], to[1] - a[1], to[2] - a[2] }; if (V3.Len(m) <= most) Moves[bone] = m; }
            static float Mid(IEnumerable<Piece> ps, int axis) { float[] b = Scene.Box(ps); return b[axis] > b[axis + 3] ? float.NaN : (b[axis] + b[axis + 3]) / 2; }
            float MidOf(string bone) { int t; if (!d.Id.TryGetValue(bone, out t)) return float.NaN; double a = 0; int n = 0; foreach (var q in d.Level[0]) { int[] b = d.BonesOf(q); float[] p = d.PointsOf(q); for (int i = 0; i < b.Length; i++) if (d.Under(b[i], t)) { a += p[3 * i + 1]; n++; } } return n == 0 ? float.NaN : (float)(a / n); }

            public List<Piece> Fitted(List<Piece> from)
            {
                var r = new List<Piece>(); foreach (Piece p in from)
                {
                    if (p.M.Role == Role.Skip || System.Text.RegularExpressions.Regex.IsMatch(p.Part, "^(wheel|hub_|brake(disc|pad|caliper)|caliper|suspension|transmission|neon_)")) continue; var q = new Piece { Part = p.Part, Lamp = p.Lamp, M = p.M, T = p.T, UV = p.UV, P = new float[p.P.Length], N = new float[p.N.Length] };
                    for (int i = 0; i < p.P.Length; i += 3) { { float[] g = F.At(p.P[i], p.P[i + 1], p.P[i + 2]); for (int k = 0; k < 3; k++) q.P[i + k] = g[k]; } float x = p.N[i] / F.Scale[0], y = p.N[i + 1] / F.Scale[1], z = p.N[i + 2] / F.Scale[2], l = (float)Math.Sqrt(x * x + y * y + z * z); q.N[i] = x / l; q.N[i + 1] = y / l; q.N[i + 2] = z / l; } r.Add(q);
                }
                return r;
            }
            /// Goes up the car's own skeleton to the first part that means something.
            string Up(string part, params string[] any) { for (int i = 0; part != null && i < 60; i++) { if (any.Contains(part)) return part; string up; part = s.Parent.TryGetValue(part, out up) ? up : null; } return null; }

            public string Target(Piece p)
            {
                if (p.M.Look != null) return LidLamps.All.Contains(p.Part) ? p.Part : Base();
                float[] b = Scene.Box(new[] { p }); float x = (b[0] + b[3]) / 2, y = (b[1] + b[4]) / 2; bool lampGlass = p.M.Role == Role.Glass && System.Text.RegularExpressions.Regex.IsMatch(p.Part, "^(headlight|taillight|indicator|brakelight|reversinglight)"); string lamp = p.Lamp ?? (lampGlass ? p.Part.Split('_')[0] : null);
                if (p.M.Role == Role.Lamp && lamp == "platelight") return "platelight"; if (p.M.Role == Role.Lamp && lamp == "taillight" && p.Part == "boot") return x < 0 ? "taillight_m1_glass" : "taillight_m2_glass"; if (p.M.Role == Role.Lamp && lamp == "indicator" && p.Part.StartsWith("door_")) return x < 0 ? "indicator_lm_glass" : "indicator_rm_glass";
                if (lamp != null && (p.M.Role == Role.Lamp || lampGlass)) { string l = LampBone(lamp, x, y); if (l != null) return l; }
                if (p.M.Role == Role.Glass) { foreach (string k in new[] { "window_lf", "window_rf", "window_lr", "window_rr", "windscreen", "windscreen_r", "window_quarter_lr", "window_quarter_rr" }) if (p.Part == k && d.Id.ContainsKey(k) && !(k == "windscreen_r" && y > 0) && !(k.StartsWith("window_") && !k.Contains("quarter") && Up(p.Part, "door_dside_f", "door_pside_f", "door_dside_r", "door_pside_r") == null)) return k; }
                string door = Up(p.Part, "door_dside_f", "door_pside_f", "door_dside_r", "door_pside_r", "bonnet", "boot", "bumper_f", "bumper_r", "steeringwheel"); if (door == null) return Base(); if (swap) door = door == "bonnet" ? "boot" : door == "boot" ? "bonnet" : door;
                if (door.StartsWith("door_") && d.Id.ContainsKey(door)) return door; if ((door == "bonnet" || door == "boot") && d.Id.ContainsKey(door)) return door; return d.Id.ContainsKey(door) ? door : Base();
            }
            public string LampBone(string lamp, float x, float y)
            {
                string s1 = Side(x), f = y > 0 ? "f" : "r"; var t = new List<string>(); if (Math.Abs(x) < 0.12 && (lamp == "brakelight" || lamp == "taillight")) t.AddRange(new[] { "brakelight_m", "taillight_m" }); switch (lamp) { case "indicator": t.AddRange(new[] { "indicator_" + s1 + f, "indicator_" + s1 + "m", y > 0 ? "drlight_" + s1 + "f" : "taillight_" + s1, "headlight_" + s1 }); break; case "brakelight": t.AddRange(new[] { "brakelight_" + s1, "taillight_" + s1 }); break; case "taillight": t.AddRange(new[] { "taillight_" + s1, "brakelight_" + s1 }); break; case "reversinglight": t.AddRange(new[] { "reversinglight_" + s1, "taillight_" + s1 }); break; case "headlight_hi": t.AddRange(new[] { "headlight_hi_" + s1, "headlight_" + s1 }); break; case "drlight": t.AddRange(new[] { "drlight_" + s1 + "f", "headlight_" + s1 }); break; default: t.AddRange(new[] { "headlight_" + s1, "headlight_" + s1 + "f" }); break; }
                foreach (string k in t) { if (d.Id.ContainsKey(k + "_glass")) return k + "_glass"; int i = k.LastIndexOf('_'); string o = k.Substring(0, i) + "_glass" + k.Substring(i); if (d.Id.ContainsKey(o)) return o; } return null;
            }
        }

        // ---- one of the three files ----
        class One
        {
            readonly Shell d; readonly Plan plan; readonly Scene s; readonly string suf; readonly Action<string> log; readonly List<int> added = new List<int>(); readonly Dictionary<string,int> sharedImages = new Dictionary<string,int>(); readonly Dictionary<string, int> record = new Dictionary<string, int>(); readonly SortedDictionary<uint, int> dict = new SortedDictionary<uint, int>(); readonly Dictionary<Mat, int> made = new Dictionary<Mat, int>(); int digest = 1; readonly HashSet<int> keep = new HashSet<int>(); readonly Dictionary<int, float> outward = new Dictionary<int, float>(); readonly int most;
            readonly Dictionary<Mat, Mat> same = new Dictionary<Mat, Mat>();

            public One(Scene sc, Shell sh, Plan p, string suffix, Action<string> l) { s = sc; d = sh; plan = p; suf = suffix; log = l; most = suf == "_hi" ? 4096 : 1024; }

            public Model Go()
            {
                foreach (string w in new[] { "wheel_lf", "wheel_rf", "wheel_lr", "wheel_rr" }) { int b = d.Id[w]; while (d.Parent[b] > 0 && d.Parent[d.Parent[b]] >= 0) b = d.Parent[b]; for (int i = 0; i < d.Bone.Length; i++) if (d.Under(i, b)) keep.Add(i); }
                var plates = new Dictionary<int, int>(); foreach (string k in new[] { "plate_r", "plate_f" }) if (d.Id.ContainsKey(k)) plates[d.Id[k]] = d.PartFrame(d.World(d.Id[k]));
                var frames = d.PartFrames(plates.Values.First()); foreach (var m in plan.Moves) if (d.Id.ContainsKey(m.Key)) { int b0 = d.Id[m.Key]; var by = (float[])m.Value.Clone(); for (int up = d.Parent[b0]; up >= 0; up = d.Parent[up]) { float[] pm; if (plan.Moves.TryGetValue(d.Bone[up], out pm)) { for (int k = 0; k < 3; k++) by[k] -= pm[k]; break; } } d.Move(b0, by); }
                foreach (string w in new[] { "wheel_lf", "wheel_rf", "wheel_lr", "wheel_rr" }) { int b = d.Id[w]; while (d.Parent[b] > 0 && d.Parent[d.Parent[b]] >= 0) b = d.Parent[b]; float out1 = (w[6] == 'l' ? -1 : 1) * plan.Wider; d.Move(b, new[] { out1, 0f, 0f }); for (int i = 0; i < d.Bone.Length; i++) if (d.Under(i, b)) outward[i] = out1; }
                if (d.Id.ContainsKey("plate_r")) d.Lean(d.Id["plate_r"], 13.2);
                foreach (var k in plates) { float[] by; string nm = d.Id.First(q => q.Value == k.Key).Key; d.FollowJoint(k.Value, k.Key, plan.Moves.TryGetValue(nm, out by) ? by : new float[3]); } d.FramesFollow(frames, log);
                var lod = new List<Lvl>(); for (int l = 0; l < 4; l++) if (d.Level[l] != null) lod.Add(Level(l)); Glow(); Tables(lod);
                foreach (var q in d.Level) if (q != null) foreach (var x in q) { B.P64(d.V, x.Vb + 24, 0x60000000); B.P64(d.V, d.P(d.P(x.Geo + 64)) + 24, 0x60000000); }      // the old ones are not used any more
                // Whole blocks of 64 KB: the game loads what is left over after them into another place, and a record cut in two there crashes it.
                while (d.V.Count % 65536 != 0) d.V.Add(0); while (d.Out.Length % 65536 != 0) d.Out.WriteByte(0);
                int map = d.P(8); if (map < 0) throw new Oops("this donor's file has no block list: pick another donor"); d.V[map + 8] = 1; d.V[map + 9] = 1; byte[] g = d.Out.ToArray(), all = new byte[d.V.Count + g.Length]; d.V.CopyTo(all); Buffer.BlockCopy(g, 0, all, d.V.Count, g.Length); log("  " + lod.Sum(x => x.Points) + " points, " + dict.Count + " pictures, " + (all.Length / 1048576.0).ToString("0.0") + " MB"); return new Model { Bytes = all, Virt = d.V.Count };
            }

            /// The list of joints that carry lamps: the tailgate takes the place of the side marker the RS6 does not have.
            /// How large the glowing panels of every joint are, all levels of the file together. The game spreads a lamp's light over this size:
            /// with the V-STR's own numbers the RS6's smaller panels were 4 to 19 times too dark.
            readonly Dictionary<int, double> Lit = new Dictionary<int, double>();
            static double Size(Piece p) { double s = 0; for (int i = 0; i + 2 < p.T.Length; i += 3) { int a = 3 * p.T[i], b = 3 * p.T[i + 1], c = 3 * p.T[i + 2]; double ux = p.P[b] - p.P[a], uy = p.P[b + 1] - p.P[a + 1], uz = p.P[b + 2] - p.P[a + 2], vx = p.P[c] - p.P[a], vy = p.P[c + 1] - p.P[a + 1], vz = p.P[c + 2] - p.P[a + 2], x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx; s += Math.Sqrt(x * x + y * y + z * z) / 2; } return s; }

            /// How bright a lamp is against its natural brightness: a smaller size on the list makes it brighter. Set by pictures from the game next to a video of the real car.
            static readonly Dictionary<string, double> Bright = new Dictionary<string, double> { { "taillight_l", 2.2 }, { "taillight_r", 2.2 }, { "taillight_m1", 2.2 }, { "brakelight_l", 0.22 }, { "brakelight_r", 0.22 }, { "brakelight_m1", 0.7 }, { "brakelight_m", 2 }, { "indicator_lr", 1.5 }, { "indicator_rr", 1.5 }, { "indicator_lm", 1.5 }, { "indicator_rm", 1.5 } }; double k0;

            void Glow()
            {
                int a = d.P(d.Sk + 80); if (a < 0) return; int n = (int)B.U32(d.D, a + 0x88), hit = 0; var to = new Dictionary<int, KeyValuePair<int, float>>();
                // the side markers' places go to the lamps on the tailgate (checks/bootlamps.py); every joint once
                foreach (var w in new[] { new { O = "marker_ls1", N = "taillight_m1", A = 0.012f }, new { O = "marker_rs1", N = "brakelight_m1", A = 0.016f }, new { O = "marker_ls2", N = "indicator_lm", A = 0.004f }, new { O = "marker_rs2", N = "indicator_rm", A = 0.004f }, new { O = "marker_ls3", N = "boot", A = 0.031f } }) to[d.Id[w.O]] = new KeyValuePair<int, float>(d.Id[w.N], w.A);
                for (int i = 0; i < n; i++) { int was = (int)B.U32(d.D, a + 0xb8 + 4 * i); KeyValuePair<int, float> w; if (was == d.Id["reversinglight_l"]) { B.P32(d.V, a + 0xb8 + 4 * n + 4 * i, BitConverter.ToUInt32(BitConverter.GetBytes(0.003f), 0)); hit++; continue; } if (!to.TryGetValue(was, out w)) continue; B.P32(d.V, a + 0xb8 + 4 * i, (uint)w.Key); B.P32(d.V, a + 0xb8 + 4 * n + 4 * i, BitConverter.ToUInt32(BitConverter.GetBytes(w.Value), 0)); hit++; } if (hit != 6) throw new Oops("the list of glowing joints is not as expected");
                for (int i = 0; i < n; i++) { int j = (int)B.U32(d.V.GetRange(a + 0xb8 + 4 * i, 4).ToArray(), 0); double s; if (Lit.TryGetValue(j, out s) && s > 0) { B.P32(d.V, a + 0xb8 + 4 * n + 4 * i, BitConverter.ToUInt32(BitConverter.GetBytes((float)(s / (Bright.TryGetValue(d.Bone[j], out k0) ? k0 : 1))), 0)); log("  lamp size " + d.Bone[j] + " " + s.ToString("0.0000")); Lit.Remove(j); } } foreach (var k in Lit) throw new Oops("a glowing lamp is not in the list: " + d.Bone[k.Key]); log("  the tailgate is in the list of glowing joints");
            }

            class Lvl { public List<int> Geo = new List<int>(), Mat = new List<int>(); public List<float[]> Box = new List<float[]>(); public List<byte[]> Bones = new List<byte[]>(); public int Points; public List<int> Count = new List<int>(), From = new List<int>(), Ends = new List<int>(); }

            Shell.Sec Best(IEnumerable<Shell.Sec> all, Func<Shell.Sec, bool> ok, string[] on) { Shell.Sec best = null; double top = -1; foreach (var q in all) { if (d.Width(q, 20) == 0 || d.Width(q, 0) != 8 || q.Count < 3 || !ok(q)) continue; int[] b = d.BonesOf(q); double v = b.Count(i => on.Contains(d.Bone[i])) + b.Length * 0.01 + (d.Width(q, 20) <= 2 ? 0.5 : 0); if (v > top) { top = v; best = q; } } return best; }

            /// The part of the donor that carries the most of its first colour (the top byte of the first vertex colour picks the paint: 0 = the first, 0b = dark plastic).
            Shell.Sec PaintOf(IEnumerable<Shell.Sec> all, string[] on)
            {
                Shell.Sec best = null; int top = -1; foreach (var q in all) { if (q.Family != Body && q.Family != FarBody || q.Bucket != 0 || d.Width(q, 20) == 0 || d.Width(q, 24) != 4 || d.Width(q, 25) != 4) continue; int[] b = d.BonesOf(q); int n = 0; for (int i = 0; i < b.Length; i++) if (B.U32(d.G, d.Where(q, 24, i)) == 0 && on.Contains(d.Bone[b[i]])) n++; if (n > top) { top = n; best = q; } } return best;
            }

            Lvl Level(int l)
            {
                bool far = suf == "" || l > 0; var secs = d.Level[l]; var all = secs.Concat(d.Level.Where(x => x != null).SelectMany(x => x)); var o = new Lvl(); string[] body = { "bodyshell", "chassis", "door_dside_f", "door_pside_f", "bonnet", "boot", "bonnet_mesh", "boot_mesh", "bumper_f", "bumper_r" };
                var paint = PaintOf(secs, body) ?? PaintOf(all, body); if (paint == null) throw new Oops("this donor's paint is of a kind this program does not know: pick another donor");
                var glass = Best(secs, q => q.Family == Pane, new[] { "windscreen", "window_lf", "window_rf", "windscreen_r" }) ?? Best(all, q => q.Family == Pane, new[] { "windscreen", "window_lf", "window_rf" });
                // the pieces of this level, no more triangles than it should have
                List<Piece> ps = plan.At(suf == "_hi" ? 0 : suf == "_mid" ? 1 + Math.Min(1, l) : 3); var bone = plan.Bone;
                var outs = new Dictionary<string, Out>(); Func<string, int, Shell.Sec, bool, Out> at = (k, mat, like, pic) => { Out x; if (!outs.TryGetValue(k, out x)) outs[k] = x = new Out { Mat = mat, Like = like, Pictured = pic }; return x; };
                foreach (Piece p in ps)
                {
                    string b = bone[p]; string wh = b.StartsWith("door") || b.StartsWith("mirror") ? "|door" : b == "steeringwheel" || p.M.Code >= 0x28 && p.M.Code < 0x40 || p.M.Inside ? "|in" : ""; int id; if (!d.Id.TryGetValue(b, out id)) id = d.Id.ContainsKey("bodyshell") ? d.Id["bodyshell"] : 0; Mat m = p.M; string look = m.Look ?? b; bool lens = look.Contains("_glass") || m.Role == Role.Lamp && b.StartsWith("platelight"); int lid = d.Id[look]; string here = b + "/" + look; Out x;
                    if (m.Role == Role.Paint) { x = at("paint" + wh, paint.Mat, paint, false); x.Fix[24] = new byte[] { 0, 0, 0, 0 }; x.Fix[25] = new byte[] { 0x40, 0x80, 0x80, 0x3f }; x.Fix[26] = With(paint, 0); x.P.Add(p); x.Bone.Add(id); continue; }
                    if (m.Cover) { var cq = secs.Where(k => k.Family == Lens && d.Width(k, 20) > 0 && d.BonesOf(k).Contains(lid)).OrderByDescending(k => Spread(k, lid)).FirstOrDefault(); if (cq == null) continue; x = at("9lens cover " + here, cq.Mat, cq, false); if (x.P.Count == 0) Sample(x, cq, look); x.Look = look; x.Cover = true; x.P.Add(p); x.Bone.Add(id); continue; }
                    if (m.Code > 0 && !lens && suf != "" && (far || !Finish.Restore(m,p))) { x = at("code " + m.Code.ToString("x2") + wh, paint.Mat, paint, false); if (x.P.Count == 0) Swatch(x, m.Code, secs, all); if (x.Uv != null) { x.P.Add(p); x.Bone.Add(id); continue; } }
                    if (m.Role == Role.Glass && !lens && glass == null && !far) continue; if (m.Role == Role.Glass && !lens && glass != null) { for (int sheet = 0; sheet < 2; sheet++) { x = at("0glass " + here + " " + sheet, glass.Mat, glass, false); if (x.P.Count == 0) Middle(x, glass, lid, sheet, p); x.P.Add(sheet == 0 ? p : Inner(p, 0.005f)); x.Bone.Add(id); } continue; }
                    if (lens) { if (look == "brakelight_l_glass" || look == "brakelight_r_glass") { look = look.Replace("brakelight", "taillight"); lid = d.Id[look]; }   // the V-STR's brake lens lets no light of ours through (seen in the game), its tail lens does
                        Shell.Sec q = LensOf(secs, lid) ?? LensOf(all, lid); if (q == null && suf != "") throw new Oops("the game's car has no lens at " + look); if (q != null) { Piece c = m.Role == Role.Lamp ? Puff(p, 0.0015f) : p; x = at("9lens " + here, q.Mat, q, false); if (x.P.Count == 0) Sample(x, q, look); x.Look = look; x.P.Add(c); x.Bone.Add(id); } if (m.Role != Role.Lamp) continue;
                        // the bulb itself: only this kind of material lights up, in ordinary paint it stays dark and just the game's small light points show
                        if (lens) { look = m.Look ?? b; lid = d.Id[look]; } int lamp = look.Contains("_glass") ? d.Parent[lid] : lid; if (m.Look == null) id = lamp; Shell.Sec bq = suf == "" ? null : BulbOf(secs, lamp) ?? BulbOf(all, lamp); if (bq != null) { x = at("8bulb " + d.Bone[lamp] + "@" + d.Bone[id], bq.Mat, bq, false); if (x.P.Count == 0) Bulb(x, bq, lamp); x.Look = d.Bone[lamp]; x.P.Add(p); x.Bone.Add(id); if (Mine.Contains(d.Bone[id])) { List<Piece> on; if (!panels.TryGetValue(d.Bone[id], out on)) panels[d.Bone[id]] = on = new List<Piece>(); on.Add(p); } double was; Lit.TryGetValue(id, out was); Lit[id] = was + Size(p); continue; } if (suf != "") log("  bulb " + d.Bone[lamp] + ": the donor has none, stays a picture"); }
                    if (far && !(suf == "_mid" && Finish.KeepFar(m))) { x = at("dark" + wh, paint.Mat, paint, false); x.Fix[24] = new byte[] { 0, 0, 0, 0x0b }; x.Fix[25] = new byte[] { 0, 0x80, 0x80, 0x3f }; x.Fix[26] = With(paint, 0x0b000000); x.P.Add(p); x.Bone.Add(id); continue; }
                    int mi = MaterialOf(m); x = at("pic " + mi + wh, mi, Like(m, all), true); x.Fix[24] = x.Fix[25] = new byte[] { 255, 255, 255, 255 }; x.P.Add(p); x.Bone.Add(id);
                }
                Spread(null);
                // Every section of the game's own file stays at its number, in its group (doors and glass, shell, inside): with the new shape, with the wheel
                // parts that were in it, or empty. The breakable windows and the game's other lists go by those numbers. What does not fit in goes behind its group.
                var groups = d.Groups[l]; int from = 0; var home = new Dictionary<int, List<Out>>(); var tail = new Dictionary<int, List<Out>>();
                foreach (var g in outs.OrderBy(k => k.Key, StringComparer.Ordinal)) { int gi = groups.Count == 1 ? 0 : GroupOf(g.Key, g.Value), at0 = Home(secs, groups, g.Value, gi); var to = at0 < 0 ? tail : home; int key = at0 < 0 ? gi : at0; if (at0 >= 0) g.Value.Like = secs[at0]; List<Out> li; if (!to.TryGetValue(key, out li)) to[key] = li = new List<Out>(); li.Add(g.Value); }
                for (int gi = 0; gi < groups.Count; gi++)
                {
                    var more = new Lvl(); for (int i = from; i < from + groups[gi]; i++)
                    {
                        List<Out> li; var one = new Lvl(); if (home.TryGetValue(i, out li)) { Write(one, li.Select(x => x).ToList()); for (int k = 0; k < one.Geo.Count; k++) Take(k == 0 ? o : more, one, k, i); var w = new Lvl(); Wheels(w, secs[i]); for (int k = 0; k < w.Geo.Count; k++) Take(more, w, k, i); continue; }
                        Wheels(one, secs[i]); if (one.Geo.Count == 0) Empty(one, secs[i]); for (int k = 0; k < one.Geo.Count; k++) Take(k == 0 ? o : more, one, k, i);
                    }
                    List<Out> rest; if (tail.TryGetValue(gi, out rest)) foreach (Out x in rest) { var one = new Lvl(); Write(one, new List<Out> { x }); for (int k = 0; k < one.Geo.Count; k++) Take(more, one, k, -1); }
                    for (int k = 0; k < more.Geo.Count; k++) Take(o, more, k, more.From[k]); from += groups[gi]; o.Ends.Add(o.Geo.Count);
                }
                return o;
            }
            static void Take(Lvl to, Lvl x, int k, int from) { to.Geo.Add(x.Geo[k]); to.Mat.Add(x.Mat[k]); to.Box.Add(x.Box[k]); to.Bones.Add(x.Bones[k]); to.Points += x.Count[k]; to.Count.Add(x.Count[k]); to.From.Add(from); }
            /// 0 = doors, lamps and glass, 1 = the shell, 2 = the inside.
            int GroupOf(string key, Out x) { if (key.StartsWith("0glass") || key.StartsWith("9lens")) return 0; if (key.EndsWith("|door")) return 0; if (key.EndsWith("|in")) return 2; return 1; }
            int Home(List<Shell.Sec> secs, List<int> groups, Out x, int gi) { int at = 0; var first = -1; for (int g = 0; g < groups.Count; g++) for (int i = 0; i < groups[g]; i++, at++) { if (secs[at].Mat != x.Mat || d.Width(secs[at], 20) == 0) continue; if (g == gi) return at; if (first < 0) first = at; } return -1; }
            /// A section with nothing to see in it: one triangle without a size, at a point the game's own section had.
            void Empty(Lvl o, Shell.Sec q)
            {
                var ch = new byte[52][]; for (int c = 0; c < 52; c++) { int w = d.Width(q, c); if (w > 0) ch[c] = B.Sub(d.G, d.Where(q, c, 0), w); } float[] p; if (d.Width(q, 0) == 8) { float[] all = d.PointsOf(q); p = new[] { all[0], all[1], all[2] }; } else throw new Oops("this donor has a part laid out in a way this program does not know: pick another donor");
                Store(o, q.Mat, q, ch, 1, B.Sub(d.G, q.At + 96, 32), new[] { p[0], p[1], p[2], p[0], p[1], p[2] }, new[] { 0, 0, 0 }, p, d.Width(q, 20) == 0 ? new int[0] : null, false, d.Width(q, 20));
            }

            /// The third colour that goes with a paint, where the donor's part has one.
            byte[] With(Shell.Sec q, uint first) { if (d.Width(q, 26) != 4) return null; var on = Enumerable.Range(0, q.Count).Where(i => B.U32(d.G, d.Where(q, 24, i)) == first).GroupBy(i => B.U32(d.G, d.Where(q, 26, i))).OrderByDescending(g => g.Count()).FirstOrDefault(); return on == null ? null : BitConverter.GetBytes(on.Key); }

            double Spread(Shell.Sec q, int bone) { int[] b = d.BonesOf(q), t = d.TrisOf(q); float[] p = d.PointsOf(q); double a = 0; for (int i = 0; i < t.Length; i += 3) { if (b[t[i]] != bone) continue; var u = new float[3]; var v = new float[3]; for (int k = 0; k < 3; k++) { u[k] = p[3 * t[i + 1] + k] - p[3 * t[i] + k]; v[k] = p[3 * t[i + 2] + k] - p[3 * t[i] + k]; } a += V3.Len(V3.Cross(u, v)); } return a; }
            Shell.Sec LensOf(IEnumerable<Shell.Sec> all, int bone) { return all.FirstOrDefault(q => q.Family == Lens && d.Width(q, 20) > 0 && d.BonesOf(q).Contains(bone)); }
            Shell.Sec BulbOf(IEnumerable<Shell.Sec> all, int bone) { return all.FirstOrDefault(q => q.Family == Bulbs && q.Count > 2 && d.Width(q, 20) > 0 && d.Width(q, 31) == 4 && d.BonesOf(q).Contains(bone)); }
            /// The look of the donor's own bulb of that name: all its settings from the point in the middle of its place on the glow picture.
            void Bulb(Out x, Shell.Sec q, int bone)
            {
                int[] b = d.BonesOf(q); var on = Enumerable.Range(0, b.Length).Where(i => b[i] == bone && d.G[d.Where(q, 24, i) + 3] == 0x0b).ToList(); if (on.Count == 0) on = Enumerable.Range(0, b.Length).Where(i => b[i] == bone).ToList();
                Func<int, double[]> uv = i => new[] { 28, 28, 29, 29 }.Select((c, k) => BitConverter.ToInt16(d.G, d.Where(q, c, i) + 2 * (k % 2)) / 8192.0).ToArray(); var u = on.Select(uv).ToList(); var mid = Enumerable.Range(0, 4).Select(k => u.Select(v => v[k]).OrderBy(v => v).ElementAt(u.Count / 2)).ToArray();
                int best = on[Enumerable.Range(0, on.Count).OrderBy(i => Enumerable.Range(0, 4).Sum(k => (u[i][k] - mid[k]) * (u[i][k] - mid[k]))).First()]; foreach (int c in new[] { 24, 25, 26, 27, 29, 30 }) { int w = d.Width(q, c); if (w > 0) x.Fix[c] = B.Sub(d.G, d.Where(q, c, best), w); }
                var t = uv(best);
                // tail, brake and turn lamps as in the finished cars Jetta 2012 and Vectra 2003 (same glow picture in every car): one plain spot each
                bool red = d.Bone[bone].StartsWith("taillight") || d.Bone[bone].StartsWith("brakelight"), turn = d.Bone[bone] == "indicator_lr" || d.Bone[bone] == "indicator_rr";
                if (red || turn) { if (suf == "_hi") { x.Fix[24] = new byte[] { 0, 0, 0, 0x0b }; x.Fix[25] = new byte[] { 0, 0x80, 0x80, 0x3f }; x.Fix[26] = new byte[] { 255, 255, 0, 2 }; } x.Fix[29] = red ? new byte[] { 0x8c, 0x03, 0x90, 0x1e } : new byte[] { 0x4e, 0x02, 0x64, 0x1d }; x.Fix[30] = new byte[] { 0x01, 0x00, 0xff, 0x1f }; t = new[] { 0x0a55 / 8192.0, 0x1110 / 8192.0 }; }
                x.Uv = new[] { (float)t[0], (float)t[1] }; log("  bulb " + d.Bone[bone] + ": " + BitConverter.ToString(x.Fix[24]) + " " + BitConverter.ToString(x.Fix[26]) + " uv " + t[0].ToString("0.000") + " " + t[1].ToString("0.000"));
            }
            /// The commonest value of every channel on that part of the donor.
            void Sample(Out x, Shell.Sec q, string bone)
            {
                int id; d.Id.TryGetValue(bone, out id); int[] b = d.BonesOf(q); var on = Enumerable.Range(0, b.Length).Where(i => b[i] == id).ToList(); if (on.Count == 0) on = Enumerable.Range(0, b.Length).ToList(); foreach (int c in new[] { 24, 25, 26, 27 }) { int w = d.Width(q, c); if (w == 0) continue; var n = on.GroupBy(i => BitConverter.ToString(d.G, d.Where(q, c, i), w)).OrderByDescending(g => g.Count()).First().First(); x.Fix[c] = B.Sub(d.G, d.Where(q, c, n), w); }
            }
            /// The look of a pane: every channel from the game's own point nearest to its middle, on the outer (0) or inner (1) sheet.
            void Middle(Out x, Shell.Sec q, int bone, int sheet, Piece p)
            {
                float[] c = Scene.Box(new[] { p }), w = d.PointsOf(q); for (int k = 0; k < 3; k++) c[k] = (c[k] + c[k + 3]) / 2; int[] b = d.BonesOf(q); int best = -1; double top = 1e9; for (int go = 0; go < 3 && best < 0; go++) for (int i = 0; i < b.Length; i++) { if (b[i] != bone || go < 1 && d.G[d.Where(q, 25, i) + 2] != 0 || go < 2 && d.G[d.Where(q, 25, i) + 3] != sheet) continue; double m = 0; for (int k = 0; k < 3; k++) m += (w[3 * i + k] - c[k]) * (w[3 * i + k] - c[k]); if (m < top) { top = m; best = i; } }
                if (best < 0) throw new Oops("the donor has no pane at " + d.Bone[bone]); foreach (int c2 in new[] { 24, 25, 26, 27, 29, 30, 31 }) { int n = d.Width(q, c2); if (n > 0) x.Fix[c2] = B.Sub(d.G, d.Where(q, c2, best), n); } if (x.Fix[25] != null) { x.Fix[25][2] = 0; x.Fix[25][3] = (byte)sheet; }
                int a = d.Where(q, 28, best); x.Uv = d.Width(q, 28) == 8 ? new[] { BitConverter.ToSingle(d.G, a), BitConverter.ToSingle(d.G, a + 4) } : new[] { BitConverter.ToInt16(d.G, a) / 8192f, BitConverter.ToInt16(d.G, a + 2) / 8192f };
                log("  pane " + d.Bone[bone] + " sheet " + sheet + ": " + BitConverter.ToString(x.Fix[24]) + " " + BitConverter.ToString(x.Fix[25]) + " " + BitConverter.ToString(x.Fix[26]) + " uv " + x.Uv[0].ToString("0.000") + " " + x.Uv[1].ToString("0.000"));
            }
            /// The same sheet a little further in, looking the other way.
            static Piece Inner(Piece p, float by) { var q = new Piece { Part = p.Part, Lamp = p.Lamp, M = p.M, UV = p.UV, P = (float[])p.P.Clone(), N = (float[])p.N.Clone(), T = (int[])p.T.Clone() }; for (int i = 0; i < q.P.Length; i++) { q.P[i] -= p.N[i] * by; q.N[i] = -p.N[i]; } for (int i = 0; i < q.T.Length; i += 3) { q.T[i + 1] = p.T[i + 2]; q.T[i + 2] = p.T[i + 1]; } return q; }
            /// Takes the look of the donor's own points that carry this material code: every channel from the commonest such point.
            void Swatch(Out x, int code, IEnumerable<Shell.Sec> secs, IEnumerable<Shell.Sec> all)
            {
                foreach (var set in new[] { secs, all }) { Shell.Sec bq = null; int bi = -1, top = 0; foreach (var q in set.Distinct()) { if (q.Family != Body && q.Family != FarBody || d.Width(q, 0) != 8 || d.Width(q, 20) == 0 || d.Width(q, 24) != 4 || d.Width(q, 28) != 4) continue; var g = Enumerable.Range(0, q.Count).Where(i => d.G[d.Where(q, 24, i) + 3] == code && (B.U32(d.G, d.Where(q, 24, i)) & 0xffffff) == 0).GroupBy(i => BitConverter.ToString(d.G, d.Where(q, 25, i), 4) + BitConverter.ToString(d.G, d.Where(q, 28, i), 4)).OrderByDescending(k => k.Count()).FirstOrDefault(); if (g != null && g.Count() > top) { top = g.Count(); bq = q; bi = g.First(); } }
                    if (bq == null) continue; x.Mat = bq.Mat; x.Like = bq; foreach (int c in new[] { 24, 25, 26, 27, 29, 30, 31 }) { int w = d.Width(bq, c); if (w > 0) x.Fix[c] = B.Sub(d.G, d.Where(bq, c, bi), w); } x.Uv = new[] { 0.003f, 0.995f }; log("  code " + code.ToString("x2") + ": " + top + " donor points alike, " + BitConverter.ToString(x.Fix[24]) + " " + BitConverter.ToString(x.Fix[25]) + " uv " + x.Uv[0] + " " + x.Uv[1]); return; }
                log("  code " + code.ToString("x2") + " is not on this model: its picture is used");
            }
            static Piece Puff(Piece p, float by) { var q = new Piece { Part = p.Part, Lamp = p.Lamp, M = p.M, N = p.N, UV = p.UV, T = p.T, P = (float[])p.P.Clone() }; for (int i = 0; i < q.P.Length; i++) q.P[i] += q.N[i] * by; return q; }

            // ---- materials and pictures ----
            Shell.Sec Like(Mat m, IEnumerable<Shell.Sec> all) { uint f = B.U32(d.V.GetRange(RecordOf(made[m]), 4).ToArray(), 0); return Best(all, q => q.Family == f, new[] { "bodyshell", "interior" }) ?? Best(all, q => (q.Family == Picture || q.Family == Cut) && d.Width(q, 9) > 0, new string[0]) ?? Best(all, q => q.Family == Picture || q.Family == Cut || q.Family == Body, new string[0]); }
            int RecordOf(int mat) { return mat < d.Materials ? d.Record(mat) : added[mat - d.Materials]; }
            int Find(uint family, byte bucket) { for (int i = 0; i < d.Materials; i++) { int r = d.Record(i); if (r >= 0 && B.U32(d.D, r) == family && d.D[r + 57] == bucket) return i; } return -1; }

            int MaterialOf(Mat m)
            {
                int i; if (made.TryGetValue(m, out i)) return i; bool cut = Finish.Cutout(m); int from = cut ? Find(Cut, 3) : Find(Picture, 0); if (from < 0) from = cut ? Find(Picture, 3) : Find(Cut, 0); if (from < 0) from = Find(Picture, 3); if (from < 0) from = Find(Cut, 3); if (from < 0) throw new Oops("this donor has no material that can show a picture: pick another donor");
                int old = d.Record(from), r = d.Clone(old, 64), inf = d.P(old + 32), blk = d.P(old + 8), sl = d.P(old + 16), slots = d.D[inf + 1], span = sl - blk, bufs = d.D[inf]; if (span < 0) throw new Oops("this donor's materials are laid out in a way this program does not know: pick another donor");
                int nb = d.Clone(blk, span + 8 * slots); d.Link(r + 8, nb); d.Link(r + 16, nb + span); for (int k = 0; k < bufs; k++) d.Link(nb + 8 * k, nb + d.P(blk + 8 * k) - blk); d.Link(r + 32, d.Clone(inf, 8 + 8 * d.D[inf + 4]));
                int size = most; Pic dif = m.Dif == null ? null : Pics.Ready(m.Dif, size, cut), bump = m.Bump == null ? null : Pics.Ready(m.Bump, size, true); if (dif == null) { Func<float, byte> c = v => (byte)Math.Max(0, Math.Min(255, v * 255)); float[] q = m.Missing == null ? m.Color : m.Missing.Contains("black") ? new[] { .05f, .05f, .05f, 1 } : new[] { .16f, .16f, .17f, 1 }; dif = Pics.Flat("flat_" + c(q[0]) + "_" + c(q[1]) + "_" + c(q[2]), c(q[2]), c(q[1]), c(q[0]), 255, 91, 4); }
                byte rough = (byte)(m.Rough * 255), metal = (byte)(m.Metal * 255); Finish.Spec(dif.Name,ref rough,ref metal); if(bump==null || bump.Name=="g87_flat_nm_1px")bump=Pics.Flat("m2_neutral_n",255,128,128,255,87,4); log("SURFACE|"+suf+"|"+(d.Materials+added.Count)+"|"+dif.Name+"|"+rough+"|"+metal+"|"+bump.Name+"|"+(cut?"cut":"solid")+"|"+m.Code); Bind(old, nb + span, DiffuseTex, dif, true); Bind(old, nb + span, SpecTex, Pics.Flat("spec_" + rough + "_" + metal, 255, rough, metal, 255, 87, 4), false); Bind(old, nb + span, GlowTex, dif.Name=="dash" || dif.Name=="dash_radio_stock" || m.Shader.Contains("dash_emissive") || m.Shader.Contains("emissive_opaque") ? dif : Pics.Flat("noglow", 0, 0, 0, 255, 91, 16), true); if (bump != null) Bind(old, nb + span, BumpTex, bump, false);
                added.Add(r); return made[m] = d.Materials + added.Count - 1;
            }

            void Bind(int oldRecord, int slots, uint key, Pic p, bool srgb)
            {
                int inf = d.P(oldRecord + 32), sl = d.P(oldRecord + 16); for (int k = 0; k < d.D[inf + 4]; k++)
                {
                    uint x = B.U32(d.D, inf + 12 + 8 * k); if (B.U32(d.D, inf + 8 + 8 * k) != key || (x & 3) != 0 || (x >> 2) >= d.D[inf + 1]) continue; int n = (int)(x >> 2), stub = d.P(sl + 8 * n); if (stub < 0) return;
                    int name = Texture(p, srgb), c = d.Clone(stub, 80);
                    // Its own copy of the name chain: the game turns the picture's chain into addresses first, and stops when a material leads it there again.
                    log("MAP|"+suf+"|"+(d.Materials+added.Count)+"|"+key.ToString("x8")+"|"+p.Name+"|"+name); int own = d.Clone(name - 16, 32); d.Link(own + 16, own + 5); d.Link(c + 48, own + 16); d.Link(slots + 8 * n, c); return;
                }
            }

            /// Stores a picture (once) and gives the place of its name record.
            int Texture(Pic p, bool srgb)
            {
                int f = p.Format; switch (f) { case 71: case 72: f = srgb ? 72 : 71; break; case 74: case 75: f = srgb ? 75 : 74; break; case 77: case 78: f = srgb ? 78 : 77; break; case 98: case 99: f = srgb ? 99 : 98; break; case 87: case 91: f = srgb ? 91 : 87; break; }
                string key = "lck_" + H.Name64(p.Name + "|" + p.W + "x" + p.H + "|" + f + "|" + s.Name + "|" + p.Levels[0].Length + "|" + H.Fnv(p.Levels[p.Levels.Count - 1])).ToString("x16"); int at; if (record.TryGetValue(key, out at)) return at;
                byte[] g = Pics.Tile(new Pic { W = p.W, H = p.H, Format = f, Levels = p.Levels }); string identity = f+"|"+p.W+"|"+p.H+"|"+p.Levels.Count+"|"+BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(g)); if(sharedImages.TryGetValue(identity,out at)){record[key]=at;return at;} uint ph = d.AddG(g, 4096); log("IMAGE|"+suf+"|"+p.Name+"|"+ph+"|"+g.Length+"|"+f+"|"+p.W+"|"+p.Levels.Count+"|"+BitConverter.ToString(System.Security.Cryptography.SHA256.Create().ComputeHash(g)).Replace("-","")); uint h32 = H.Joaat(key); while (dict.ContainsKey(h32)) { key += "x"; h32 = H.Joaat(key); } int n = Pic.Bytes(f);
                var b = new byte[16 + 16 + 112]; B.P64(b, 0, 6); B.P32(b, 8, h32); B.P64(b, 24, H.Name64(key)); int t = 32; B.P32(b, t + 8, (uint)(g.Length / n)); b[t + 12] = (byte)n; b[t + 14] = 8; B.P32(b, t + 16, 0x980); B.P64(b, t + 24, 0x60000000UL + ph); b[t + 56] = (byte)p.W; b[t + 57] = (byte)(p.W >> 8); b[t + 58] = (byte)p.H; b[t + 59] = (byte)(p.H >> 8); b[t + 60] = 1; b[t + 62] = 1; b[t + 63] = (byte)f; b[t + 64] = 5; b[t + 66] = (byte)p.Levels.Count; b[t + 70] = 1; b[t + 76] = 2; b[t + 96] = 0x41; b[t + 97] = 2; for (int i = 98; i < 104; i++) b[t + i] = 255;
                at = d.Add(b); d.Link(at + 16, at + 5); d.Link(at + 32 + 40, at + 32 + 80); d.Link(at + 32 + 48, at + 16); dict[h32] = at + 32; sharedImages[identity]=record[key]=at+16; return at + 16;
            }

            // ---- geometry ----
            static int Q10(float v) { return Math.Max(0, Math.Min(1023, (int)Math.Round((v + 1) * 511.5))); }
            static uint NormalWord(float x, float y, float z) { float s = Math.Abs(x) + Math.Abs(y) + Math.Abs(z); x /= s; y /= s; if (z < 0) { float a = (1 - Math.Abs(y)) * (x < 0 ? -1 : 1), b = (1 - Math.Abs(x)) * (y < 0 ? -1 : 1); x = a; y = b; } return 0x80000000u | (uint)Q10(y) << 10 | (uint)Q10(x); }

            void Write(Lvl o, List<Out> xs)
            {
                xs = xs.Where(x => x.P.Count > 0).ToList(); if (xs.Count == 0) return; var P = new List<float>(); var N = new List<float>(); var U = new List<float>(); var bo = new List<int>(); var of = new List<Out>(); var T = new List<int>(); int start = 0; Action flush = () => { if (T.Count > 0) Section(o, xs[0], P.ToArray(), N.ToArray(), U.ToArray(), bo.ToArray(), of.ToArray(), T.ToArray()); P.Clear(); N.Clear(); U.Clear(); bo.Clear(); of.Clear(); T.Clear(); start = 0; };
                foreach (Out x in xs) for (int i = 0; i < x.P.Count; i++)
                {
                    foreach (Piece p in Parts(x.P[i])) { if (start + p.Points > 45000 || (T.Count + p.T.Length) / 3 > 48000) flush(); P.AddRange(p.P); N.AddRange(p.N); if (x.Pictured && p.UV != null) U.AddRange(p.UV); else for (int k = 0; k < p.Points; k++) { U.Add(x.Uv == null ? 0.003f : x.Uv[0]); U.Add(x.Uv == null ? 0.995f : x.Uv[1]); } for (int k = 0; k < p.Points; k++) { bo.Add(x.Bone[i]); of.Add(x); } foreach (int t in p.T) T.Add(t + start); start += p.Points; }
                }
                flush();
            }
            static IEnumerable<Piece> Parts(Piece p) { if (p.Points <= 45000 && p.T.Length / 3 <= 40000) { yield return p; yield break; } for (int i = 0; i < p.T.Length; i += 90000) { var l = new List<int>(); for (int k = i; k < Math.Min(p.T.Length, i + 90000); k++) l.Add(p.T[k]); Piece q = V3.Pick(p, l); if (q != null) yield return q; } }

            void Section(Lvl o, Out x, float[] P, float[] N, float[] U, int[] bo, Out[] of, int[] T)
            {
                Shell.Sec q = x.Like; int n = bo.Length; var ch = new byte[52][]; float[] box; byte[] rec, pos = Positions(P, out rec, out box); ch[0] = pos; float[] tan = Tangents(P, N, U, T); bool big = bo.Any(b => b > 255), wide = false; if (d.Width(q, 28) == 4) for (int i = 0; i < U.Length && !wide; i++) wide = Math.Abs(U[i]) >= 3.99f;
                var nm = new byte[4 * n]; var tg = new byte[4 * n]; for (int i = 0; i < n; i++) { B.P32(nm, 4 * i, NormalWord(N[3 * i], N[3 * i + 1], N[3 * i + 2])); B.P32(tg, 4 * i, (uint)Q10(tan[4 * i]) | (uint)Q10(tan[4 * i + 1]) << 10 | (uint)Q10(tan[4 * i + 2]) << 20 | (tan[4 * i + 3] < 0 ? 0xc0000000u : 0)); } if (d.Width(q, 4) == 4) ch[4] = nm; if (d.Width(q, 9) == 4) ch[9] = tg;
                int bw = d.Width(q, 20); if (bw == 0) throw new Oops("this donor has a part without bones where one is needed: pick another donor"); if (bw == 1 && big) bw = 2; if (bw == 4 && big) bw = 8; var bb = new byte[bw * n]; for (int i = 0; i < n; i++) { bb[bw * i] = (byte)bo[i]; if (bw == 2 || bw == 8) bb[bw * i + 1] = (byte)(bo[i] >> 8); } ch[20] = bb; if (d.Width(q, 16) > 0) { int w = d.Width(q, 16); ch[16] = new byte[w * n]; for (int i = 0; i < n; i++) if (w == 4) ch[16][4 * i] = 255; else { ch[16][w * i] = 255; ch[16][w * i + 1] = 255; } }
                int uw = d.Width(q, 28); if (uw > 0) { if (wide) uw = 8; bool fl = uw == 8; ch[28] = new byte[uw * n]; for (int i = 0; i < n; i++) if (fl) { Buffer.BlockCopy(U, 8 * i, ch[28], 8 * i, 8); } else for (int k = 0; k < 2; k++) { int v = Math.Max(-32768, Math.Min(32767, (int)Math.Round(U[2 * i + k] * 8192))); ch[28][4 * i + 2 * k] = (byte)v; ch[28][4 * i + 2 * k + 1] = (byte)(v >> 8); } }
                for (int c = 0; c < 52; c++)
                {
                    int w = d.Width(q, c); if (w == 0 || ch[c] != null) continue; ch[c] = new byte[w * n]; if (c == 33) { if (w != 8) throw new Oops("this donor keeps its crash data in a way this program does not know"); Locked(P, bo, ch[c]); continue; }
                    byte[] any = B.Sub(d.G, d.Where(q, c, 0), w); byte[] mode = Mode(q, c, w); for (int i = 0; i < n; i++) { byte[] v = of[i].Fix[c]; if (v == null || v.Length != w) v = mode; Buffer.BlockCopy(v, 0, ch[c], w * i, w); }
                }
                if (q.Family == Lens || q.Family == Bulbs) Patch(q, of, P, bo, ch, uw);
                Store(o, x.Mat, q, ch, n, rec, box, T, P, bo, wide, bw);
            }
            /// A lamp glows by the place its points have on the game's light picture: every point takes it (and its tint) from the same place on the game's own lamp of that name.
            /// The RS6's own points of light, one list for each lamp, spread evenly over its glowing panels (car/lamptable.py puts them into the game's table).
            /// They must lie on the panel: 5 cm behind it the panel stays dark (seen in the game).
            static readonly string[] Mine = { "taillight_l", "taillight_r", "taillight_m1", "brakelight_l", "brakelight_r", "brakelight_m1", "brakelight_m", "indicator_lr", "indicator_rr", "indicator_lm", "indicator_rm", "indicator_lf", "indicator_rf", "reversinglight_l" };
            static readonly Dictionary<string, List<float[]>> Spots = new Dictionary<string, List<float[]>>(); readonly Dictionary<string, List<Piece>> panels = new Dictionary<string, List<Piece>>();
            void Spread(string to)
            {
                if (Spots.Count > 0 || panels.Count == 0) return; var file = new System.Text.StringBuilder();
                foreach (var lamp in panels.OrderBy(x => x.Key, StringComparer.Ordinal))
                {
                    var all = new List<float[]>(); double size = 0, way = lamp.Value[0].P[1] > 0 ? -1 : 1; int part = 0; var box = new List<float[]>(); foreach (Piece p in lamp.Value.SelectMany(x => Tidy.Split(x)).OrderBy(x => Scene.Box(new[] { x })[0]).ToList()) { box.Add(Scene.Box(new[] { p })); part++; for (int i = 0; i + 2 < p.T.Length; i += 3)
                    {
                        int a = 3 * p.T[i], b = 3 * p.T[i + 1], c = 3 * p.T[i + 2]; double[] u = new double[3], v = new double[3]; for (int k = 0; k < 3; k++) { u[k] = p.P[b + k] - p.P[a + k]; v[k] = p.P[c + k] - p.P[a + k]; }
                        double x = u[1] * v[2] - u[2] * v[1], y = u[2] * v[0] - u[0] * v[2], z = u[0] * v[1] - u[1] * v[0], s = Math.Sqrt(x * x + y * y + z * z); if (s < 1e-9 || way * y / s > -0.3 && Math.Abs(x / s) < 0.8) continue; size += s / 2;      // only what faces outwards (backwards, at the front forwards) or sideways
                        int m = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(Math.Max(u.Sum(q => q * q), v.Sum(q => q * q))) / 0.003)); for (int e = 0; e < m; e++) for (int f = 0; e + f < m; f++) { double g = (e + 1 / 3.0) / m, h = (f + 1 / 3.0) / m; all.Add(new[] { (float)(p.P[a] + g * u[0] + h * v[0]), (float)(p.P[a + 1] + g * u[1] + h * v[1]), (float)(p.P[a + 2] + g * u[2] + h * v[2]), part - 1 }); }
                    } }
                    int most = Math.Min(all.Count, Math.Max(8, Math.Min(200, (int)Math.Max(size / 0.000064, box.Max(x => Math.Max(x[3] - x[0], x[5] - x[2])) * box.Count(x => x[3] - x[0] > 0.1) / 0.007)))); var near = Enumerable.Repeat(1e9, all.Count).ToArray(); var pick = new List<float[]>(); int next = Enumerable.Range(0, all.Count).OrderBy(i => all[i][0]).First();
                    while (pick.Count < most) { float[] o = all[next]; pick.Add(o); double far = -1; for (int i = 0; i < near.Length; i++) { double dd = 0; for (int k = 0; k < 3; k++) dd += (all[i][k] - o[k]) * (all[i][k] - o[k]); if (dd < near[i]) near[i] = dd; if (near[i] > far) { far = near[i]; next = i; } } }
                    // piece by piece, along each piece: the game goes from one number to the next between two points of the panel, so neighbours need numbers next to each other
                    pick = pick.OrderBy(o => o[3]).ThenBy(o => { float[] x = box[(int)o[3]]; return x[3] - x[0] > x[5] - x[2] ? o[0] : o[2]; }).ToList(); Spots[lamp.Key] = pick; log("  light points " + lamp.Key + " " + pick.Count + " on " + size.ToString("0.0000"));
                    foreach (var o in pick) file.Append(lamp.Key + " " + string.Join(" ", o.Take(3).Select(q => q.ToString("0.00000", System.Globalization.CultureInfo.InvariantCulture))) + "\n");
                }
                if (to != null) File.WriteAllText(to, file.ToString());
            }
            void Patch(Shell.Sec like, Out[] of, float[] P, int[] bo, byte[][] ch, int uw)
            {
                var all = d.Level.Where(z => z != null).First(z => z.Contains(like)); int n = bo.Length;
                foreach (var g in Enumerable.Range(0, n).GroupBy(i => (of[i].Look ?? d.Bone[bo[i]]) + (LidLamps.All.Contains(d.Bone[bo[i]]) ? " boot" : "")))
                {
                    int id; if (!d.Id.TryGetValue(g.Key.Split(' ')[0], out id)) continue; Shell.Sec q = all.FirstOrDefault(z => z.Family == like.Family && z.Mat == like.Mat && d.Width(z, 20) > 0 && d.BonesOf(z).Contains(id)); if (q == null) { log("  lamp " + g.Key + ": none of its own on this level"); continue; }
                    int[] b = d.BonesOf(q); float[] w = d.PointsOf(q); var from = Enumerable.Range(0, b.Length).Where(i => b[i] == id).ToList(); var to = g.ToList(); float[] lo = { 1e9f, 1e9f, 1e9f }, hi = { -1e9f, -1e9f, -1e9f }, lo2 = { 1e9f, 1e9f, 1e9f }, hi2 = { -1e9f, -1e9f, -1e9f };
                    foreach (int i in from) for (int k = 0; k < 3; k++) { lo[k] = Math.Min(lo[k], w[3 * i + k]); hi[k] = Math.Max(hi[k], w[3 * i + k]); } foreach (int i in to) for (int k = 0; k < 3; k++) { lo2[k] = Math.Min(lo2[k], P[3 * i + k]); hi2[k] = Math.Max(hi2[k], P[3 * i + k]); }
                    foreach (int i in to) { int best = from[0]; double top = 1e9; foreach (int j in from) { double m = 0; for (int k = 0; k < 3; k++) { double u = hi2[k] - lo2[k] < 1e-5 ? .5 : (P[3 * i + k] - lo2[k]) / (hi2[k] - lo2[k]), v = hi[k] - lo[k] < 1e-5 ? .5 : (w[3 * j + k] - lo[k]) / (hi[k] - lo[k]); m += (u - v) * (u - v) * (k == 1 ? 0.15 : 1); } if (m < top) { top = m; best = j; } }
                        foreach (int c in like.Family == Bulbs ? new[] { 31 } : new[] { 24, 25, 26, 27, 28, 29, 30, 31 }) { int wd = d.Width(q, c); if (wd == 0 || ch[c] == null || c == 28 && wd != uw || ch[c].Length != wd * n) continue; Buffer.BlockCopy(d.G, d.Where(q, c, best), ch[c], wd * i, wd); } }
                    // lamps with light points of the RS6's own (car/lamptable.py): every point of the panel takes the nearest one
                    if (like.Family == Bulbs && ch[31] != null && ch[31].Length == 4 * n)
                        foreach (var own in to.GroupBy(i => d.Bone[bo[i]]))
                        {
                            List<float[]> spot; if (!Spots.TryGetValue(own.Key, out spot)) continue;
                            foreach (int i in own) { int at = 0; double top = 1e9; for (int s = 0; s < spot.Count; s++) { double m = 0; for (int k = 0; k < 3; k++) m += (P[3 * i + k] - spot[s][k]) * (P[3 * i + k] - spot[s][k]); if (m < top) { top = m; at = s; } } if (top > 0.0036) throw new Oops("a lamp without a point of light near it: " + own.Key); short u = (short)Math.Round((at + 0.5) / spot.Count * 8192); ch[31][4 * i] = (byte)u; ch[31][4 * i + 1] = (byte)(u >> 8); ch[31][4 * i + 2] = 0; ch[31][4 * i + 3] = 0x20; }
                        }
                    if (like.Family == Lens && ch[25] != null && ch[25].Length == 4 * n) foreach (int i in to) if (of[i].Cover && P[3 * i + 1] < 0) ch[25][4 * i] = 0x0e;      // red, as the glass of the Jugular's tail lamps
                    log("  lamp " + g.Key + ": " + to.Count + " points take their light from " + from.Count);
                }
            }
            readonly Dictionary<string, byte[]> modes = new Dictionary<string, byte[]>();
            byte[] Mode(Shell.Sec q, int c, int w) { string k = q.Geo + ":" + c; byte[] r; if (modes.TryGetValue(k, out r)) return r; int a = Enumerable.Range(0, q.Count).GroupBy(i => BitConverter.ToString(d.G, d.Where(q, c, i), w)).OrderByDescending(g => g.Count()).First().First(); return modes[k] = B.Sub(d.G, d.Where(q, c, a), w); }

            /// Every point goes with its own joint: 0x8000 + joint, then its place at rest in 1/8192 m from -4 m. A slot copied from a neighbour (Damage, below) ties it to another part.
            static void Locked(float[] P, int[] bo, byte[] into) { for (int i = 0; i < bo.Length; i++) { int id = 0x8000 | bo[i]; into[8 * i] = (byte)id; into[8 * i + 1] = (byte)(id >> 8); for (int k = 0; k < 3; k++) { int v = Math.Max(0, Math.Min(65535, (int)Math.Round((P[3 * i + k] + 4) * 8192))); into[8 * i + 2 + 2 * k] = (byte)v; into[8 * i + 3 + 2 * k] = (byte)(v >> 8); } } }

            // how a point gives way in a crash: as the nearest point of the donor's body does
            Dictionary<long, List<int[]>> near; List<Shell.Sec> nearSecs; const float Cell = 0.12f; static long Key(int x, int y, int z) { return (long)(x + 512) | (long)(y + 512) << 12 | (long)(z + 512) << 24; }
            void Damage(Shell.Sec q, float[] P, int[] bo, byte[] into)
            {
                if (near == null) { near = new Dictionary<long, List<int[]>>(Slim.mix); nearSecs = d.Level.First(x => x != null).Where(x => d.Width(x, 33) == 8 && x.Family != Pane && x.Family != Lens).ToList(); for (int k = 0; k < nearSecs.Count; k++) { float[] p = d.PointsOf(nearSecs[k]); int[] b = d.BonesOf(nearSecs[k]); for (int i = 0; i < b.Length; i += 1 + b.Length / 12000) { if (keep.Contains(b[i])) continue; long c = Key((int)Math.Floor(p[3 * i] / Cell), (int)Math.Floor(p[3 * i + 1] / Cell), (int)Math.Floor(p[3 * i + 2] / Cell)); List<int[]> l; if (!near.TryGetValue(c, out l)) near[c] = l = new List<int[]>(); if (l.Count < 24) l.Add(new[] { k, i }); } } }
                byte[] last = Mode(q, 33, 8); var cache = new Dictionary<long, byte[]>(Slim.mix); for (int i = 0; i < bo.Length; i++)
                {
                    float x = P[3 * i], y = P[3 * i + 1], z = P[3 * i + 2]; long fine = Key((int)Math.Floor(x * 40), (int)Math.Floor(y * 40), (int)Math.Floor(z * 40)) ^ (long)bo[i] << 40; byte[] v; if (!cache.TryGetValue(fine, out v))
                    {
                        int cx = (int)Math.Floor(x / Cell), cy = (int)Math.Floor(y / Cell), cz = (int)Math.Floor(z / Cell); double best = 1e9; int[] w = null; int side = Panel(bo[i]); for (int r = 1; r <= 3 && w == null; r++) for (int a = -r; a <= r; a++) for (int b = -r; b <= r; b++) for (int c = -r; c <= r; c++) { List<int[]> l; if (!near.TryGetValue(Key(cx + a, cy + b, cz + c), out l)) continue; foreach (int[] e in l) { float[] p = nearSecs[e[0]].Pos; float dx = p[3 * e[1]] - x, dy = p[3 * e[1] + 1] - y, dz = p[3 * e[1] + 2] - z; double m = dx * dx + dy * dy + dz * dz + (Panel(nearSecs[e[0]].Bones[e[1]]) == side ? 0 : 1); if (m < best) { best = m; w = e; } } } v = w == null ? last : B.Sub(d.G, d.Where(nearSecs[w[0]], 33, w[1]), 8); cache[fine] = v;
                    }
                    Buffer.BlockCopy(v, 0, into, 8 * i, 8);
                }
            }
            readonly Dictionary<int, int> panel = new Dictionary<int, int>(); int Panel(int b) { int r; if (panel.TryGetValue(b, out r)) return r; r = 0; foreach (string k in new[] { "door_dside_f", "door_pside_f", "door_dside_r", "door_pside_r", "bonnet", "boot" }) { int t; if (d.Id.TryGetValue(k, out t) && d.Under(b, t)) r = t; } return panel[b] = r; }

            static byte[] Positions(float[] P, out byte[] rec, out float[] box)
            {
                box = new[] { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; for (int i = 0; i < P.Length; i++) { int a = i % 3; if (P[i] < box[a]) box[a] = P[i]; if (P[i] > box[a + 3]) box[a + 3] = P[i]; } float[] ex = { box[3] - box[0], box[4] - box[1], box[5] - box[2] }; int ax = ex[0] <= ex[1] && ex[0] <= ex[2] ? 0 : ex[1] <= ex[2] ? 1 : 2; int[] or = new[] { new[] { 2, 1, 0 }, new[] { 2, 0, 1 }, new[] { 0, 1, 2 } }[ax]; int[] mx = { 0xffffff, 0xffffff, 0xffff }; var st = new float[3]; rec = new byte[32]; for (int k = 0; k < 3; k++) { st[k] = Math.Max(ex[or[k]], 1e-12f) * (float)(1.0 / mx[k]); Buffer.BlockCopy(BitConverter.GetBytes(box[or[k]]), 0, rec, 4 * k, 4); Buffer.BlockCopy(BitConverter.GetBytes(st[k]), 0, rec, 16 + 4 * k, 4); } B.P32(rec, 12, (uint)ax); B.P32(rec, 28, 0x40800000);
                var o = new byte[P.Length / 3 * 8]; for (int i = 0; i < P.Length / 3; i++) { var v = new uint[3]; for (int k = 0; k < 3; k++) v[k] = (uint)Math.Min(mx[k], Math.Max(0, Math.Floor(((double)P[3 * i + or[k]] - box[or[k]]) / st[k] + 0.5))); B.P32(o, 8 * i, v[0] << 8 | v[1] & 255); B.P32(o, 8 * i + 4, v[2] << 16 | v[1] >> 8); } return o;
            }
            static float[] Tangents(float[] P, float[] N, float[] U, int[] T)
            {
                int n = P.Length / 3; var t = new float[3 * n]; var b = new float[3 * n]; for (int i = 0; i < T.Length; i += 3) { int a = T[i], c = T[i + 1], e = T[i + 2]; float u = U[2 * c] - U[2 * a], v = U[2 * c + 1] - U[2 * a + 1], s = U[2 * e] - U[2 * a], w = U[2 * e + 1] - U[2 * a + 1], q = u * w - v * s; if (Math.Abs(q) < 1e-12) continue; for (int k = 0; k < 3; k++) { float x = P[3 * c + k] - P[3 * a + k], y = P[3 * e + k] - P[3 * a + k], tt = (w * x - v * y) / q, bb = (u * y - s * x) / q; foreach (int z in new[] { a, c, e }) { t[3 * z + k] += tt; b[3 * z + k] += bb; } } }
                var o = new float[4 * n]; for (int i = 0; i < n; i++) { float[] m = { N[3 * i], N[3 * i + 1], N[3 * i + 2] }, x = { t[3 * i], t[3 * i + 1], t[3 * i + 2] }; float dt = V3.Dot(m, x); for (int k = 0; k < 3; k++) x[k] -= dt * m[k]; float l = V3.Len(x); if (!(l > 1e-9f) || float.IsInfinity(l)) { x = V3.Cross(Math.Abs(m[2]) < .9f ? new float[] { 0, 0, 1 } : new float[] { 1, 0, 0 }, m); l = V3.Len(x); } for (int k = 0; k < 3; k++) o[4 * i + k] = x[k] / l; o[4 * i + 3] = V3.Dot(V3.Cross(m, x), new[] { b[3 * i], b[3 * i + 1], b[3 * i + 2] }) < 0 ? -1 : 1; } return o;
            }

            /// The donor's own wheels and suspension, as they are.
            void Wheels(Lvl o, Shell.Sec q)
            {
                if (d.Width(q, 0) != 8) return; int[] b = d.BonesOf(q); if (!b.Any(keep.Contains)) return; int[] t = d.TrisOf(q); var map = new int[q.Count]; for (int i = 0; i < map.Length; i++) map[i] = -1; var from = new List<int>(); var T = new List<int>(); for (int i = 0; i < t.Length; i += 3) { if (!keep.Contains(b[t[i]]) || !keep.Contains(b[t[i + 1]]) || !keep.Contains(b[t[i + 2]])) continue; if (t[i] == t[i + 1] || t[i + 1] == t[i + 2] || t[i] == t[i + 2]) continue; for (int k = 0; k < 3; k++) { int v = t[i + k]; if (map[v] < 0) { map[v] = from.Count; from.Add(v); } T.Add(map[v]); } } if (T.Count == 0) return;
                var ch = new byte[52][]; for (int c = 0; c < 52; c++) { int w = d.Width(q, c); if (w == 0) continue; ch[c] = new byte[w * from.Count]; for (int i = 0; i < from.Count; i++) Buffer.BlockCopy(d.G, d.Where(q, c, from[i]), ch[c], w * i, w); } float[] p = d.PointsOf(q); var P = new float[3 * from.Count]; for (int i = 0; i < from.Count; i++) for (int k = 0; k < 3; k++) P[3 * i + k] = p[3 * from[i] + k]; for (int i = 0; i < from.Count; i++) { float by = outward[b[from[i]]]; P[3 * i] += by; if (ch[33] != null && ch[33].Length == 8 * from.Count && (ch[33][8 * i + 1] & 0x80) != 0) { int v = B.U16(ch[33], 8 * i + 2) + (int)Math.Round(by * 8192); ch[33][8 * i + 2] = (byte)v; ch[33][8 * i + 3] = (byte)(v >> 8); } } byte[] rec; float[] box; ch[0] = Positions(P, out rec, out box);
                Store(o, q.Mat, q, ch, from.Count, rec, box, T.ToArray(), P, null, false, d.Width(q, 20));
            }

            void Store(Lvl o, int mat, Shell.Sec q, byte[][] ch, int n, byte[] rec, float[] box, int[] T, float[] P, int[] bones, bool wide, int bw)
            {
                var mask = new byte[144]; mask[0] = 1; Action<int> on = k => { if (k < 1152) mask[k >> 3] |= (byte)(1 << (k & 7)); }; if (bones != null) foreach (int k in bones) on(k); else { int w = ch[20].Length / n, ww = ch[16] == null ? 0 : ch[16].Length / n; for (int i = 0; i < n; i++) if (w <= 2) on(w == 1 ? ch[20][i] : B.U16(ch[20], 2 * i)); else if (w == 16) on(checked((int)B.U32(ch[20],16*i))); else for (int k = 0; k < 4; k++) if (ww != 4 || ch[16][4 * i + k] > 0) on(w == 4 ? ch[20][4 * i + k] : B.U16(ch[20], 8 * i + 2 * k)); }
                // Keep the index width consistent with the highest active joint, as in the reference cars.
                // All of the game's own cars keep to it. A part stored otherwise is read wrong: every other point stays behind when a door, lid or steering wheel moves.
                if (ch[20] != null) { int top = Enumerable.Range(0, 1152).Last(k => (mask[k >> 3] >> (k & 7) & 1) != 0), w0 = ch[20].Length / n; bool two = top > 255; if (w0 == 16) { if (!two) throw new Oops("joint numbers of a kind this program does not know"); } else { int each = w0 >= 4 ? 4 : 1, was = w0 / each, now = two ? 2 : 1; if (was != now) { var z = new byte[each * now * n]; for (int k = 0; k < each * n; k++) { z[now * k] = ch[20][was * k]; if (now == 2) z[2 * k + 1] = 0; } ch[20] = z; } bw = each * now; } }
                var v = new MemoryStream(); byte[] head = B.Sub(d.G, q.At, 128); Buffer.BlockCopy(rec, 0, head, 96, 32); v.Write(head, 0, 128); int de = d.Clone(q.Decl, 320), stride = 0; var words = new Dictionary<int, uint>();
                for (int c = 0; c < 52; c++)
                {
                    if (ch[c] == null) continue; if (q.Chan[c] < 0) throw new Oops("this donor has a part laid out in a way this program does not know: pick another donor"); int w = ch[c].Length / n; stride += w; while (v.Length % 4 != 0) v.WriteByte(0); uint at = (uint)v.Length; v.Write(ch[c], 0, ch[c].Length); uint f = q.Head[q.Chan[c]] & 255; if (c == 28 && wide) { f = 0x42; d.V[de + 208 + c] = 8; d.V[de + 260 + c] = 16; } if (c == 20 && bw != 16) { d.V[de + 208 + c] = (byte)bw; d.V[de + 260 + c] = (byte)(bw == 1 ? 62 : bw == 2 ? 57 : bw == 4 ? 30 : 12); f = bw == 8 ? 0x4au : bw == 4 ? 0x25u : 0; } B.P32(d.V, de + 4 * c, at); words[q.Chan[c]] = at / 2 << 8 | f;
                }
                while (v.Length % 4 != 0) v.WriteByte(0); byte[] vb = v.ToArray(); foreach (var w in words) B.P32(vb, 4 * w.Key, w.Value); B.P64(d.V, de + 312, (ulong)n << 10 | (uint)(stride << 2) | B.U64(d.D, q.Decl + 312) & 3);
                // Preserve the donor index encoding, except for the variable-width rigid joint field.
                // A group table must be regenerated after reordering or replacing vertices.
                int donorHeader = d.P(q.Geo + 64), donorBuffer = d.P(donorHeader);
                int donorStart = checked((int)(B.U64(d.D, donorBuffer + 24) - 0x60000000UL));
                uint flags = B.U32(d.G, donorStart) & 0xffff0000u;
                if (bw == 1 || bw == 2)
                {
                    if ((flags & 0xfffd0000u) != 0xc0000000u) throw new Oops("unexpected rigid index layout");
                    flags = bw == 2 ? 0xc0020000u : 0xc0000000u;
                }
                else if (bw == 0)
                {
                    if ((flags >> 29) != 7) throw new Oops("missing fixed joint");
                    on((int)((flags >> 17) & 0xfff));
                }
                else if (flags != 0x80000000u && flags != 0xc0000000u)
                    throw new Oops("unexpected weighted index layout");
                bool table = (flags & 0x40000000u) != 0;
                uint meta = (table ? 0x80000000u : 0u) | (bw <= 2 ? 0x80u : 0u);
                if ((B.U32(d.D, donorHeader + 12) & 0xff0000ffu) != meta)
                    throw new Oops("donor index descriptor mismatch");
                int[] joint = new int[n];
                for (int i = 0; i < n; ++i)
                {
                    if (bw == 0) joint[i] = (int)((flags >> 17) & 0xfff);
                    else if (bw == 1) joint[i] = ch[20][i];
                    else if (bw == 2) joint[i] = B.U16(ch[20], i * 2);
                    else
                    {
                        // A blended point prevents a rigid fast path for its entire meshlet.
                        if (ch[16] == null || ch[16].Length != 4 * n) throw new Oops("missing weights");
                        int k = Array.IndexOf(ch[16], (byte)255, 4*i, 4);
                        if (k < 0) joint[i] = 65535;
                        else joint[i] = bw == 4 ? ch[20][k] : bw == 8 ? B.U16(ch[20], 2*k) : checked((int)B.U32(ch[20], 4*k));
                    }
                    if (joint[i] != 65535 && joint[i] >= d.Bone.Length) throw new Oops("invalid joint");
                }
                byte[] ib = Groups(P, T, flags, joint); int g = d.Clone(q.Geo, 80), nv = Buf(q.Vb, vb), oh = d.P(q.Geo + 64), nh = d.Clone(oh, 16), ni = Buf(d.P(oh), ib); d.Link(nv + 64, de); d.Link(g + 8, nv); d.Link(g + 64, nh); d.Link(nh, ni); int groups = B.U16(ib, 0); uint faces = B.U32(ib, 4), entries = B.U32(ib, 8); d.V[nh + 8] = (byte)groups; d.V[nh + 9] = (byte)(groups >> 8); d.V[nh + 10] = (byte)faces; d.V[nh + 11] = (byte)(faces >> 8); B.P32(d.V, nh + 12, entries << 8 | meta);
                // Stock Cypher has all nine low bits clear, including the paired-face bit.
                B.P64(d.V, g + 48, (H.Fnv(vb) ^ (ulong)digest++ * 0x9e3779b97f4a7c15UL) & ~0x1ffUL); o.Geo.Add(g); o.Mat.Add(mat); o.Box.Add(box); o.Points += n; o.Count.Add(n);
                o.Bones.Add(mask);
            }
            int Buf(int like, byte[] data) { int b = d.Clone(like, 80), x = d.P(like + 40); if (x >= 0) d.Link(b + 40, d.Clone(x, 32)); B.P32(d.V, b + 8, (uint)(data.Length / 4)); B.P64(d.V, b + 24, 0x60000000UL + d.AddG(data, 16)); return b; }

            /// Triangles in groups of at most 128 with at most 128 points (after OpenRage's MIT-licensed writer).
            static byte[] Groups(float[] P, int[] T, uint flags, int[] joint)
            {
                var groupJoints = new List<ushort>(); var gs = new List<byte[]>(); var words = new MemoryStream(); var ids = new MemoryStream(); var map = new Dictionary<int, int>(); var order = new List<int>(); var tri = new List<int>(); int nw = 0, ne = 0; Action end = () =>
                {
                    if (tri.Count == 0) return;
                    int j = joint[order[0]];
                    foreach (int vertex in order) if (joint[vertex] != j) { j = 65535; break; }
                    groupJoints.Add(checked((ushort)j));
                    float[] b = { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (int i in order) for (int k = 0; k < 3; k++) { b[k] = Math.Min(b[k], P[3 * i + k]); b[k + 3] = Math.Max(b[k + 3], P[3 * i + k]); } double step = 0; var f = new int[3]; int ex = 0; for (; ex < 16; ex++) { step = Math.Pow(2, ex - 4); bool ok = true; for (int k = 0; k < 3; k++) { f[k] = 2048 + (int)Math.Floor((b[k] + b[k + 3]) / 2.0 / step); ok &= f[k] >= 0 && f[k] < 4096; } if (ok) break; }
                    if (ex == 16) throw new Oops("the model is far too big"); double r = 0; foreach (int i in order) { double x = P[3 * i] - (f[0] - 2048) * step, y = P[3 * i + 1] - (f[1] - 2048) * step, z = P[3 * i + 2] - (f[2] - 2048) * step; r = Math.Max(r, Math.Sqrt(x * x + y * y + z * z)); } var h = new byte[16]; B.P32(h, 0, (uint)(order.Count - 1) | (uint)(tri.Count / 3 - 1) << 7 | (uint)HalfUp(r) << 16); h[4] = (byte)ne; h[5] = (byte)(ne >> 8); h[6] = (byte)nw; h[7] = (byte)(nw >> 8); B.P32(h, 8, (uint)f[0] | (uint)f[1] << 12 | (uint)ex << 28); B.P32(h, 12, (uint)f[2]);
                    for (int i = 0; i < tri.Count; i += 3) words.Write(BitConverter.GetBytes((uint)gs.Count << 21 | (uint)tri[i + 2] << 14 | (uint)tri[i + 1] << 7 | (uint)tri[i]), 0, 4); foreach (int i in order) { ids.WriteByte((byte)i); ids.WriteByte((byte)(i >> 8)); } nw += tri.Count / 3; ne += order.Count; gs.Add(h); map.Clear(); order.Clear(); tri.Clear();
                };
                for (int i = 0; i < T.Length; i += 3) { int add = 0; for (int k = 0; k < 3; k++) if (!map.ContainsKey(T[i + k])) add++; if (tri.Count == 384 || order.Count + add > 128 ||
                        (order.Count != 0 && joint[order[0]] != joint[T[i]] && joint[T[i]] == joint[T[i+1]] && joint[T[i]] == joint[T[i+2]])) end(); for (int k = 0; k < 3; k++) { int m; if (!map.TryGetValue(T[i + k], out m)) { m = order.Count; map[T[i + k]] = m; order.Add(T[i + k]); } tri.Add(m); } } end();
                if (ne > 65535 || gs.Count > 2048 || T.Length / 3 > 65535) throw new Oops("a part of the model is too fine for the game (" + ne + " entries)"); var o = new MemoryStream(); o.Write(BitConverter.GetBytes(flags | (uint)gs.Count), 0, 4); o.Write(BitConverter.GetBytes(T.Length / 3), 0, 4); o.Write(BitConverter.GetBytes(ne), 0, 4); foreach (var g in gs) o.Write(g, 0, 16); words.WriteTo(o); ids.WriteTo(o);
                // No padding between the last index and the first 16-bit group joint.
                if ((flags & 0x40000000u) != 0) foreach (ushort jointId in groupJoints)
                {
                    o.WriteByte((byte)jointId);
                    o.WriteByte((byte)(jointId >> 8));
                }
                while (o.Length % 16 != 0) o.WriteByte(0); return o.ToArray();
            }
            static int HalfUp(double r) { if (r <= 0) return 0; int e = (int)Math.Floor(Math.Log(r, 2)); if (e < -14) e = -14; int m = (int)Math.Ceiling((r / Math.Pow(2, e) - 1) * 1024); if (m >= 1024) { m = 0; e++; } if (m < 0) m = 0; return (e + 15) << 10 | m; }

            // ---- the tables ----
            void Tables(List<Lvl> lod)
            {
                int k = 0; for (int l = 0; l < 4; l++)
                {
                    if (d.Level[l] == null) continue; Lvl o = lod[k++]; int lv0 = d.P(d.Dr + 80 + 8 * l), start = 0; var ms = new List<byte>(); for (int gi = 0; gi < o.Ends.Count; gi++)
                    {
                        int n = o.Ends[gi] - start, m = d.Clone(d.P(d.P(lv0) + 8 * gi), 64); var a = new List<byte>(); foreach (int g in o.Geo.Skip(start).Take(n)) a.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)g)); d.Link(m + 8, d.Add(a.ToArray())); a.Clear(); foreach (int x in o.Mat.Skip(start).Take(n)) a.AddRange(BitConverter.GetBytes((ushort)x)); d.Link(m + 32, d.Add(a.ToArray())); a.Clear(); var bx = o.Box.Skip(start).Take(n).ToList(); float[] w = Whole(bx); foreach (float[] b in new[] { w }.Concat(bx)) Eight(a, b); d.Link(m + 24, d.Add(a.ToArray())); a.Clear(); foreach (var x in o.Bones.Skip(start).Take(n)) a.AddRange(x); d.Link(m + 40, d.Add(a.ToArray()));
                        foreach (int at in new[] { 16, 18, 54 }) { d.V[m + at] = (byte)n; d.V[m + at + 1] = (byte)(n >> 8); } ms.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)m)); start = o.Ends[gi];
                    }
                    int t = d.Add(ms.ToArray()); var lv = new byte[16]; B.P64(lv, 0, 0x50000000UL + (uint)t); lv[8] = lv[10] = (byte)o.Ends.Count; d.Link(d.Dr + 80 + 8 * l, d.Add(lv));
                }
                // materials and pictures
                int c = d.Materials, tab = d.P(d.Group + 16); var all = new List<byte>(B.Sub(d.D, tab, 8 * c)); foreach (int r in added) all.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)r)); d.Link(d.Group + 16, d.Add(all.ToArray())); c += added.Count; foreach (int at in new[] { 24, 26 }) { d.V[d.Group + at] = (byte)c; d.V[d.Group + at + 1] = (byte)(c >> 8); }
                if (dict.Count > 0) { int di = d.P(d.Group + 8); if (di >= 0 && B.U16(d.D, di + 56) > 0) { int hs = d.P(di + 32), ts = d.P(di + 48); for (int i = 0; i < B.U16(d.D, di + 56); i++) dict[B.U32(d.D, hs + 4 * i)] = d.P(ts + 8 * i); throw new Oops("this donor has pictures of its own inside: pick another donor"); } var h = new List<byte>(); var p = new List<byte>(); foreach (var x in dict) { h.AddRange(BitConverter.GetBytes(x.Key)); p.AddRange(BitConverter.GetBytes(0x50000000UL + (uint)x.Value)); } int n = d.Add(new byte[64]); d.V[n + 24] = 1; d.Link(n + 32, d.Add(h.ToArray())); d.Link(n + 48, d.Add(p.ToArray())); foreach (int at in new[] { 40, 42, 56, 58 }) { d.V[n + at] = (byte)dict.Count; d.V[n + at + 1] = (byte)(dict.Count >> 8); } d.Link(d.Group + 8, n); }
                // breakable windows: the game's list says in which section of the first group the panes are; they have to be there
                int gl = d.P(0xf0); if (gl >= 0 && d.D[gl] == 'H') for (int i = 0; i < B.U16(d.D, gl + 6); i++) { int e = gl + (int)B.U32(d.D, gl + 12 + 8 * i + 4), s0 = B.U16(d.D, e + 0x46); if (s0 >= lod[0].Ends[0] || B.U32(d.D, d.Record(lod[0].Mat[s0])) != Pane) throw new Oops("the panes are not where the game looks for them"); }
                // sizes
                float[] z = Whole(lod.SelectMany(x => x.Box)); float[] mid = { (z[0] + z[3]) / 2, (z[1] + z[4]) / 2, (z[2] + z[5]) / 2 }; float ra = V3.Len(new[] { z[3] - mid[0], z[4] - mid[1], z[5] - mid[2] }); Put(d.Dr + 32, mid[0], mid[1], mid[2], ra); Put(d.Dr + 48, z[0], z[1], z[2]); Put(d.Dr + 64, z[3], z[4], z[5]);
                // what is on screen how big: tells the game which pictures to load
                int st = d.P(d.Dr + 176); if (d.D[d.Dr + 184] != 3 || st < 0) throw new Oops("this donor's picture table is of another kind: pick another donor"); int tot = lod.Sum(x => x.Geo.Count), was = 0, nl = 0; byte[] den = B.Sub(d.D, d.P(st), 16); var r0 = new List<byte>(); for (int l = 0; l < 4; l++) { if (d.Level[l] == null) continue; foreach (int f0 in lod[nl++].From) { if (f0 < 0) for (int i = 0; i < 4; i++) r0.AddRange(den); else r0.AddRange(B.Sub(d.D, d.P(st) + 64 * (was + f0), 64)); } was += d.Level[l].Count; } var r4 = new List<byte>(); foreach (float[] b in lod.SelectMany(x => x.Box)) { Eight(r4, b); foreach (float f in new float[] { 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0 }) r4.AddRange(BitConverter.GetBytes(f)); } var r2 = new List<int>(); int sum = 0; var r1 = new List<int>(); int mods = 0; foreach (Lvl o in lod) { r1.Add(mods); mods += o.Ends.Count; r1.Add(mods); int st0 = 0; foreach (int e in o.Ends) { r2.Add(sum + st0); r2.Add(sum + e); st0 = e; } sum += o.Geo.Count; }
                Func<IEnumerable<int>, byte[]> pack = x => x.SelectMany(v => BitConverter.GetBytes((ushort)v)).ToArray(); Row(st, 0, r0.ToArray(), 4 * tot); Row(st, 1, pack(r1), lod.Count); Row(st, 2, pack(r2), mods); Row(st, 3, pack(Enumerable.Range(0, tot).SelectMany(i => new[] { i, i + 1 })), tot); Row(st, 4, r4.ToArray(), tot);
            }
            void Row(int st, int i, byte[] b, int n) { int f = st + 16 * i; d.Link(f, d.Add(b)); foreach (int at in new[] { 8, 10 }) { d.V[f + at] = (byte)n; d.V[f + at + 1] = (byte)(n >> 8); } B.P32(d.V, f + 12, 0); }
            void Put(int at, params float[] v) { for (int i = 0; i < v.Length; i++) B.P32(d.V, at + 4 * i, BitConverter.ToUInt32(BitConverter.GetBytes(v[i]), 0)); }
            static void Eight(List<byte> a, float[] b) { foreach (float f in new[] { b[0], b[1], b[2], 0, b[3], b[4], b[5], 0 }) a.AddRange(BitConverter.GetBytes(f)); }
            static float[] Whole(IEnumerable<float[]> x) { var r = new[] { 1e9f, 1e9f, 1e9f, -1e9f, -1e9f, -1e9f }; foreach (float[] b in x) for (int k = 0; k < 3; k++) { r[k] = Math.Min(r[k], b[k]); r[k + 3] = Math.Max(r[k + 3], b[k + 3]); } return r; }
        }
    }
}
