using UnityEngine;

// Hit volumes use the effects layer, so small fittings never obstruct navigation or sight.
public sealed class ShipFitting : MonoBehaviour
{
    public enum Type { Strip, Steam, Fuse }
    public Type kind;
    public GameObject live;
    public Light lamp;
    [System.NonSerialized] public float pressure;
    public bool Broken=>!live.activeSelf;
    public void Restore(){
        pressure=0;
        live.SetActive(true);
        GetComponent<Collider>().enabled=true;
        if(lamp)lamp.enabled=true;
    }
    public void Trip(){
        live.SetActive(false);
        GetComponent<Collider>().enabled=false;
        if(lamp)lamp.enabled=false;
        pressure=kind==Type.Steam?10:1.2f;
    }
}
