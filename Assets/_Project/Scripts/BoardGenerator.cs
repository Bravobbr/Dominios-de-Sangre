using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardGenerator : MonoBehaviour
{
    public GameObject casillaClaraPrefab;
    public GameObject casillaOscuraPrefab;

    private void Start()
    {
        GenerarTablero();
    }

    private void GenerarTablero()
    {
        // Limpiamos casillas viejas si las hay
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                bool esClara = (x + y) % 2 == 0;
                GameObject prefab = esClara ? casillaClaraPrefab : casillaOscuraPrefab;
                if (prefab == null) continue;

                // Usamos la utilidad para obtener la posición exacta (X, Y)
                Vector2 pos = ChessGridUtility.GridAPosicion(x, y);
                
                // Instanciamos de frente (Quaternion.identity) sin rotaciones 3D
                Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity, transform);
            }
        }
    }
}