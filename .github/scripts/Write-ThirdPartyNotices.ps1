<#
.SYNOPSIS
Puts THIRD-PARTY-NOTICES.txt and licenses\ into a published folder.

.DESCRIPTION
The packages are read from the folder's own *.deps.json, so the list is what the package really carries (the runtime of a
self-contained one included). A package's own license and notice files are copied; one that ships none gets the standard text
of the license its nuspec names, from .github\licenses. The fonts and themes in data\ are listed with the license file that
sits next to them. Anything that can't be accounted for fails the build; a bundled font with no license file is only warned about.
#>
param(
	[Parameter(Mandatory)][string]$PublishDir,
	[string]$TextsDir = (Join-Path $PSScriptRoot '..\licenses')
)

$ErrorActionPreference = 'Stop'

$NoticesFileName = 'THIRD-PARTY-NOTICES.txt'
$LicensesFolderName = 'licenses'

# Every folder in data\fonts that ships must be here: Name, License (SPDX id when it is one, else $null) and LicenseFile
# (relative to the folder; $null when the font comes without one).
$Fonts = @{
	'fusion-pixel'   = @{ Name = 'Fusion Pixel Font'; License = 'OFL-1.1'; LicenseFile = 'OFL.txt'; Url = 'https://github.com/TakWolf/fusion-pixel-font' }
	'generale-mono'  = @{ Name = 'Generale Mono'; License = 'OFL-1.1'; LicenseFile = 'LICENSE.txt' }
	'jetbrains-mono' = @{ Name = 'JetBrains Mono'; License = 'OFL-1.1'; LicenseFile = 'OFL.txt'; Url = 'https://github.com/JetBrains/JetBrainsMono' }
	'racespace'      = @{ Name = 'Race Space'; LicenseFile = 'LICENSE.txt' }
	'roboto'         = @{ Name = 'Roboto'; License = 'Apache-2.0'; LicenseFile = 'LICENSE.txt' }
	'roboto-mono'    = @{ Name = 'Roboto Mono'; License = 'Apache-2.0'; LicenseFile = 'LICENSE.txt' }
}

# "Name/Version" of every package and runtime pack the published app carries.
function Get-DepsPackages {
	param([string]$Directory)

	$manifests = @(Get-ChildItem -LiteralPath $Directory -Filter '*.deps.json' -File)
	if (-not $manifests) { throw "No *.deps.json in $Directory" }

	$packages = @{}
	foreach ($manifest in $manifests) {
		$libraries = (Get-Content -LiteralPath $manifest.FullName -Raw | ConvertFrom-Json).libraries
		foreach ($library in $libraries.PSObject.Properties) {
			if ($library.Value.type -notin 'package', 'runtimepack') { continue }

			$name, $version = $library.Name -split '/'
			if ($library.Value.type -eq 'runtimepack') { $name = $name -replace '^runtimepack\.', '' }
			$packages["$name/$version"] = [pscustomobject]@{ Name = $name; Version = $version }
		}
	}

	$packages.Values | Sort-Object Name, Version
}

function Get-NuspecValue {
	param([xml]$Nuspec, [string]$Element)

	$node = $Nuspec.package.metadata.ChildNodes | Where-Object { $_.LocalName -eq $Element } | Select-Object -First 1
	if ($node -and $node.InnerText.Trim()) { $node.InnerText.Trim() }
}

function Get-CopyrightLine {
	param([string]$Path)

	Get-Content -LiteralPath $Path -Encoding utf8 | Where-Object { $_ -match '^Copyright\s+(\(c\)|©|\d)' } | Select-Object -First 1
}

$cache = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget\packages' }
$licensesDir = Join-Path $PublishDir $LicensesFolderName
New-Item -ItemType Directory -Path $licensesDir -Force | Out-Null

$notices = [System.Collections.Generic.List[string]]::new()
$notices.Add('Third-party components bundled with Turing Monitor. Each component is covered by its own license.')
$notices.Add('Turing Monitor itself is released under the MIT License, see LICENSE.')

