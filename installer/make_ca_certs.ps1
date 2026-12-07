# Writes ca_certs.h: the certificate authorities the installer trusts when it
# talks to GitHub, so it can check it really is GitHub whatever the Vita's own
# (2017) list of authorities holds.
#   powershell -File make_ca_certs.ps1     (Windows, openssl on the path, online)
#
# GitHub holds two certificates for github.com and api.github.com and picks by
# what the client offers: an RSA one (Sectigo DV R36 -> Root R46 -> USERTrust
# RSA) and, since 2025, an ECDSA one (Sectigo DV E36 -> Root E46 -> USERTrust
# ECC). Which one a Vita gets depends on its firmware's SSL library, so both
# families are here. The release files come from Let's Encrypt hosts (ISRG Root
# X1). The roots come from Windows's own trusted roots, picked by their SHA-256
# fingerprints; the two intermediates come from api.github.com, are kept only if
# they chain to those roots, and are trusted directly as well. (They were added
# so the Vita's own SSL never had to check a SHA-384 signature; with OpenSSL,
# see net.c, the roots carry the chain, E46 included.)
param([string[]]$Extra = @()) # PEM files to take roots from too, still only by the fingerprints below
$ErrorActionPreference = 'Stop'
$roots = [ordered]@{
	'e793c9b02fd8aa13e21c31228accb08119643b749c898964b1746d46c3d4cbd2' = 'USERTrust RSA Certification Authority (github.com, api.github.com: RSA)'
	'7bb647a62aeeac88bf257aa522d01ffea395e0ab45c73f93f65654ec38f25a06' = 'Sectigo Public Server Authentication Root R46 (the same two: RSA)'
	'96bcec06264976f37460779acf28c5a7cfe8a3c0aae11a8ffcee05c0bddf08c6' = "ISRG Root X1 (Let's Encrypt: the hosts the release files come from)"
	'4ff460d54b9c86dabfbcfc5712e0400d2bed3fbc4d4fbdaa86e06adcd2a9ad7a' = 'USERTrust ECC Certification Authority (github.com, api.github.com: ECDSA)'
	'c90f26f0fb1b4018b22227519b5ca2b53e2ca5b3be5cf18efe1bef47380c5383' = 'Sectigo Public Server Authentication Root E46 (the same two: ECDSA; without it only a partial chain checks)'
}
# name, the cipher that makes api.github.com send that chain
$middles = @(
	@('Sectigo Public Server Authentication CA DV R36', 'ECDHE-RSA-AES128-GCM-SHA256:AES128-GCM-SHA256', 'RSA'),
	@('Sectigo Public Server Authentication CA DV E36', 'ECDHE-ECDSA-AES128-GCM-SHA256', 'ECDSA')
)

$sha = [Security.Cryptography.SHA256]::Create()
function Fingerprint([byte[]]$der) { ([BitConverter]::ToString($sha.ComputeHash($der)) -replace '-', '').ToLower() }
function Pem([byte[]]$der) {
	$b64 = [Convert]::ToBase64String($der)
	$rows = for ($i = 0; $i -lt $b64.Length; $i += 64) { $b64.Substring($i, [Math]::Min(64, $b64.Length - $i)) }
	"-----BEGIN CERTIFICATE-----`n" + ($rows -join "`n") + "`n-----END CERTIFICATE-----`n"
}
$tmp = Join-Path ([IO.Path]::GetTempPath()) ("ca_" + [Guid]::NewGuid())
New-Item -ItemType Directory $tmp | Out-Null
function Subject([byte[]]$der) {
	$f = Join-Path $tmp 'one.pem'
	[IO.File]::WriteAllText($f, (Pem $der))
	((& openssl x509 -in $f -noout -subject -enddate) | ForEach-Object { $_.Trim() }) -join ', '
}

