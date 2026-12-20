using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;

public partial class Operation
{
    int movie;
    float reel;
    AudioSource speech;
    string caption,caller;
    float captionLife;
    bool pausedFilm;
    DepthOfField cinemaFocus;
    Bloom cinemaBloom;
    Vignette cinemaEdges;
    void CameraGrade(bool cinema){
        if(!cinemaFocus){
            var profile=FindAnyObjectByType<UnityEngine.Rendering.Volume>().profile;
            profile.TryGet(out cinemaFocus);profile.TryGet(out cinemaBloom);profile.TryGet(out cinemaEdges);
        }
        if(cinemaFocus)cinemaFocus.mode.value=cinema&&quality==0?DepthOfFieldMode.Gaussian:DepthOfFieldMode.Off;
        if(cinemaBloom)cinemaBloom.intensity.value=reduceFlash?.11f:cinema?.34f:.23f;
        if(cinemaEdges)cinemaEdges.intensity.value=cinema?.28f:.19f;
    }
    float Duration=>chapter>0?9.6f:movie==2?8.9f:movie==3&&!pumps?5.5f:8.6f;
    void Say(string id,string line,bool engineer=false){
        caption=line;caller=engineer?"МЕХАНИК":"БОРТ  06";
        speech.clip=sounds["VO"+id];speech.volume=voiceMix;speech.Play();
        captionLife=speech.clip.length+.28f;noticeTime=0;
    }
    void PlayMovie(int number){
        movie=number;reel=0;pausedFilm=false;
        if(chapter>0){StartSequence(number);return;}
        SetMode(Mode.Film);
        Sound("Transition",.43f);
        if(number==1)Say("Approach","Шестой на связи. С платформы пришёл сигнал бедствия.");
        else if(number==2)Say("Logbook","Нас шестеро в нижнем отсеке. Вода прибывает.",true);
        else{
            CompleteChapter();
            boarded=true;
            boat.gameObject.SetActive(pumps);
            if(pumps)Say("Signal","Мы на катере. Видим ваш вертолёт. Спасибо!",true);
            else Say("Lost","Координаты у меня. Нижний отсек не отвечает. Уходим.");
        }
        FilmCamera(0);
    }
    void EndMovie(){
        int n=movie;movie=0;pausedFilm=false;
        speech.Stop();captionLife=0;noticeTime=0;
        if(n==3){
            egress=12;SetMode(Mode.Clear);Sound("confirmation_002",.64f);return;
        }
        SetMode(Mode.Live);
        view.transform.localPosition=up*eyeHeight;view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
        view.fieldOfView=68;grace=1.76f;
        if(chapter>0){ChapterBriefing();return;}
        if(n==2){
            At("Servo",lockDoor.position,.86f);
            Radio("Запусти насосы в блоке 02 или иди к выходу 09.","БОРТ  06",4.5f);
        }else Radio("Найди журнал в архиве слева. Щиты с крестом можно разбить.");
    }
    void TickFilm(){
        if(pausedFilm){
            if(Pressed(Key.Space)||Pressed(Key.Escape)||Pressed(Key.Enter)){
                AudioListener.pause=false;Time.timeScale=1;pausedFilm=false;
            }
            return;
        }
        float old=reel;reel+=Dt;
        if(reel>=Duration||!automatic&&(Pressed(Key.Space)||Pressed(Key.Escape)||Pressed(Key.Enter))){
            EndMovie();return;
        }
        if(chapter>0){SequenceCamera(reel,old);return;}
        if(movie==1&&old<4.12f&&reel>=4.12f)
            Say("Land","Высаживаю у седьмого блока. Найди бортовой журнал.");
        if(movie==2&&old<4.74f&&reel>=4.74f)
            Say("Backup","Справа насосная. Запусти резерв, если успеешь.");
        if(movie==3&&pumps&&old<3.79f&&reel>=3.79f)
            Say("Safe","Все шестеро на катере. Мы забираем тебя. Уходим!");
        FilmCamera(reel);
    }
    void CameraTrack(Vector3 pos,Vector3 target,float fov,float roll=0){
        if(cinemaFocus){
            float distance=Vector3.Distance(pos,target);
            cinemaFocus.gaussianStart.Override(distance+2);
            cinemaFocus.gaussianEnd.Override(distance+Max(8,distance*.83f));
        }
        if(steady)roll=0;
        view.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(target-pos)*Quaternion.Euler(0,0,roll));
        view.fieldOfView=fov;
    }
    void FilmCamera(float t){
        float u=t/Duration;
        if(movie==1){
            var h=V(-16+13*u,10.8f-6.4f*u+.28f*Sin(t*1.8f),-63+21*u);
            helicopter.SetPositionAndRotation(h,Quaternion.Euler(6-12*u,31+u*21,-7+11*u));
            if(t<4.12f)CameraTrack(h+V(11-5*u,4,-9),h+V(1,0,3),52-6*u,-4+7*u);
            else CameraTrack(Vector3.Lerp(V(-3.8f,3.21f,-44.3f),V(0,1.64f,-42),SmoothStep(0,1,(t-4.12f)/4.47f)),V(0,2.3f,-34),59+8*u);
        }else if(movie==2){
            if(t<4.74f)CameraTrack(V(-13.13f+.39f*t,1.3f+.126f*t,-27.87f+.31f*t),V(-10.45f,1.47f,-23.96f),39,-2+u*5);
            else CameraTrack(V(7.73f+.46f*(t-4.74f),1.26f,-28.56f+.36f*(t-4.74f)),V(10.88f,1.63f,-23.9f),46,3-u*4);
        }else{
            var h=V(-.68f*t-.13f*t*t,4.88f+1.06f*t,84+.32f*t+.18f*t*t);
            helicopter.SetPositionAndRotation(h,Quaternion.Euler(7,-82+42*u,6-9*u));
            if(pumps){
                float z=77+5.36f*t;
                float bow=Swell(22,z+2),stern=Swell(22,z-2);
                var p=V(22,-4.07f+.5f*(bow+stern),z);
                boat.SetPositionAndRotation(p,Quaternion.Euler(-Atan2(bow-stern,4)*Rad2Deg-2,0,5*Sin(t)));
                foreach(int d in sides){
                    var spray=boat.TransformPoint(V(d*1.28f,.21f,Random.Range(-1.7f,1.23f)));
                    Emit(haze,spray,V(d*1.52f,.86f,-2)+Random.insideUnitSphere,new Color(.66f,.9f,1,.38f),.69f,.65f);
                }
                if(t<3.79f){CameraTrack(p+V(9-.82f*t,4.13f,9),p+up*1.24f,38,2);return;}
            }
            CameraTrack(h+V(-13+.48f*t,3.27f-.26f*t,-13-1.04f*t),h+V(1,.5f,-.67f),43-5*u,-2*u);
        }
    }
    // Same long waves as Sea.shader, sampled at bow and stern.
    float Swell(float x,float z){
        float t=Time.time;
        return (1+storm*.63f)*(.48f*Sin((.8f*x+.6f*z)*.33f+t*1.35f)
            +.21f*Sin((-.4f*x+.9f*z)*.65f-t*1.76f)
            +.13f*Sin((.71f*x-.7f*z)*.94f+t*2.5f));
    }
    static readonly int[] sides={-1,1};
    void FilmHud(){
        float bar=H*.106f;
        RectFill(0,0,W,bar,Color.black);RectFill(0,H-bar,W,bar,Color.black);
        float intro=Clamp01(Min(reel*2,(Duration-reel)*2.2f));
        RectFill(0,0,W,H,Opacity(Color.black,1-intro));
        string tag=movie==1?"СЕВЕРНОЕ МОРЕ    /    19:46":movie==2?"БЛОК   07    /    SOS":pumps?"БОРТ   06    /    СПАСЕНИЕ":"БОРТ   06    /    ЭВАКУАЦИЯ";
        if(chapter>0)tag=chapter==1?"МЫС СКАРВ    /    23:40":"ЛЕДОКОЛ «ДРЕЙФ»    /    05:12";
        Label(tag,61,bar*.5f,16,gold,mono);
        Label(pausedFilm?"ПАУЗА    /    ПРОБЕЛ  —  ПРОДОЛЖИТЬ":"ПРОБЕЛ   /   ПРОПУСТИТЬ",W-61,bar*.5f,14,gray,mono,2);
        RectFill(0,bar-2,W*reel/Duration,2,gold);
        if(captionLife>0){
            Label(caller,X,H-bar*.72f,13,blue,mono,1);
            Label(caption,X,H-bar*.4f,largePrint?26:21,paper,body,1);
        }
    }
}
