// HTTPS to GitHub with libcurl and OpenSSL (VitaSDK's curl and openssl-1.1.1
// packages), on the Vita's own sockets.
//
// The Vita's SceHttp/SceSsl can no longer reach GitHub: since late 2025
// github.com and api.github.com accept only TLS 1.2 with SHA-256 or AES-GCM
// ciphers, none of which the Vita's 2017 library offers, so every request
// failed in the handshake (0x80431075, SCE_HTTPS_ERROR_HANDSHAKE). OpenSSL
// speaks those, and checks the whole certificate chain itself, against only the
// authorities in ca_certs.h.
#include "net.h"

#include <curl/curl.h>
#include <psp2/io/fcntl.h>
#include <psp2/kernel/threadmgr.h>
#include <psp2/net/net.h>
#include <psp2/net/netctl.h>
#include <psp2/sysmodule.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "ca_certs.h"
#include "sha256.h"

#define USER_AGENT "TweaksPluginsInstaller"
#define NET_POOL (1024 * 1024)
#define TIMEOUT_SEC 20L

static bool started;
static char *ca_bundle; // the PEM text of every authority in ca_certs.h, one after another
static size_t ca_bundle_len;
static bool start_once(char *why, int why_size);

bool net_start(char *why, int why_size) {
	// One thread at a time: the background lookups and an install may both get here first.
	static volatile int busy;
	while (__sync_lock_test_and_set(&busy, 1))
		sceKernelDelayThread(10 * 1000);
	bool ok = start_once(why, why_size);
	__sync_lock_release(&busy);
	return ok;
}

static bool start_once(char *why, int why_size) {
	if (!started) {
		// (answers with an error if something else loaded it first, which is fine)
		sceSysmoduleLoadModule(SCE_SYSMODULE_NET);
		SceNetInitParam param;
		param.memory = malloc(NET_POOL);
		param.size = NET_POOL;
		param.flags = 0;
		if (!param.memory) {
			snprintf(why, (size_t)why_size, "Out of memory for the network.");
			return false;
		}
		sceNetInit(&param);
		sceNetCtlInit();
		CURLcode res = curl_global_init(CURL_GLOBAL_ALL);
		if (res != CURLE_OK) {
			snprintf(why, (size_t)why_size, "Couldn't start the network (%s).", curl_easy_strerror(res));
			return false;
		}
		for (int i = 0; i < CA_CERT_COUNT; i++)
			ca_bundle_len += strlen(ca_pem[i]);
		ca_bundle = malloc(ca_bundle_len + 1);
		if (!ca_bundle) {
			snprintf(why, (size_t)why_size, "Out of memory for the network.");
			return false;
		}
		ca_bundle[0] = '\0';
		for (int i = 0; i < CA_CERT_COUNT; i++)
			strcat(ca_bundle, ca_pem[i]);
		started = true;
	}
	int state = SCE_NETCTL_STATE_DISCONNECTED;
	if (sceNetCtlInetGetState(&state) < 0 || state != SCE_NETCTL_STATE_CONNECTED) {
		snprintf(why, (size_t)why_size, "The Vita isn't connected to the internet.");
		return false;
	}
	return true;
}

// "github.com" of "https://github.com/a/b", for messages.
static void host_of(const char *url, char *host, int size) {
	const char *from = strstr(url, "://");
	from = from ? from + 3 : url;
	int n = 0;
	while (from[n] && from[n] != '/' && n < size - 1) {
		host[n] = from[n];
		n++;
	}
	host[n] = '\0';
}