$store = @{}
foreach ($loc in 'LocalMachine', 'CurrentUser') {
	foreach ($c in Get-ChildItem "Cert:\$loc\Root") { $store[(Fingerprint $c.RawData)] = $c.RawData }
}
# Windows fetches some roots only when something asks for them, so the ones in
# the current ca_certs.h count too: still only by the fingerprints above.
foreach ($file in $Extra) {
	foreach ($m in [regex]::Matches([IO.File]::ReadAllText($file), '-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----', 'Singleline')) {
		$der = [Convert]::FromBase64String(($m.Groups[1].Value -replace '\s', ''))
		$fp = Fingerprint $der
		if (-not $store.ContainsKey($fp)) { $store[$fp] = $der }
	}
}
$current = Join-Path $PSScriptRoot 'ca_certs.h'
if (Test-Path $current) {
	$text = [IO.File]::ReadAllText($current) -replace '\\n"\s*"', '' -replace '"\s*', ''
	foreach ($m in [regex]::Matches($text, '-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----', 'Singleline')) {
		$der = [Convert]::FromBase64String(($m.Groups[1].Value -replace '\\n|\s', ''))
		$fp = Fingerprint $der
		if (-not $store.ContainsKey($fp)) { $store[$fp] = $der }
	}
}
$certs = New-Object System.Collections.ArrayList
foreach ($fp in $roots.Keys) {
	if (-not $store.ContainsKey($fp)) { throw "Windows has no root $($roots[$fp])" }
	[void]$certs.Add(@($roots[$fp], $store[$fp]))
}
$rootsFile = Join-Path $tmp 'roots.pem'
[IO.File]::WriteAllText($rootsFile, (($certs | ForEach-Object { Pem $_[1] }) -join ''))

foreach ($m in $middles) {
	$shown = (cmd /c "echo. | openssl s_client -connect api.github.com:443 -servername api.github.com -tls1_2 -cipher $($m[1]) -showcerts 2>nul") -join "`n"
	$chain = @([regex]::Matches($shown, '-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----', 'Singleline') |
		ForEach-Object { , [Convert]::FromBase64String(($_.Groups[1].Value -replace '\s', '')) })
	$mid = $chain | Where-Object { (Subject $_).Split(',')[0..2] -join ',' -match [regex]::Escape('CN=' + $m[0]) } | Select-Object -First 1
	if (-not $mid) { throw "api.github.com didn't send $($m[0])" }
	# The intermediate must chain to the roots, through whatever else the server sent.
	$midFile = Join-Path $tmp 'middle.pem'; $others = Join-Path $tmp 'others.pem'
	[IO.File]::WriteAllText($midFile, (Pem $mid))
	[IO.File]::WriteAllText($others, (($chain | ForEach-Object { Pem $_ }) -join ''))
	cmd /c "openssl verify -no-CApath -CAfile `"$rootsFile`" -untrusted `"$others`" `"$midFile`" >nul 2>nul"
	if ($LASTEXITCODE -ne 0) { throw "$($m[0]) does not chain to the roots" }
	[void]$certs.Add(@("$($m[0]) ($($m[2]); trusted directly as well, so a partial chain checks too)", $mid))
}

$out = New-Object System.Collections.Generic.List[string]
$out.AddRange([string[]]@('// Made by make_ca_certs.ps1: the certificate authorities trusted for GitHub.',
	'// Public certificates, as PEM text and as DER bytes.', '#ifndef CA_CERTS_H', '#define CA_CERTS_H', '',
	"#define CA_CERT_COUNT $($certs.Count)", ''))
for ($i = 0; $i -lt $certs.Count; $i++) {
	$note = $certs[$i][0]; $der = [byte[]]$certs[$i][1]
	$out.Add("// $note"); $out.Add("// " + (Subject $der))
	$out.Add("static const char ca_pem_$i[] =")
	$rows = (Pem $der).Trim().Split("`n")
	for ($r = 0; $r -lt $rows.Count; $r++) { $out.Add("`t`"$($rows[$r])\n`"" + $(if ($r -eq $rows.Count - 1) { ';' } else { '' })) }
	$out.Add("static const unsigned char ca_der_$i[] = {")
	for ($at = 0; $at -lt $der.Length; $at += 20) {
		$n = [Math]::Min(20, $der.Length - $at)
		$out.Add("`t" + (($der[$at..($at + $n - 1)] | ForEach-Object { '0x{0:X2},' -f $_ }) -join ''))
	}
	$out.Add('};'); $out.Add('')
}
$idx = 0..($certs.Count - 1)
$out.Add('static const char *const ca_pem[CA_CERT_COUNT] = {' + (($idx | ForEach-Object { "ca_pem_$_" }) -join ', ') + '};')
$out.Add('static const unsigned char *const ca_der[CA_CERT_COUNT] = {' + (($idx | ForEach-Object { "ca_der_$_" }) -join ', ') + '};')
$out.Add('static const unsigned ca_der_size[CA_CERT_COUNT] = {' + (($idx | ForEach-Object { "sizeof(ca_der_$_)" }) -join ', ') + '};')
$out.AddRange([string[]]@('', '#endif', ''))
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'ca_certs.h'), ($out -join "`n"), (New-Object Text.UTF8Encoding $false))
foreach ($c in $certs) { "{0} bytes: {1}" -f ([byte[]]$c[1]).Length, $c[0] }
Remove-Item -Recurse $tmp
