using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

// 크로마 그린 위에 그려진 매끈한 원화를 게임용 픽셀 스프라이트로 바꾼다.
// 1) 초록 배경을 걷어 내고, 세로 빈 줄로 인물을 하나씩 잘라 낸다
// 2) 가장 큰 인물이 targetH 점이 되도록 블록 크기를 정한다 (모든 인물 같은 배율, 발끝에 격자를 맞춤)
// 3) 칸마다 가장 많이 나온 색(최빈 색)으로 점 하나. 반 이상 비면 투명, 외곽선이 대부분이면 외곽선
// 4) 전체 공용 k-means 팔레트, 외톨이 점 정리, 1점 외곽선을 새로 두른다
public static class SpriteFromArt
{
    const int K = unchecked((int)0xFF0E0B16);
    static int R(int c) { return (c >> 16) & 255; }
    static int G(int c) { return (c >> 8) & 255; }
    static int B(int c) { return c & 255; }
    static int Rgb(int r, int g, int b) { return (255 << 24) | (r << 16) | (g << 8) | b; }

    static int[] Load(string path, out int w, out int h)
    {
        using (var src = new Bitmap(path))
        {
            w = src.Width; h = src.Height;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, w, h);
            var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new int[w * h]; Marshal.Copy(d.Scan0, px, 0, px.Length); bmp.UnlockBits(d); bmp.Dispose(); return px;
        }
    }
    static void Save(string path, int[] px, int w, int h, int scale, int bg)
    {
        var bmp = new Bitmap(w * scale, h * scale, PixelFormat.Format32bppArgb);
        var o = new int[w * scale * h * scale];
        for (int y = 0; y < h * scale; y++) for (int x = 0; x < w * scale; x++) { int c = px[(y / scale) * w + x / scale]; o[y * w * scale + x] = c == 0 ? bg : c; }
        var d = bmp.LockBits(new Rectangle(0, 0, w * scale, h * scale), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(o, 0, d.Scan0, o.Length); bmp.UnlockBits(d); bmp.Save(path, ImageFormat.Png); bmp.Dispose();
    }

    static bool IsBg(int c) { return G(c) > R(c) + 45 && G(c) > B(c) + 25; }
    static bool IsInk(int c) { return R(c) + G(c) + B(c) < 120; }
    static bool IsAccent(int c) { int mx = Math.Max(R(c), Math.Max(G(c), B(c))), mn = Math.Min(R(c), Math.Min(G(c), B(c))); return mx > 190 && mx - mn > 110; }

    class Spr { public int w, h; public int[] c; }

    public static string Run(string inPath, string outDir, string prefix, int targetH, int colors)
    {
        var log = new StringBuilder();
        int w, h; var px = Load(inPath, out w, out h);
        var fg = new bool[w * h];
        for (int i = 0; i < px.Length; i++) fg[i] = !IsBg(px[i]);

        // 인물 분리: 이어진 덩어리(4방향 연결)마다 번호를 붙이고, 큰 덩어리를 인물로 본다
        var lab = new int[w * h]; var csz = new List<int> { 0 }; var bb = new List<int[]> { null };
        var q = new int[w * h];
        for (int i0 = 0; i0 < w * h; i0++)
        {
            if (!fg[i0] || lab[i0] != 0) continue;
            int id = csz.Count, qh = 0, qt = 0; q[qt++] = i0; lab[i0] = id; int n = 0; var box = new[] { w, h, -1, -1 };
            while (qh < qt)
            {
                int i = q[qh++], x = i % w, y = i / w; n++;
                if (x < box[0]) box[0] = x; if (y < box[1]) box[1] = y; if (x > box[2]) box[2] = x; if (y > box[3]) box[3] = y;
                if (x > 0 && fg[i - 1] && lab[i - 1] == 0) { lab[i - 1] = id; q[qt++] = i - 1; }
                if (x < w - 1 && fg[i + 1] && lab[i + 1] == 0) { lab[i + 1] = id; q[qt++] = i + 1; }
                if (y > 0 && fg[i - w] && lab[i - w] == 0) { lab[i - w] = id; q[qt++] = i - w; }
                if (y < h - 1 && fg[i + w] && lab[i + w] == 0) { lab[i + w] = id; q[qt++] = i + w; }
            }
            csz.Add(n); bb.Add(box);
        }
        int maxN = 0; for (int i = 1; i < csz.Count; i++) maxN = Math.Max(maxN, csz[i]);
        var owner = new int[csz.Count]; var majors = new List<int>();
        for (int i = 1; i < csz.Count; i++) if (csz[i] >= maxN * 0.05) { owner[i] = i; majors.Add(i); }
        for (int i = 1; i < csz.Count; i++)
        {
            if (owner[i] != 0 || csz[i] < 20) continue;
            int cx0 = (bb[i][0] + bb[i][2]) / 2, cy0 = (bb[i][1] + bb[i][3]) / 2;
            foreach (int m in majors) { var b = bb[m]; if (cx0 >= b[0] - 25 && cx0 <= b[2] + 25 && cy0 >= b[1] - 25 && cy0 <= b[3] + 25) { owner[i] = m; var bi = bb[i]; b[0] = Math.Min(b[0], bi[0]); b[1] = Math.Min(b[1], bi[1]); b[2] = Math.Max(b[2], bi[2]); b[3] = Math.Max(b[3], bi[3]); break; } }
        }
        majors.Sort((a, b) => bb[a][0].CompareTo(bb[b][0]));
        var boxes = new List<int[]>(); var boxId = new List<int>();
        foreach (int m in majors) { boxes.Add(bb[m]); boxId.Add(m); }
        int maxH = 0; foreach (var b in boxes) maxH = Math.Max(maxH, b[3] - b[1] + 1);
        double blk = (double)maxH / targetH;
        log.AppendLine(string.Format("input {0}x{1}, figures {2}, tallest {3}px -> block {4:F2}px", w, h, boxes.Count, maxH, blk));

        // 칸마다 최빈 색
        var sprites = new List<Spr>(); var all = new List<int>();
        var buckets = new Dictionary<int, int[]>();
        for (int bi = 0; bi < boxes.Count; bi++)
        {
            var b = boxes[bi]; int me = boxId[bi];
            int gw = (int)Math.Ceiling((b[2] - b[0] + 1) / blk), gh = (int)Math.Ceiling((b[3] - b[1] + 1) / blk);
            double ox = b[0], oyBottom = b[3] + 1; // 발끝 기준
            var sp = new Spr { w = gw, h = gh, c = new int[gw * gh] };
            for (int cy = 0; cy < gh; cy++)
                for (int cx = 0; cx < gw; cx++)
                {
                    int x0 = (int)(ox + cx * blk), x1 = (int)(ox + (cx + 1) * blk);
                    int y1 = (int)(oyBottom - (gh - 1 - cy) * blk), y0 = (int)(oyBottom - (gh - cy) * blk);
                    int tot = 0, nfg = 0, nink = 0, nacc = 0; buckets.Clear();
                    for (int y = Math.Max(0, y0); y < Math.Min(h, y1); y++)
                        for (int x = Math.Max(0, x0); x < Math.Min(w, x1); x++)
                        {
                            tot++; int i = y * w + x; if (!fg[i] || owner[lab[i]] != me) continue; nfg++;
                            int c = px[i];
                            if (IsInk(c)) { nink++; continue; }
                            if (IsAccent(c)) nacc++;
                            int key = ((R(c) >> 4) << 8) | ((G(c) >> 4) << 4) | (B(c) >> 4);
                            int[] a; if (!buckets.TryGetValue(key, out a)) { a = new int[4]; buckets[key] = a; }
                            a[0]++; a[1] += R(c); a[2] += G(c); a[3] += B(c);
                        }
                    if (tot == 0) continue;
                    double f = (double)nfg / tot;
                    bool keep = f >= 0.5 || (f >= 0.22 && nacc >= tot * 0.12);
                    if (!keep) continue;
                    int colored = nfg - nink;
                    if (colored < nfg * 0.4 || buckets.Count == 0) { sp.c[cy * gw + cx] = K; continue; }
                    int[] best = null; foreach (var kv in buckets) if (best == null || kv.Value[0] > best[0]) best = kv.Value;
                    int col2 = Rgb(best[1] / best[0], best[2] / best[0], best[3] / best[0]);
                    sp.c[cy * gw + cx] = col2; all.Add(col2);
                }
            sprites.Add(sp);
        }

        // 공용 팔레트 (k-means++, 사람 눈 가중치)
        int N = all.Count; colors = Math.Min(colors, Math.Max(1, N));
        var rnd = new Random(11); var cen = new double[colors, 3]; var dist = new double[N];
        int f0 = all[rnd.Next(N)]; cen[0, 0] = R(f0); cen[0, 1] = G(f0); cen[0, 2] = B(f0);
        Func<int, int, double> D = (c, j) => { double dr = R(c) - cen[j, 0], dg = G(c) - cen[j, 1], db = B(c) - cen[j, 2]; return dr * dr * .3 + dg * dg * .59 + db * db * .11; };
        for (int k = 1; k < colors; k++)
        {
            double tot = 0;
            for (int i = 0; i < N; i++) { double m = double.MaxValue; for (int j = 0; j < k; j++) m = Math.Min(m, D(all[i], j)); dist[i] = m; tot += m; }
            double r = rnd.NextDouble() * tot; int pick = 0; for (int i = 0; i < N; i++) { r -= dist[i]; if (r <= 0) { pick = i; break; } }
            cen[k, 0] = R(all[pick]); cen[k, 1] = G(all[pick]); cen[k, 2] = B(all[pick]);
        }
        for (int it = 0; it < 25; it++)
        {
            var sum = new double[colors, 3]; var cnt = new int[colors];
            for (int i = 0; i < N; i++) { int bj = 0; double m = double.MaxValue; for (int j = 0; j < colors; j++) { double d = D(all[i], j); if (d < m) { m = d; bj = j; } } sum[bj, 0] += R(all[i]); sum[bj, 1] += G(all[i]); sum[bj, 2] += B(all[i]); cnt[bj]++; }
            for (int j = 0; j < colors; j++) if (cnt[j] > 0) { cen[j, 0] = sum[j, 0] / cnt[j]; cen[j, 1] = sum[j, 1] / cnt[j]; cen[j, 2] = sum[j, 2] / cnt[j]; }
        }
        Func<int, int> Q = c => { int bj = 0; double m = double.MaxValue; for (int j = 0; j < colors; j++) { double d = D(c, j); if (d < m) { m = d; bj = j; } } return Rgb((int)Math.Round(cen[bj, 0]), (int)Math.Round(cen[bj, 1]), (int)Math.Round(cen[bj, 2])); };

        int idx = 0; var outs = new List<Spr>();
        foreach (var sp in sprites)
        {
            int gw = sp.w, gh = sp.h;
            for (int i = 0; i < sp.c.Length; i++) if (sp.c[i] != 0 && sp.c[i] != K) sp.c[i] = Q(sp.c[i]);
            // 외톨이 점 정리 (불투명 칸만, 8이웃 중 6개 이상 같은 색)
            var cl = (int[])sp.c.Clone();
            for (int y = 1; y < gh - 1; y++) for (int x = 1; x < gw - 1; x++)
                {
                    int me = sp.c[y * gw + x]; if (me == 0) continue;
                    var votes = new Dictionary<int, int>();
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { if (dx == 0 && dy == 0) continue; int a = sp.c[(y + dy) * gw + x + dx]; if (a == 0) continue; int v; votes.TryGetValue(a, out v); votes[a] = v + 1; }
                    foreach (var kv in votes) if (kv.Value >= 6 && kv.Key != me) cl[y * gw + x] = kv.Key;
                }
            // 여백 2점 두고 바깥 1점 외곽선
            int W2 = gw + 4, H2 = gh + 4; var o = new int[W2 * H2];
            for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++) o[(y + 2) * W2 + x + 2] = cl[y * gw + x];
            var ol = (int[])o.Clone();
            for (int y = 0; y < H2; y++) for (int x = 0; x < W2; x++)
                {
                    if (o[y * W2 + x] != 0) continue;
                    int[][] nb = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
                    foreach (var n in nb) { int xx = x + n[0], yy = y + n[1]; if (xx < 0 || yy < 0 || xx >= W2 || yy >= H2) continue; int a = o[yy * W2 + xx]; if (a != 0 && a != K) { ol[y * W2 + x] = K; break; } }
                }
            var res = new Spr { w = W2, h = H2, c = ol }; outs.Add(res);
            Save(Path.Combine(outDir, prefix + idx + ".png"), ol, W2, H2, 1, 0);
            log.AppendLine(string.Format("  {0}{1}.png {2}x{3}", prefix, idx, W2, H2));
            idx++;
        }
        // 미리보기 시트 (x6, 어두운 바탕)
        int SW = 8; foreach (var s in outs) SW += s.w + 8; int SH = 0; foreach (var s in outs) SH = Math.Max(SH, s.h); SH += 16;
        var sheet = new int[SW * SH]; int sx = 8;
        foreach (var s in outs) { for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++) sheet[(SH - 8 - s.h + y) * SW + sx + x] = s.c[y * s.w + x]; sx += s.w + 8; }
        Save(Path.Combine(outDir, prefix + "sheet.png"), sheet, SW, SH, 6, unchecked((int)0xFF12101C));
        log.AppendLine(string.Format("palette {0} colors + outline", colors));
        return log.ToString();
    }
}
