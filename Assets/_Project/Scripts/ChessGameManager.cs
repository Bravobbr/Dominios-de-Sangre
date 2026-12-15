using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Genera las piezas del tablero. El ejército negro se define por nivel
/// (LevelDefinition); si no hay LevelManager usa el ejército estándar.
/// Mantiene los campos serializados originales para no romper la escena.
/// </summary>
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
        // Orden de inicialización: audio y niveles garantizados antes del spawn.
        AudioManager.EnsureExists();
        var levelManager = LevelManager.EnsureExists();

        if (levelManager != null && levelManager.LevelCount > 0)
        {
            // LevelManager aplicará el nivel inicial y llamará a RebuildForLevel.
            levelManager.RegisterGameManager(this);
        }
        else
        {
            // Fallback: comportamiento original (configuración estándar).
            RebuildForLevel(null);
        }
    }

    /// <summary>
    /// Limpia las piezas actuales y reconstruye el tablero para un nivel.
    /// Si level es null se usa el ejército negro estándar.
    /// </summary>
    public void RebuildForLevel(LevelDefinition level)
    {
        LimpiarPiezas();
        SpawnEjercitoBlanco();

        List<PiecePlacement> ejercitoNegro = level != null
            ? level.GetBlackArmy()
            : LevelDefinition.StandardBlackArmy();

        foreach (var colocacion in ejercitoNegro)
        {
            var prefab = PrefabNegro(colocacion.tipo);
            SpawnPieza(prefab, colocacion.x, colocacion.y);
        }

        string nombreNivel = level != null ? level.displayName : "Estándar";
        Debug.Log($"[ChessGameManager] Rebuild '{nombreNivel}': blancas={16}, negras={ejercitoNegro.Count}.");
    }

    private void LimpiarPiezas()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var hijo = transform.GetChild(i);
            // Desactivar primero para que FindObjectsOfType no las vea mientras
            // se destruyen (Destroy es diferido hasta el final del frame).
            hijo.gameObject.SetActive(false);
            hijo.SetParent(null, false);
            Destroy(hijo.gameObject);
        }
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

    private void SpawnPieza(GameObject prefab, int x, int y)
    {
        if (prefab == null)
        {
            Debug.LogWarning($"Falta asignar un prefab en el ChessGameManager (Posición {x},{y})");
            return;
        }

        Vector2 pos = ChessGridUtility.GridAPosicion(x, y);
        Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity, transform);
    }

    private GameObject PrefabNegro(PieceSelector.TipoPieza tipo)
    {
        switch (tipo)
        {
            case PieceSelector.TipoPieza.Peon: return peonNegro;
            case PieceSelector.TipoPieza.Torre: return torreNegra;
            case PieceSelector.TipoPieza.Caballo: return caballoNegro;
            case PieceSelector.TipoPieza.Alfil: return alfilNegro;
            case PieceSelector.TipoPieza.Reina: return reinaNegra;
            case PieceSelector.TipoPieza.Rey: return reyNegro;
            default: return null;
        }
    }
}
