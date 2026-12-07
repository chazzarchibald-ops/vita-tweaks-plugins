// Draws the Tweaks Reborn Installer's bubble (sce_sys/icon0.png, 128 x 128) and
// its LiveArea (the 840 x 500 background and the 280 x 158 start gate). The
// bubble is the "Rows" design: your plugins as rows of one list, the middle one
// chosen. The LiveArea is "Gather": loose rows run into one hub, where the gate
// sits, and come out as one tidy list.
//
// It does what the Engram Installer's make_icons.py, make_mockups.py and
// make_livearea.py do between them, in C# so that it runs on a Windows PC with
// nothing installed (design/make_art.ps1 compiles and runs it). The Vita wants
// 8-bit palette PNGs, so each image is fitted to 255 colours and dithered.
// The fonts (Righteous and Poppins, SIL Open Font License) only draw the images.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

public static class TwArt {
	static readonly PrivateFontCollection fonts = new PrivateFontCollection();
	static FontFamily title, body;

	static readonly Color Top = Color.FromArgb(14, 16, 24), Bottom = Color.FromArgb(28, 34, 62);
	static readonly Color Text = Color.FromArgb(236, 236, 240), Dim = Color.FromArgb(168, 174, 190);
	static readonly Color Accent = Color.FromArgb(124, 192, 255);
	// "Reborn": the ring that comes round again, amber into magenta
	static readonly Color Ember = Color.FromArgb(255, 184, 76), Rose = Color.FromArgb(255, 84, 150);
	// edge and core of a ball: violet, teal, magenta, blue
	static readonly Color[][] Hues = {
		new[] { Color.FromArgb(92, 24, 228), Color.FromArgb(200, 130, 255) },
		new[] { Color.FromArgb(0, 124, 160), Color.FromArgb(110, 246, 200) },
		new[] { Color.FromArgb(200, 20, 140), Color.FromArgb(255, 138, 196) },
		new[] { Color.FromArgb(20, 60, 235), Color.FromArgb(70, 190, 255) },
	};

	public static void Fonts(string righteous, string poppins) {
		fonts.AddFontFile(righteous);
		fonts.AddFontFile(poppins);
		foreach (FontFamily f in fonts.Families) {
			if (f.Name.StartsWith("Righteous"))
				title = f;
			else
				body = f;
		}
	}

	// ---- drawing ----

	static Graphics Begin(Bitmap b, float scale) {
		Graphics g = Graphics.FromImage(b);
		g.SmoothingMode = SmoothingMode.AntiAlias;
		g.PixelOffsetMode = PixelOffsetMode.HighQuality;
		g.TextRenderingHint = TextRenderingHint.AntiAlias;
		g.ScaleTransform(scale, scale);
		return g;
	}

	static void Ground(Graphics g, float w, float h, Color top, Color bottom) {
		using (LinearGradientBrush b = new LinearGradientBrush(new PointF(0, -1), new PointF(0, h + 1), top, bottom))
			g.FillRectangle(b, 0, 0, w, h);
	}

	static void Glow(Graphics g, float cx, float cy, float r, Color color, float strength) {
		using (GraphicsPath p = new GraphicsPath()) {
			p.AddEllipse(cx - r, cy - r, r * 2, r * 2);
			using (PathGradientBrush b = new PathGradientBrush(p)) {
				b.CenterColor = Color.FromArgb((int)(255 * strength), color);
				b.SurroundColors = new[] { Color.FromArgb(0, color) };
				g.FillPath(b, p);
			}
		}
	}

	// A ball lit from the upper left, as Engram's are. alpha: 0 to 1.
	static void Orb(Graphics g, float cx, float cy, float r, Color[] hue, float alpha) {
		int a = (int)(255 * alpha);
		using (GraphicsPath p = new GraphicsPath()) {
			p.AddEllipse(cx - r, cy - r, r * 2, r * 2);
			using (PathGradientBrush b = new PathGradientBrush(p)) {
				b.CenterPoint = new PointF(cx - r * 0.3f, cy - r * 0.35f);
				b.CenterColor = Color.FromArgb(a, hue[1]);
				b.SurroundColors = new[] { Color.FromArgb(a, hue[0]) };
				g.FillPath(b, p);
			}
			GraphicsState state = g.Save();
			g.SetClip(p, CombineMode.Intersect);
			Glow(g, cx - r * 0.32f, cy - r * 0.4f, r * 0.55f, Color.White, 0.6f * alpha);
			g.Restore(state);
		}
	}

