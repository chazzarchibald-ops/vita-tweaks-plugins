// Tweaks/Plugins' own icons in Settings.
//
// Settings' top menu (and every page under it, ours included) takes its icons
// from the textures in vs0:app/NPXS10015/system_settings_plugin.rco, by name.
// rco_build() makes a copy of that file with our six textures added (rco_icons.h,
// made by installer/design/make_rco_icon.ps1), and main.c points Settings at the
// copy. The copy is made from the console's own file, so it fits its firmware,
// and made again whenever that file changes (the stamp records its size and sum).
//
// An RCO (version 0x110) begins with eight (offset, size) pairs at 0x08: the
// element tree, id strings, id ints, strings, chars, styles, int arrays, float
// arrays, and files. A tree element is name, attribute count, parent, previous,
// next, first child, last child (4 bytes each), then 16-byte attributes: name,
// type, two values. A texture's attributes are origsize (type 1), src (type 8:
// offset and size in the file block), compress, type, and id (type 11: where its
// (element, hash) pair is in the id ints). Its picture is a zlib-compressed GIM.

#include <psp2/io/fcntl.h>
#include <psp2/io/stat.h>
#include <psp2/kernel/clib.h>
#include <psp2/kernel/sysmem.h>

#include "tweaks.h"
#include "rco_icons.h"

#define RCO_MAX (256 * 1024)
#define TEX_SYSTEM_ID 0x7D17AB35 // SHA-1("tex_system"), the texture ours copy the layout of
#define ELEMENT_HEAD 28
#define ATTR 16
#define STAMP_PATH DATA_DIR "/system_settings_plugin.stamp"
#define RCO_ICONS_VERSION 2 // bump when rco_icons.h changes, so copies are made again

static unsigned int u32(const unsigned char *b, int o) {
	return b[o] | b[o + 1] << 8 | b[o + 2] << 16 | (unsigned int)b[o + 3] << 24;
}
static void put32(unsigned char *b, int o, unsigned int v) {
	b[o] = v;
	b[o + 1] = v >> 8;
	b[o + 2] = v >> 16;
	b[o + 3] = v >> 24;
}
static int align16(int v) {
	return (v + 15) & ~15;
}

static int read_all(const char *path, unsigned char *buf, int max) {
	SceUID fd = sceIoOpen(path, SCE_O_RDONLY, 0);
	if (fd < 0)
		return fd;
	int n = sceIoRead(fd, buf, max);
	sceIoClose(fd);
	return n;
}

// The tree offset of the element whose id is `id`, or -1.
static int find(const unsigned char *r, unsigned int id) {
	int o = u32(r, 0x18), n = u32(r, 0x1C);
	for (int i = 0; i + 8 <= n; i += 8)
		if (u32(r, o + i + 4) == id)
			return u32(r, o + i);
	return -1;
}

static unsigned int sum(const unsigned char *b, int n) {
	unsigned int h = 2166136261u;
	for (int i = 0; i < n; i++)
		h = (h ^ b[i]) * 16777619u;
	return h;
}