foreach ($package in Get-DepsPackages -Directory $PublishDir) {
	$label = "$($package.Name) $($package.Version)"
	$packageDir = Join-Path $cache (Join-Path $package.Name.ToLowerInvariant() $package.Version.ToLowerInvariant())
	$nuspecPath = Join-Path $packageDir "$($package.Name.ToLowerInvariant()).nuspec"
	if (-not (Test-Path -LiteralPath $nuspecPath)) { throw "${label}: no package in $cache, so its license can't be copied." }

	$nuspec = [xml](Get-Content -LiteralPath $nuspecPath -Raw -Encoding utf8)
	$licenseNode = $nuspec.package.metadata.ChildNodes | Where-Object { $_.LocalName -eq 'license' } | Select-Object -First 1
	$expression = if ($licenseNode -and $licenseNode.type -eq 'expression') { $licenseNode.InnerText.Trim() }
	$own = @(Get-ChildItem -LiteralPath $packageDir -File | Where-Object { $_.Name -match 'license|notice' })
	$copyright = Get-NuspecValue $nuspec 'copyright'
	if (-not $copyright) { $copyright = "Authors: $(Get-NuspecValue $nuspec 'authors')" }

	$notices.Add('')
	$notices.Add($label)
	$notices.Add("  License: $(if ($expression) { $expression } else { 'see its license terms' })")
	$notices.Add("  $copyright")
	if ($url = Get-NuspecValue $nuspec 'projectUrl') { $notices.Add("  $url") }

	if ($own) {
		$target = Join-Path $licensesDir "$($package.Name)-$($package.Version)"
		New-Item -ItemType Directory -Path $target -Force | Out-Null
		Copy-Item -LiteralPath $own.FullName -Destination $target -Force
		$notices.Add("  Files: $LicensesFolderName/$($package.Name)-$($package.Version)/")
	}

	# A package with only a notice file still needs the license's text. One that names its terms only by address gets that address.
	if (-not ($own | Where-Object { $_.Name -like 'license*' })) {
		$text = if ($expression) { Join-Path $TextsDir "$expression.txt" }
		if ($text -and (Test-Path -LiteralPath $text)) {
			Copy-Item -LiteralPath $text -Destination $licensesDir -Force
			$notices.Add("  Text: $LicensesFolderName/$expression.txt")
		}
		elseif (-not $expression -and ($licenseUrl = Get-NuspecValue $nuspec 'licenseUrl')) {
			$notices.Add("  License terms: $licenseUrl")
		}
		else {
			throw "${label}: no license file and no text for '$(if ($expression) { $expression } else { '(none)' })' in $TextsDir."
		}
	}
}

$fontsDir = Join-Path $PublishDir 'data\fonts'
if (Test-Path -LiteralPath $fontsDir) {
	foreach ($folder in Get-ChildItem -LiteralPath $fontsDir -Directory | Sort-Object Name) {
		$font = $Fonts[$folder.Name]
		if (-not $font) { throw "data\fonts\$($folder.Name) ships but isn't in `$Fonts - add it with its license." }

		$notices.Add('')
		$notices.Add("$($font.Name) (data/fonts/$($folder.Name))")
		$notices.Add("  License: $(if ($font.License) { $font.License } elseif ($font.LicenseFile) { 'see its license file' } else { 'not stated, no license file ships with this font' })")
		if ($font.Url) { $notices.Add("  $($font.Url)") }

		if ($font.LicenseFile) {
			$licensePath = Join-Path $folder.FullName $font.LicenseFile
			if (-not (Test-Path -LiteralPath $licensePath)) { throw "$($font.Name): data\fonts\$($folder.Name)\$($font.LicenseFile) is missing." }
			if ($copyright = Get-CopyrightLine $licensePath) { $notices.Add("  $copyright") }
			$notices.Add("  Files: data/fonts/$($folder.Name)/$($font.LicenseFile)")
		}
		else {
			Write-Warning "$($font.Name): no license file ships with the font, so THIRD-PARTY-NOTICES.txt can't say under what terms it is used."
		}
	}
}

if (Test-Path -LiteralPath (Join-Path $PublishDir 'data\themes')) {
	$notices.Add('')
	$notices.Add('Themes (data/themes)')
	Copy-Item -LiteralPath (Join-Path $TextsDir 'GPL-3.0.txt') -Destination $licensesDir -Force
	$notices.Add('  License: GPL-3.0')
	$notices.Add('  Taken from the turing-smart-screen-python project; some themes carry their own Credits.md.')
	$notices.Add('  Modified by Sefinek in 2027: Digital_CPU_0.96Inch, Example_0.96Inch_Clock, NVIDIA, Terminal (fonts), LandscapeModernDevice35 (time format).')
	$notices.Add('  https://github.com/mathoudebine/turing-smart-screen-python')
	$notices.Add("  Text: $LicensesFolderName/GPL-3.0.txt")
}

Set-Content -LiteralPath (Join-Path $PublishDir $NoticesFileName) -Value $notices -Encoding utf8NoBOM
