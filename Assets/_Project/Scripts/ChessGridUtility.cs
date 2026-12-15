using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ChessGridUtility
{
    public static Vector2Int PosicionAGrid(Vector2 posicion)
    {
        if (ChessBoardManager.Instance == null) return Vector2Int.zero;
        return ChessBoardManager.Instance.ObtenerGridDesdeMundo(posicion);
    }

    public static Vector2Int PosicionAGrid(Vector3 posicion)
    {
        return PosicionAGrid(new Vector2(posicion.x, posicion.y));
    }

    public static Vector2 GridAPosicion(int x, int y)
    {
        if (ChessBoardManager.Instance == null) return Vector2.zero;
        return ChessBoardManager.Instance.ObtenerPosicionMundo(new Vector2Int(x, y));
    }

    public static string AAlfanumerico(int x, int y)
    {
        char columna = (char)('a' + x);
        return $"{columna}{y + 1}";
    }
}