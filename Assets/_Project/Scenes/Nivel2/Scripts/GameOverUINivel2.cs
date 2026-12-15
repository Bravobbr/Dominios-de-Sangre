using UnityEngine;
using System;

namespace Aetheria.Nivel2
{
    // Se puede reutilizar en los otros niveles
    public sealed class GameOverUINivel2
    {
        public bool Visible { get; private set; }
        public string Resultado { get; private set; }
        public string Motivo { get; private set; }
        public event Action Reiniciar;
        public void Show(string resultado, string motivo) { Resultado=resultado; Motivo=motivo; Visible=true; }
        public void Hide() { Visible=false; }
        public void Draw(GUIStyle title, GUIStyle body, GUIStyle btn, Texture2D panel, Texture2D gold)
        {
            if(!Visible)return;
            GUI.DrawTexture(new Rect(0,0,1600,900),panel);
            GUI.DrawTexture(new Rect(460,256,680,388),gold);
            GUI.DrawTexture(new Rect(464,260,672,380),panel);
            GUI.Label(new Rect(495,308,610,78),Resultado,title);
            GUI.Label(new Rect(495,395,610,80),Motivo,body);
            if(GUI.Button(new Rect(650,520,300,66),"VOLVER A COMBATIR",btn)) Reiniciar?.Invoke();
        }
    }
}