	static GraphicsPath Pill(float x, float y, float w, float h, float r) {
		GraphicsPath p = new GraphicsPath();
		float d = r * 2;
		p.AddArc(x, y, d, d, 180, 90);
		p.AddArc(x + w - d, y, d, d, 270, 90);
		p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
		p.AddArc(x, y + h - d, d, d, 90, 90);
		p.CloseFigure();
		return p;
	}

	// One row of the list: a glass pill, a ball, and a line of "text". 84 x 19 at scale 1.
	// bar: how long the line of "text" is, or 0 for the usual length.
	static void Row(Graphics g, float x, float y, float scale, Color[] hue, bool chosen, float alpha, float bar = 0) {
		float w = 84 * scale, h = 19 * scale;
		if (bar <= 0)
			bar = chosen ? 48 : 38;
		using (GraphicsPath p = Pill(x, y, w, h, h / 2)) {
			Color fill = chosen ? Color.FromArgb((int)(77 * alpha), 110, 246, 200) : Color.FromArgb((int)(33 * alpha), 255, 255, 255);
			Color edge = chosen ? Color.FromArgb((int)(140 * alpha), 170, 255, 226) : Color.FromArgb((int)(51 * alpha), 255, 255, 255);
			using (SolidBrush b = new SolidBrush(fill))
				g.FillPath(b, p);
			using (Pen pen = new Pen(edge, 0.8f * scale))
				g.DrawPath(pen, p);
		}
		Orb(g, x + 11 * scale, y + 9.5f * scale, 6.2f * scale, hue, alpha);
		using (GraphicsPath line = Pill(x + 23 * scale, y + 7 * scale, bar * scale, 5 * scale, 2.5f * scale))
		using (SolidBrush b = new SolidBrush(Color.FromArgb((int)((chosen ? 245 : 148) * alpha), 236, 236, 240)))
			g.FillPath(b, line);
	}

	// The three rows of the bubble, whose top left is at (x, y): 84 x 67 at scale 1.
	static void Rows(Graphics g, float x, float y, float scale, float alpha) {
		int[] order = { 0, 1, 2 };
		for (int i = 0; i < 3; i++)
			Row(g, x, y + i * 24 * scale, scale, Hues[order[i]], i == 1, alpha);
	}

	// A line that leaves a level and arrives level, in one colour at a and another at b, with a soft edge.
	static void Curve(Graphics g, PointF a, PointF b, float bend, Color from, Color to) {
		using (GraphicsPath p = new GraphicsPath()) {
			p.AddBezier(a, new PointF(a.X + bend, a.Y), new PointF(b.X - bend, b.Y), b);
			foreach (float[] pass in new[] { new[] { 7f, 0.14f }, new[] { 1.8f, 0.85f } })
				using (LinearGradientBrush brush = new LinearGradientBrush(a, b, Color.FromArgb((int)(255 * pass[1]), from),
				                                                           Color.FromArgb((int)(255 * pass[1]), to)))
				using (Pen pen = new Pen(brush, pass[0])) {
					brush.WrapMode = WrapMode.TileFlipXY;
					pen.StartCap = LineCap.Round;
					pen.EndCap = LineCap.Round;
					g.DrawPath(pen, p);
				}
		}
	}

