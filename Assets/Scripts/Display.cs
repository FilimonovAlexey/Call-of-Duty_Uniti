using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

public partial class Operation
{
    Font title,body,mono;

    Texture2D fade,edge;
    readonly Color ink=new(.036f,.062f,.081f,.95f), paper=new(.957f,.962f,.94f),
        gray=new(.72f,.78f,.79f), gold=new(1,.68f,.17f), orange=new(1,.322f,.08f), blue=new(.26f,.906f,.97f);
    float W,H,X,Y,uiScale;
    Vector2 pointer;
    bool tapped,settings;
    BoxCollider[] chart;
    static Color Opacity(Color c,float k){c.a=k;return c;}
    void InitHud(){
        title=Resources.Load<Font>("Heading");body=Resources.Load<Font>("Body");mono=Resources.Load<Font>("Mono");
        fade=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<256;i++)fade.SetPixel(i,0,new Color(1,1,1,1-SmoothStep(0,1,i/255f)));
        fade.Apply();
        edge=new Texture2D(128,128,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        for(int i=0;i<128;i++)for(int j=0;j<128;j++){
            var a=new Vector2(i/63.5f-1,j/63.5f-1).magnitude;
            edge.SetPixel(i,j,new Color(1,1,1,Pow(Clamp01((a-.31f)*1.21f),2)));
        }
        edge.Apply();
        chart=GameObject.Find("Kestrel 09  |  North Sea").GetComponentsInChildren<BoxCollider>();
    }
    string Clock(float time)=>$"{FloorToInt(time/60):00}:{FloorToInt(time)%60:00}";
    void Tag(string text,float x,float y,Color c){
        float w=Max(26,text.Length*9+11);
        RectFill(x-w/2,y-11,w,22,c);Label(text,x,y-.4f,14,ink,mono,1,false);
    }
    bool Button(float x,float y,float width,string cap,string key,bool primary=false){
        bool hover=new Rect(x,y,width,52).Contains(pointer)&&!automatic;
        var bg=primary?(hover?paper:gold):Opacity(ink,hover?.92f:.58f);
        var fg=primary?ink:hover?gold:paper;
        RectFill(x,y,width,52,bg);
        if(!primary)RectFill(x,y,3,52,hover?gold:Opacity(gray,.38f));
        Label(cap,x+21,y+25,17,fg,body,0,false);
        Label(key,x+width-21,y+26,14,fg,mono,2,false);
        return tapped&&hover;
    }
    void Insignia(float x,float y){
        for(int i=0;i<3;i++){
            Stroke(x+10,y+i*7,20,3.3f,-27,gold);
            Stroke(x+27,y+i*7,20,3.3f,27,gold);
        }
        Label("СЕВЕРНЫЙ ФЛОТ     /     ОПЕРАЦИЯ  09",x+54,y+6,15,paper,mono);
    }
    void Cover(){
        RectFill(0,0,W*.75f,H,new Color(.016f,.036f,.057f,.975f),fade);
        RectFill(0,0,W,H,new Color(.026f,.052f,.083f,.4f),edge);
        RectFill(0,0,W*.64f,H,Opacity(ink,.52f),fade);
        float x=W*.069f,y=Y-188;
        Insignia(x,76);
        if(!settings)Label("58° 42′ С. Ш.    01° 12′ В. Д.       /       19:46",W-x,83,14,paper,mono,2);
        if(chaptersOpen){ChapterMenu(x,y);return;}
        if(confirmReset){
            Label("НАЧАТЬ ЗАНОВО?",x,y+64,61,paper,title);
            Label("Текущая контрольная точка будет заменена.",x,y+146,20,gold);
            if(Button(x,y+214,420,"ВЕРНУТЬСЯ","ESC",true))confirmReset=false;
            if(Button(x,y+276,420,"НАЧАТЬ НОВУЮ КАМПАНИЮ","[N]")){confirmReset=false;NewRun();}
            return;
        }
        if(settings){RectFill(0,0,W,H,Opacity(ink,.78f));Options(X+60,Y-368);Controls(x,Y-238);if(Button(x,Y+221,411,"НАЗАД","ESC",true)){settings=false;SavePreferences();}return;}
        RectFill(x,y-9,46,3,gold);
        Label("СЕВЕРНЫЙ КОНТУР    /    КАМПАНИЯ",x+62,y-8,15,gold,mono);
        Label("ВОЛНОЛОМ",x-5,y+74,112,paper,title);
        Label(saved!=null?"Глава 0"+(saved.chapter+1)+"    /    "+chapters[saved.chapter]:"Шесть человек заперты под палубой.",x,y+170,20,paper);
        Label(saved!=null?"Последняя точка    /    "+Clock(saved.time):"Найдите источник сигнала бедствия.",x,y+200,20,paper);
        float row=y+246;
        if(saved!=null){
            if(Button(x,row,392,"ПРОДОЛЖИТЬ","ENTER   ›",true)){MenuResume();return;}
            row+=58;
        }
        if(Button(x,row,392,saved==null?"НАЧАТЬ КАМПАНИЮ":"НАЧАТЬ ЗАНОВО",saved==null?"ENTER   ›":"[N]",saved==null)){RequestNew();return;}
        if(Button(x,row+58,392,"СЛОЖНОСТЬ",Veteran?"ВЕТЕРАН   [V]":"БОЕЦ   [V]"))Veteran=!Veteran;
        if(Button(x,row+116,392,"НАСТРОЙКИ","[F1]"))settings=true;
        if(Button(x,row+174,392,"ВЫБОР ГЛАВЫ","[L]"))chaptersOpen=true;
        if(Button(x,H-92,168,"ВЫХОД","ESC"))QuitGame();
        Label(Application.version+"    /    СЕВЕРНЫЙ КОНТУР",W-x,H-68,14,paper,mono,2);
    }
    void QuitGame(){
        SavePreferences();Application.Quit();
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
        #endif
    }
    void Controls(float x,float y){
        Label("УПРАВЛЕНИЕ",x,y,36,paper,title);
        string[] a={"WASD / SHIFT","ПРОБЕЛ / "+binds[4],"ЛКМ  /  ПКМ","1–4 / КОЛЕСО","T  /  B  /  X",binds[3]+"  /  "+binds[2],binds[1]+"  /  "+binds[0],"TAB  /  ESC"};
        string[] b={"Движение и спринт","Прыжок, перелезание / подкат","Огонь и прицел","Смена оружия","Глушитель, рукоятка, оптика","Перезарядка и граната","ЭМИ и взаимодействие","Карта и пауза"};
        for(int i=0;i<a.Length;i++){
            Label(a[i],x,y+54+i*32,16,gold,mono);
            Label(b[i],x+194,y+54+i*32,17,paper);
        }
        Label("F2  /  ГРАФИКА",x,y+310,16,gold,mono);
        Label(presets[quality]+"     /     F3   FPS",x+194,y+310,16,paper,mono);
        sensitivity=.018f+Slider(x,y+350,"Чувствительность",(sensitivity-.018f)/.192f)*.192f;
        masterVolume=Slider(x,y+399,"Громкость",masterVolume);AudioListener.volume=masterVolume;
    }
    float Slider(float x,float y,string name,float value){
        Label(name,x,y,16,paper);if(!name.StartsWith("Поле"))Label(RoundToInt(value*100).ToString("00"),x+411,y,16,gold,mono,2);
        RectFill(x,y+20,411,5,Opacity(gray,.33f));RectFill(x,y+20,value*411,5,gold);RectFill(x+value*411-4,y+15,8,15,paper);
        if(!automatic&&mouse!=null&&mouse.leftButton.isPressed&&new Rect(x-14,y+6,439,36).Contains(pointer))
            value=Clamp01((pointer.x-x)/411);
        return value;
    }
    void Panel(){
        RectFill(0,0,W,H,Opacity(ink,mode==Mode.Paused?.87f:.76f));
        if(mode==Mode.Paused){
            if(settings){
                Options(X+48,Y-368);Controls(W*.144f,Y-229);
                if(Button(W*.144f,Y+225,411,"НАЗАД","ESC")){settings=false;SavePreferences();}
                return;
            }
            Label("ПАУЗА",W*.144f,Y-176,79,paper,title);
            Label(Goal(),W*.144f,Y-80,18,gold);
            if(Button(W*.144f,Y-8,386,"ПРОДОЛЖИТЬ","ESC",true)){SavePreferences();SetMode(Mode.Live);}
            if(Button(W*.144f,Y+51,386,"С КОНТРОЛЬНОЙ ТОЧКИ","R")){SavePreferences();Begin(true);}
            if(Button(W*.144f,Y+110,386,"ГЛАВНОЕ МЕНЮ","M")){SavePreferences();SetMode(Mode.Brief);}
            if(Button(W*.144f,Y+169,386,"ВЫХОД ИЗ ИГРЫ",""))QuitGame();
            if(Button(W*.144f,Y+229,386,"НАСТРОЙКИ","F1")){settings=true;}
            Controls(X+82,Y-215);return;
        }
        bool win=mode==Mode.Clear;
        if(win){Debrief();return;}
        Label(win?"ПАКЕТ ДОСТАВЛЕН   /   БОРТ 06":"СИГНАЛ ПОТЕРЯН   /   "+chapters[chapter],X,Y-185,17,win?blue:orange,mono,1);
        Label(win?"ЭВАКУАЦИЯ ЗАВЕРШЕНА":"ОПЕРАТОР ПОТЕРЯН",X,Y-93,79,paper,title,1);
        Label($"ВРЕМЯ   {Clock(run)}     БОЙЦЫ   {personnel:00}     ДРОНЫ   {kills:00}     ТОЧНОСТЬ   {(shots==0?0:100*hits/shots)}%",X,Y+13,19,paper,mono,1);
        if(win)Label(pumps?"Все шестеро вышли из отсека. Катер на связи.":"Сигнал передан. Судьба экипажа неизвестна.",X,Y+71,20,pumps?blue:gold,body,1);
        else Label("Выйдите из луча до выстрела. ЭМИ отключает ближайших дронов.",X,Y+71,18,gray,body,1);
        if(Button(X-215,Y+130,430,win?"ГЛАВНОЕ МЕНЮ":"С КОНТРОЛЬНОЙ ТОЧКИ","ENTER",true)){
            if(win)SetMode(Mode.Brief);else Begin(true);
        }
        if(!win&&Button(X-215,Y+191,430,"ГЛАВНОЕ МЕНЮ",""))SetMode(Mode.Brief);
    }
    string Goal(){
        if(chapter>0)return ChapterGoal();
        if(!archive)return "Найдите журнал в архиве";
        if(!yard)return "Выйдите на палубу 09";
        if(!Open)return "Отключите глушители   "+(flags==0?"0":"1")+" / 2";
        if(!Off(Relay))return "Запустите передачу в рубке";
        if(!Done)return InRoom?"Удерживайте рубку":"Вернитесь в рубку";
        if(!ambushed)return "Выйдите на площадку";
        return BossAlive?"Уничтожьте тяжёлый дрон":egress<12?"До посадки   "+CeilToInt(12-egress)+" с":"К центру площадки";
    }
    void Diamond(float x,float y,string key,Color c){
        Stroke(x,y,27,27,45,ink);Stroke(x,y,25,25,45,c);Stroke(x,y,21,21,45,ink);
        Label(key,x,y-1,17,c,mono,1,false);
    }
    void Marker(Vector3 target,string k,Color c,bool small=false){
        Vector3 q=view.WorldToScreenPoint(target);
        float x=q.x/uiScale,y=H-q.y/uiScale;
        if(q.z<0){x=x<X?W:0;y=Y;}
        if(zoom>.5f&&Abs(x-X)<121&&Abs(y-Y)<109){
            if(k=="+"&&directed&&chapter==2&&!small){
                Stroke(x,y,21,2,0,blue);Stroke(x,y,2,21,0,blue);
            }
            return;
        }
        float xx=Clamp(x,39,W-39),yy=Clamp(y,139,H-180);
        int dist=RoundToInt(Vector3.Distance(Location,target));
        if(small){
            if(xx!=x||y!=yy)return;
            Stroke(x,y,10,10,45,c);return;
        }
        Diamond(xx,yy,k,c);
        Label(dist+" м",xx,yy+31,15,paper,mono,1);
    }
    void Hud()
    {
        if(hp<65||hitTime>3.21f)RectFill(0,0,W,H,new Color(.71f,.043f,.019f,Clamp01((69-hp)/73+Max(0,hitTime-3.2f)*.81f)),edge);
        if(empFlash>0&&!reduceFlash)RectFill(0,0,W,H,Opacity(blue,empFlash*.7f),edge);
        if(hitTime>2.46f){
            float a=impactSide*Deg2Rad;
            Stroke(X+Sin(a)*129,Y-Cos(a)*129,67,5,impactSide,Opacity(orange,Clamp01(hitTime-2.46f)));
        }
        RectFill(0,30,330,92,Opacity(ink,.89f));
        RectFill(330,30,182,92,Opacity(ink,.89f),fade);
        RectFill(X-243,23,486,52,Opacity(ink,.72f));
        RectFill(45,47,3,52,gold);
        Label(chapter>0?"0"+(chapter+1)+"    /    "+chapters[chapter]:!yard?"01    /    СИГНАЛ":!Open?"02    /    ПОМЕХИ":!Done?"03    /    СВЯЗЬ":"04    /    ЭВАКУАЦИЯ",62,56,15,gold,mono);
        if(chapter==0&&pumpAvailable){
            RectFill(43,127,316,32,Opacity(ink,.79f));
            Label("P   /   Включите насосы",56,143,15,blue,mono);
        }
        if(checkpointToast>0)Label("ТОЧКА СОХРАНЕНА",W-49,155,14,blue,mono,2);
        Label(Goal(),62,85,19,paper);
        if(Defending){
            RectFill(62,111,224,5,Opacity(ink,.8f));RectFill(62,111,224*download,5,blue);
            Label(RoundToInt(download*100)+"%",302,112,14,paper,mono);
        }
        TacticalDisplay();
        Label("КАРТА    [TAB]",W-49,55,14,paper,mono,2);
        Label(Clock(run),W-49,83,18,paper,mono,2);
        int bearing=RoundToInt(Repeat(yaw,360))%360;
        for(int a=-30;a<=30;a++){
            int deg=(a+bearing+360)%360;if(deg%5!=0)continue;
            float x=X+(a-DeltaAngle(bearing,yaw))*7.3f;
            RectFill(x,36,1.45f,deg%15==0?11:5,Opacity(paper,.87f));
            if(deg%15==0&&Abs(a)>4){
                string sign=deg==0?"С":deg==90?"В":deg==180?"Ю":deg==270?"З":deg.ToString("000");
                Label(sign,x,59,13,deg%90==0?gold:paper,mono,1);
            }
        }
        RectFill(X-2,29,4,14,gold);Label(bearing.ToString("000"),X,59,16,gold,mono,1);
        if(chapter==0){
        if(pumpAvailable)Marker(ballast.position+up*2.51f,"P",blue);
        if(!archive)Marker(recorder.position+up*2.51f,"D",gold);
        else if(!yard)Marker(V(0,2,-8.1f),"09",gold);
        else if(!Open){
            if(!Off(0))Marker(terms[0].position+up*3,"A",gold);
            if(!Off(1))Marker(terms[1].position+up*3,"B",gold);
        }else if(!Done)Marker(terms[2].position+up*2.6f,"C",gold);
        else Marker(extraction+up*1.2f,"H",blue);
        }
        foreach(var item in supply)
            if(item.gameObject.activeSelf&&(item.position-Eye).magnitude<(reserve<31?55:11))Marker(item.position+up*1.34f,"+",blue,reserve>=31);
        foreach(var d in swarm){
            if(d.hp<=0)continue;
            var p=d.t.position;
            if(d==linked||d.guardian&&Done||d.stun>0||d.alert&&(p-Eye).magnitude<29&&!Physics.Linecast(Eye,p,Walls)){
                var q=view.WorldToScreenPoint(p+up*(d.heavy?1.02f:.63f));
                if(q.z<0)continue;
                float x=q.x/uiScale,y=H-q.y/uiScale;
                var c=d.stun>0||d==linked?blue:orange;
                if(d.heavy){RectFill(x-40,y,80,6,ink);RectFill(x-39,y+1,d.hp/375*78,4,c);}
                else {Stroke(x-4,y,11,2,32,c);Stroke(x+4,y,11,2,-32,c);}
                if(d==linked)Label("СВОЙ",x,y-14,13,blue,mono,1);
                else if(d.stun>0)Label("ЭМИ",x,y-14,13,blue,mono,1);
            }
        }
        foreach(var g in patrols){
            if(g.life<=0)continue;
            var p=g.head.position+up*.14f;
            var ray=p-Eye;
            if(ray.sqrMagnitude>36*36||Vector3.Dot(ray.normalized,Face)<.69f||Physics.Linecast(Eye,p,Walls))continue;
            var screen=view.WorldToScreenPoint(p+up*.34f);
            float sx=screen.x/uiScale,sy=H-screen.y/uiScale;
            if(sy<94||sy>H-96)continue;
            var tint=bands[(int)g.role];
            Stroke(sx-4,sy,11,2,32,tint);Stroke(sx+4,sy,11,2,-32,tint);
            if(Abs(sx-X)<143&&Abs(sy-Y)<245){
                Label(names[(int)g.role],sx,sy-19,12,paper,mono,1);
                RectFill(sx-28,sy-9,56,3,ink);RectFill(sx-28,sy-9,56*g.life/g.max,3,tint);
            }
        }
        float gap=(slot==2?26:10)+rifleKick*10+velocity.magnitude*1.4f;
        if(zoom<.58f&&reload<=0&&sprint<.78f){
            foreach(int k in sides){
                RectFill(X+gap*k-4,Y-1,8,2,paper);RectFill(X-1,Y+gap*k-4,2,8,paper);
            }
            RectFill(X-1.3f,Y-1.3f,2.6f,2.6f,paper);
        }
        if(zoom>.52f){
            if(slot==3&&zoom>.92f){
                for(int i=-1;i<=1;i+=2){
                    RectFill(X+(i<0?-200:8),Y-1,192,2,ink);
                    RectFill(X-1,Y+(i<0?-200:8),2,192,ink);
                    for(int k=1;k<6;k++){
                        RectFill(X+25*i*k,Y-5,2,10,ink);RectFill(X-5,Y+25*i*k,10,2,ink);
                    }
                }
            }
            RectFill(X-6,Y-6,12,12,Opacity(orange,.4f),edge);
            RectFill(X-2,Y-2,4,4,new Color(1,.14f,.02f));
        }
        if(mark>0)for(int i=0;i<4;i++){
            float a=(45+i*90)*Deg2Rad;
            Stroke(X+Cos(a)*16,Y+Sin(a)*16,12,killMark?3:2,a*Rad2Deg,killMark?orange:weakMark?gold:paper);
        }
        if(near>=0&&reload==0){
            RectFill(X-166,Y+75,332,54,ink);Tag(Hint(Key.E),X-139,Y+102,gold);
            string action=near>=10?ActionText():near==6?"Включить насосы":near==5?"Забрать журнал":near==4?"Перехватить дрон":near==3?"Пополнить запасы":near==Relay?"Передать координаты":"Отключить глушитель";
            if(near==Relay&&!pumps){
                Label("Передача закроет доступ к насосам. Экипаж останется внизу.",X,Y+158,17,gold,body,1);
                if(warned)action=waitRelease?"Отпустите клавишу":"Подтвердить передачу";
            }
            Label(action,X-113,Y+100,18,paper);
            RectFill(X-166,Y+127,332*hold,3,gold);
        }else if(reload>0||rounds<=current.capacity/4){
            Label(reload>0?"ПЕРЕЗАРЯДКА":reserve==0?"НАЙДИТЕ СНАБЖЕНИЕ":"["+binds[3]+"]   ПЕРЕЗАРЯДКА",X,Y+112,15,gold,mono,1);
            if(reload>0)RectFill(X-66,Y+133,132*(1-reload/Cycle),2,paper);
        }
        if(captionLife>0){
            RectFill(X-360,H-201,720,63,Opacity(ink,.88f));
            Label(caller,X,H-185,13,blue,mono,1);
            Label(caption,X,H-158,largePrint?22:17,paper,body,1);
        }else if(noticeTime>.01f&&zoom<.6f){
            RectFill(X-365,H-164,730,42,Opacity(ink,.915f));RectFill(X-365,H-164,3,42,blue);
            Label(noticeName,X-346,H-143,15,blue,mono);
            Label(notice,X-223,H-143,16,paper);
        }
        RectFill(0,H-150,420,124,Opacity(ink,.91f),fade);
        Label("+",45,H-111,32,hp<32?orange:paper,mono);
        Label(CeilToInt(hp).ToString(),76,H-111,25,paper,title);
        for(int i=0;i<5;i++){
            RectFill(133+i*34,H-115,31,9,Opacity(ink,.89f));
            RectFill(133+i*34,H-115,31*Clamp01((hp-i*20)/20),9,hp<32?orange:paper);
        }
        Tag(Hint(Key.Q),62,H-61,emp>0?gray:blue);
        Label(emp>0?"ЭМИ  "+CeilToInt(emp)+" с":"ЭМИ",85,H-62,16,emp>0?gray:blue,mono);
        Tag(Hint(Key.G),209,H-61,paper);Label("ГРАНАТЫ  "+grenades,232,H-62,16,paper,mono);
        RectFill(W-265,H-152,265,130,Opacity(ink,.6f));
        Label($"[{slot+1}]  {current.name}   /   {current.action}",W-52,H-128,15,paper,mono,2);
        string mods=(Silenced?"БЕСШУМНО  ":"")+(Supported?"УПОР  ":"")+(magnify&&(slot==0||slot==3)?"ЗУМ+":"");
        if(mods.Length>0)Label(mods.TrimEnd(),W-52,H-166,13,blue,mono,2);
        if((run<9||swap>0||inspection>0)&&zoom<.5f)Label("[1–4]  ОРУЖИЕ    [F4]  ОСМОТР",W-52,H-191,14,paper,mono,2);
        Label(rounds.ToString("00"),W-144,H-80,53,rounds>current.capacity/4?paper:gold,title,2);
        RectFill(W-129,H-93,2,36,gray);Label(reserve.ToString("000"),W-52,H-75,23,paper,mono,2);
        float spacing=180f/current.capacity;
        for(int i=0;i<current.capacity;i++)RectFill(W-228+i*spacing,H-38,spacing-2,6,i<rounds?gold:Opacity(gray,.37f));
    }
    void Chart(){
        if(chapter>0){ChapterMap();return;}
        RectFill(0,0,W,H,Opacity(ink,.971f));
        float o=X-170,b=Y+136,k=5.45f;
        void Deck(float x,float z,float w,float h,Color color)=>RectFill(o+(x-w*.5f)*k,b-(z+h*.5f)*k,w*k,h*k,color);
        var steel=new Color(.33f,.45f,.52f);
        Deck(0,22.5f,44,63,steel);Deck(0,59,20,10,steel);Deck(0,67.5f,11,7,steel);Deck(0,83,25,24,steel);
        Deck(0,-27,36,36,steel);
        Deck(-10,-25,12,20,new Color(.28f,.55f,.59f));
        Deck(10,-25,12,20,new Color(.58f,.46f,.39f));
        Deck(0,59,20,10,new Color(.48f,.54f,.58f));
        for(int i=-4;i<=4;i++)RectFill(o+i*10*k,b-100*k,1,150*k,Opacity(gray,.11f));
        for(int i=-5;i<=10;i++)RectFill(o-40*k,b-i*10*k,80*k,1,Opacity(gray,.11f));
        foreach(var c in chart){
            if(!c.gameObject.activeInHierarchy||c.gameObject.layer==9||c.bounds.center.y>3.5f)continue;
            if(c.transform.parent&&c.transform.parent.gameObject.layer==9)continue;
            var p=c.bounds.center;Deck(p.x,p.z,Max(.29f,c.bounds.size.x),Max(.29f,c.bounds.size.z),Opacity(ink,.75f));
        }
        for(int j=0;j<3;j++)Diamond(o+terms[j].position.x*k,b-terms[j].position.z*k,"ABC"[j].ToString(),Off(j)?gray:gold);
        Diamond(o,b-83*k,"H",blue);
        Diamond(o+recorder.position.x*k,b-recorder.position.z*k,"D",archive?gray:gold);
        Diamond(o+ballast.position.x*k,b-ballast.position.z*k,"P",pumps||Off(Relay)?gray:blue);
        if(!yard)Diamond(o,b+9*k,"09",gold);
        foreach(var s in supply)if(s.gameObject.activeSelf)Label("+",o+s.position.x*k,b-s.position.z*k,19,blue,mono,1);
        float x=o+Location.x*k,y=b-Location.z*k;
        Stroke(x,y,18,18,45,ink);
        Stroke(x,y,12,12,45,paper);Stroke(x+Sin(yaw*Deg2Rad)*12,y-Cos(yaw*Deg2Rad)*12,17,3,yaw-90,paper);
        Label("ПЛАН СТАНЦИИ",X+109,Y-250,51,paper,title);
        Label(Goal(),X+109,Y-157,22,gold);
        string[] rows={"D          Журнал в архиве","P          Насосы  /  по желанию","A  /  B    Глушители","C          Рубка связи","H          Эвакуация","+          Снабжение"};
        for(int i=0;i<rows.Length;i++)Label(rows[i],X+109,Y-103+i*34,17,i==1||i>=4?blue:gold,mono);
        Label(binds[1]+" глушит дронов в радиусе 18 м.",X+109,Y+113,18,paper);
        Label("Затем наведите прицел на лёгкий дрон",X+109,Y+144,18,paper);
        Label("и зажмите "+binds[0]+", чтобы перехватить его.",X+109,Y+175,18,paper);
        Label(binds[6]+"  ОБЗОР    "+binds[7]+"  СЕКТОР    "+binds[8]+"  РЕЛЕ",X+109,Y+206,16,blue,mono);
        Label("ОТПУСТИТЕ TAB, ЧТОБЫ ВЕРНУТЬСЯ",X+109,Y+253,15,gray,mono);
    }
}



