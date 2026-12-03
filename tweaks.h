// Tweaks/Plugins: gathers the Settings pages other plugins add into one
// "Tweaks/Plugins" row straight under HENkaku Settings, the way a jailbroken
// iPhone lists its tweaks together in Settings.
//
// tweaks.suprx goes under *NPXS10015 in the taiHEN config (the Settings app):
//   main.c     the hooks, and which page gets which edit
//   regroup.c  the XML text edits themselves (no hooks or IO; can be tested on a PC)
//   store.c    config file, log, and the cache of entries found on other pages

#pragma once

#include "regroup.h"

#define TWEAKS_VERSION "1.1"

#define DATA_DIR "ur0:data/tweaks"
#define CONFIG_PATH DATA_DIR "/config.txt"
#define LOG_PATH DATA_DIR "/log.txt"
#define CACHE_DIR DATA_DIR "/cache"
#define OLD_LOG_PATH DATA_DIR "/log_old.txt" // the log before this one, once it passed LOG_MAX
#define LOG_MAX (64 * 1024)
#define GUARD_PATH DATA_DIR "/building"        // exists until a launch has proved stable; holds its last step
#define STRIKE_PATH DATA_DIR "/strike"         // older versions: the last launch ended badly (now only removed)
#define DISABLED_PATH DATA_DIR "/disabled"     // older versions: kept Tweaks/Plugins off after two bad launches (now only removed)
#define NOPROBE_PATH DATA_DIR "/noprobe"       // the up-front page check crashed Settings once: skip it

#define MAX_NAMES 16
#define NAME_LEN 48

typedef struct {
	int enabled;
	int probe; // 0: never check the other pages up front (probe=0)
	int log;   // 0: write no log.txt (log=0)
	int reorder; // 0: leave plugins that replace a whole page where they are (reorder=0)
	int ownicons; // 0: no RCO copy and no path rewrite; our icons show as the spanner (ownicons=0)
	tw_rules_t rules;
	// name=<id>:<title> lines: what an entry is called in Tweaks/Plugins
	int names;
	char name_id[MAX_NAMES][TW_ID_LEN];
	char name_title[MAX_NAMES][NAME_LEN];
	// icon=<texture>: the icon on our row in Settings' top menu (empty: Rows, or the spanner without our RCO copy)
	char icon[96];
	// iconof=<id>:<texture>: the icon of a plugin's entry in Tweaks/Plugins
	int icons;
	char icon_id[MAX_NAMES][TW_ID_LEN];
	char icon_tex[MAX_NAMES][32];
} Config;

// The title Tweaks/Plugins gives an entry, or NULL to keep its own.
const char *config_name(const Config *cfg, const char *id);
// The icon Tweaks/Plugins gives an entry (iconof=), or NULL to keep its own.
const char *config_icon(const Config *cfg, const char *id);

// Reads CONFIG_PATH, writing a commented default first if it's missing.
void config_load(Config *cfg);
// Changes made from the Settings pages: a key=0/1 line, and whether an entry is
// listed in Tweaks/Plugins (shown) or left where its plugin put it.
void config_set(const char *key, int value);
void config_set_shown(const char *id, const char *title, int shown, int custom);
// Sets prefix<value> as the one line starting with prefix (value NULL: no line).
void config_set_text(const char *prefix, const char *value);

// Our own icons (rco.c): makes `dst`, a copy of the RCO `src` with them added, unless
// it's there already from this very `src`. Returns 1 if made, 0 if up to date, < 0 on error.
int rco_build(const char *src, const char *dst);
const char *rco_icon_name(int i);
int rco_icon_count(void);

// The plugin lines of the taiHEN config, for turning on and off. See store.c.
#define TAI_MAX_LINES 192
#define TAI_MAX_SECTIONS 48
#define TAI_PATH_LEN 96
#define TAI_SECTION_LEN 24
#define TAI_BACKUP_PATH DATA_DIR "/tai_config_backup.txt" // the file before this launch's first change

typedef struct {
	short number;  // which line of the file, from 0
	short section; // index into TaiConfig.section
	int on;        // not commented out
	char path[TAI_PATH_LEN];
} TaiLine;

typedef struct {
	char file[32]; // the config taiHEN is using
	int nsections, nlines;
	char section[TAI_MAX_SECTIONS][TAI_SECTION_LEN]; // "*KERNEL", "*main", ... each once
	TaiLine line[TAI_MAX_LINES];
} TaiConfig;

// Returns how many plugin lines there are to show, or -1 if the file can't be used.
int tai_load(TaiConfig *tai);
// Turns one line on or off in the file. Returns 0 if it was written.
int tai_set(TaiConfig *tai, int index, int on);
// Moves the active line for `path` to after the last plugin line of `section`
// ("*NPXS10015"). Returns 1 if moved, 0 if it was last already or isn't there, -1 on error.
int tai_move_last(TaiConfig *tai, const char *section, const char *path);

// The fallback for when probing can't find Sony's pages: entries that plugins
// put on other pages are remembered here the first time their page opens, and
// join Tweaks/Plugins from the next launch.
//
// Calls add for every cached entry. Entries cached while a since-removed plugin
// was installed are left out, so a plugin's page never outlives the plugin.
// Returns how many there were.
typedef void (*cache_add_t)(const char *id, const char *block, int len);
int cache_collect(cache_add_t add);
// Replaces what's cached for one page with these blocks of its XML.
void cache_store(const char *page, const char *xml, const tw_block_t *blocks, int nblocks);

// String helpers: there is no libc.
int str_len(const char *s);
int str_eq(const char *a, const char *b);
int str_starts(const char *s, const char *prefix);
int str_contains(const char *s, const char *needle);

int file_exists(const char *path);
void write_marker(const char *path);

// Crash guard. GUARD_PATH is there from module_start until the top menu has been
// on screen a few seconds, and holds the step the launch had reached. A launch
// that finds it knows the one before ended badly.
//
// If the last launch ended badly: copies the step it reached to last, and
// returns 1. Its log is the last one in LOG_PATH.
int guard_check(char *last, int last_size);
void guard_arm(void);
void guard_step(const char *fmt, ...) __attribute__((format(printf, 1, 2)));
void guard_clear(void);
// NOPROBE_PATH: set by us, and in force until the file is deleted (DISABLED_PATH was too, in older versions)
// or another version is installed.
void switch_set(const char *path);
int switch_on(const char *path);

void log_enable(int on);
void log_rotate(void);
void log_line(const char *fmt, ...) __attribute__((format(printf, 1, 2)));
