"""Offline sound design. Run from project root with numpy, scipy, soundfile, piper-tts.
Use --effects for just the synthesized Foley. Place the two medium Russian Piper
voices (ONNX + JSON) listed in Licenses/Credits.md under Work/VoiceModels.
"""
import sys
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfilt
import soundfile as sf

out = Path("Assets/Resources/Sound")
rate = 22050
rnd = np.random.default_rng(906)
def time(seconds):
    return np.arange(int(rate*seconds)) / rate
def noise(t):
    return rnd.standard_normal(len(t))
def band(x, low, high):
    return sosfilt(butter(3,[low,high], btype="bandpass",fs=rate,output="sos"),x)
def save(name,x,wrap=False):
    if "--campaign" in sys.argv and not name.startswith("VO"):
        return
    if wrap:
        n=int(.25*rate)
        u=np.linspace(0,1,n)
        if x.ndim>1: u=u[:,None]
        x[:n]=x[:n]*np.sqrt(u)+x[-n:]*np.sqrt(1-u)
        x=x[:-n]
    else:
        x[:60]*=np.linspace(0,1,60)
        x[-160:]*=np.linspace(1,0,160)
    x=.91*x/max(1e-7,np.max(abs(x)))
    sf.write(out/(name+".ogg"),x,rate,format="OGG",subtype="VORBIS")
    print(name,round(len(x)/rate,2),flush=True)
def drops(t,count,hard):
    x=np.zeros_like(t)
    for i in range(count):
        b=rnd.integers(0,len(t)-3200)
        u=t[:3100]
        f=rnd.uniform(850,4900)
        d=rnd.uniform(.39,1.23)
        x[b:b+len(u)]+=d*np.exp(-u*(35 if hard else 130))*(np.sin(6.283*f*u*(1+u*1.3))+.51*noise(u))
    return x
t=time(12.25)
save("Squall",np.column_stack([(.29*band(noise(t),320,7850)+1.65*band(noise(t),39,280)+.21*drops(t,2000,False))*(.78+.18*np.sin(2.47*t)+.1*np.sin(4.8*t)) for i in range(2)]),True)
save("OnTin",.76*band(noise(t),130,950)+.11*drops(t,1250,True)+.047*np.sin(6.283*72*t),True)
save("Dynamos",band(noise(t),32,280)+sum(.11*np.sin(2*np.pi*f*t+.14*np.sin(2.2*t)) for f in (49,50,98,201,348)),True)
t=time(6.7)
save("Thunder",sum((band(noise(t),29,130+420*np.exp(-i))+.12*band(noise(t),61,2500))*np.exp(-np.maximum(t-p,0)*(4 if i==0 else .88))*(t>=p) for i,p in enumerate([0,.12,.38,.63,1.53,2.32])))
t=time(1.35)
save("Splinter",sum((t>u)*np.exp(-24*np.maximum(t-u,0))*band(noise(t),70,2700)*.66 for u in [0,.017,.077,.14,.305,.46]))
save("GlassFall",sum(np.sin(6.283*rnd.uniform(1400,7800)*t)*np.exp(-rnd.uniform(15,32)*np.maximum(t-u,0))*(t>u) for u in [0]*14+list(rnd.uniform(.05,.9,75)))+3*noise(t)*np.exp(-14*t))
save("Servo",np.sin(6.283*(127*t+13*t*t))*.3+band(noise(t),92,800)+.7*noise(t)*np.exp(-25*abs(t-1.19)))
t=time(3.6)
save("Transition",np.tanh(1.27*np.sin(6.283*(42*t-2*t*t))+.36*np.sin(6.283*71*t)+band(noise(t),43,900))*np.exp(-1.2*t))
if "--effects" not in sys.argv:
    sys.path.insert(0,"Work/VoiceRuntime")
    from piper_tts import PiperVoice, SynthesisConfig
    lines = {
        "denis":{
            "Approach":"Шестой на связи. С платформы пришёл сигнал бедствия.",
            "Land":"Высаживаю у седьмого блока. Найди бортовой журнал.",
            "Backup":"Справа насосная. Запусти резерв, если успеешь.",
            "Deck":"Выход на палубу открыт. Отключи оба глушителя.",
            "Entry":"Есть сигнал. Передай координаты из рубки ноль девять.",
            "Hold":"Держи рубку, пока идёт передача. Они заходят с двух сторон.",
            "Guardian":"Тяжёлый дрон над площадкой! Бей в оптику!",
            "Green":"Вижу твой маяк. Иду на посадку.",
            "Safe":"Все шестеро на катере. Мы забираем тебя. Уходим!",
            "Lost":"Координаты у меня. Нижний отсек не отвечает. Уходим.",
        },
        "dmitri":{
            "Logbook":"Говорит старший механик. Нас шестеро в нижнем отсеке. Вода прибывает.",
            "Drain":"Насосы заработали. Идём к спасательному катеру!",
            "Signal":"Мы на катере. Видим ваш вертолёт. Спасибо!",
        }
    }
    campaign = {
        "denis": {
            "Split":"Левый узел гасит свет. Правый перекроет им вызов дронов.",
            "Static":"Помехи с юга! Бей по красной антенне или закрой створку.",
            "Blind":"Сорвали щит! Добей боковые модули.",
            "Cape":"В журнале ложный сигнал маяка. Он ведёт конвой на скалы.",
            "Cliff":"На востоке патруль. Слева проход под скалой.",
            "Breaker":"Проход открыт. На западе сервер. Скопируй частоты до подрыва.",
            "Charge":"Поставь заряд у вышки или разбей красный изолятор.",
            "Trace":"Передатчик на борту ледокола. Заберу тебя на северном причале.",
            "Charts":"Есть частоты! На мостике сможем вернуть конвой на курс.",
            "BlindRun":"Код потерян. На мостике придётся рубить питание.",
            "Board":"Это Дрейф. С ледокола подменяют сигнал береговой службы.",
            "Engine":"Сними блокировку в машинном отделении или на верхней палубе.",
            "Helm":"Мостик открыт. Сначала сбей перехватчик над рубкой.",
            "Rudder":"У антенны наведи прицел на головной корабль. Держи луч!",
            "KillPower":"Аварийный выключатель на мостике. Обесточь передатчик!",
            "North":"Конвой меняет курс. Вижу, как они обходят рифы.",
            "Adrift":"Сигнал погас. Капитаны остановили машины у самых скал.",
            "Out":"Работа закончена. Шестой уходит с частоты.",
        },
        "dmitri": {
            "Code":"Мы в укрытии. Открыл тебе западный тоннель, иди по синим огням.",
            "Channel":"Частоты у нас. Проложим судам безопасный маршрут.",
            "Home":"Вижу огни конвоя. Спасибо, что вернулся за нами.",
        }
    }
    if "--campaign" in sys.argv:
        lines=campaign
    else:
        for key, cues in campaign.items():
            lines[key].update(cues)
    for name,script in lines.items():
        voice=PiperVoice.load(f"Work/VoiceModels/ru_RU-{name}-medium.onnx")
        for cue,text in script.items():
            clips=[c.audio_float_array for c in voice.synthesize(text,SynthesisConfig(length_scale=.97))]
            x=np.concatenate([np.r_[c,np.zeros(2200)] for c in clips])
            x=band(x,230,3970)
            x=np.tanh(2.65*x)+.014*band(noise(x),500,5700)
            x[:1000]+=.18*band(noise(x[:1000]),700,6100)*np.linspace(1,0,1000)
            save("VO"+cue, np.r_[np.zeros(900),x])
