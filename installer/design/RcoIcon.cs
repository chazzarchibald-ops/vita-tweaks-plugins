// Adds Tweaks/Plugins' own icon to a copy of Settings' system_settings_plugin.rco.
//
// That RCO holds the top menu's icons (tex_system, tex_network, ...) as GIM
// textures. Each is an 80 x 80, 8-bit indexed picture with a 256-colour RGBA
// palette, zlib-compressed, under a <texture> element of <texturetable>; the
// element's id is the first 4 bytes of SHA-1 of its name, read big-endian.
// This appends one more texture, tex_tweaks, and leaves the rest as it was.
//
// Run by make_rco_icon.ps1. Read ReadMe() for the layout this relies on.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

public static class RcoIcon {
	const int TREE = 0x08, IDSTR = 0x10, IDINT = 0x18, STR = 0x20, CHAR = 0x28, STYLE = 0x30, INTARR = 0x38,
	          FLOATARR = 0x40, FILES = 0x48;
	const int ELEMENT_HEAD = 28, ATTR = 16;

	static uint U32(byte[] b, int o) { return BitConverter.ToUInt32(b, o); }
	static void Put(byte[] b, int o, uint v) { BitConverter.GetBytes(v).CopyTo(b, o); }
	static int Align(int v) { return (v + 15) & ~15; }

	public static uint Hash(string name) {
		byte[] h = SHA1.Create().ComputeHash(System.Text.Encoding.ASCII.GetBytes(name));
		return (uint)(h[0] << 24 | h[1] << 16 | h[2] << 8 | h[3]);
	}

	// The Rows glyph, Sony style: a light shape with soft shading, no disc,
	// about 44 px tall in the middle of the 80 px slot, as tex_system's cube is.
	public static Bitmap Draw() {
		var bmp = new Bitmap(80, 80, PixelFormat.Format32bppArgb);
		using (var g = Graphics.FromImage(bmp)) {
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.Clear(Color.Transparent);
			var shape = new GraphicsPath();
			float[] rowY = { 23f, 36f, 49f }, barW = { 30f, 30f, 21f };
			for (int i = 0; i < 3; i++) {
				shape.AddEllipse(17f, rowY[i], 9f, 9f);
				float x = 30f, y = rowY[i] + 1.2f, h = 6.6f, w = barW[i];
				var bar = new GraphicsPath();
				bar.AddArc(x, y, h, h, 90, 180);
				bar.AddArc(x + w - h, y, h, h, 270, 180);
				bar.CloseFigure();
				shape.AddPath(bar, false);
			}
			// A soft shadow under it, as Sony's icons have.
			using (var m = new Matrix()) {
				var shadow = (GraphicsPath)shape.Clone();
				m.Translate(0.8f, 1.6f);
				shadow.Transform(m);
				using (var b = new SolidBrush(Color.FromArgb(90, 0, 40, 0))) g.FillPath(b, shadow);
			}
			using (var b = new LinearGradientBrush(new RectangleF(0, 20, 80, 40), Color.FromArgb(255, 250, 252, 249),
			                                       Color.FromArgb(255, 205, 222, 201), 90f))
				g.FillPath(b, shape);
		}
		return bmp;
	}

	// The six designs from the icon mockups, as regions in a 30 x 30 box (the
	// mockups' units). Draw(name) scales one up to Sony's size and style.
	public static readonly string[] Designs = { "rows", "gather", "sliders", "plug", "switch", "tiles",
	                                            "engram", "wifi", "storage", "bluetooth", "yamt" };

	static GraphicsPath Pill(float x, float y, float w, float h) {
		var p = new GraphicsPath();
		float r = Math.Min(w, h);
		if (w >= h) { p.AddArc(x, y, r, r, 90, 180); p.AddArc(x + w - r, y, r, r, 270, 180); }
		else { p.AddArc(x, y, r, r, 180, 180); p.AddArc(x, y + h - r, r, r, 0, 180); }
		p.CloseFigure();
		return p;
	}
	static GraphicsPath Round(float x, float y, float w, float h, float rad) {
		var p = new GraphicsPath(); float d = rad * 2;
		p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
		p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
		p.CloseFigure();
		return p;
	}
	static GraphicsPath Dot(float cx, float cy, float r) {
		var p = new GraphicsPath(); p.AddEllipse(cx - r, cy - r, r * 2, r * 2); return p;
	}

