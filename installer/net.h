// HTTPS with libcurl and OpenSSL (see net.c for why not the Vita's own), for
// asking GitHub about new versions and fetching them. The server's certificate
// is always checked, against the authorities in ca_certs.h only; a server that
// fails the check gets no request and nothing it sends is read.
#ifndef NET_H
#define NET_H

#include <stdbool.h>

// Starts the network libraries, once. False with the reason in why (the Vita
// being offline, say).
bool net_start(char *why, int why_size);

// GETs url into memory: malloc'd and NUL-terminated, *len its size. accept is
// the Accept header, or NULL. progress, if given, hears how much has arrived
// (total is 0 when the server didn't say). NULL, with the reason in why, if
// the answer isn't a whole 200 of at most max bytes.
char *net_get(const char *url, const char *accept, int max, int *len, void (*progress)(int got, int total), char *why,
              int why_size);

// GETs url into the file at path a piece at a time, for something bigger than
// memory. *len gets its size and digest its SHA-256, worked out as it arrives.
// progress, if given, hears how much has arrived and can stop the download by
// answering false. False, with the reason in why and the file deleted, if the
// answer isn't a whole 200 of at most max bytes.
bool net_get_file(const char *url, const char *path, unsigned max, int *len, char digest[65],
                  bool (*progress)(int got, int total), char *why, int why_size);

#endif
