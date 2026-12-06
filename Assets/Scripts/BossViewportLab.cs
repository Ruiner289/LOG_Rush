using UnityEngine;
namespace LogRush {
    public sealed partial class OriginalLab {
        void DrawBossViewportBars(){
            // A GUI group clips authored negative local sprite rectangles before
            // their actor transforms. Mask only outside the final screen viewport.
            var previous=GUI.matrix;GUI.matrix=Matrix4x4.identity;
            if(viewport.y>0)Box(new Rect(0,0,Screen.width,viewport.y),Color.black);
            if(viewport.yMax<Screen.height)Box(new Rect(0,viewport.yMax,Screen.width,Screen.height-viewport.yMax),Color.black);
            if(viewport.x>0)Box(new Rect(0,viewport.y,viewport.x,viewport.height),Color.black);
            if(viewport.xMax<Screen.width)Box(new Rect(viewport.xMax,viewport.y,Screen.width-viewport.xMax,viewport.height),Color.black);
            GUI.matrix=previous;
        }
    }
}
