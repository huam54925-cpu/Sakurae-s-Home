"""Stage the local FLAC library, preserving the first 12 serialized clip ids."""
import hashlib
from pathlib import Path
import shutil
import sys

root = Path(__file__).resolve().parents[1]
folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path.home() / 'Music'
out = root / 'Assets/Audio'
library = [
    ('Sunroom', 'Summer'), ('Bedroom', 'Innocent'), ('Story', '风之甬道'),
    ('Lounge', 'il porco rosso'), ('Kitchen', "Kiki's Delivery Service"), ('Rest', '那个夏天'),
    ('Sunroom2', 'My Neighbour TOTORO'), ('Bedroom2', 'HANA-BI'), ('Story2', 'Fantasia'),
    ('Lounge2', '生辰'), ('Kitchen2', '天人的音乐'), ('Rest2', 'Ballade'),
    ('Spring', '春天'), ('SilentLove', '沉默的爱'), ('AshitakaSan', 'Ashitaka and San'),
    ('MerryGoRound', '人生的旋转木马'), ('Ponyo', 'Ponyo on the Cliff by the Sea'), ('Nostalgia', '乡愁'),
    ('EastWind', '东风'), ('AngelsSpring', '天使的春天'), ('Mononoke', 'PRINCESS MONONOKE'),
    ('OldMovie', '怀旧电影'), ('KidsReturn', 'KIDS RETURN'), ('Departures', 'Departures'),
    ('WindOfLife', '生命之风'), ('WaterTraveller', 'Water Traveller'), ('Asia', '梦游亚细亚'), ('Madness', 'Madness'),
]

def sha(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()

def stage():
    out.mkdir(exist_ok=True)
    pool = list(folder.glob('*.flac'))
    manifest = []
    for stem, title in library:
        matches = [p for p in pool if p.stem.split(' - ',1)[-1].split(' (',1)[0].split(' [',1)[0] == title]
        if len(matches)!=1:
            raise ValueError(f'Expected one local recording for {title!r}')
        src = matches[0]
        dst = out / (stem + '.flac')
        digest = sha(src)
        if not dst.exists():
            shutil.copyfile(src,dst)
        if sha(dst) != digest:
            raise ValueError(f'Local clip and delivered file differ: {dst}')
        manifest.append(f'{digest}  {dst.relative_to(root).as_posix()}')
    assert len(set(line[:64] for line in manifest))==len(library)==28
    (root/'Audit').mkdir(exist_ok=True)
    (root/'Audit/MusicInputs.sha256').write_text('\n'.join(manifest)+'\n',encoding='ascii')
    print(f'{len(manifest)} distinct FLAC sources verified. Originals were left in place.')

if __name__ == '__main__':
    stage()
