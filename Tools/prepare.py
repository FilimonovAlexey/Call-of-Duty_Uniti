"""Prepare fonts, PBR sources and layered game audio from the cached downloads."""
from fetch import work, sounds, props, textures, fonts, Path, marine_props
import zipfile
from shutil import copyfile
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
import io, numpy as np, soundfile as sf
from scipy import signal

art=Path('Assets/Art')
res=Path('Assets/Resources')
audio=res/'Sound'
audio.mkdir(parents=True, exist_ok=True)
legal=Path('Licenses')
legal.mkdir(exist_ok=True)
for family,key,w in [('oswald','Heading',650),('inter','Body',590),('ibmplexmono','Mono',500)]:
    src=work/family/fonts[family]
    if family!='ibmplexmono':
        f=TTFont(src)
        inst={a.axisTag:a.defaultValue for a in f['fvar'].axes}
        inst['wght']=w
        instantiateVariableFont(f,inst,inplace=True)
        f.save(res/(key+'.ttf'))
    else:copyfile(src,res/(key+'.ttf'))
    copyfile(src.parent/'OFL.txt',legal/(family+'-OFL.txt'))

for name in list(textures)+props+marine_props:

    for tag,part in [('Diffuse','diff'),('nor_gl','nor_gl'),('arm','arm')]:
        src=next((work/name/'textures').glob('*_'+part+'_*.jpg')) if name in props+marine_props else work/name/(tag+'.jpg')
        copyfile(src,art/(name+'_'+part+'.jpg'))
clips={}
for n in sounds:
    z=zipfile.ZipFile(work/(n+'.zip'))
    for file in z.namelist():
        if file.endswith('.ogg'): clips[Path(file).stem]=z.read(file)
for n in ['footstep_concrete_00'+str(i) for i in range(4)]+['impactMetal_light_001','impactMetal_medium_002','impactMetal_heavy_003','impactPlate_light_003','impactPunch_heavy_001','confirmation_002','switch_004','glitch_003','forceField_001','computerNoise_001','impactMetal_003','engineCircular_001','explosionCrunch_001','lowFrequency_explosion_000','error_006','click_002']:
    (audio/(n+'.ogg')).write_bytes(clips[n])
sr=44100
rand=np.random.default_rng(803)
def save(name,s,peak=.92):
    sf.write(audio/(name+('.wav' if len(s)>sr else '.ogg')),np.float32(s*(peak/np.max(np.abs(s)))),sr)
def tone(sec):
    return np.arange(round(sec*sr))/sr
def noise(t,low,high):
    a=signal.sosfilt(signal.butter(3,(low,high),'bandpass',fs=sr,output='sos'),rand.normal(size=t.shape))
    return a/a.std()
def mix(into,source,offset,level=1):
    p=round(offset*sr)
    a=source[:len(into)-p]
    into[p:p+len(a)]+=a*level

# Muzzle blast, action and stereo reflections from the steel walls.
for kind in range(3):
    t=tone(.65)
    body=noise(t,100,560)*np.exp(-t*22)*.81+noise(t,800,10800)*np.exp(-t*79)*1.22
    body+=np.sin(6.28*(t*(78+kind*17)+2.8*(1-np.exp(-t*126))))*np.exp(-t*30)
    body+=noise(t,60,125)*np.exp(-t*15)*.4
    rattle,r=sf.read(io.BytesIO(clips['impactMetal_light_001']))
    if rattle.ndim>1:rattle=rattle.mean(axis=1)
    mix(body,signal.resample(rattle,int(len(rattle)*sr/r)),.038,.55)
    channels=[]
    for ch in range(2):
        out=body.copy()
        for tm,gain in [(.031,.22),(.087,.14),(.144,.09),(.25,.04)]:
            mix(out,body,tm+rand.uniform(0,.008),gain)
        out+=noise(t,180,1500)*np.exp(-t*8)*.114
        channels.append(np.tanh(out*1.7))
    save('shot'+str(kind),np.array(channels).T)

# Seamless wind/surf bed, rotor throb and a musical tension loop.
t=tone(24)
swell=.42+.21*np.sin(t*6.28/8)+.16*np.sin(t*6.28/4.8)
breeze=noise(t,48,260)*.15
def loop(x):
    width=int(sr*.1)
    x[:width]*=np.linspace(0,1,width)
    x[-width:]*=np.linspace(1,0,width)
    return x
save('Surf',np.stack([loop(breeze+noise(t,300,2400)*(.08+.18*swell)+noise(t,55,460)*swell*.61+noise(t,1000,5200)*swell**2*.12) for _ in range(2)],axis=1))
t=tone(4)
save('Rotor',loop((.25+.75*(.5+.5*np.cos(6.28*14*t))**4)*(noise(t,44,235)+.27*noise(t,200,2100))+np.sin(6.28*56*t)*.23))
t=tone(32)
def sine(x):return np.sin(2*np.pi*x)
drone=np.zeros_like(t)
pulses=np.zeros_like(t)
for beat in range(64):
    q=tone(2)
    f=[36.708,36.708,32.703,43.653,36.708,36.708,48.999,32.703][beat//8]
    b=sine(f*q+.22*sine(.5*q))+.48*sine(f*2*q)+.27*sine(f*3*q)+.18*sine(f*4.01*q)
    mix(drone,b*np.exp(-4*q)*(1-np.exp(-40*q)),beat*.5,.6 if beat%4==0 else .32)
    for off in [0,.25,.375]:
        mix(pulses,(sine(q*54+1.7*(1-np.exp(-q*57)))+.32*noise(q,100,1300))*np.exp(-q*17),beat*.5+off,.65 if off==0 else .18)
    if beat%8==0:
        q=tone(6)
        chord=sum(sine(q*k+(.24*sine(q*.46))) for k in [f*4,f*6,293.664,292.97,f*8])
        mix(drone,chord*np.exp(-q*.33)*(1-np.exp(-q*2)),beat*.5,.083)
save('Undertow',loop(drone))
save('Pursuit',loop(pulses+.3*drone))


