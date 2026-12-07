# Makes a project's built-in bubble for My other projects (icons/<name>_48.rgb
# and _34.rgb) from its VPK: the VPK's sce_sys/icon0.png, made smaller, as
# plain red, green and blue bytes, rows from the top. The installer shows these
# until it has fetched the project's newest bubble itself (live.c).
#   powershell -File make_project_icons.ps1 -Vpk engram_installer.vpk -Name engram
param([Parameter(Mandatory)][string]$Vpk, [Parameter(Mandatory)][string]$Name)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem, System.Drawing
$icons = Join-Path (Split-Path -Parent $PSScriptRoot) 'icons'
$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path $Vpk))
try {
	$entry = $zip.GetEntry('sce_sys/icon0.png')
	if (-not $entry) { throw "$Vpk has no sce_sys/icon0.png" }
	$stream = $entry.Open(); $copy = New-Object IO.MemoryStream; $stream.CopyTo($copy); $stream.Close()
} finally { $zip.Dispose() }
$copy.Position = 0
$icon = [Drawing.Bitmap]::FromStream($copy)
foreach ($size in 48, 34) {
	$small = New-Object Drawing.Bitmap $size, $size, ([Drawing.Imaging.PixelFormat]::Format24bppRgb)
	$g = [Drawing.Graphics]::FromImage($small)
	$g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
	$g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
	$wrap = New-Object Drawing.Imaging.ImageAttributes
	$wrap.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY) # no dark fringe at the edges
	$g.DrawImage($icon, (New-Object Drawing.Rectangle 0, 0, $size, $size), 0, 0, $icon.Width, $icon.Height, [Drawing.GraphicsUnit]::Pixel, $wrap)
	$g.Dispose()
	$bits = $small.LockBits((New-Object Drawing.Rectangle 0, 0, $size, $size), 'ReadOnly', $small.PixelFormat)
	$row = New-Object byte[] ($size * 3); $out = New-Object byte[] ($size * $size * 3)
	for ($y = 0; $y -lt $size; $y++) {
		[Runtime.InteropServices.Marshal]::Copy([IntPtr]($bits.Scan0.ToInt64() + $y * $bits.Stride), $row, 0, $size * 3)
		for ($x = 0; $x -lt $size; $x++) { # (Windows keeps blue, green, red)
			$out[($y * $size + $x) * 3] = $row[$x * 3 + 2]
			$out[($y * $size + $x) * 3 + 1] = $row[$x * 3 + 1]
			$out[($y * $size + $x) * 3 + 2] = $row[$x * 3]
		}
	}
	$small.UnlockBits($bits); $small.Dispose()
	$path = Join-Path $icons ("{0}_{1}.rgb" -f $Name, $size)
	[IO.File]::WriteAllBytes($path, $out)
	"wrote icons\{0}_{1}.rgb ({2} bytes)" -f $Name, $size, $out.Length
}
$icon.Dispose()
