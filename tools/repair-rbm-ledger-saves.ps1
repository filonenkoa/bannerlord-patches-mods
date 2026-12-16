<#
.SYNOPSIS
Repairs Bannerlord saves whose RBM Campaign finance/settlement history string
exceeds the save system's signed 16-bit entry length limit (32767 bytes).

.DESCRIPTION
RBM Campaign stores its finance history as comma-separated day columns in one
string per series. When the string becomes longer than 32767 UTF-8 bytes, the
save file writes a negative entry length and the game fails to load the save
with "Array dimensions exceeded supported range".

This script finds oversized string entries in the save's Strings archive,
replaces the oldest comma-separated columns with "-" until the UTF-8 string
length is at most -MaxBytes (default 30000), rebuilds the archive with valid
positive entry lengths, updates the metadata's predicted String size and
rewrites the compressed save. Other game data, objects, containers and the
newest history columns are left untouched.

The original save is backed up before it is replaced. The script refuses to
modify a save if the game is running and restores the backup if the repaired
file fails read-back verification.

.PARAMETER Path
One or more .sav files or directories containing .sav files. Defaults to the
current user's Mount and Blade II Bannerlord Game Saves folder.

.PARAMETER MaxBytes
Maximum UTF-8 byte length for the repaired history string. Must be between 64
and 32763. Defaults to 30000.

.PARAMETER BackupDirectory
Directory for original-save backups. By default a timestamped folder
"_RBMRepairBackup_YYYYMMDD_HHmmss" is created next to each repaired save.

.PARAMETER AllowGameRunning
Skip the check that refuses to run while Bannerlord is running. Use only for
repairing copies, never for saves the running game may write to.

.EXAMPLE
.\tools\repair-rbm-ledger-saves.ps1 -Path 'C:\Users\Alex\Documents\Mount and Blade II Bannerlord\Game Saves'

