param(
    [string]$InputFolder=(Join-Path $HOME 'Downloads'),
    [string]$FFmpeg='ffmpeg'
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$films=@(
    @{name='BakeryMorning'; id='dc0571aa'; blend=20},
    @{name='RainyLastTrain'; id='68e08be4'; blend=10},
    @{name='MoonAquarium'; id='1c1785a2'; blend=13}
)
$folder=Join-Path $root 'Assets\Resources\TV'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
foreach($film in $films){
    $name=$film.name
    $inputFile=Join-Path $InputFolder ('gemini_generated_video_'+$film.id+'.mp4')
    $outputFile=Join-Path $root ('Source\'+$name+'.mp4')
    if(!(Test-Path -LiteralPath $inputFile)){throw "Missing $inputFile"}
    # All three original clips contain exactly 240 frames at 24 fps. Place
    # the wrap between two consecutive frames, dissolve inside the video.
    $k=$film.blend
    $cut=240-$k
    $graph="[0:v]split=3[a][b][c];[a]trim=start_frame=$k"+":end_frame=$cut,setpts=PTS-STARTPTS[body];"+
        "[b]trim=start_frame=$cut"+":end_frame=240,setpts=PTS-STARTPTS[tail];"+
        "[c]trim=end_frame=$k,setpts=PTS-STARTPTS[head];"+
        "[tail][head]blend=all_expr='A*(1-N/$k)+B*N/$k'[wrap];[body][wrap]concat=n=2:v=1:a=0[out]"
    & $FFmpeg -nostdin -v error -y -threads 3 -i $inputFile -filter_complex_threads 2 -filter_complex $graph -map '[out]' -an -sn -dn -c:v libx264 -threads 4 -preset fast -pix_fmt yuv420p -crf 17 -profile:v high -level 3.1 -bf 0 -g 48 -movflags +faststart -map_metadata -1 $outputFile
    if($LASTEXITCODE -ne 0){throw "Transcode failed for $name"}
    $stats=& $FFmpeg -nostdin -v error -xerror -threads 3 -i $outputFile -progress pipe:1 -f null -
    if($LASTEXITCODE -ne 0 -or $stats -notcontains "frame=$cut"){throw "Decode failed for $name"}
    Copy-Item -LiteralPath $outputFile -Destination $folder -Force
    Write-Output "$name $cut frames, silent, decoded"
}