// A request with what every one of ours has: the authorities, redirects, timeouts.
static CURL *request(const char *url, const char *accept, struct curl_slist **headers, char *err) {
	CURL *c = curl_easy_init();
	if (!c)
		return NULL;
	struct curl_blob ca = {ca_bundle, ca_bundle_len, CURL_BLOB_NOCOPY};
	curl_easy_setopt(c, CURLOPT_URL, url);
	curl_easy_setopt(c, CURLOPT_USERAGENT, USER_AGENT);
	curl_easy_setopt(c, CURLOPT_CAINFO_BLOB, &ca);
	curl_easy_setopt(c, CURLOPT_SSL_VERIFYPEER, 1L);
	curl_easy_setopt(c, CURLOPT_SSL_VERIFYHOST, 2L);
	curl_easy_setopt(c, CURLOPT_FOLLOWLOCATION, 1L); // a release's file is a redirect away
	curl_easy_setopt(c, CURLOPT_MAXREDIRS, 8L);
	curl_easy_setopt(c, CURLOPT_PROTOCOLS_STR, "https");
	curl_easy_setopt(c, CURLOPT_REDIR_PROTOCOLS_STR, "https");
	curl_easy_setopt(c, CURLOPT_CONNECTTIMEOUT, TIMEOUT_SEC);
	curl_easy_setopt(c, CURLOPT_LOW_SPEED_LIMIT, 1L); // nothing at all for TIMEOUT_SEC: give up
	curl_easy_setopt(c, CURLOPT_LOW_SPEED_TIME, TIMEOUT_SEC);
	curl_easy_setopt(c, CURLOPT_NOSIGNAL, 1L);
	curl_easy_setopt(c, CURLOPT_ERRORBUFFER, err);
	curl_easy_setopt(c, CURLOPT_NOPROGRESS, 0L);
	if (accept) {
		char line[160];
		snprintf(line, sizeof(line), "Accept: %s", accept);
		*headers = curl_slist_append(*headers, line);
		curl_easy_setopt(c, CURLOPT_HTTPHEADER, *headers);
	}
	return c;
}

// Why a transfer failed, in words, or false if it didn't.
static bool failed(CURLcode res, CURL *c, const char *host, const char *err, char *why, int why_size) {
	if (res == CURLE_OK) {
		long status = 0;
		curl_easy_getinfo(c, CURLINFO_RESPONSE_CODE, &status);
		if (status == 200)
			return false;
		snprintf(why, (size_t)why_size, "%s answered %ld.", host, status);
		return true;
	}
	const char *detail = err[0] ? err : curl_easy_strerror(res);
	if (res == CURLE_PEER_FAILED_VERIFICATION || res == CURLE_SSL_CACERT_BADFILE || res == CURLE_SSL_CONNECT_ERROR)
		snprintf(why, (size_t)why_size, "Couldn't check that %s is who it says (%s).%s", host, detail,
		         strstr(detail, "expired") || strstr(detail, "not yet valid") ? " Is the Vita's date right?" : "");
	else if (res == CURLE_COULDNT_RESOLVE_HOST || res == CURLE_COULDNT_CONNECT || res == CURLE_OPERATION_TIMEDOUT)
		snprintf(why, (size_t)why_size, "Couldn't reach %s (%s).", host, detail);
	else
		snprintf(why, (size_t)why_size, "The connection to %s broke (%s).", host, detail);
	return true;
}

// ---- into memory ----

typedef struct {
	char *buf;
	int got, room, max;
	bool too_big;
	void (*progress)(int got, int total);
} Memory;

static size_t to_memory(char *data, size_t size, size_t n, void *ctx) {
	Memory *m = ctx;
	size_t len = size * n;
	if ((long long)m->got + (long long)len > m->max) {
		m->too_big = true;
		return 0;
	}
	if (m->got + (int)len > m->room) {
		int room = m->room ? m->room : 64 * 1024;
		while (room < m->got + (int)len)
			room *= 2;
		if (room > m->max)
			room = m->max;
		char *bigger = realloc(m->buf, (size_t)room + 1);
		if (!bigger)
			return 0;
		m->buf = bigger;
		m->room = room;
	}
	memcpy(m->buf + m->got, data, len);
	m->got += (int)len;
	return len;
}

static int memory_progress(void *ctx, curl_off_t total, curl_off_t now, curl_off_t ut, curl_off_t un) {
	Memory *m = ctx;
	if (m->progress && now > 0)
		m->progress((int)now, total > 0 && total <= m->max ? (int)total : 0);
	return 0;
}