.EXAMPLE
.\tools\repair-rbm-ledger-saves.ps1 -Path '.\a4.sav', '.\a5.sav', '.\saveauto1.sav'
#>
param(
    [Parameter(Position = 0)]
    [string[]]$Path = @((Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Mount and Blade II Bannerlord\Game Saves')),

    [int]$MaxBytes = 30000,

    [string]$BackupDirectory = '',

    [switch]$AllowGameRunning
)

$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression

$script:DefaultMaxBytes = $MaxBytes
$script:Utf8 = [System.Text.Encoding]::UTF8

function Get-Int24([byte[]]$Bytes, [int]$Offset)
{
    if ($Bytes[$Offset] -eq 0xFF -and $Bytes[$Offset + 1] -eq 0xFF -and $Bytes[$Offset + 2] -eq 0xFF)
    {
        return -1
    }

    return [int]$Bytes[$Offset] -bor ([int]$Bytes[$Offset + 1] -shl 8) -bor ([int]$Bytes[$Offset + 2] -shl 16)
}

function Test-RbmHistoryColumnSeries([string]$Text)
{
    if ([string]::IsNullOrEmpty($Text))
    {
        return $false
    }

    $columns = $Text.Split([char]',')
    $nonDashColumns = 0

    foreach ($column in $columns)
    {
        if ($column -eq '-')
        {
            continue
        }

        $nonDashColumns++
        $tokens = $column.Split([char]';')
        if ($tokens.Length -eq 0)
        {
            return $false
        }

        foreach ($token in $tokens)
        {
            if ([string]::IsNullOrEmpty($token))
            {
                return $false
            }

            $eq = $token.LastIndexOf('=')
            if ($eq -le 0 -or $eq -ge ($token.Length - 1))
            {
                return $false
            }

            [int]$parsed = 0
            if (-not [int]::TryParse($token.Substring($eq + 1), [ref]$parsed))
            {
                return $false
            }
        }
    }

    return $nonDashColumns -gt 0
}

function Get-TrimmedHistoryString([string]$Text, [int]$LimitBytes)
{
    if ([string]::IsNullOrEmpty($Text))
    {
        return $Text
    }

    $totalBytes = $script:Utf8.GetByteCount($Text)
    if ($totalBytes -le $LimitBytes)
    {
        return $Text
    }

    $columns = $Text.Split([char]',')
    for ($i = 0; $i -lt $columns.Length -and $totalBytes -gt $LimitBytes; $i++)
    {
        if ($columns[$i] -eq '-')
        {
            continue
        }

        $columnBytes = $script:Utf8.GetByteCount($columns[$i])
        $columns[$i] = '-'
        $totalBytes -= ($columnBytes - 1)
    }

    return ($columns -join ',')
}

function Open-SaveArchive([byte[]]$FileBytes, [string]$FilePath)
{
    if ($FileBytes.Length -lt 8)
    {
        throw "File is too short to be a Bannerlord save: $FilePath"
    }

    $metaLength = [BitConverter]::ToInt32($FileBytes, 0)
    if ($metaLength -le 0 -or (4 + $metaLength) -ge $FileBytes.Length)
    {
        throw "Invalid metadata length $metaLength in $FilePath"
    }

    $metaEnd = 4 + $metaLength
    $metaText = $script:Utf8.GetString($FileBytes, 4, $metaLength)
    $compressedLength = $FileBytes.Length - $metaEnd

    $inputStream = New-Object System.IO.MemoryStream($FileBytes, $metaEnd, $compressedLength, $false)
    $deflate = New-Object System.IO.Compression.DeflateStream($inputStream, [System.IO.Compression.CompressionMode]::Decompress)
    $output = New-Object System.IO.MemoryStream
    try
    {
        $deflate.CopyTo($output)
    }
    finally
    {
        $deflate.Dispose()
        $inputStream.Dispose()
    }

    $data = $output.ToArray()
    $output.Dispose()

    if ($data.Length -lt 16)
    {
        throw "Decompressed save data is too short: $FilePath"
    }

    $p = 0
    $headerLength = [BitConverter]::ToInt32($data, $p)
    $p += 4
    if ($headerLength -lt 0 -or $p + $headerLength -gt $data.Length)
    {
        throw "Invalid header length $headerLength in $FilePath"
    }
    $p += $headerLength

    $objectCount = [BitConverter]::ToInt32($data, $p)
    $p += 4
    if ($objectCount -lt 0 -or $objectCount -gt 10000000)
    {
        throw "Invalid object count $objectCount in $FilePath"
    }
    for ($i = 0; $i -lt $objectCount; $i++)
    {
        if ($p + 4 -gt $data.Length) { throw "Truncated object length at index $i in $FilePath" }
        $length = [BitConverter]::ToInt32($data, $p)
        $p += 4
        if ($length -lt 0 -or $p + $length -gt $data.Length) { throw "Invalid object length $length at index $i in $FilePath" }
        $p += $length
    }

    $containerCount = [BitConverter]::ToInt32($data, $p)
    $p += 4
    if ($containerCount -lt 0 -or $containerCount -gt 10000000)
    {
        throw "Invalid container count $containerCount in $FilePath"
    }
    for ($i = 0; $i -lt $containerCount; $i++)
    {
        if ($p + 4 -gt $data.Length) { throw "Truncated container length at index $i in $FilePath" }
        $length = [BitConverter]::ToInt32($data, $p)
        $p += 4
        if ($length -lt 0 -or $p + $length -gt $data.Length) { throw "Invalid container length $length at index $i in $FilePath" }
        $p += $length
    }

    $stringLengthOffset = $p
    if ($p + 4 -gt $data.Length) { throw "Missing strings length in $FilePath" }
    $stringLength = [BitConverter]::ToInt32($data, $p)
    $p += 4
    $stringOffset = $p
    if ($stringLength -lt 0 -or $p + $stringLength -ne $data.Length)
    {
        throw "Invalid strings block length $stringLength in $FilePath (expected $($data.Length - $p) trailing bytes, parsed end $p)"
    }

    return [pscustomobject]@{
        MetaText = $metaText
        Data = $data
        StringLengthOffset = $stringLengthOffset
        StringOffset = $stringOffset
        StringLength = $stringLength
        Strings = $null
    }
}

function Read-StringsArchiveInfo([byte[]]$Strings, [string]$FilePath)
{
    if ($Strings.Length -lt 8)
    {
        throw "Strings archive is too short in $FilePath"
    }

    $readerStream = New-Object System.IO.MemoryStream($Strings, $false)
    $reader = New-Object System.IO.BinaryReader($readerStream)
    try
    {
        $folderCount = $reader.ReadInt32()
        if ($folderCount -lt 0 -or ($folderCount * 10) -gt ($Strings.Length - 8))
        {
            throw "Invalid folder count $folderCount in strings archive of $FilePath"
        }

        $folderBytes = $reader.ReadBytes($folderCount * 10)
        if ($folderBytes.Length -ne ($folderCount * 10))
        {
            throw "Truncated folder table in strings archive of $FilePath"
        }

        $entryCount = $reader.ReadInt32()
        if ($entryCount -lt 0 -or $entryCount -gt 10000000)
        {
            throw "Invalid entry count $entryCount in strings archive of $FilePath"
        }

        $headerOffsets = New-Object 'int[]' $entryCount
        $dataOffsets = New-Object 'int[]' $entryCount
        $dataLengths = New-Object 'int[]' $entryCount
        $oversizedIds = New-Object 'System.Collections.Generic.List[int]'

        for ($i = 0; $i -lt $entryCount; $i++)
        {
            $headerOffset = [int]$readerStream.Position
            if ($headerOffset + 9 -gt $Strings.Length)
            {
                throw "Truncated entry header at index $i in strings archive of $FilePath"
            }

            $header = $reader.ReadBytes(7)
            $rawLength = $reader.ReadInt16()
            $dataOffset = [int]$readerStream.Position
            $headerOffsets[$i] = $headerOffset
            $dataOffsets[$i] = $dataOffset

            if ($rawLength -ge 0)
            {
                $dataLengths[$i] = $rawLength
                if ($dataOffset + $rawLength -gt $Strings.Length)
                {
                    throw "Entry $i length $rawLength runs past the end of the strings archive in $FilePath"
                }
                $readerStream.Position = $dataOffset + $rawLength
            }
            else
            {
                $extension = $header[6]
                if ($extension -ne 10)
                {
                    throw "Entry $i has a negative length and extension $extension (expected Txt=10) in $FilePath; refusing to repair an unknown archive layout"
                }
                if ($dataOffset + 4 -gt $Strings.Length)
                {
                    throw "Oversized entry $i has no readable inner string length in $FilePath"
                }

                $innerLength = [BitConverter]::ToInt32($Strings, $dataOffset)
                $dataLength = 4 + $innerLength
                if ($innerLength -lt 0 -or $dataOffset + $dataLength -gt $Strings.Length)
                {
                    throw "Oversized entry $i inner length $innerLength runs past the strings archive in $FilePath"
                }

                $dataLengths[$i] = $dataLength
                $oversizedIds.Add($i)
                $readerStream.Position = $dataOffset + $dataLength
            }
        }

        if ($readerStream.Position -ne $Strings.Length)
        {
            throw "Strings archive has $($Strings.Length - $readerStream.Position) trailing bytes after $entryCount entries in $FilePath"
        }

        return [pscustomobject]@{
            FolderCount = $folderCount
            FolderBytes = $folderBytes
            EntryCount = $entryCount
            HeaderOffsets = $headerOffsets
            DataOffsets = $dataOffsets
            DataLengths = $dataLengths
            OversizedIds = $oversizedIds
        }
    }
    finally
    {
        $reader.Dispose()
        $readerStream.Dispose()
    }
}

function Build-StringsArchive([byte[]]$OriginalStrings, [object]$ArchiveInfo, [hashtable]$Replacements)
{
    $stream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($stream)
    try
    {
        $writer.Write([int]$ArchiveInfo.FolderCount)
        $writer.Write($ArchiveInfo.FolderBytes)
        $writer.Write([int]$ArchiveInfo.EntryCount)

        for ($i = 0; $i -lt $ArchiveInfo.EntryCount; $i++)
        {
            $writer.Write($OriginalStrings, $ArchiveInfo.HeaderOffsets[$i], 7)

            if ($Replacements.ContainsKey($i))
            {
                $replacement = [byte[]]$Replacements[$i]
                $length = $replacement.Length
                if ($length -lt 0 -or $length -gt 32767)
                {
                    throw "Replacement data for entry $i is $length bytes; cannot encode as a positive 16-bit save entry length"
                }
                $writer.Write([int16]$length)
                $writer.Write($replacement)
            }
            else
            {
                $length = $ArchiveInfo.DataLengths[$i]
                if ($length -lt 0 -or $length -gt 32767)
                {
                    throw "Entry $i length $length cannot be encoded as a positive 16-bit save entry length"
                }
                $writer.Write([int16]$length)
                $writer.Write($OriginalStrings, $ArchiveInfo.DataOffsets[$i], $length)
            }
        }

        $writer.Flush()
        return $stream.ToArray()
    }
    finally
    {
        $writer.Dispose()
        $stream.Dispose()
    }
}

function Build-RepairedSaveBytes([object]$ArchiveData, [byte[]]$NewStrings, [int]$NewStringLength)
{
    $newDataStream = New-Object System.IO.MemoryStream
    $newDataStream.Write($ArchiveData.Data, 0, $ArchiveData.StringLengthOffset)
    $lengthBytes = [BitConverter]::GetBytes([int]$NewStringLength)
    $newDataStream.Write($lengthBytes, 0, 4)
    $newDataStream.Write($NewStrings, 0, $NewStrings.Length)
    $newData = $newDataStream.ToArray()
    $newDataStream.Dispose()

    $compressedStream = New-Object System.IO.MemoryStream
    $deflate = New-Object System.IO.Compression.DeflateStream($compressedStream, [System.IO.Compression.CompressionLevel]::Fastest, $true)
    try
    {
        $deflate.Write($newData, 0, $newData.Length)
    }
    finally
    {
        $deflate.Dispose()
    }
    $compressed = $compressedStream.ToArray()
    $compressedStream.Dispose()

    $metaText = $ArchiveData.MetaText
    $pattern = '("SavePredictedSizes"\s*:\s*"[^"]*?str=)(\d+)'
    $newMetaText = [regex]::Replace($metaText, $pattern, ('${1}' + $NewStringLength))
    $newMetaBytes = $script:Utf8.GetBytes($newMetaText)

    $outStream = New-Object System.IO.MemoryStream
    $metaLengthBytes = [BitConverter]::GetBytes([int]$newMetaBytes.Length)
    $outStream.Write($metaLengthBytes, 0, 4)
    $outStream.Write($newMetaBytes, 0, $newMetaBytes.Length)
    $outStream.Write($compressed, 0, $compressed.Length)
    $result = $outStream.ToArray()
    $outStream.Dispose()
    return $result
}

function Test-RepairedSave([string]$FilePath)
{
    $bytes = [System.IO.File]::ReadAllBytes($FilePath)
    $archiveData = Open-SaveArchive -FileBytes $bytes -FilePath $FilePath
    $strings = New-Object byte[] $archiveData.StringLength
    [Buffer]::BlockCopy($archiveData.Data, $archiveData.StringOffset, $strings, 0, $archiveData.StringLength)
    $info = Read-StringsArchiveInfo -Strings $strings -FilePath $FilePath
    if ($info.OversizedIds.Count -ne 0)
    {
        throw "Read-back check found $($info.OversizedIds.Count) oversized entry(ies) in $FilePath"
    }
    return $info
}

function Repair-SaveFile([System.IO.FileInfo]$SaveFile, [string]$ExplicitBackupDirectory, [string]$Timestamp)
{
    $savePath = $SaveFile.FullName
    $originalBytes = [System.IO.File]::ReadAllBytes($savePath)
    $originalHash = (Get-FileHash -LiteralPath $savePath -Algorithm SHA256).Hash

    $archiveData = Open-SaveArchive -FileBytes $originalBytes -FilePath $savePath
    $strings = New-Object byte[] $archiveData.StringLength
    [Buffer]::BlockCopy($archiveData.Data, $archiveData.StringOffset, $strings, 0, $archiveData.StringLength)
    $info = Read-StringsArchiveInfo -Strings $strings -FilePath $savePath

    $result = [pscustomobject]@{
        File = $savePath
        Status = 'OK'
        RepairedEntries = 0
        Backup = $null
        Message = 'no oversized string entries'
    }

    if ($info.OversizedIds.Count -eq 0)
    {
        return $result
    }

    $replacements = @{}
    foreach ($entryIndex in $info.OversizedIds)
    {
        $dataOffset = $info.DataOffsets[$entryIndex]
        $innerLength = [BitConverter]::ToInt32($strings, $dataOffset)
        $text = $script:Utf8.GetString($strings, $dataOffset + 4, $innerLength)

        if (-not (Test-RbmHistoryColumnSeries -Text $text))
        {
            throw "Oversized entry $entryIndex is not a recognized RBM ledger column series; refusing to modify $savePath"
        }

        $trimmed = Get-TrimmedHistoryString -Text $text -LimitBytes $script:DefaultMaxBytes
        $newTextBytes = $script:Utf8.GetBytes($trimmed)
        if ($newTextBytes.Length -gt $script:DefaultMaxBytes)
        {
            throw "Trimmed history for entry $entryIndex is still $($newTextBytes.Length) bytes (limit $($script:DefaultMaxBytes)); refusing to modify $savePath"
        }

        $replacement = New-Object byte[] (4 + $newTextBytes.Length)
        $innerLengthBytes = [BitConverter]::GetBytes([int]$newTextBytes.Length)
        [Buffer]::BlockCopy($innerLengthBytes, 0, $replacement, 0, 4)
        [Buffer]::BlockCopy($newTextBytes, 0, $replacement, 4, $newTextBytes.Length)
        if ($replacement.Length -gt 32767)
        {
            throw "Replacement entry $entryIndex is $($replacement.Length) bytes; cannot fit a 16-bit save entry length"
        }

        $replacements[$entryIndex] = $replacement
        Write-Host ("  entry {0}: {1} -> {2} UTF-8 bytes, {3} columns" -f $entryIndex, $innerLength, $newTextBytes.Length, $text.Split([char]',').Length)
    }

    $newStrings = Build-StringsArchive -OriginalStrings $strings -ArchiveInfo $info -Replacements $replacements
    if ($newStrings.Length -gt 2147483647)
    {
        throw "Repaired strings archive is too large"
    }

    $newBytes = Build-RepairedSaveBytes -ArchiveData $archiveData -NewStrings $newStrings -NewStringLength $newStrings.Length

    if ([string]::IsNullOrEmpty($ExplicitBackupDirectory))
    {
        $backupDir = Join-Path (Split-Path -Parent $savePath) ("_RBMRepairBackup_" + $Timestamp)
    }
    else
    {
        $backupDir = $ExplicitBackupDirectory
    }

    [System.IO.Directory]::CreateDirectory($backupDir) | Out-Null
    $backupPath = Join-Path $backupDir ($SaveFile.Name)
    if (Test-Path -LiteralPath $backupPath)
    {
        $backupPath = Join-Path $backupDir ($SaveFile.BaseName + "_" + $Timestamp + $SaveFile.Extension)
    }
    [System.IO.File]::Copy($savePath, $backupPath, $false)
    $backupHash = (Get-FileHash -LiteralPath $backupPath -Algorithm SHA256).Hash
    if ($backupHash -ne $originalHash)
    {
        throw "Backup verification failed for $savePath; original save was not modified"
    }

    $tempPath = $savePath + '.repairing-' + $PID + '.tmp'
    try
    {
        [System.IO.File]::WriteAllBytes($tempPath, $newBytes)
        Move-Item -LiteralPath $tempPath -Destination $savePath -Force
        try
        {
            $null = Test-RepairedSave -FilePath $savePath
        }
        catch
        {
            Copy-Item -LiteralPath $backupPath -Destination $savePath -Force
            throw "Read-back verification failed; restored original save from $backupPath. Detail: $($_.Exception.Message)"
        }
    }
    finally
    {
        if (Test-Path -LiteralPath $tempPath)
        {
            Remove-Item -LiteralPath $tempPath -Force -ErrorAction SilentlyContinue
        }
    }

    $result.Status = 'REPAIRED'
    $result.RepairedEntries = $replacements.Count
    $result.Backup = $backupPath
    $result.Message = "new strings block $($newStrings.Length) bytes"
    return $result
}

try
{
    if ($MaxBytes -lt 64 -or $MaxBytes -gt 32763)
    {
        throw "-MaxBytes must be between 64 and 32763 (the save format allows at most 32763 UTF-8 string bytes)."
    }

    if (-not $AllowGameRunning)
    {
        $running = Get-Process -Name Bannerlord -ErrorAction SilentlyContinue
        if ($null -ne $running)
        {
            throw "Mount & Blade II Bannerlord is running. Close the game before repairing saves."
        }
    }

    $resolvedFiles = New-Object System.Collections.Generic.List[System.IO.FileInfo]
    foreach ($item in $Path)
    {
        if (-not (Test-Path -LiteralPath $item))
        {
            throw "Path not found: $item"
        }

        if ((Get-Item -LiteralPath $item).PSIsContainer)
        {
            foreach ($file in (Get-ChildItem -LiteralPath $item -File -Filter '*.sav' | Sort-Object Name))
            {
                $resolvedFiles.Add($file)
            }
        }
        else
        {
            $resolvedFiles.Add((Get-Item -LiteralPath $item))
        }
    }

    if ($resolvedFiles.Count -eq 0)
    {
        throw "No .sav files found in the specified path(s)."
    }

    $timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
    $repaired = 0
    $skipped = 0
    $failed = 0

    foreach ($file in $resolvedFiles)
    {
        Write-Host ("Checking {0}..." -f $file.FullName)
        try
        {
            $outcome = Repair-SaveFile -SaveFile $file -ExplicitBackupDirectory $BackupDirectory -Timestamp $timestamp
            if ($outcome.Status -eq 'REPAIRED')
            {
                $repaired++
                Write-Host ("  REPAIRED: {0}; backup: {1}" -f $outcome.Message, $outcome.Backup) -ForegroundColor Green
            }
            else
            {
                $skipped++
                Write-Host ("  OK: {0}" -f $outcome.Message)
            }
        }
        catch
        {
            $failed++
            Write-Host ("  FAILED: {0}" -f $_.Exception.Message) -ForegroundColor Red
        }
    }

    Write-Host ""
    Write-Host ("Done. repaired={0} ok={1} failed={2}" -f $repaired, $skipped, $failed)
    if ($failed -gt 0)
    {
        exit 1
    }
    exit 0
}
catch
{
    Write-Host ("ERROR: {0}" -f $_.Exception.Message) -ForegroundColor Red
    exit 1
}
