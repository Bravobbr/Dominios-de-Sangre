using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PieceSelector : MonoBehaviour
{
    public bool esBlanca = true;

    public enum TipoPieza { Peon, Torre, Alfil, Caballo, Reina, Rey }
    public TipoPieza tipoPieza;

    [HideInInspector] public bool estaSeleccionada = false;

    public void Resaltar(bool activa)
    {
        estaSeleccionada = activa;
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = activa ? Color.yellow : Color.white;
    }
}