	// The Reborn ring: an arc of `sweep` degrees from `start` (clockwise, from
	// three o'clock), amber at its tail and magenta at its head, where an arrow
	// points on round into the gap. A soft wide pass under it glows.
	static void Ring(Graphics g, float cx, float cy, float r, float width, float start, float sweep) {
		RectangleF box = new RectangleF(cx - r, cy - r, r * 2, r * 2);
		double end = (start + sweep) * Math.PI / 180;
		float ex = cx + r * (float)Math.Cos(end), ey = cy + r * (float)Math.Sin(end);
		foreach (float[] pass in new[] { new[] { 2.6f, 0.22f }, new[] { 1f, 1f } })
			using (LinearGradientBrush brush = new LinearGradientBrush(new PointF(cx - r, cy + r), new PointF(cx + r, cy - r),
			                                                           Color.FromArgb((int)(255 * pass[1]), Ember),
			                                                           Color.FromArgb((int)(255 * pass[1]), Rose)))
			using (Pen pen = new Pen(brush, width * pass[0])) {
				pen.StartCap = LineCap.Round;
				g.DrawArc(pen, box, start, sweep);
			}
		// the arrowhead: along the way round (the tangent), as wide as the ring and then some
		float tx = -(float)Math.Sin(end), ty = (float)Math.Cos(end), nx = (float)Math.Cos(end), ny = (float)Math.Sin(end);
		float back = width * 0.2f, reach = width * 1.5f, half = width * 1.25f;
		PointF[] head = {
			new PointF(ex + tx * reach, ey + ty * reach),
			new PointF(ex - tx * back + nx * half, ey - ty * back + ny * half),
			new PointF(ex - tx * back - nx * half, ey - ty * back - ny * half),
		};
		using (SolidBrush b = new SolidBrush(Rose))
			g.FillPolygon(b, head);
	}

