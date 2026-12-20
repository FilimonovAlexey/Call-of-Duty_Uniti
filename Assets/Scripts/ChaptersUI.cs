using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    readonly string[] coastUse={"Открыть западный шлюз","Открыть восточный шлюз","Скопировать частоты","Установить заряд","Открыть тоннель"};
    readonly string[] shipUse={"Открыть мостик","Открыть мостик","Подключить антенну","Отключить питание"};
    readonly string[] synopsis={
        "Сигнал бедствия с морской станции. Шесть человек под палубой.",
        "Ночная высадка. Найдите источник ложного сигнала.",
        "Остановите ледокол, который уводит конвой на скалы."
    };
    string ActionText()=>(chapter==1?coastUse:shipUse)[near-10];
    void ChapterMenu(float x,float y){
        Label("ВЫБОР ГЛАВЫ",x,y,60,paper,title);
        Label("Отдельный запуск сохранит прогресс основной кампании.",x,y+66,18,blue);
        for(int i=0;i<3;i++){
            if(Button(x,y+118+i*94,454,"0"+(i+1)+"    /    "+chapters[i],"["+(i+1)+"]",i==0)){Replay(i);return;}
            Label(synopsis[i],x,y+188+i*94,16,paper);
        }
        if(Button(x,y+428,214,"НАЗАД","ESC"))chaptersOpen=false;
    }
    void Debrief(){
        bool last=chapter==2;
        Label((replay?"ПОВТОР":"СЕВЕРНЫЙ КОНТУР")+"    /    0"+(chapter+1)+"    "+chapters[chapter],X,Y-200,17,blue,mono,1);
        Label(last?(directed?"КУРС ВОССТАНОВЛЕН":"КОНВОЙ ОСТАНОВЛЕН"):chapter==1?"ИСТОЧНИК НАЙДЕН":"ЭВАКУАЦИЯ ЗАВЕРШЕНА",X,Y-114,71,paper,title,1);
        Label($"ВРЕМЯ  {Clock(run)}    БОЙЦЫ  {personnel}    ДРОНЫ  {kills}    ТОЧНОСТЬ  {(shots==0?0:100*hits/shots)}%    ТРЕВОГИ  {calls}",X,Y-22,17,paper,mono,1);
        Label(pumps?"Все шестеро вышли из отсека. Катер на связи.":"Нижний отсек не отвечает. Судьба экипажа неизвестна.",X,Y+38,20,pumps?blue:gold,body,1);
        Label(last?(directed?"Конвой миновал рифы и вышел в открытое море.":"Капитаны встали на якорь. Буксиры уже в пути."):
            chapter==0?"В журнале обнаружен ложный сигнал с мыса Скарв.":frequencies?"Частоты получены. Теперь можно вернуть конвой на курс.":"Частоты утрачены. Остаётся аварийное отключение.",X,Y+78,18,paper,body,1);
        if(Button(X-217,Y+141,434,last||replay?"ГЛАВНОЕ МЕНЮ":"ДАЛЕЕ    /    "+chapters[chapter+1],"ENTER",true))ContinueCampaign();
        if(!last&&!replay&&Button(X-217,Y+204,434,"ВЫЙТИ В МЕНЮ","ESC"))SetMode(Mode.Brief);
    }
    string ChapterGoal(){
        if(stage==0)return chapter==1?"Откройте любой шлюз":"Снимите блокировку мостика";
        if(chapter==1)return stage==1?"Разрушьте изолятор у вышки":"На северный причал";
        if(stage==1)return "Сбейте перехватчик у мостика";
        return directed?"Удерживайте корабль в прицеле":frequencies?"Антенна или рубильник":"Обесточьте передатчик";
    }
    string PointId(int i)=>chapter==1?"ABSTK"[i].ToString():"ABRT"[i].ToString();
    void ChapterDisplay(){
        for(int i=0;i<panelsAt.Length;i++){
            if(!CanUse(i)||directed&&i==2)continue;
            Marker(panelsAt[i].position+up*2.4f,PointId(i),i==2||i==4?blue:gold);
        }
        string tip="";
        if(chapter==1){
            if(stage==0)tip=access?"Тоннель открыт   /   N  ПНВ":"K  Код тоннеля   /   N  ПНВ";
            if(stage==1)tip=frequencies?"Частоты скопированы":"S  Забрать частоты до взрыва";
            if(stage==2)Marker(pickup+up,"H",blue);
            if(sweepContact>0&&stage==0){
                Label("ПРОЖЕКТОР",X,157,14,gold,mono,1);RectFill(X-75,176,150*sweepContact,4,orange);
            }
        }else{
            if(stage==0)tip="A  Машинный зал   /   B  Палуба";
            if(stage==1&&Location.y<3)Marker(V(0,1.3f,32),"↑",blue);
            if(directed){
                float dist=Vector3.Distance(Location,panelsAt[2].position);
                Marker(Course,"+",blue);
                Label(dist<5?"ПКМ   /   СОВМЕСТИТЕ ПРИЦЕЛ С КОРАБЛЁМ":"ВЕРНИТЕСЬ К АНТЕННЕ R",X,Y-112,16,blue,mono,1);
                RectFill(X-112,Y-92,224,6,ink);RectFill(X-112,Y-92,224*beamLock,6,blue);
                if(dist>=5)Marker(panelsAt[2].position+up*2,"R",blue);
            }
        }
        if(tip.Length>0){
            RectFill(43,127,366,32,Opacity(ink,.8f));
            Label(tip.Replace("N  ПНВ",binds[9]+"  ПНВ"),57,143,16,blue,body);
        }
    }
    void ChapterMap(){
        RectFill(0,0,W,H,Opacity(ink,.975f));
        bool coast=chapter==1;
        float x=X-211,y=Y+96,k=5.6f;
        void R(float a,float z,float w,float l,Color col)=>RectFill(x+k*(a-w/2),y-k*(z+l/2),k*w,k*l,col);
        R(0,15,coast?40:32,118,new Color(.22f,.33f,.39f));
        if(coast){
            R(0,-2,15,38,ink);R(-12,-2,8,36,Opacity(blue,.21f));
            R(0,20,40,1,stage==0?gold:gray);R(-7,58,7,7,ink);
            Diamond(x,y-68*k,"H",blue);
        }else{
            R(0,30,32,88,Opacity(blue,.14f));
            R(0,38,6,12,gold);
            foreach(int d in sides)R(12*d,-20,4,12,gold);
            R(0,48,32,1,stage==0?gold:gray);
        }
        for(int i=0;i<panelsAt.Length;i++){
            var p=panelsAt[i].position;
            Diamond(x+k*p.x,y-k*p.z,PointId(i),CanUse(i)?gold:gray);
        }
        var a=x+k*Location.x;var b=y-k*Location.z;
        Stroke(a,b,14,14,45,blue);Stroke(a+Sin(yaw*Deg2Rad)*13,b-Cos(yaw*Deg2Rad)*13,16,4,yaw-90,paper);
        Label(chapters[chapter],X+15,Y-242,60,paper,title);
        Label(ChapterGoal(),X+15,Y-158,21,gold);
        string[] rows=coast?new[]{"A / B    Открыть проход с любой стороны","K         Код западного тоннеля","S         Скопировать частоты до подрыва","T         Передатчик. Огонь или заряд","H         Северный причал",binds[9]+"         Ночное видение"}:
            new[]{"A         Нижняя палуба, машинный зал","B         Верхняя палуба, грузовой пост","R         Антенна. Требуются частоты","T         Аварийное отключение","Жёлтые полосы обозначают трапы",Location.y>2?"Вы на верхней палубе":"Вы на нижней палубе"};
        for(int i=0;i<rows.Length;i++)Label(rows[i],X+15,Y-95+37*i,17,paper,mono);
        Label(binds[1]+"   ЭМИ     /     ПКМ + "+binds[0]+"   ПЕРЕХВАТ",X+15,Y+174,16,blue,mono);
        Label(binds[6]+"   РАЗВЕДКА     "+binds[7]+"   СЕКТОР     "+binds[8]+"   РЕЛЕ",X+15,Y+208,16,blue,mono);
        Label("ОТПУСТИТЕ TAB, ЧТОБЫ ВЕРНУТЬСЯ",X+15,Y+270,15,gray,mono);
    }
}
