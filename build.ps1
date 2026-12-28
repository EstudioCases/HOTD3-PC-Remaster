[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Payload,
    [Parameter(Mandatory=$true)][string]$Output,
    [switch]$Review
)
$ErrorActionPreference='Stop'
$blob=(Resolve-Path -LiteralPath $Payload).Path
$out=[IO.Path]::GetFullPath($Output)
if(Test-Path -LiteralPath $out){throw 'Use a fresh output file / Elige otro archivo de salida'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler=Join-Path $framework 'csc.exe'
$sha=(Get-FileHash -LiteralPath $blob -Algorithm SHA256).Hash.ToLowerInvariant()
$scratch=Join-Path ([IO.Path]::GetTempPath()) ('ecpc-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
$info=Join-Path $scratch 'BuildInfo.cs'
$icon=Join-Path $scratch 'EC.ico'
try{
    $code='namespace Cases.Patch { internal static class BuildInfo {public const string Digest="'+$sha+'";} }'
    [IO.File]::WriteAllText($info,$code,[Text.Encoding]::ASCII)
    # Convert the existing EC Play studio mark to the Windows application icon.
    Add-Type -AssemblyName System.Drawing
    $mark=[Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'src\estudio.png'))
    try{
        $ico=[IO.BinaryWriter]::new([IO.File]::Open($icon,[IO.FileMode]::CreateNew))
        try{
            $sizes=@(16,24,32,48,64,128,256)
            $ico.Write([uint16]0)
            $ico.Write([uint16]1)
            $ico.Write([uint16]$sizes.Count)
            $start=6+16*$sizes.Count
            $icons=New-Object 'System.Collections.Generic.List[byte[]]'
            foreach($n in $sizes){
                $mem=[IO.MemoryStream]::new()
                $img=[Drawing.Bitmap]::new($mark,[Drawing.Size]::new($n,$n))
                try{
                    $img.Save($mem,[Drawing.Imaging.ImageFormat]::Png)
                    $icons.Add($mem.ToArray())
                    $ico.Write([byte]($n%256))
                    $ico.Write([byte]($n%256))
                    $ico.Write([uint16]0)
                    $ico.Write([uint16]1)
                    $ico.Write([uint16]32)
                    $ico.Write([uint32]$mem.Length)
                    $ico.Write([uint32]$start)
                    $start+=$mem.Length
                }finally{
                    $img.Dispose()
                    $mem.Dispose()
                }
            }
            foreach($image in $icons){$ico.Write([byte[]]$image)}
        }finally{$ico.Dispose()}
    }finally{$mark.Dispose()}
    $flags=@('/nologo','/target:winexe','/platform:x64','/optimize+','/debug-','/codepage:65001','/warn:4','/warnaserror+',
        "/out:$out","/win32icon:$icon","/win32manifest:$PSScriptRoot\src\setup.manifest","/resource:$blob,EC.payload",
        '/r:System.dll','/r:System.Core.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.IO.Compression.dll',
        "/resource:$PSScriptRoot\docs\img\juego.png,es0","/resource:$PSScriptRoot\docs\img\game.png,en0",
        "/resource:$PSScriptRoot\docs\img\pausa_es.png,es1","/resource:$PSScriptRoot\docs\img\pause_en.png,en1",
        "/resource:$PSScriptRoot\docs\img\trofeos.png,es2","/resource:$PSScriptRoot\docs\img\trophies.png,en2")
    if($Review){$flags+='/define:REVIEW'}
    $files=@('Program.cs','Wizard.cs','Install.cs','LegacyDx.cs','Payload.cs','SafePath.cs','Textures.cs')|ForEach-Object {Join-Path $PSScriptRoot "src\$_"}
    & $compiler @flags @files $info
    if($LASTEXITCODE -ne 0){throw 'Build failed / Error de compilación'}
    Get-FileHash -LiteralPath $out -Algorithm SHA256
}finally{
    if(Test-Path -LiteralPath $info){Remove-Item -LiteralPath $info}
    if(Test-Path -LiteralPath $icon){Remove-Item -LiteralPath $icon}
    [IO.Directory]::Delete($scratch,$false)
}
