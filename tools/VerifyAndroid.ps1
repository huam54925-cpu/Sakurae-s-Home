param(
    [string]$AndroidPlayer='C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Data\PlaybackEngines\AndroidPlayer',
    [string]$BuildToolsVersion='36.0.0'
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$apk=Join-Path $root 'Builds\PinkCompanion-1.5.0.apk'
$report=Join-Path $root 'Audit\EveningApkCheck.txt'
$tools=Join-Path $AndroidPlayer "SDK\build-tools\$BuildToolsVersion"
$entry=Get-Item -LiteralPath $apk
$badging=& "$tools\aapt.exe" dump badging $apk
if ($LASTEXITCODE -ne 0) {throw 'aapt failed'}
$fields=$badging | Where-Object {$_ -match '^(package:|sdkVersion:|targetSdkVersion:|application-label:|native-code:|launchable-activity:)'}
if (!($fields -match "^package: name='com\.pinkcompanion\.sunroom' versionCode='18' versionName='1\.5\.0'") -or
    !($fields -match "^sdkVersion:'26'") -or !($fields -match "^native-code: 'arm64-v8a'") -or
    !($fields -match "^launchable-activity:")){throw 'Unexpected Android manifest'}
$signature=& "$AndroidPlayer\OpenJDK\bin\java.exe" -jar "$tools\lib\apksigner.jar" verify --verbose --print-certs $apk
if ($LASTEXITCODE -ne 0) {throw 'APK signature verification failed'}
if (!($signature -match 'certificate SHA-256 digest: 150311a5ccf83bb8e8e12b14973bd49dbf78a1baa7ae43737bd0fd2cd9e3ee6d')){throw 'Certificate does not match PinkCompanion-0.5.0-Refined.apk'}
& "$tools\zipalign.exe" -c -P 16 4 $apk
if ($LASTEXITCODE -ne 0) {throw 'APK alignment failed'}
$result=@'
from zipfile import ZipFile
import sys, re, struct
from pathlib import Path
root=Path(sys.argv[1]).resolve().parents[1]
with ZipFile(sys.argv[1]) as z:
    bad = z.testzip()
    if bad: raise RuntimeError("CRC " + bad)
    names = set(z.namelist())
    for n in ["lib/arm64-v8a/libil2cpp.so", "lib/arm64-v8a/libunity.so", "AndroidManifest.xml",
              "assets/NotoSerifSC-OFL.txt", "assets/LakeCredits.txt", "assets/lilToon-LICENSE.txt", "assets/lilToon-ThirdParty.txt", "assets/UniVRM-LICENSE.txt"]:
        if n not in names: raise RuntimeError("Missing " + n)
    print("ZIP CRC PASS, %d entries. ARM64 IL2CPP libraries and licenses present."%len(names))
    # Inspect class_defs, not just strings referring to a class or interface.
    def dex_classes(data):
        if not data.startswith(b"dex\n"): raise RuntimeError("Invalid DEX header")
        def u32(pos): return struct.unpack_from("<I",data,pos)[0]
        strings,types=u32(60),u32(68)
        count,start=u32(96),u32(100)
        for pos in range(start,start+32*count,32):
            index=u32(types+4*u32(pos))
            ptr=u32(strings+4*index)
            while data[ptr]&0x80: ptr+=1   # ULEB128 UTF-16 length
            yield data[ptr+1:data.index(b"\0",ptr+1)]
    required_classes={b"Lcom/pinkcompanion/travel/PhotoPicker;",b"Lcom/pinkcompanion/travel/PhotoPicker$Callback;"}
    required_classes.update({b"Lcom/pinkcompanion/words/WordPicker;",b"Lcom/pinkcompanion/words/WordPicker$Callback;",b"Lcom/pinkcompanion/words/PoemGallery;"})
    dexes=sorted(n for n in names if re.fullmatch(r"classes\d*\.dex",n))
    for n in dexes:
        required_classes.difference_update(dex_classes(z.read(n)))
    if required_classes: raise RuntimeError("Missing DEX definitions: "+str(sorted(required_classes)))
    print("PASS PhotoPicker, WordPicker, both callbacks and PoemGallery class definitions in %d DEX file(s)"%len(dexes))
    scenes={n.split("/")[-1].split(".")[0] for n in names if re.fullmatch(r"assets/bin/Data/level\d+(\.split\d+)?",n)}
    if scenes!={"level0"}: raise RuntimeError("Expected one home scene, got "+str(sorted(scenes)))
    print("PASS single packaged scene (level0)")
    def chunks(group):
        prefix="assets/bin/Data/"+group
        parts=sorted((n for n in names if n.startswith(prefix+".split")),key=lambda n:int(n.split(".split")[-1]))
        return parts or [prefix]
    def check(group, required, excluded=()):
        wanted=set(required)
        tail=b""
        for name in chunks(group):
            data=tail+z.read(name)
            for item in excluded:
                if item.encode() in data: raise RuntimeError("Unexpected asset " + item)
            wanted={s for s in wanted if s.encode() not in data}
            tail=data[-96:]
        if wanted: raise RuntimeError("Missing in %s: %s"%(group,sorted(wanted)))
        print("PASS "+group+"  "+", ".join(required))
    check("level0",["FridgeHinge","CupboardHinge","DiningChair","Sakura Lake","PetalGate","Lake03 shadow","RoseBath","Window light grading","Summer shadow","Winter shadow","Rose shadow","Yoga shadow","Petal shadow","Soft shadow"],["Chengyin shadow","Yayi shadow","Blush shadow"])
    check("level0",["Part01","Part12","Part25","Part26","Part41","Part53","Part55"],["Part38","Part44","Part49","Part50","Part51","Part52","Part54"])
    print("PASS original workstation, rolling chair, lamp, table and vase retained")
    check("Managed/Metadata/global-metadata.dat",["ToggleScheduleLock","ParkSuggestion","DrawPlan","SendToStop","WatchSofaScreen","GlassSettings","DesktopActive","StartEvening","StayUpLater","SeatStory","RainyLastTrain","MoonAquarium","BakeryMorning","ClearView"])
    check("globalgamemanagers.assets",["WardrobeURP","WardrobeForward","PinkOutline"])
    check("Managed/Metadata/global-metadata.dat",["home.foreground.seconds.v1","home.foreground.seconds.v2","home.care.v1","home.diary.v1","pink.leaves.120","com.pinkcompanion.words.WordPicker","com.pinkcompanion.words.PoemGallery","LakeDrift","_PinkWeather","_PinkSeason","TravelBackdrop","TravelDrift","com.pinkcompanion.travel.PhotoPicker"])
    def guid(path):
        return re.search(r"^guid: (\w+)",Path(str(path)+".meta").read_text(encoding="utf-8"),re.M).group(1)
    resources=root/"Assets/Resources"
    for title in ("RainyLastTrain","BakeryMorning","MoonAquarium"):
        film=resources/"TV"/(title+".mp4")
        if film.is_file():
            if film.read_bytes()!=(root/"Source"/film.name).read_bytes():
                raise RuntimeError("TV source and staged file differ: "+title)
            check(guid(film),[title])
    check(guid(resources/"Typography/SerifSC.ttf"),["SerifSC"])
    check(guid(resources/"Words/First.json"),["First","xf01","xf24"])
    check(guid(resources/"ParkDay.shader"),["Pink/Park Day"])
    check(guid(resources/"ParkSky.shader"),["Pink/Park Sky","_Clouds"])
    check(guid(resources/"ParkGarden.shader"),["Pink/Park Garden"])
    routes=root/"Assets/PinkParkSeasons/Data/ParkRoutes.json"
    if routes.read_bytes() not in b"".join(z.read(name) for name in chunks(guid(routes))):
        raise RuntimeError("Park course data differs from source")
    print("PASS park route data matches ParkRoutes.json")
    check(guid(root/"Assets/PinkParkSeasons/Resources/PinkParkSeasons/Park_Spring.prefab"),
          ["Seat_Picnic","Picnic_BasketLid","Run_00","Run_31","Dash_Start","Vend_Approach","Hop_Start"])
    check("Managed/Metadata/global-metadata.dat",["PinkParkSeasons/Park_Spring","ParkRun","ParkDash","ParkPicnic"])
    check(guid(resources/"LakeDrift.shader"),["Pink/Lake Drift","_PinkSeason"])
    check(guid(resources/"TravelBackdrop.shader"),["Pink/Travel Backdrop"])
    check(guid(resources/"TravelDrift.shader"),["Pink/Travel Drift"])
    for route in ("sakura_gate","seaside_train","sunflower","maple_path","snow_town"):
        for suffix in (".jpg","_thumb.png"):
            photo=resources/"Travel"/(route+suffix)
            check(guid(photo),[photo.stem])
    check("sharedassets0.assets",["Pink/Quilt","_QuiltBreath","_MealCentre","_WaveLeft","_Wake","_TapA","Lake03_11","Pink/Lake Ripples","Pink/Lake Shore","Pink/Lake Sky","_PinkSeason","Pink/Household Item","Pink/HomeScreen","SeaTrain_01","Phone_01","HandTowel_01","HairDryer_01","DeskLamp_01","Pillow_01","Toothbrush_01","ClothBag_01","BathTowel_01_Folded","Blanket_01_Draped","SoupNoodles_01","Pink/Wardrobe lilToon","Pink/Glints lilToon","Pink/Sunroom360","Pink/Bedroom","Pink/Apartment","Pink/Pom","_TouchState","_ClothMotion","Pom_L","Pom_R","Rest_Hem","Summer_11","Summer_13","Summer_16","Winter_11","Winter_13","Winter \u2022 pink knit","Soft \u2022 pink knit","Rose_3","Yoga_11","Petal_3","Soft_11","_HosierySheen","Soft_13","Pink/DayScreen","Pink/BathWater"],["Chengyin_3","Yayi_3","Blush_3"])
    # Unity converts the FLAC sources to streaming Vorbis AudioClips. Check
    # scene GUIDs and then the actual clip records and their payload bounds.
    tracks=list((root/"Assets/Audio").glob("*.flac"))
    if len(tracks)!=28: raise RuntimeError("Expected 28 FLAC sources, found %d"%len(tracks))
    scene=(root/"Assets/Scenes/PinkCompanionMain.unity").read_text(encoding="utf-8")
    playlist=re.search(r"^  tracks:\n((?:  - .*\n)+)",scene,re.M)
    bound=re.findall(r"fileID: 8300000, guid: (\w+)",playlist.group(1) if playlist else "")
    if sorted(bound)!=sorted(guid(t) for t in tracks):
        raise RuntimeError("Scene music references do not match 28 FLAC sources. Recreate the scene.")
    def unity_name(text):
        raw=text.encode("utf-8")
        return struct.pack("<I",len(raw))+raw+b"\0"*(-len(raw)%4)
    missing={unity_name(t.stem):t.stem for t in tracks}
    resource="sharedassets0.resource"
    capacity=sum(z.getinfo(n).file_size for n in chunks(resource))
    source_name=unity_name(resource)
    tail=b""
    for name in chunks("sharedassets0.assets"):
        data=tail+z.read(name)
        for match in re.finditer(re.escape(source_name),data):
            # Unity 6000.6 AudioClip has 32 bytes between m_Name and m_Source.
            start=match.start()-32
            if start<0 or match.end()+20>len(data): continue
            key=next((key for key in missing if data[start-len(key):start]==key),None)
            if not key: continue
            offset,size,codec=struct.unpack_from("<QQI",data,match.end())
            if struct.unpack_from("<I",data,start)[0]!=2 or codec!=1 or not size or offset+size>capacity:
                raise RuntimeError("Invalid streaming audio record "+missing[key])
            del missing[key]
        tail=data[-512:]
    if missing: raise RuntimeError("Missing packaged AudioClips: "+str(sorted(missing.values())))
    print("PASS 28 FLAC source bindings, 28 streaming Vorbis clips and payload bounds")
    # Check the rendered mesh itself, including the split between skin and stockings.
    source=(root/"Assets/Data/SeatedWinter.asset").read_text()
    indices=bytes.fromhex(re.search(r"m_IndexBuffer: ([a-fA-F0-9]+)",source).group(1))
    groups=re.findall(r"firstByte: (\d+)\s+indexCount: (\d+)",source)
    if len(groups)!=6: raise RuntimeError("Expected 6 winter submeshes")
    header=[struct.pack("<III",int(offset),int(count),0) for offset,count in groups]
    tail=b""
    for name in chunks("sharedassets0.assets"):
        block=tail+z.read(name)
        offset=block.find(indices)
        if offset>=0:
            start=block.rfind(header[0],0,offset)
            if start>=0 and all(block.startswith(h,start+48*i) for i,h in enumerate(header)):
                print("PASS Winter index buffer %d bytes and 6 submesh offsets match SeatedWinter.asset"%len(indices))
                break
        tail=block[-(len(indices)+65536):]
    else: raise RuntimeError("Could not match the winter submesh layout")
'@ | python -X utf8 - "$apk"
if ($LASTEXITCODE -ne 0) {throw 'Archive verification failed'}
$lines=@(
    "$($entry.Name)  $($entry.Length) bytes"
    $fields
    $signature | Where-Object {$_ -match '^Verified using|^Number of signers|^Signer #1 certificate (DN|SHA-256 digest)'}
    'zipalign -c -P 16 4 PASS'
    $result
    "SHA256 $((Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash)"
    'APK CHECK PASS'
)
$lines | Set-Content -LiteralPath $report -Encoding utf8
$lines