	// s in the Reborn colours, amber to magenta across its width.
	static void WriteWarm(Graphics g, string s, Font f, float x, float y) {
		float w = Math.Max(1, Width(g, s, f));
		using (LinearGradientBrush b = new LinearGradientBrush(new PointF(x - 1, 0), new PointF(x + w + 1, 0), Ember, Rose))
			g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic);
	}

	// "Tweaks Reborn": "Tweaks" in white, "Reborn" warm, each over a shadow. Returns the width.
	static float Name(Graphics g, Font f, float x, float y, bool draw) {
		// (GenericTypographic drops a trailing space when it measures, so the space is measured between two letters)
		float space = Width(g, "T T", f) - Width(g, "TT", f);
		float first = Width(g, "Tweaks", f) + space, all = first + Width(g, "Reborn", f);
		if (!draw)
			return all;
		Write(g, "Tweaks", f, Color.FromArgb(150, 0, 0, 0), x + 1, y + 2);
		Write(g, "Reborn", f, Color.FromArgb(150, 0, 0, 0), x + first + 1, y + 2);
		Write(g, "Tweaks", f, Text, x, y);
		WriteWarm(g, "Reborn", f, x + first, y);
		return all;
	}

	static float Width(Graphics g, string s, Font f) {
		return g.MeasureString(s, f, 4000, StringFormat.GenericTypographic).Width;
	}

	static void Write(Graphics g, string s, Font f, Color c, float x, float y) {
		using (SolidBrush b = new SolidBrush(c))
			g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic);
	}

	// Letters with space between them, as "INSTALLER" is set. Returns the width.
	static float Spaced(Graphics g, string s, Font f, Color c, float x, float y, float gap, bool draw) {
		float at = x;
		foreach (char ch in s) {
			string one = ch.ToString();
			if (draw)
				Write(g, one, f, c, at, y);
			at += Width(g, one, f) + gap;
		}
		return at - gap - x;
	}

	static Bitmap Shrink(Bitmap big, int w, int h) {
		Bitmap small = new Bitmap(w, h, PixelFormat.Format24bppRgb);
		using (Graphics g = Graphics.FromImage(small)) {
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			using (ImageAttributes wrap = new ImageAttributes()) {
				wrap.SetWrapMode(WrapMode.TileFlipXY); // no dark fringe at the edges
				g.DrawImage(big, new Rectangle(0, 0, w, h), 0, 0, big.Width, big.Height, GraphicsUnit.Pixel, wrap);
			}
		}
		return small;
	}

	// ---- the three images ----

	// The home screen cuts the icon to a circle, so what matters stays within about 56 of the middle.
	public static Bitmap Icon() {
		using (Bitmap big = new Bitmap(512, 512, PixelFormat.Format32bppArgb))
		using (Graphics g = Begin(big, 4)) {
			Ground(g, 128, 128, Color.FromArgb(12, 14, 24), Color.FromArgb(30, 38, 74));
			Glow(g, 64, 64, 64, Color.FromArgb(10, 200, 180), 0.26f);
			Glow(g, 64, 64, 56, Rose, 0.10f);
			Ring(g, 64, 64, 47, 6.5f, -40, 290);
			Rows(g, 64 - 84 * 0.74f / 2, 64 - 67 * 0.74f / 2, 0.74f, 1);
			return Shrink(big, 128, 128);
		}
	}

	// The Vita puts its three buttons (x 273-571, y 0-65), the gate (x 275-568,
	// y 133-305) and the page curl (x 760-840, y 0-80) over the background, which
	// also shows bare for a moment as the page opens, so it is whole without them.
	public static Bitmap Background() {
		const int W = 840, H = 500;
		using (Bitmap big = new Bitmap(W * 2, H * 2, PixelFormat.Format32bppArgb))
		using (Graphics g = Begin(big, 2)) {
			Ground(g, W, H, Color.FromArgb(11, 13, 24), Color.FromArgb(24, 30, 58));
			Glow(g, 421, 219, 330, Color.FromArgb(10, 200, 180), 0.16f);
			Glow(g, 90, 120, 260, Color.FromArgb(120, 60, 240), 0.12f);
			Glow(g, 770, 330, 260, Color.FromArgb(220, 40, 150), 0.08f);
			// the hub is the middle of the gate; a row here is 150 x 34
			PointF hub = new PointF(421, 219);
			Color teal = Hues[1][1];
			const float one = 150f / 84;
			int[] hues = { 0, 2, 3, 1 };
			float[] bars = { 39, 47, 35, 44 };
			// loose rows on the left, each at its own angle, each with a line to the hub
			float[][] loose = { new[] { 30f, 80, -13 }, new[] { 84f, 148, 9 }, new[] { 22f, 214, -5 }, new[] { 78f, 282, 14 } };
			for (int i = 0; i < loose.Length; i++) {
				float cx = loose[i][0] + 75, cy = loose[i][1] + 17;
				double turn = loose[i][2] * Math.PI / 180;
				Curve(g, new PointF(cx + 75 * (float)Math.Cos(turn), cy + 75 * (float)Math.Sin(turn)), hub, 90, Hues[hues[i]][1], teal);
				GraphicsState state = g.Save();
				g.TranslateTransform(cx, cy);
				g.RotateTransform(loose[i][2]);
				Row(g, -75, -17, one, Hues[hues[i]], false, 0.95f, bars[i]);
				g.Restore(state);
			}
			// the same rows on the right, as one list in one panel
			using (GraphicsPath panel = Pill(596, 96, 220, 246, 18)) {
				using (SolidBrush b = new SolidBrush(Color.FromArgb(13, 255, 255, 255)))
					g.FillPath(b, panel);
				using (Pen pen = new Pen(Color.FromArgb(41, 255, 255, 255), 1.2f))
					g.DrawPath(pen, panel);
			}
			using (Font label = new Font(body, 13, FontStyle.Regular, GraphicsUnit.Pixel))
				Write(g, "Tweaks Reborn", label, Color.FromArgb(230, 236, 236, 240), 616, 112);
			using (SolidBrush b = new SolidBrush(Color.FromArgb(36, 255, 255, 255)))
				g.FillRectangle(b, 612, 138, 188, 1);
			for (int i = 0; i < 4; i++) {
				float y = 150 + i * 46;
				Curve(g, hub, new PointF(616, y + 20), 90, teal, Hues[hues[i]][1]);
				Row(g, 616, y, one * 1.2f, Hues[hues[i]], i == 0, 1, bars[i]);
			}
			Glow(g, hub.X, hub.Y, 110, teal, 0.4f);
			Glow(g, hub.X, hub.Y, 70, Rose, 0.18f);
			Ring(g, hub.X, hub.Y, 40, 6, -40, 290);
			Orb(g, hub.X, hub.Y, 24, Hues[1], 1);
			// the name stands on a darker foot
			using (LinearGradientBrush foot = new LinearGradientBrush(new PointF(0, 318), new PointF(0, H + 1),
			                                                          Color.FromArgb(0, 12, 14, 24), Color.FromArgb(236, 12, 14, 24)))
				g.FillRectangle(foot, 0, 320, W, H - 320);
			using (Font name = new Font(title, 46, FontStyle.Regular, GraphicsUnit.Pixel))
			using (Font small = new Font(body, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel))
			using (Font line = new Font(body, 15, FontStyle.Regular, GraphicsUnit.Pixel)) {
				float after = 36 + Name(g, name, 36, 386, true) + 14;
				Spaced(g, "INSTALLER", small, Accent, after, 415, 4.2f, true);
				Write(g, "Formerly Tweaks/Plugins", small, Dim, 38, 446);
				string a = "Your plugins' settings", b = "in one place";
				Write(g, a, line, Text, W - 34 - Width(g, a, line), 392);
				Write(g, b, line, Text, W - 34 - Width(g, b, line), 416);
			}
			return Shrink(big, W, H);
		}
	}

	// The gate. The Vita puts its Start button over x 73-207, y 118-152.
	public static Bitmap Gate() {
		const int W = 280, H = 158;
		using (Bitmap big = new Bitmap(W * 3, H * 3, PixelFormat.Format32bppArgb))
		using (Graphics g = Begin(big, 3)) {
			Ground(g, W, H, Color.FromArgb(12, 14, 24), Color.FromArgb(30, 38, 74));
			Glow(g, 140, 60, 150, Color.FromArgb(10, 200, 180), 0.26f);
			Glow(g, 140, 24, 40, Rose, 0.16f);
			Ring(g, 140, 24, 13, 2.6f, -40, 290);
			Orb(g, 140, 24, 6.5f, Hues[1], 1);
			using (Font name = new Font(title, 30, FontStyle.Regular, GraphicsUnit.Pixel))
			using (Font small = new Font(body, 10.5f, FontStyle.Regular, GraphicsUnit.Pixel)) {
				float w = Name(g, name, 0, 0, false);
				Name(g, name, 140 - w / 2, 46, true);
				float sw = Spaced(g, "INSTALLER", small, Accent, 0, 0, 3.6f, false);
				Spaced(g, "INSTALLER", small, Accent, 140 - sw / 2, 88, 3.6f, true);
			}
			return Shrink(big, W, H);
		}
	}

	// ---- 255 colours, dithered ----

	class Box {
		public List<int> bins = new List<int>();
		public int lo0, hi0, lo1, hi1, lo2, hi2;
		public long count;
	}

	static void Measure(Box b, int[] hist) {
		b.lo0 = b.lo1 = b.lo2 = 255;
		b.hi0 = b.hi1 = b.hi2 = 0;
		b.count = 0;
		foreach (int bin in b.bins) {
			int r = bin >> 10, gr = (bin >> 5) & 31, bl = bin & 31;
			b.lo0 = Math.Min(b.lo0, r); b.hi0 = Math.Max(b.hi0, r);
			b.lo1 = Math.Min(b.lo1, gr); b.hi1 = Math.Max(b.hi1, gr);
			b.lo2 = Math.Min(b.lo2, bl); b.hi2 = Math.Max(b.hi2, bl);
			b.count += hist[bin];
		}
	}

	// Saves an image as an 8-bit palette PNG: a median cut of its colours (counted
	// 5 bits a channel), then Floyd-Steinberg dithering so shading doesn't band.
	public static void Save(Bitmap src, string path) {
		int w = src.Width, h = src.Height;
		byte[] px = new byte[w * h * 3];
		BitmapData bits = src.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
		for (int y = 0; y < h; y++)
			Marshal.Copy(new IntPtr(bits.Scan0.ToInt64() + (long)y * bits.Stride), px, y * w * 3, w * 3);
		src.UnlockBits(bits); // (rows are blue, green, red)

		int[] hist = new int[32768];
		long[] sumR = new long[32768], sumG = new long[32768], sumB = new long[32768];
		for (int i = 0; i < w * h; i++) {
			int b = px[i * 3], g = px[i * 3 + 1], r = px[i * 3 + 2], bin = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
			hist[bin]++;
			sumR[bin] += r; sumG[bin] += g; sumB[bin] += b;
		}
		Box first = new Box();
		for (int bin = 0; bin < 32768; bin++)
			if (hist[bin] > 0)
				first.bins.Add(bin);
		Measure(first, hist);
		List<Box> boxes = new List<Box> { first };
		while (boxes.Count < 255) {
			Box pick = null;
			long best = -1;
			foreach (Box b in boxes) { // the box with the most pixels that can still be cut
				int span = Math.Max(b.hi0 - b.lo0, Math.Max(b.hi1 - b.lo1, b.hi2 - b.lo2));
				long score = b.bins.Count > 1 ? b.count * (span + 1) : -1;
				if (score > best) { best = score; pick = b; }
			}
			if (pick == null || best < 0)
				break;
			int s0 = pick.hi0 - pick.lo0, s1 = pick.hi1 - pick.lo1, s2 = pick.hi2 - pick.lo2;
			int shift = s0 >= s1 && s0 >= s2 ? 10 : s1 >= s2 ? 5 : 0;
			pick.bins.Sort(delegate(int a, int b) { return ((a >> shift) & 31).CompareTo((b >> shift) & 31); });
			long half = pick.count / 2, run = 0;
			int cut = 1;
			for (int i = 0; i < pick.bins.Count - 1; i++) {
				run += hist[pick.bins[i]];
				cut = i + 1;
				if (run >= half)
					break;
			}
			Box other = new Box();
			other.bins = pick.bins.GetRange(cut, pick.bins.Count - cut);
			pick.bins = pick.bins.GetRange(0, cut);
			Measure(pick, hist);
			Measure(other, hist);
			boxes.Add(other);
		}
		int n = boxes.Count;
		int[] pr = new int[n], pg = new int[n], pb = new int[n];
		for (int i = 0; i < n; i++) {
			long r = 0, g = 0, b = 0, c = 0;
			foreach (int bin in boxes[i].bins) { r += sumR[bin]; g += sumG[bin]; b += sumB[bin]; c += hist[bin]; }
			pr[i] = (int)(r / c); pg[i] = (int)(g / c); pb[i] = (int)(b / c);
		}

		// dither, a row at a time, the error carried in fixed point
		byte[] index = new byte[w * h];
		int[] cache = new int[32768];
		for (int i = 0; i < 32768; i++)
			cache[i] = -1;
		float[] err = new float[(w + 2) * 3], next = new float[(w + 2) * 3];
		for (int y = 0; y < h; y++) {
			Array.Clear(next, 0, next.Length);
			for (int x = 0; x < w; x++) {
				int i = (y * w + x) * 3, e = (x + 1) * 3;
				float fr = px[i + 2] + err[e], fg = px[i + 1] + err[e + 1], fb = px[i] + err[e + 2];
				int r = Math.Max(0, Math.Min(255, (int)Math.Round(fr))), g = Math.Max(0, Math.Min(255, (int)Math.Round(fg)));
				int b = Math.Max(0, Math.Min(255, (int)Math.Round(fb)));
				int bin = ((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3);
				int pick = cache[bin];
				if (pick < 0) {
					int bestD = int.MaxValue;
					for (int k = 0; k < n; k++) {
						int dr = r - pr[k], dg = g - pg[k], db = b - pb[k], d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
						if (d < bestD) { bestD = d; pick = k; }
					}
					cache[bin] = pick;
				}
				index[y * w + x] = (byte)pick;
				float er = fr - pr[pick], eg = fg - pg[pick], eb = fb - pb[pick];
				err[e + 3] += er * 7 / 16; err[e + 4] += eg * 7 / 16; err[e + 5] += eb * 7 / 16;
				next[e - 3] += er * 3 / 16; next[e - 2] += eg * 3 / 16; next[e - 1] += eb * 3 / 16;
				next[e] += er * 5 / 16; next[e + 1] += eg * 5 / 16; next[e + 2] += eb * 5 / 16;
				next[e + 3] += er / 16; next[e + 4] += eg / 16; next[e + 5] += eb / 16;
			}
			float[] swap = err; err = next; next = swap;
		}

		using (Bitmap dst = new Bitmap(w, h, PixelFormat.Format8bppIndexed)) {
			ColorPalette pal = dst.Palette;
			for (int i = 0; i < 256; i++)
				pal.Entries[i] = i < n ? Color.FromArgb(pr[i], pg[i], pb[i]) : Color.Black;
			dst.Palette = pal;
			BitmapData to = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format8bppIndexed);
			for (int y = 0; y < h; y++)
				Marshal.Copy(index, y * w, new IntPtr(to.Scan0.ToInt64() + (long)y * to.Stride), w);
			dst.UnlockBits(to);
			dst.Save(path, ImageFormat.Png);
		}
	}
}
