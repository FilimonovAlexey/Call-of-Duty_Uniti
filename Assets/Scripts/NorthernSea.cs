using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    Transform beacon;
    UnityEngine.Rendering.Universal.ColorAdjustments grade;
    void SetSky(){
        if(!beacon)beacon=cape.Find("Beacon lens");
        if(!grade)FindAnyObjectByType<UnityEngine.Rendering.Volume>().profile.TryGet(out grade);
        if(grade){
            grade.postExposure.Override(chapter==1?.82f:.14f);
            grade.colorFilter.Override(Color.white);grade.saturation.Override(-8);
        }
        bool night=chapter==1;
        sun.transform.rotation=chapter==2?Quaternion.Euler(14,-123,0):Quaternion.Euler(16,154,0);
        RenderSettings.ambientSkyColor=night?new Color(.35f,.48f,.65f):new Color(.64f,.73f,.83f);
        RenderSettings.ambientEquatorColor=night?new Color(.27f,.33f,.47f):new Color(.46f,.55f,.67f);
        RenderSettings.ambientGroundColor=night?new Color(.07f,.12f,.21f):new Color(.31f,.33f,.38f);
        RenderSettings.reflectionIntensity=night?.16f:.82f;
        Shader.SetGlobalFloat("_Night",night?1:0);
        Shader.SetGlobalFloat("_Dawn",chapter==2?1:0);
        vents=(chapter==2?ship:platform).GetComponentsInChildren<Transform>(true);
        vents=System.Array.FindAll(vents,t=>t.name=="Vent"&&chapter!=1);
        storm=night?.4f:.17f;rumble=flashTime=0;
        drops.Clear();haze.Clear();sparks.Clear();
    }
    void SeaLight(){
        if(chapter==0)return;
        if(chapter==1){
            beacon.rotation=Quaternion.Euler(5,97+Time.time*34,0);
            sun.intensity=nightVision?2.78f:.8f;
            if(grade){
                grade.postExposure.value=nightVision?1.55f:.82f;
                grade.saturation.value=nightVision?-65:-8;
                grade.colorFilter.value=nightVision?new Color(.58f,1,.75f):Color.white;
            }
            sun.color=nightVision?new Color(.48f,1,.72f):new Color(.47f,.66f,1);
            RenderSettings.fogDensity=nightVision?.0081f:.015f;
            RenderSettings.fogColor=nightVision?new Color(.09f,.34f,.25f):new Color(.104f,.181f,.285f);
            if(nightVision&&mode==Mode.Live)Shader.SetGlobalFloat("_SkyFire",.08f);
        }else{
            sun.intensity=3.15f;sun.color=new Color(1,.637f,.396f);
            RenderSettings.fogDensity=.0068f;RenderSettings.fogColor=new Color(.85f,.72f,.68f);
        }
    }
    void StartSequence(int n){
        SetMode(Mode.Film);Sound("Transition",.42f);
        if(n==3)CompleteChapter();
        if(chapter==1){
            if(n==1)Say("Cape","В журнале ложный сигнал маяка. Он ведёт конвой на скалы.");
            else if(frequencies)Say("Charts","Есть частоты! На мостике сможем вернуть конвой на курс.");
            else Say("BlindRun","Код потерян. На мостике придётся рубить питание.");
        }else if(n==1)Say("Board","Это «Дрейф». С ледокола подменяют сигнал береговой службы.");
        else if(directed)Say("North","Конвой меняет курс. Вижу, как они обходят рифы.");
        else Say("Adrift","Сигнал погас. Капитаны остановили машины у самых скал.");
        SequenceCamera(0,0);
    }
    void SequenceCamera(float t,float old){
        float u=t/Duration;
        bool start=movie==1,night=chapter==1;
        if(old<4.78f&&t>=4.78f){
            if(start&&night){
                if(pumps)Say("Code","Открыл тебе западный тоннель. Иди по синим огням.",true);
                else Say("Cliff","На востоке патруль. Слева проход под скалой.");
            }else if(start)Say("Engine","Сними блокировку в машинном отделении или на палубе.");
            else if(night)Say("Board","Это «Дрейф». С ледокола подменяют сигнал береговой службы.");
            else if(pumps)Say("Home","Вижу огни конвоя. Спасибо, что вернулся за нами.",true);
            else Say("Out","Работа закончена. Шестой уходит с частоты.");
        }
        var h=start?V(-5+u*8,16-u*10,-70+u*24):V(3+t*2,5+1.48f*t,69+t*3);
        helicopter.SetPositionAndRotation(h,Quaternion.Euler(4,night&&!start?41:12,3*Sin(t)));
        if(start){
            if(t<4.78f){
                if(night)CameraTrack(V(38-4*t,18+.42f*t,21+t*3),V(-6,13,55),45,-4+1.4f*t);
                else CameraTrack(V(-48+t*4,16+1.2f*t,-53+t*6),V(1,6,17),55,-4+t);
            }else CameraTrack(Vector3.Lerp(V(-2,8,-54),V(0,1.64f,-41),Ease(4.78f,9.6f,t)),V(0,2,-18),64);
        }else if(night)CameraTrack(h+V(15-t*.48f,5,14),h+V(-5,1,-8),51,2*Sin(t*.28f));
        else{
            convoy.position=V(10+(directed?u*u*42:0),.24f*Sin(t),121-5*t+.22f*t*t);
            convoy.rotation=Quaternion.Euler(0,directed?SmoothStep(0,71,u):0,1.7f*Sin(t));
            if(t<4.78f)CameraTrack(V(-12+1.7f*t,8,77),Course,41-1.1f*t);
            else CameraTrack(convoy.position+V(28,11+1.47f*(t-4.78f),-27),Course,51,3-u*3);
        }
    }
    void ChapterBriefing(){
        if(chapter==1)Radio((access?"Западный тоннель открыт. ":"Возьми код K или иди справа. ")+binds[9]+" включает ПНВ.");
        else Radio("Боковые трапы ведут наверх. Прямо — в машинный зал.");
    }
}