// Builds `out` (an RCO) from `in`, our textures added. Returns its size, or < 0.
static int add_icons(const unsigned char *in, int in_len, unsigned char *out, int out_max) {
	if (in_len < 0x50 || sceClibMemcmp(in, "RCOF", 4) != 0 || u32(in, 4) != 0x110)
		return -1;
	for (int i = 0; i < RCO_ICONS; i++)
		if (find(in, RCO_ICON[i].id) >= 0)
			return -2; // already there: not an original
	int tree = u32(in, 0x08), tree_len = u32(in, 0x0C);
	int model = find(in, TEX_SYSTEM_ID);
	if (model < 0)
		return -3;
	int count = u32(in, tree + model + 4), size = ELEMENT_HEAD + count * ATTR;
	int parent = u32(in, tree + model + 8);
	int last = u32(in, tree + parent + 24);
	if (last + size != tree_len || size > 256)
		return -4; // the texture table isn't where we add to it
	int idint_len = u32(in, 0x1C), files_len = u32(in, 0x4C);

	int pos = 0, need = in_len + RCO_ICONS * (size + 8 + 16) + 256;
	for (int i = 0; i < RCO_ICONS; i++)
		need += RCO_ICON[i].size;
	if (need > out_max)
		return -5;

	// The tree, our elements after the last texture.
	sceClibMemcpy(out, in, tree + tree_len);
	pos = tree + tree_len;
	int file_at = align16(files_len), prev = last;
	int el_at[RCO_ICONS], file_of[RCO_ICONS];
	for (int i = 0; i < RCO_ICONS; i++) {
		int el = pos - tree;
		el_at[i] = el;
		file_of[i] = file_at;
		sceClibMemcpy(out + pos, in + tree + model, size);
		put32(out, pos + 8, parent);
		put32(out, pos + 12, prev);
		put32(out, pos + 16, 0xFFFFFFFF);
		for (int a = 0; a < count; a++) {
			int at = pos + ELEMENT_HEAD + a * ATTR;
			int type = u32(out, at + 4);
			if (type == 1)
				put32(out, at + 8, RCO_ICON_GIM_SIZE);
			else if (type == 8) {
				put32(out, at + 8, file_at);
				put32(out, at + 12, RCO_ICON[i].size);
			} else if (type == 11)
				put32(out, at + 8, idint_len + i * 8);
		}
		put32(out, tree + prev + 16, el); // the one before now has this one next
		prev = el;
		pos += size;
		file_at = align16(file_at + RCO_ICON[i].size);
	}
	int new_tree_len = pos - tree;
	put32(out, tree + parent + 24, prev); // the table's last child
	while (pos % 16)
		out[pos++] = 0;

	// The other sections, as they were: the id ints with our pairs, the files with ours.
	static const int SECTION[] = {0x10, 0x18, 0x20, 0x28, 0x30, 0x38, 0x40, 0x48};
	for (unsigned s = 0; s < sizeof(SECTION) / sizeof(*SECTION); s++) {
		int o = u32(in, SECTION[s]), n = u32(in, SECTION[s] + 4), start = pos;
		if (o < 0 || n < 0 || o + n > in_len)
			return -6;
		sceClibMemcpy(out + pos, in + o, n);
		pos += n;
		if (SECTION[s] == 0x18)
			for (int i = 0; i < RCO_ICONS; i++) {
				put32(out, pos, el_at[i]);
				put32(out, pos + 4, RCO_ICON[i].id);
				pos += 8;
			}
		if (SECTION[s] == 0x48)
			for (int i = 0; i < RCO_ICONS; i++) {
				while (pos - start < file_of[i])
					out[pos++] = 0;
				sceClibMemcpy(out + pos, RCO_ICON[i].data, RCO_ICON[i].size);
				pos += RCO_ICON[i].size;
			}
		put32(out, SECTION[s], start);
		put32(out, SECTION[s] + 4, pos - start);
		while (pos % 16)
			out[pos++] = 0;
	}
	put32(out, 0x0C, new_tree_len);
	return pos;
}

int rco_build(const char *src, const char *dst) {
	SceUID block = sceKernelAllocMemBlock("tweaks_rco", SCE_KERNEL_MEMBLOCK_TYPE_USER_RW, 2 * RCO_MAX, NULL);
	unsigned char *mem;
	if (block < 0 || sceKernelGetMemBlockBase(block, (void **)&mem) < 0)
		return -10;
	int ret = 0;
	int n = read_all(src, mem, RCO_MAX);
	char stamp[64], was[64];
	if (n <= 0 || n >= RCO_MAX) {
		ret = -11;
		goto done;
	}
	sceClibSnprintf(stamp, sizeof(stamp), "%d %08X %d\n", n, sum(mem, n), RCO_ICONS_VERSION);
	int w = read_all(STAMP_PATH, (unsigned char *)was, sizeof(was) - 1);
	SceIoStat st;
	if (w > 0 && (was[w] = '\0', str_eq(was, stamp)) && sceIoGetstat(dst, &st) >= 0) {
		ret = 0; // made from this very file already
		goto done;
	}
	int len = add_icons(mem, n, mem + RCO_MAX, RCO_MAX);
	if (len < 0) {
		ret = len;
		goto done;
	}
	// Written whole to a new name, then put in place, so a cut-off write never gets used.
	char tmp[96];
	sceClibSnprintf(tmp, sizeof(tmp), "%s.new", dst);
	SceUID fd = sceIoOpen(tmp, SCE_O_WRONLY | SCE_O_CREAT | SCE_O_TRUNC, 0666);
	if (fd < 0) {
		ret = -12;
		goto done;
	}
	int wr = sceIoWrite(fd, mem + RCO_MAX, len);
	sceIoClose(fd);
	if (wr != len) {
		sceIoRemove(tmp);
		ret = -13;
		goto done;
	}
	sceIoRemove(dst);
	if (sceIoRename(tmp, dst) < 0) {
		ret = -14;
		goto done;
	}
	fd = sceIoOpen(STAMP_PATH, SCE_O_WRONLY | SCE_O_CREAT | SCE_O_TRUNC, 0666);
	if (fd >= 0) {
		sceIoWrite(fd, stamp, str_len(stamp));
		sceIoClose(fd);
	}
	ret = 1; // made
done:
	sceKernelFreeMemBlock(block);
	return ret;
}

const char *rco_icon_name(int i) {
	return i >= 0 && i < RCO_ICONS ? RCO_ICON[i].name : NULL;
}

int rco_icon_count(void) {
	return RCO_ICONS;
}
