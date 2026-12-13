# Помечает сгенерированные *_n.png как Normal Map (linear) в метаданных Unity.
# Иначе Unity импортирует карту нормалей как обычную sRGB-текстуру, и освещение врёт.
# Запуск: powershell -ExecutionPolicy Bypass -File Tools\fix_normal_metas.ps1
# Шаблон берётся у любой обычной PNG-текстуры в той же папке (мета уже создана Unity).
$ErrorActionPreference = 'Stop'

$root = Join-Path $PSScriptRoot '..\Assets\Resources\Textures'
$folders = @('Character', 'Terrain', 'Props')

function New-Guid32([string]$name)
{
    $md5 = [System.Security.Cryptography.MD5]::Create()
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($name)
    $hash = $md5.ComputeHash($bytes)
    return ([System.BitConverter]::ToString($hash) -replace '-', '').ToLowerInvariant()
}

$updated = 0
foreach ($dir in $folders)
{
    $folder = Join-Path $root $dir
    if (-not (Test-Path $folder)) { continue }

    $template = Get-ChildItem $folder -Filter '*.png.meta' |
        Where-Object { $_.Name -notlike '*_n.png.meta' } |
        Select-Object -First 1
    if (-not $template) { continue }
    $templateText = [System.IO.File]::ReadAllText($template.FullName)

    Get-ChildItem $folder -Filter '*_n.png' | ForEach-Object {
        $guid = New-Guid32 $_.Name
        $text = $templateText -replace 'guid: [0-9a-f]{32}', "guid: $guid"
        $text = $text -replace 'sRGBTexture: 1', 'sRGBTexture: 0'
        $text = $text -replace 'textureType: 0', 'textureType: 1'
        $text = $text -replace 'textureShape: 1', 'textureShape: 1'
        $metaPath = "$($_.FullName).meta"
        [System.IO.File]::WriteAllText($metaPath, $text, (New-Object System.Text.UTF8Encoding($false)))
        $updated++
        "$($_.Name).meta -> NormalMap"
    }
}

"обновлено мет: $updated"
