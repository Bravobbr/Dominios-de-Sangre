using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChessGameManager : MonoBehaviour
{
    [Header("Prefabs Blancas")]
    public GameObject peonBlanco;
    public GameObject torreBlanca;
    public GameObject caballoBlanco;
    public GameObject alfilBlanco;
    public GameObject reinaBlanca;
    public GameObject reyBlanco;

    [Header("Prefabs Negras")]
    public GameObject peonNegro;
    public GameObject torreNegra;
    public GameObject caballoNegro;
    public GameObject alfilNegro;
    public GameObject reinaNegra;
    public GameObject reyNegro;

    private void Start()
    {
        SpawnEjercitoBlanco();
        SpawnEjercitoNegro();
    }

    private void SpawnEjercitoBlanco()
    {
        // Peones blancos en la fila 2 (índice Y = 1)
        for (int x = 0; x < 8; x++) SpawnPieza(peonBlanco, x, 1);

        // Piezas mayores blancas en la fila 1 (índice Y = 0)
        SpawnPieza(torreBlanca,   0, 0);
        SpawnPieza(caballoBlanco, 1, 0);
        SpawnPieza(alfilBlanco,   2, 0);
        SpawnPieza(reinaBlanca,   3, 0);
        SpawnPieza(reyBlanco,     4, 0);
        SpawnPieza(alfilBlanco,   5, 0);
        SpawnPieza(caballoBlanco, 6, 0);
        SpawnPieza(torreBlanca,   7, 0);
    }

    private void SpawnEjercitoNegro()
    {
        // Peones negros en la fila 7 (índice Y = 6)
        for (int x = 0; x < 8; x++) SpawnPieza(peonNegro, x, 6);

        // Piezas mayores negras en la fila 8 (índice Y = 7)
        SpawnPieza(torreNegra,   0, 7);
        SpawnPieza(caballoNegro, 1, 7);
        SpawnPieza(alfilNegro,   2, 7);
        SpawnPieza(reinaNegra,   3, 7);
        SpawnPieza(reyNegro,     4, 7);
        SpawnPieza(alfilNegro,   5, 7);
        SpawnPieza(caballoNegro, 6, 7);
        SpawnPieza(torreNegra,   7, 7);
    }

    private void SpawnPieza(GameObject prefab, int x, int y)
    {
        if (prefab == null)
        {
            Debug.LogWarning($"Falta asignar un prefab en el ChessGameManager (Posición {x},{y})");
            return;
        }

        // Usamos la utilidad para obtener la posición exacta en el mundo
        Vector2 pos = ChessGridUtility.GridAPosicion(x, y);
        
        // Instanciamos en 2D (Z=0)
        Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity, transform);
    }
}