	// Each design is one or more paths, filled in turn with edges smoothed. Within a
	// path, overlapping parts fill as one (winding); the Switch's first path has its
	// knob's hole in it (alternate), and the knob is its second.
	public static GraphicsPath[] Glyph(string name) {
		var shape = new GraphicsPath(FillMode.Winding);
		var more = new System.Collections.Generic.List<GraphicsPath>();
		Action<GraphicsPath> add = p => shape.AddPath(p, false);
		switch (name) {
		case "rows":
			foreach (var r in new[] { new[] { 9.6f, 10f }, new[] { 15f, 10f }, new[] { 20.4f, 7f } }) {
				add(Dot(9, r[0], 2.1f)); add(Pill(12.4f, r[0] - 1.5f, r[1], 3));
			}
			break;
		case "gather": {
			var lines = new GraphicsPath();
			lines.AddBezier(9f, 9.2f, 14f, 9.2f, 14.5f, 15f, 19.6f, 15f);
			lines.StartFigure(); lines.AddLine(9f, 15f, 19.6f, 15f);
			lines.StartFigure(); lines.AddBezier(9f, 20.8f, 14f, 20.8f, 14.5f, 15f, 19.6f, 15f);
			using (var pen = new Pen(Color.Black, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) lines.Widen(pen);
			add(lines);
			add(Dot(8.2f, 9.2f, 2.2f)); add(Dot(8.2f, 15f, 2.2f)); add(Dot(8.2f, 20.8f, 2.2f)); add(Dot(20.6f, 15f, 3.9f));
			break;
		}
		case "sliders":
			foreach (var s in new[] { new[] { 8.6f, 11.5f }, new[] { 14.05f, 18.5f }, new[] { 19.5f, 13.3f } }) {
				add(Pill(s[0], 7.5f, 1.9f, 15f)); add(Dot(s[0] + 0.95f, s[1], 2.7f));
			}
			break;
		case "plug": {
			add(Pill(11.6f, 6.6f, 2f, 5f)); add(Pill(16.4f, 6.6f, 2f, 5f));
			var body = new GraphicsPath();
			body.AddLine(9.6f, 11.2f, 20.4f, 11.2f); body.AddLine(20.4f, 11.2f, 20.4f, 14.6f);
			body.AddArc(9.6f, 9.2f, 10.8f, 10.8f, 0, 180); body.AddLine(9.6f, 14.6f, 9.6f, 11.2f); body.CloseFigure();
			add(body); add(Pill(13.9f, 19.5f, 2.2f, 4.4f));
			break;
		}
		case "switch":
			shape.FillMode = FillMode.Alternate;
			add(Pill(6.2f, 10.4f, 17.6f, 9.2f));
			add(Dot(19.2f, 15f, 3.5f));
			more.Add(Dot(19.2f, 15f, 2.5f));
			break;
		case "tiles":
			add(Round(8f, 8f, 6.2f, 6.2f, 1.6f)); add(Round(15.8f, 8f, 6.2f, 6.2f, 1.6f));
			add(Round(8f, 15.8f, 6.2f, 6.2f, 1.6f)); add(Dot(18.9f, 18.9f, 3.1f));
			break;
		// The other plugins' icons. Details inside a shape that stay white are in Keep().
		case "engram": // Engram's bubble: a big orb in a ring of six small ones
			add(Dot(15f, 15f, 3.7f));
			for (int k = 0; k < 6; k++) {
				double a = (-90 + k * 60) * Math.PI / 180;
				add(Dot(15f + 8f * (float)Math.Cos(a), 15f + 8f * (float)Math.Sin(a), 2f));
			}
			break;
		case "wifi": { // Wi-Fi Turbo: a dot under three waves
			add(Dot(15f, 21.2f, 1.9f));
			var waves = new GraphicsPath();
			foreach (float r in new[] { 5f, 8.6f, 12.2f }) {
				waves.StartFigure();
				waves.AddArc(15f - r, 21.6f - r, 2 * r, 2 * r, 227, 86);
			}
			using (var pen = new Pen(Color.Black, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) waves.Widen(pen);
			add(waves);
			break;
		}
		case "storage": { // Storage Turbo: an SD card (corner cut off), a bolt in it
			var card = new GraphicsPath();
			card.AddLines(new[] { new PointF(13.2f, 7f), new PointF(20.6f, 7f), new PointF(20.6f, 23f), new PointF(9.4f, 23f),
			                      new PointF(9.4f, 10.8f) });
			card.CloseFigure();
			add(card);
			break;
		}
		case "bluetooth": { // Bluetooth Turbo: the rune
			var rune = new GraphicsPath();
			rune.AddLines(new[] { new PointF(10.6f, 10.9f), new PointF(19.2f, 19.1f), new PointF(15f, 23.2f), new PointF(15f, 6.8f),
			                      new PointF(19.2f, 10.9f), new PointF(10.6f, 19.1f) });
			using (var pen = new Pen(Color.Black, 2.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
				rune.Widen(pen);
			add(rune);
			break;
		}
		case "yamt": // YAMT: a memory card, an arrow going into it
			add(Round(9f, 8.6f, 12f, 14.6f, 2.2f));
			break;
		default: throw new Exception("no design " + name);
		}
		more.Insert(0, shape);
		return more.ToArray();
	}

	// A design in Sony's top-menu style: light, softly shaded, with a shadow, about
	// 44 px across in the middle of the 80 px slot (the 30-unit box at 2.45x).
	public static Bitmap Draw(string name) {
		var bmp = new Bitmap(80, 80, PixelFormat.Format32bppArgb);
		using (var g = Graphics.FromImage(bmp)) {
			g.SmoothingMode = SmoothingMode.AntiAlias;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.Clear(Color.Transparent);
			const float s = 2.45f;
			using (var m = new Matrix(s, 0, 0, s, 40 - 15 * s, 40 - 15 * s)) {
				GraphicsPath[] parts = Glyph(name);
				foreach (var p in parts) p.Transform(m);
				using (var t = new Matrix())
				using (var b = new SolidBrush(Color.FromArgb(90, 0, 40, 0))) {
					t.Translate(0.8f, 1.6f);
					foreach (var p in parts) { var sh = (GraphicsPath)p.Clone(); sh.Transform(t); g.FillPath(b, sh); }
				}
				using (var b = new LinearGradientBrush(new RectangleF(0, 18, 80, 44), Color.FromArgb(255, 250, 252, 249),
				                                       Color.FromArgb(255, 205, 222, 201), 90f))
					foreach (var p in parts) g.FillPath(b, p);
			}
		}
		return bmp;
	}

	// Details inside a design's shape that stay white on the badge (30-unit box).
	static GraphicsPath[] Keep(string name) {
		var p = new GraphicsPath();
		switch (name) {
		case "storage": // a lightning bolt
			p.AddPolygon(new[] { new PointF(16.4f, 9.4f), new PointF(12.1f, 16f), new PointF(14.6f, 16f), new PointF(13.5f, 21f),
			                     new PointF(17.9f, 14.1f), new PointF(15.3f, 14.1f), new PointF(16.9f, 9.4f) });
			break;
		case "yamt": // an arrow down into the card
			p.AddPolygon(new[] { new PointF(13.9f, 10.6f), new PointF(16.1f, 10.6f), new PointF(16.1f, 14.8f), new PointF(18.5f, 14.8f),
			                     new PointF(15f, 19.4f), new PointF(11.5f, 14.8f), new PointF(13.9f, 14.8f) });
			break;
		default:
			return new GraphicsPath[0];
		}
		return new[] { p };
	}

	// A design as a badge, like HENkaku's tex_spanner: a white disc at about 85%
	// opacity with the shape cut right through it, and a soft shadow under it. The
	// spanner is a 30 px disc in a 60 px picture; ours are 80 px, so the disc is 40
	// (the mockups' 30-unit box at 4/3). Drawn at 4x and scaled down, so the edges
	// of the disc and of the cut-out are smooth.
	public static Bitmap DrawBadge(string name) {
		const int K = 4, S = 80 * K;
		var big = new Bitmap(S, S, PixelFormat.Format32bppArgb);
		using (var g = Graphics.FromImage(big)) {
			g.Clear(Color.Transparent);
			float unit = 40f / 30f * K, off = 20f * K;
			using (var m = new Matrix(unit, 0, 0, unit, off, off)) {
				GraphicsPath[] parts = Glyph(name);
				var cut = new Region(new Rectangle(0, 0, 0, 0));
				if (name == "switch") {
					// The mockup's switch: the pill cut out, its knob left white.
					cut.Union(Pill(6.2f, 10.4f, 17.6f, 9.2f));
					cut.Exclude(Dot(19.2f, 15f, 3.2f));
				} else {
					foreach (var p in parts) cut.Union(p);
					foreach (var p in Keep(name)) cut.Exclude(p);
				}
				cut.Transform(m);
				var disc = new GraphicsPath();
				disc.AddEllipse(off, off, 30 * unit, 30 * unit);
				// Shadow: the disc, a little lower, dark and faint.
				using (var b = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) {
					for (int i = 0; i < 3; i++) {
						var sh = (GraphicsPath)disc.Clone();
						using (var t = new Matrix()) { t.Translate(0, (1.2f + i * 0.6f) * K); sh.Transform(t); }
						g.FillPath(b, sh);
					}
				}
				var face = new Region(disc);
				face.Exclude(cut);
				// The shadow doesn't show through the cut-out: clear it there first.
				using (var clear = new Region(disc)) {
					clear.Intersect(cut);
					g.CompositingMode = CompositingMode.SourceCopy;
					using (var b = new SolidBrush(Color.Transparent)) g.FillRegion(b, clear);
					g.CompositingMode = CompositingMode.SourceOver;
				}
				using (var b = new LinearGradientBrush(new RectangleF(off, off, 30 * unit, 30 * unit), Color.FromArgb(226, 255, 255, 255),
				                                       Color.FromArgb(204, 250, 252, 250), 90f))
					g.FillRegion(b, face);
			}
		}
		var bmp = new Bitmap(80, 80, PixelFormat.Format32bppArgb);
		using (var g = Graphics.FromImage(bmp)) {
			g.Clear(Color.Transparent);
			g.CompositingMode = CompositingMode.SourceCopy;
			g.InterpolationMode = InterpolationMode.HighQualityBicubic;
			g.PixelOffsetMode = PixelOffsetMode.HighQuality;
			g.DrawImage(big, new Rectangle(0, 0, 80, 80), 0, 0, S, S, GraphicsUnit.Pixel);
		}
		big.Dispose();
		return bmp;
	}

	// Writes the C header the plugin builds its RCO copy from: for each design,
	// tex_tw_<name>'s id and its GIM, compressed as the RCO keeps it.
	public static string Header(string modelRcoPath, string headerPath, string previewDir) {
		byte[] model = Texture(File.ReadAllBytes(modelRcoPath), "tex_system");
		var h = new System.Text.StringBuilder();
		h.Append("// Generated by installer/design/make_rco_icon.ps1 from RcoIcon.cs: do not edit.\n");
		h.Append("// Tweaks/Plugins' own icons, as textures for Settings' system_settings_plugin.rco:\n");
		h.Append("// 80 x 80 INDEX8 GIMs (7632 bytes each), zlib-compressed. The id is the first 4\n");
		h.Append("// bytes of SHA-1 of the name, big-endian, as Settings' RCOs name textures.\n");
		h.Append("#pragma once\n\n#define RCO_ICON_GIM_SIZE 7632\n");
		h.AppendFormat("#define RCO_ICONS {0}\n\n", Designs.Length);
		var all = new System.Collections.Generic.List<string>();
		Directory.CreateDirectory(previewDir);
		using (var sheet = new Bitmap(80 * 3 * Designs.Length, 80 * 3))
		using (var sg = Graphics.FromImage(sheet)) {
			sg.Clear(Color.FromArgb(255, 34, 121, 12));
			sg.InterpolationMode = InterpolationMode.NearestNeighbor;
			for (int i = 0; i < Designs.Length; i++) {
				string tex = "tex_tw_" + Designs[i];
				byte[] gim;
				using (var art = DrawBadge(Designs[i])) gim = Gim(model, art);
				byte[] z = Zlib(gim);
				h.AppendFormat("static const unsigned char rco_icon_{0}[{1}] = {{", Designs[i], z.Length);
				for (int k = 0; k < z.Length; k++) h.Append(k % 24 == 0 ? "\n\t" : " ").AppendFormat("0x{0:X2},", z[k]);
				h.Append("\n};\n");
				all.Add(string.Format("\t{{\"{0}\", 0x{1:X8}, rco_icon_{2}, sizeof(rco_icon_{2})}},", tex, Hash(tex), Designs[i]));
				using (var back = new Bitmap(80, 80)) {
					for (int y = 0; y < 80; y++)
						for (int x = 0; x < 80; x++) {
							int o = 0x19D0 + gim[0x80 + y * 80 + x] * 4;
							back.SetPixel(x, y, Color.FromArgb(gim[o + 3], gim[o], gim[o + 1], gim[o + 2]));
						}
					sg.DrawImage(back, i * 240, 0, 240, 240);
				}
			}
			sheet.Save(Path.Combine(previewDir, "tw_icons_x3.png"), ImageFormat.Png);
		}
		h.Append("\nstatic const struct {\n\tconst char *name;\n\tunsigned int id;\n\tconst unsigned char *data;\n\tunsigned int size;\n} RCO_ICON[RCO_ICONS] = {\n");
		h.Append(string.Join("\n", all)).Append("\n};\n");
		File.WriteAllText(headerPath, h.ToString().Replace("\r\n", "\n"));
		return string.Format("{0}: {1} icons\n", headerPath, Designs.Length);
	}

	// Up to 256 colours: each pixel rounded (RGB to 32 levels, alpha to 16), then
	// the most used kept and the rest mapped to the nearest kept.
	static void Index(Bitmap bmp, byte[] idx, byte[] pal) {
		var count = new Dictionary<uint, int>();
		var px = new uint[80 * 80];
		for (int y = 0; y < 80; y++)
			for (int x = 0; x < 80; x++) {
				Color c = bmp.GetPixel(x, y);
				uint a = (uint)(c.A * 15 + 127) / 255 * 17;
				uint r = a == 0 ? 0 : (uint)(c.R >> 3 << 3), gg = a == 0 ? 0 : (uint)(c.G >> 3 << 3), b = a == 0 ? 0 : (uint)(c.B >> 3 << 3);
				uint k = r | gg << 8 | b << 16 | a << 24;
				px[y * 80 + x] = k;
				int n;
				count.TryGetValue(k, out n);
				count[k] = n + 1;
			}
		var keys = new List<uint>(count.Keys);
		keys.Sort((p, q) => count[q].CompareTo(count[p]));
		if (keys.Count > 256) keys.RemoveRange(256, keys.Count - 256);
		var at = new Dictionary<uint, int>();
		for (int i = 0; i < keys.Count; i++) {
			at[keys[i]] = i;
			BitConverter.GetBytes(keys[i]).CopyTo(pal, i * 4); // R G B A
		}
		for (int i = 0; i < px.Length; i++) {
			int j;
			if (!at.TryGetValue(px[i], out j)) {
				long best = long.MaxValue;
				for (int k = 0; k < keys.Count; k++) {
					long d = 0;
					for (int s = 0; s < 32; s += 8) {
						long e = (long)((px[i] >> s) & 255) - (long)((keys[k] >> s) & 255);
						d += e * e;
					}
					if (d < best) { best = d; j = k; }
				}
				at[px[i]] = j;
			}
			idx[i] = (byte)j;
		}
	}

	// A GIM in tex_system's exact layout, with our pixels and palette.
	public static byte[] Gim(byte[] model, Bitmap bmp) {
		byte[] gim = (byte[])model.Clone();
		const int PIXELS = 0x80, PALETTE = 0x19D0;
		if (gim.Length != 7632 || gim[0x44] != 5 || gim[0x48] != 80 || gim[0x4A] != 80)
			throw new Exception("tex_system isn't an 80 x 80 INDEX8 GIM of 7632 bytes on this firmware");
		var idx = new byte[6400];
		var pal = new byte[1024];
		Index(bmp, idx, pal);
		idx.CopyTo(gim, PIXELS);
		pal.CopyTo(gim, PALETTE);
		return gim;
	}

	public static byte[] Zlib(byte[] data) {
		var ms = new MemoryStream();
		ms.WriteByte(0x78); ms.WriteByte(0xDA);
		using (var d = new DeflateStream(ms, CompressionLevel.Optimal, true)) d.Write(data, 0, data.Length);
		uint a = 1, b = 0;
		foreach (byte x in data) { a = (a + x) % 65521; b = (b + a) % 65521; }
		uint adler = b << 16 | a;
		ms.WriteByte((byte)(adler >> 24)); ms.WriteByte((byte)(adler >> 16)); ms.WriteByte((byte)(adler >> 8)); ms.WriteByte((byte)adler);
		return ms.ToArray();
	}

	public static byte[] Unzlib(byte[] rco, int at, int len) {
		using (var d = new DeflateStream(new MemoryStream(rco, at + 2, len - 2), CompressionMode.Decompress)) {
			var o = new MemoryStream();
			d.CopyTo(o);
			return o.ToArray();
		}
	}

	// The tree offset of the texture element with this id, or -1.
	public static int Find(byte[] rco, uint id) {
		int o = (int)U32(rco, IDINT), n = (int)U32(rco, IDINT + 4);
		for (int i = 0; i + 8 <= n; i += 8)
			if (U32(rco, o + i + 4) == id) return (int)U32(rco, o + i);
		return -1;
	}

	// An element's attribute (by string-table offset of its name): its two values.
	public static uint[] Attr(byte[] rco, int element, int nameOffset) {
		int e = (int)U32(rco, TREE) + element, count = (int)U32(rco, e + 4);
		for (int i = 0; i < count; i++) {
			int a = e + ELEMENT_HEAD + i * ATTR;
			if (U32(rco, a) == nameOffset) return new uint[] { U32(rco, a + 8), U32(rco, a + 12) };
		}
		return null;
	}

	public static byte[] Texture(byte[] rco, string name) {
		int el = Find(rco, Hash(name));
		if (el < 0) return null;
		uint[] src = Attr(rco, el, 0x3C);
		return Unzlib(rco, (int)U32(rco, FILES) + (int)src[0], (int)src[1]);
	}

	// Appends texture `name` (a GIM) after the last texture of the texturetable.
	public static byte[] Add(byte[] rco, string name, byte[] gim) {
		if (System.Text.Encoding.ASCII.GetString(rco, 0, 4) != "RCOF" || U32(rco, 4) != 0x110)
			throw new Exception("not an RCOF 0x110 file");
		uint id = Hash(name);
		if (Find(rco, id) >= 0) throw new Exception(name + " is in it already");

		int tree = (int)U32(rco, TREE), treeLen = (int)U32(rco, TREE + 4);
		// Model: tex_system's element, so every attribute is laid out as Sony's are.
		int model = Find(rco, Hash("tex_system"));
		if (model < 0) throw new Exception("no tex_system to copy");
		int count = (int)U32(rco, tree + model + 4);
		int size = ELEMENT_HEAD + count * ATTR;
		int parent = (int)U32(rco, tree + model + 8);
		int last = (int)U32(rco, tree + parent + 24); // the texturetable's last child
		if (last + size != treeLen) throw new Exception("the texture table isn't at the end of the tree");

		byte[] packed = Zlib(gim);
		int files = (int)U32(rco, FILES), filesLen = (int)U32(rco, FILES + 4);
		int ourFile = Align(filesLen);
		int idintLen = (int)U32(rco, IDINT + 4);

		// New layout: tree + our element, then each table as it was, the id table one
		// entry longer, and the file block with our picture at its end.
		int newTreeLen = treeLen + size;
		var outp = new MemoryStream();
		var w = new BinaryWriter(outp);
		w.Write(rco, 0, tree);
		w.Write(rco, tree, treeLen);
		int el = treeLen;
		var e = new byte[size];
		Array.Copy(rco, tree + model, e, 0, size);
		Put(e, 8, (uint)parent);
		Put(e, 12, (uint)last);          // previous sibling
		Put(e, 16, 0xFFFFFFFF);          // next sibling
		for (int i = 0; i < count; i++) {
			int a = ELEMENT_HEAD + i * ATTR;
			uint key = U32(e, a);
			if (key == 0x33) Put(e, a + 8, (uint)gim.Length);                       // origsize
			if (key == 0x3C) { Put(e, a + 8, (uint)ourFile); Put(e, a + 12, (uint)packed.Length); } // src
			if (key == 0x1D) Put(e, a + 8, (uint)idintLen);                          // id: our entry in the id table
		}
		w.Write(e);
		while (outp.Length % 16 != 0) w.Write((byte)0);

		var sections = new[] { IDSTR, IDINT, STR, CHAR, STYLE, INTARR, FLOATARR, FILES };
		var newOffset = new Dictionary<int, int>();
		foreach (int s in sections) {
			int o = (int)U32(rco, s), n = (int)U32(rco, s + 4);
			newOffset[s] = (int)outp.Length;
			if (s == FILES) {
				w.Write(rco, o, n);
				while (outp.Length - newOffset[s] < ourFile) w.Write((byte)0);
				w.Write(packed);
			} else {
				w.Write(rco, o, n);
				if (s == IDINT) { w.Write((uint)el); w.Write(id); }
			}
			while (outp.Length % 16 != 0) w.Write((byte)0);
		}
		byte[] r = outp.ToArray();
		// Links: the old last texture now has a next sibling, and the table a new last child.
		Put(r, tree + last + 16, (uint)el);
		Put(r, tree + parent + 24, (uint)el);
		Put(r, TREE + 4, (uint)newTreeLen);
		foreach (int s in sections) Put(r, s, (uint)newOffset[s]);
		Put(r, IDINT + 4, (uint)(idintLen + 8));
		Put(r, FILES + 4, (uint)(ourFile + packed.Length));
		return r;
	}

	static bool Same(byte[] a, byte[] b) {
		if (a == null || b == null || a.Length != b.Length) return false;
		for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
		return true;
	}

	static void Show(byte[] g, string path, int scale) {
		using (var bmp = new Bitmap(80 * scale, 80 * scale))
		using (var gr = Graphics.FromImage(bmp)) {
			gr.Clear(Color.FromArgb(255, 34, 121, 12));
			for (int y = 0; y < 80; y++)
				for (int x = 0; x < 80; x++) {
					int o = 0x19D0 + g[0x80 + y * 80 + x] * 4;
					using (var b = new SolidBrush(Color.FromArgb(g[o + 3], g[o], g[o + 1], g[o + 2])))
						gr.FillRectangle(b, x * scale, y * scale, scale, scale);
				}
			bmp.Save(path, ImageFormat.Png);
		}
	}

	// Builds outDir/system_settings_plugin.rco from the console's copy, checks it, and writes previews.
	public static string Run(string rcoPath, string outDir) {
		Directory.CreateDirectory(outDir);
		byte[] rco = File.ReadAllBytes(rcoPath);
		byte[] gim;
		using (var art = Draw()) gim = Gim(Texture(rco, "tex_system"), art);
		File.WriteAllBytes(Path.Combine(outDir, "tex_tweaks.gim"), gim);
		byte[] made = Add(rco, "tex_tweaks", gim);
		File.WriteAllBytes(Path.Combine(outDir, "system_settings_plugin.rco"), made);
		var r = new System.Text.StringBuilder();
		r.AppendFormat("rco: {0} -> {1} bytes; tex_tweaks id {2:X8}\n", rco.Length, made.Length, Hash("tex_tweaks"));
		if (!Same(Texture(made, "tex_tweaks"), gim)) throw new Exception("tex_tweaks did not read back");
		foreach (var n in new[] { "tex_system", "tex_network", "tex_power_save", "tex_flight_mode", "tex_accessories" })
			if (!Same(Texture(made, n), Texture(rco, n))) throw new Exception(n + " changed");
		r.Append("read back: tex_tweaks matches; Sony's textures unchanged\n");
		int tree = (int)U32(made, TREE), last = Find(made, Hash("tex_power_save")), ours = Find(made, Hash("tex_tweaks"));
		int parent = (int)U32(made, tree + ours + 8);
		r.AppendFormat("links: power_save.next 0x{0:X} = ours 0x{1:X}; ours.prev 0x{2:X}; table.last 0x{3:X}; sections at",
		               U32(made, tree + last + 16), ours, U32(made, tree + ours + 12), U32(made, tree + parent + 24));
		for (int s = 0x08; s <= 0x48; s += 8) r.AppendFormat(" {0:X}+{1:X}", U32(made, s), U32(made, s + 4));
		r.Append('\n');
		Show(Texture(made, "tex_tweaks"), Path.Combine(outDir, "tex_tweaks_x3.png"), 3);
		Show(Texture(made, "tex_system"), Path.Combine(outDir, "tex_system_x3.png"), 3);
		return r.ToString();
	}

	// Checks an RCO the plugin made on the console against the original: every
	// texture of the original unchanged, each of ours decoding to its GIM, the
	// element links, and the zlib streams' own checksums.
	public static string Check(string originalPath, string madePath) {
		byte[] o = File.ReadAllBytes(originalPath), m = File.ReadAllBytes(madePath);
		var r = new System.Text.StringBuilder();
		r.AppendFormat("original {0} bytes, made {1} bytes\n", o.Length, m.Length);
		int tree = (int)U32(m, TREE);
		int oi = (int)U32(o, IDINT), on = (int)U32(o, IDINT + 4);
		for (int i = 0; i + 8 <= on; i += 8) {
			uint id = U32(o, oi + i + 4);
			int el = (int)U32(o, oi + i);
			if (el == 0) continue;
			byte[] a = null, b = null;
			try { a = ByElement(o, el); b = ByElement(m, Find(m, id)); } catch (Exception e) { r.AppendFormat("  {0:X8}: {1}\n", id, e.Message); continue; }
			r.AppendFormat("  Sony {0:X8}: {1}\n", id, Same(a, b) ? "same" : "DIFFERENT");
		}
		foreach (string d in Designs) {
			string tex = "tex_tw_" + d;
			int el = Find(m, Hash(tex));
			if (el < 0) { r.AppendFormat("  {0}: MISSING\n", tex); continue; }
			uint[] src = Attr(m, el, -1, 8);
			int at = (int)U32(m, FILES) + (int)src[0];
			string note;
			try {
				byte[] g = Unzlib(m, at, (int)src[1]);
				note = g.Length == 7632 && g[0] == 0x4D ? "decodes, 7632-byte GIM" : "decodes to " + g.Length + " bytes";
				uint want = (uint)(m[at + src[1] - 4] << 24 | m[at + src[1] - 3] << 16 | m[at + src[1] - 2] << 8 | m[at + src[1] - 1]);
				uint a1 = 1, b1 = 0;
				foreach (byte x in g) { a1 = (a1 + x) % 65521; b1 = (b1 + a1) % 65521; }
				note += (b1 << 16 | a1) == want ? ", adler ok" : ", ADLER BAD";
			} catch (Exception e) { note = "BAD: " + e.Message; }
			r.AppendFormat("  {0} el 0x{1:X} prev 0x{2:X} next 0x{3:X} file +0x{4:X} {5} bytes: {6}\n", tex, el,
			               U32(m, tree + el + 12), U32(m, tree + el + 16), src[0], src[1], note);
		}
		return r.ToString();
	}

	// The GIM headers (everything but pixels and palette) of every texture in an
	// RCO, one line each, to see which header bytes differ between textures.
	public static string Headers(string rcoPath) {
		byte[] m = File.ReadAllBytes(rcoPath);
		var r = new System.Text.StringBuilder();
		int oi = (int)U32(m, IDINT), on = (int)U32(m, IDINT + 4);
		for (int i = 0; i + 8 <= on; i += 8) {
			int el = (int)U32(m, oi + i);
			if (el == 0) continue;
			byte[] g;
			try { g = ByElement(m, el); } catch { continue; }
			string head = BitConverter.ToString(g, 0x10, 0x70).Replace("-", "");
			string pal = BitConverter.ToString(g, 0x1980, 0x50).Replace("-", "");
			int used = 0;
			for (int k = 0; k < 256; k++) if (U32(g, 0x19D0 + k * 4) != 0) used = k + 1;
			int maxIdx = 0;
			for (int k = 0x80; k < 0x80 + 6400; k++) maxIdx = Math.Max(maxIdx, g[k]);
			r.AppendFormat("{0:X8} len {1} head {2} pal {3} palUsed {4} maxIndex {5}\n", U32(m, oi + i + 4), g.Length,
			               head, pal, used, maxIdx);
		}
		return r.ToString();
	}

	// A texture by name from any RCO, decoded to a PNG at `scale` on Settings' green,
	// with its alpha bounds and a few sampled pixels: to match a design to Sony's.
	public static string Inspect(string rcoPath, string name, string pngPath, int scale) {
		byte[] m = File.ReadAllBytes(rcoPath);
		int el = Find(m, Hash(name));
		if (el < 0) return name + ": not in " + rcoPath;
		byte[] g = ByElement(m, el);
		int w = BitConverter.ToUInt16(g, 0x48), h = BitConverter.ToUInt16(g, 0x4A);
		var r = new System.Text.StringBuilder();
		r.AppendFormat("{0}: {1} bytes, {2} x {3}, format {4}\n", name, g.Length, w, h, g[0x44]);
		int pal = 0x30 + (int)U32(g, 0x38) + 0x50; // after the image block: the palette block's headers
		int minx = 999, maxx = -1, miny = 999, maxy = -1;
		using (var bmp = new Bitmap(w * scale, h * scale))
		using (var gr = Graphics.FromImage(bmp)) {
			gr.Clear(Color.FromArgb(255, 34, 121, 12));
			for (int y = 0; y < h; y++)
				for (int x = 0; x < w; x++) {
					int o = pal + g[0x80 + y * ((w + 15) & ~15) + x] * 4; // rows padded to 16 bytes
					if (g[o + 3] > 128) { minx = Math.Min(minx, x); maxx = Math.Max(maxx, x); miny = Math.Min(miny, y); maxy = Math.Max(maxy, y); }
					using (var b = new SolidBrush(Color.FromArgb(g[o + 3], g[o], g[o + 1], g[o + 2])))
						gr.FillRectangle(b, x * scale, y * scale, scale, scale);
				}
			bmp.Save(pngPath, ImageFormat.Png);
		}
		r.AppendFormat("opaque bounds x {0}..{1}, y {2}..{3}\n", minx, maxx, miny, maxy);
		foreach (var p in new[] { new[] { w / 2, h / 2 }, new[] { w / 2, miny + 2 }, new[] { w / 2, maxy - 2 }, new[] { minx + 2, h / 2 }, new[] { maxx - 2, h / 2 }, new[] { w / 2, maxy + 2 }, new[] { minx + 6, miny + 6 } }) {
			if (p[0] < 0 || p[1] < 0 || p[0] >= w || p[1] >= h) continue;
			int o = pal + g[0x80 + p[1] * ((w + 15) & ~15) + p[0]] * 4;
			r.AppendFormat("  ({0},{1}) rgba {2},{3},{4},{5}\n", p[0], p[1], g[o], g[o + 1], g[o + 2], g[o + 3]);
		}
		return r.ToString();
	}

	static byte[] ByElement(byte[] rco, int el) {
		uint[] src = Attr(rco, el, -1, 8);
		return Unzlib(rco, (int)U32(rco, FILES) + (int)src[0], (int)src[1]);
	}

	// An attribute by type (when nameOffset is -1).
	public static uint[] Attr(byte[] rco, int element, int nameOffset, int type) {
		int e = (int)U32(rco, TREE) + element, count = (int)U32(rco, e + 4);
		for (int i = 0; i < count; i++) {
			int a = e + ELEMENT_HEAD + i * ATTR;
			if ((nameOffset >= 0 && U32(rco, a) == nameOffset) || (nameOffset < 0 && U32(rco, a + 4) == type))
				return new uint[] { U32(rco, a + 8), U32(rco, a + 12) };
		}
		throw new Exception("no attribute");
	}

	public static string ReadMe() {
		return "Header (RCOF, version 0x110): at 0x08..0x4F, eight (offset, size) pairs for the tree, id strings, " +
		       "id ints, strings, chars, styles, int arrays, float arrays and files. A tree element is name, attribute " +
		       "count, parent, previous, next, first child, last child (4 bytes each), then 16-byte attributes: " +
		       "name, type, value, value. id ints are (element, hash) pairs.";
	}
}
