using System.Collections;
using UnityEngine;

public partial class Operation
{
    // Repeatable high-preset captures. Runs only with -inspectStation -gallery.
    IEnumerator MarineGallery(){
        IEnumerator Pose(string name,Vector3 position,float azimuth,float tilt=0){
            ResetPilot(position,azimuth);autoYaw=azimuth;autoPitch=tilt;grace=60;
            yield return new WaitForSeconds(.33f);
            yield return Capture(name);
        }
        for(int i=0;i<3;i++){
            SetMode(Mode.Brief);
            Replay(i);
            yield return new WaitForSeconds(2.19f);
            yield return Capture("Arrival"+i);
            EndMovie();
            if(i==0){
                yield return Pose("Station",V(0,.07f,-42),0);
                yield return Pose("Corridor",V(0,.07f,-34),0);
                yield return Pose("Cargo",V(0,.07f,-4),0);
                inspection=2.18f;
                yield return new WaitForSeconds(.63f);
                yield return Capture("Inspect");
            }else if(i==1){
                access=true;tunnel.gameObject.SetActive(false);
                yield return Pose("Shore",V(0,.07f,-41),0);
                yield return Pose("Tunnel",V(-12,.07f,-11),0);
                nightVision=true;yield return new WaitForSeconds(.45f);
                yield return Capture("NightVision");nightVision=false;
                yield return Pose("Tower",V(-3,.07f,37),-11,-18);
            }else{
                yield return Pose("Stern",V(0,.07f,-40),0);
                yield return Pose("Engine",V(0,.07f,-10),0);
                yield return Pose("Steam",V(0,.07f,-6),-57,3);
                foreach(var f in fittings)if(f.kind==ShipFitting.Type.Steam&&(f.transform.position-Eye).sqrMagnitude<42)BreakFitting(f);
                yield return new WaitForSeconds(.7f);
                yield return Capture("Pressure");
                yield return Pose("Deck",V(-12,4.08f,-10),-14,0);
                yield return Pose("Bridge",V(0,4.08f,52),0);
            }
        }
        Debug.Log("GALLERY COMPLETE");Application.Quit();
    }
}