char *net_get(const char *url, const char *accept, int max, int *len, void (*progress)(int got, int total), char *why,
              int why_size) {
	char host[64], err[CURL_ERROR_SIZE] = "";
	host_of(url, host, sizeof(host));
	struct curl_slist *headers = NULL;
	Memory m = {NULL, 0, 0, max, false, progress};
	CURL *c = request(url, accept, &headers, err);
	if (!c) {
		snprintf(why, (size_t)why_size, "Couldn't set up the request to %s.", host);
		return NULL;
	}
	curl_easy_setopt(c, CURLOPT_WRITEFUNCTION, to_memory);
	curl_easy_setopt(c, CURLOPT_WRITEDATA, &m);
	curl_easy_setopt(c, CURLOPT_XFERINFOFUNCTION, memory_progress);
	curl_easy_setopt(c, CURLOPT_XFERINFODATA, &m);
	CURLcode res = curl_easy_perform(c);
	if (m.too_big) {
		snprintf(why, (size_t)why_size, "%s sent more than expected.", host);
	} else if (res == CURLE_WRITE_ERROR) {
		snprintf(why, (size_t)why_size, "Out of memory for the download.");
	} else if (!failed(res, c, host, err, why, why_size)) {
		if (!m.buf)
			m.buf = malloc(1); // an empty answer is still an answer
		if (m.buf) {
			m.buf[m.got] = '\0';
			*len = m.got;
			curl_easy_cleanup(c);
			curl_slist_free_all(headers);
			return m.buf;
		}
		snprintf(why, (size_t)why_size, "Out of memory for the download.");
	}
	free(m.buf);
	curl_easy_cleanup(c);
	curl_slist_free_all(headers);
	return NULL;
}

// ---- into a file ----

typedef struct {
	SceUID fd;
	unsigned got, max;
	Sha256 sha;
	bool too_big, stopped;
	int write_error;
	bool (*progress)(int got, int total);
} File;

static size_t to_file(char *data, size_t size, size_t n, void *ctx) {
	File *f = ctx;
	size_t len = size * n;
	if ((unsigned long long)f->got + len > f->max) {
		f->too_big = true;
		return 0;
	}
	sha256_add(&f->sha, (const uint8_t *)data, (uint32_t)len);
	for (size_t done = 0; done < len;) {
		int w = sceIoWrite(f->fd, data + done, (SceSize)(len - done));
		if (w <= 0) {
			f->write_error = w;
			return 0;
		}
		done += (size_t)w;
	}
	f->got += (unsigned)len;
	return len;
}

static int file_progress(void *ctx, curl_off_t total, curl_off_t now, curl_off_t ut, curl_off_t un) {
	File *f = ctx;
	if (f->progress && now > 0 && !f->progress((int)now, total > 0 && total <= f->max ? (int)total : 0)) {
		f->stopped = true;
		return 1; // stops the transfer
	}
	return 0;
}

bool net_get_file(const char *url, const char *path, unsigned max, int *len, char digest[65],
                  bool (*progress)(int got, int total), char *why, int why_size) {
	char host[64], err[CURL_ERROR_SIZE] = "";
	host_of(url, host, sizeof(host));
	bool ok = false;
	struct curl_slist *headers = NULL;
	File f;
	memset(&f, 0, sizeof(f));
	f.max = max;
	f.progress = progress;
	f.fd = sceIoOpen(path, SCE_O_WRONLY | SCE_O_CREAT | SCE_O_TRUNC, 0777);
	if (f.fd < 0) {
		snprintf(why, (size_t)why_size, "Couldn't make %s (0x%08X).", path, (unsigned)f.fd);
		return false;
	}
	sha256_begin(&f.sha);
	CURL *c = request(url, NULL, &headers, err);
	if (!c) {
		snprintf(why, (size_t)why_size, "Couldn't set up the request to %s.", host);
		goto done;
	}
	curl_easy_setopt(c, CURLOPT_WRITEFUNCTION, to_file);
	curl_easy_setopt(c, CURLOPT_WRITEDATA, &f);
	curl_easy_setopt(c, CURLOPT_XFERINFOFUNCTION, file_progress);
	curl_easy_setopt(c, CURLOPT_XFERINFODATA, &f);
	CURLcode res = curl_easy_perform(c);
	if (f.stopped)
		snprintf(why, (size_t)why_size, "Stopped.");
	else if (f.too_big)
		snprintf(why, (size_t)why_size, "%s sent more than expected.", host);
	else if (f.write_error)
		snprintf(why, (size_t)why_size, "Couldn't write to %s (0x%08X). Is the memory card full?", path,
		         (unsigned)f.write_error);
	else if (res == CURLE_PARTIAL_FILE)
		snprintf(why, (size_t)why_size, "%s sent less than expected.", host);
	else if (!failed(res, c, host, err, why, why_size)) {
		sha256_end(&f.sha, digest);
		*len = (int)f.got;
		ok = true;
	}
done:
	sceIoClose(f.fd);
	if (!ok)
		sceIoRemove(path);
	if (c)
		curl_easy_cleanup(c);
	curl_slist_free_all(headers);
	return ok;
}
