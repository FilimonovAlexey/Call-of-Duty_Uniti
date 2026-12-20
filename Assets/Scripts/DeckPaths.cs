using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Operation
{
    // Walkable cells follow the authored deck, raised landing pad and sloping gangway.
    // One scratch buffer is shared by all the path queries on the main thread.
    sealed class DeckPaths
    {
        const int Width=45, Depth=141, Count=Width*Depth;
        readonly bool[] open=new bool[Count];
        readonly Vector3[] point=new Vector3[Count];
        readonly int[] queue=new int[Count],parents=new int[Count],distance=new int[Count];
        static readonly int[] edges={-Width,Width,1,-1};
        bool raised;
        static int Cell(Vector3 p)=>Clamp(RoundToInt(p.z)+45,1,Depth-2)*Width+Clamp(RoundToInt(p.x)+22,1,43);
        public static float Ground(float z)=>Clamp((z-64)*.25f,0,1.75f);
        public DeckPaths(){
            for(int i=0;i<Count;i++){
                int x=i%Width-22,z=i/Width-45;
                point[i]=V(x,Ground(z)+.026f,z);
                if(z<=-45||z>=95||Abs(x)>(z< -9?17:z<54?21:z<64?9:z<=71?5:11))continue;
                Probe(i);
            }
        }
        void Probe(int i){
            var p=point[i];
            open[i]=!Physics.CheckCapsule(p+up*.46f,p+up*1.45f,.335f,Walls,QueryTriggerInteraction.Ignore);
        }
        public void Refresh(Vector3 p,int radius){
            for(int z=-radius;z<=radius;z++)
                for(int x=-radius;x<=radius;x++)Probe(Cell(p+V(x,0,z)));
        }
        public void Gate(bool state){
            if(raised==state)return;
            raised=state;
            for(int z=53;z<=55;z++)for(int x=-3;x<=3;x++)Probe(Cell(V(x,0,z)));
        }
        int Closest(Vector3 p){
            int id=Cell(p),best=id;
            float score=1e7f;
            for(int i=-4;i<=4;i++)for(int j=-4;j<=4;j++){
                int k=id+i+j*Width;
                if(k<0||k>=Count||!open[k])continue;
                float d=(point[k]-p).sqrMagnitude;
                if(d<score){score=d;best=k;}
            }
            return best;
        }
        public Vector3 Snap(Vector3 p)=>point[Closest(p)];

        public void Navigate(Guard g,Vector3 goal,bool engage,List<Guard> squad){
            int start=Closest(g.root.position);
            System.Array.Fill(parents,-1);
            int best=start,last=1;
            queue[0]=start;distance[start]=0;parents[start]=start;
            float bestScore=float.MaxValue;
            Vector3 relative=g.root.position-goal;
            bool retreat=g.life<g.max*.37f;
            bool flank=g.role==Role.Scout;
            float ideal=retreat?16:g.role==Role.Marksman?24:g.role==Role.Heavy?7:11;
            Vector3 side=Vector3.Cross(up,relative.normalized)*g.side;
            int checks=0;
            for(int i=0;i<last;i++){
                int id=queue[i],steps=distance[id];
                Vector3 p=point[id];
                float d=Vector3.Distance(goal,p);
                float score=d;
                if(engage){
                    score=Abs(d-ideal)+steps*.21f;
                    bool closeWall=false;
                    foreach(int e in edges)if(!open[id+e]){closeWall=true;break;}
                    if(flank&&!retreat)score-=Min(7,Vector3.Dot(side,p-goal))*.91f;
                    if(closeWall)score-=2;
                    if(steps<2&&g.relocate)score+=7;
                    foreach(var other in squad)
                        if(other!=g&&other.life>0&&(p-other.goal).sqrMagnitude<3.2f)score+=6;
                    if(score-9<bestScore&&checks<76&&(closeWall||steps<2||i%5==0)){
                        checks++;
                        var eye=goal+up*1.45f;
                        bool exposed=!Physics.Linecast(p+up*1.5f,eye,Walls);
                        bool shield=closeWall&&Physics.Linecast(p+up*.75f,eye,Walls);
                        score+=exposed?0:retreat?-.5f:7;
                        if(shield)score-=retreat?8:5;
                        if(d<3)score+=9;
                    }else score+=10;
                }
                if(score<bestScore){bestScore=score;best=id;}
                if(steps>=(engage?15:34)||(!engage&&d<.59f))continue;
                foreach(int e in edges){
                    int next=id+e;
                    if(!open[next]||parents[next]>=0)continue;
                    parents[next]=id;distance[next]=steps+1;
                    queue[last++]=next;
                }
            }
            g.path.Clear();g.goal=point[best];g.relocate=false;
            while(best!=start){
                g.path.Add(point[best]);best=parents[best];
            }
        }
    }
}
