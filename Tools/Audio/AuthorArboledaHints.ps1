param([string]$OutputRelative = 'ArtDirection/audio/Phase9Arboleda_v001')
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$destination = [IO.Path]::GetFullPath((Join-Path $projectRoot $OutputRelative))
if (-not $destination.StartsWith($projectRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Output must remain inside project' }
if (Test-Path -LiteralPath $destination) { throw 'Preserve existing voice generation; use a fresh candidate path' }
$inputPath = Join-Path $projectRoot 'ArtDirection/audio/Phase9ArboledaClues.json'
$spec = [IO.File]::ReadAllText($inputPath, [Text.Encoding]::UTF8) | ConvertFrom-Json
Add-Type -AssemblyName System.Speech
$synth = [System.Speech.Synthesis.SpeechSynthesizer]::new()
try {
    $voice = $synth.GetInstalledVoices() | Where-Object { $_.Enabled -and $_.VoiceInfo.Culture.Name -eq 'es-ES' } | Select-Object -First 1
    if ($null -eq $voice) { throw 'No installed local Spanish voice; no fallback download/service is authorized' }
    $synth.SelectVoice($voice.VoiceInfo.Name)
    $synth.Rate = -1
    $synth.Volume = 85
    $format = [System.Speech.AudioFormat.SpeechAudioFormatInfo]::new(22050,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)
    New-Item -ItemType Directory -Path $destination | Out-Null
    $files = @()
    foreach ($clue in $spec.clues) {
        $target = Join-Path $destination ($clue.id + '.wav')
        $synth.SetOutputToWaveFile($target,$format)
        $synth.Speak([string]$clue.text)
        $synth.SetOutputToNull()
        $files += @{ id=$clue.id; crossing=$clue.crossing; route=$clue.route; trueHint=$clue.trueHint; text=$clue.text; visualAudioAlternative=$clue.visualAudioAlternative; file=($OutputRelative.Replace('\','/')+'/'+$clue.id+'.wav'); bytes=(Get-Item -LiteralPath $target).Length; sha256=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant() }
    }
    $report = @{ utc=[DateTime]::UtcNow.ToString('O'); engine='Installed Windows System.Speech SAPI, local offline'; voice=$voice.VoiceInfo.Name; culture=$voice.VoiceInfo.Culture.Name; rate=-1; volume=85; sampleRate=22050; channels=1; bits=16; authority='F9 D1-C'; finalHumanVoiceApproval=$false; source='ArtDirection/audio/Phase9ArboledaClues.json'; files=$files }
    [IO.File]::WriteAllText((Join-Path $destination 'generation.json'),($report | ConvertTo-Json -Depth 9),[Text.UTF8Encoding]::new($false))
    [PSCustomObject]@{ Output=$OutputRelative; Voice=$voice.VoiceInfo.Name; Files=$files.Count; ExternalService=$false }
} finally { $synth.Dispose() }
