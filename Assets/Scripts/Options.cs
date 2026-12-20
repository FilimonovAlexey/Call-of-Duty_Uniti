using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Operation
{
    bool reduceFlash,steady,largePrint;
    float fieldAngle=68,voiceMix=.86f,effectsMix=1,musicMix=1;
    readonly Key[] defaults={Key.E,Key.Q,Key.G,Key.R,Key.C,Key.F,Key.Z,Key.H,Key.J,Key.N};
    readonly string[] actions={"Действие","Импульс","Граната","Зарядка","Присесть","Створка","Разведка","Сектор","Реле","ПНВ"};
    Key[] binds;
    int editing=-1;
    string KeyId(Key k)=>"North.key."+k;
    Key Binding(Key k){
        if(binds==null||mode!=Mode.Live)return k;
        int i=System.Array.IndexOf(defaults,k);
        return i<0?k:binds[i];
    }
    string Hint(Key k)=>Binding(k).ToString();
    void LoadOptions(){
        binds=(Key[])defaults.Clone();
        if(automatic)return;
        reduceFlash=PlayerPrefs.GetInt("North.reduced")==1;
        steady=PlayerPrefs.GetInt("North.steady")==1;
        largePrint=PlayerPrefs.GetInt("North.large")==1;
        fieldAngle=Clamp(PlayerPrefs.GetFloat("North.angle",68),60,90);
        voiceMix=Clamp01(PlayerPrefs.GetFloat("North.voice",.86f));
        effectsMix=Clamp01(PlayerPrefs.GetFloat("North.effects",1));
        musicMix=Clamp01(PlayerPrefs.GetFloat("North.music",1));
        for(int i=0;i<binds.Length;i++){
            Key k=(Key)PlayerPrefs.GetInt(KeyId(defaults[i]),(int)defaults[i]);
            if(k>=Key.A&&k<=Key.Z)binds[i]=k;
        }
    }
    void SaveOptions(){
        PlayerPrefs.SetFloat("North.angle",fieldAngle);PlayerPrefs.SetFloat("North.voice",voiceMix);
        PlayerPrefs.SetFloat("North.effects",effectsMix);PlayerPrefs.SetFloat("North.music",musicMix);
        PlayerPrefs.SetInt("North.reduced",reduceFlash?1:0);PlayerPrefs.SetInt("North.steady",steady?1:0);
        PlayerPrefs.SetInt("North.large",largePrint?1:0);
        for(int i=0;i<binds.Length;i++)PlayerPrefs.SetInt(KeyId(defaults[i]),(int)binds[i]);
    }
    void ListenForBinding(){
        if(keys==null){editing=-1;return;}
        if(keys.escapeKey.wasPressedThisFrame){editing=-1;return;}
        for(Key k=Key.A;k<=Key.Z;k++){
            if(!keys[k].wasPressedThisFrame||k==Key.A||k==Key.W||k==Key.S||k==Key.D||k==Key.T||k==Key.B||k==Key.X)continue;
            int other=System.Array.IndexOf(binds,k);
            if(other>=0)binds[other]=binds[editing];
            binds[editing]=k;editing=-1;SavePreferences();return;
        }
    }
    void Options(float x,float y){
        Label("ИЗОБРАЖЕНИЕ И ЗВУК",x,y,32,paper,title);
        fieldAngle=60+30*Slider(x,y+48,"Поле зрения    "+RoundToInt(fieldAngle)+"°",(fieldAngle-60)/30);
        voiceMix=Slider(x,y+98,"Речь",voiceMix);effectsMix=Slider(x,y+148,"Эффекты",effectsMix);
        musicMix=Slider(x,y+198,"Музыка",musicMix);
        if(Button(x,y+243,411,"СНИЗИТЬ ВСПЫШКИ",reduceFlash?"ВКЛ":"ВЫКЛ"))reduceFlash=!reduceFlash;
        if(Button(x,y+300,411,"СТАБИЛЬНАЯ КАМЕРА",steady?"ВКЛ":"ВЫКЛ"))steady=!steady;
        if(Button(x,y+357,411,"КРУПНЫЕ СУБТИТРЫ",largePrint?"ВКЛ":"ВЫКЛ"))largePrint=!largePrint;
        Label(editing<0?"Нажмите на действие для смены клавиши":"Нажмите букву или Esc для отмены",x,y+444,16,gold);
        for(int i=0;i<binds.Length;i++)
            if(Button(x+211*(i%2),y+470+(i/2)*57,201,actions[i],editing==i?"…":binds[i].ToString(),editing==i))editing=i;
    }
}
