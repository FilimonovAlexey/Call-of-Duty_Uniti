"""Cut CC0 mechanical Foley recordings at action events. See Licenses/Credits.md."""
from io import BytesIO
from pathlib import Path
import zipfile
import numpy as np
import requests
import soundfile as sf

def get(name):
    path=Path('Work')/name
    if not path.exists():
        path.parent.mkdir(exist_ok=True)
        r=requests.get('https://opengameart.org/sites/default/files/'+name,timeout=30)
        r.raise_for_status()
        path.write_bytes(r.content)
    return path

def split(source,clips):
    x,hz=sf.read(source,always_2d=True)
    for name,start,end in clips:
        a=x[int(hz*start):int(hz*end)].mean(axis=1)
        a=a-a.mean()
        a[:90]*=np.linspace(0,1,90)
        a[-610:]*=np.linspace(1,0,610)
        sf.write('Assets/Resources/Sound/'+name+'.ogg',a*.89/max(abs(a)),hz)

split(get('assaultriflereload1_0.wav'),[('Release',.215,.51),('Seat',1.02,1.53)])
split(get('gunreload1.wav'),[('Drop',.04,.4),('Lock',1.2,1.57)])
split(get('shotguncock_0.wav'),[('Action',0,.421)])
with zipfile.ZipFile(get('shotgunsounds.zip')) as source:
    split(BytesIO(source.read('ShotgunSounds/Subsequent Shells.mp3')),[('Breech',.608,1.31)])
    split(BytesIO(source.read('ShotgunSounds/Rack.mp3')),[('Rack',.59,1.11)])
