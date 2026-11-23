# make_rco_icon.ps1 <system_settings_plugin.rco from a console> <preview folder>
# Writes ../../rco_icons.h (the plugin's six icons, compressed GIMs with their ids)
# and, in the preview folder, tw_icons_x3.png plus a test RCO with tex_tweaks
# added and read back, which checks the layout RcoIcon.cs relies on.
# The RCO file comes off the console (vs0:app/NPXS10015/), e.g. over FTP.
param([string]$Rco, [string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot 'RcoIcon.cs') -ReferencedAssemblies System.Drawing, System.IO.Compression
[RcoIcon]::Header($Rco, (Join-Path $PSScriptRoot '..\..\rco_icons.h'), $Out)
[RcoIcon]::Run($Rco, $Out)
