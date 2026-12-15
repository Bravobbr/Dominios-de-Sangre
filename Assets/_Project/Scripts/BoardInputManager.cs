using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardInputManager : MonoBehaviour
{
    private PieceSelector piezaSeleccionada;
    private List<Vector2Int> movimientosValidos = new List<Vector2Int>();
    private BoardHighlighter highlighter;

    private bool esTurnoBlancas = true;
    private bool juegoTerminado = false;
    private bool iaPensando = false;
    private bool isMoving = false; // Evita clics mientras las piezas se mueven

    private void Start()
    {
        highlighter = Object.FindObjectOfType<BoardHighlighter>();
        if (MatchHudUI.Instance == null)
        {
            GameObject hudGo = new GameObject("MatchHudUI");
            hudGo.AddComponent<MatchHudUI>();
        }
        if (MatchHudUI.Instance != null)
        {
            MatchHudUI.Instance.ReiniciarHud();
        }
    }

    private void Update()
    {
        if (juegoTerminado || !esTurnoBlancas || iaPensando || isMoving) return;

        if (!Input.GetMouseButtonDown(0)) return;

        float zDistancia = Mathf.Abs(Camera.main.transform.position.z);
        Vector3 mouseMundo = Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistancia));
        Vector2Int clickGrid = ChessGridUtility.PosicionAGrid(new Vector2(mouseMundo.x, mouseMundo.y));

        if (piezaSeleccionada != null && movimientosValidos.Contains(clickGrid))
        {
            StartCoroutine(MoverPiezaCoroutine(piezaSeleccionada, clickGrid));
            return;
        }

        var piezaClick = BoardHighlighter.ObtenerPiezaEnGrid(clickGrid);
        if (piezaClick != null && piezaClick.esBlanca)
        {
            Seleccionar(piezaClick);
        }
        else
        {
            Deseleccionar();
        }
    }

    private void Seleccionar(PieceSelector pieza)
    {
        if (highlighter == null) return;
        Deseleccionar();
        piezaSeleccionada = pieza;
        pieza.Resaltar(true);
        movimientosValidos = highlighter.ObtenerListaMovimientos(pieza);
        highlighter.DibujarMarcadores(movimientosValidos);
    }

    private void Deseleccionar()
    {
        if (piezaSeleccionada != null) piezaSeleccionada.Resaltar(false);
        piezaSeleccionada = null;
        movimientosValidos.Clear();
        if (highlighter != null) highlighter.LimpiarMarcadores();
    }

    // --- Animación de movimiento suave + game feel ---
    private IEnumerator MoverPiezaCoroutine(PieceSelector pieza, Vector2Int destino)
    {
        isMoving = true;
        Deseleccionar();

        // ¿La pieza que se mueve es una torre? (para clangs/game feel)
        bool esTorre = pieza.tipoPieza == PieceSelector.TipoPieza.Torre;

        // Lógica de captura
        var piezaEnemiga = BoardHighlighter.ObtenerPiezaEnGrid(destino);
        bool huboCaptura = piezaEnemiga != null && piezaEnemiga.esBlanca != pieza.esBlanca;

        if (huboCaptura)
        {
            Vector3 posCaptura = piezaEnemiga.transform.position;
            Vector3 posAtacante = pieza.transform.position;
            bool esRey = piezaEnemiga.tipoPieza == PieceSelector.TipoPieza.Rey;

            if (MatchHudUI.Instance != null)
            {
                MatchHudUI.Instance.RegistrarCaptura(piezaEnemiga, pieza.esBlanca);
            }

            if (esTorre) PlayTowerImpact(posCaptura, posAtacante);
            else PlayGenericImpact(posCaptura, esRey);

            // Humo oscuro y ceniza al capturar
            int cantidadHumo = (esTorre || esRey) ? 22 : 13;
            float escalaHumo = (esTorre || esRey) ? 0.42f : 0.32f;
            SmokeAshVFX.Spawn(posCaptura, cantidadHumo, 2.5f, 0.7f, escalaHumo);

            if (esRey)
            {
                DestruirYTerminar(pieza, piezaEnemiga);
                yield break;
            }

            Destroy(piezaEnemiga.gameObject);
        }
        else if (esTorre)
        {
            // Clang ligero al mover una torre sin capturar.
            if (AudioManager.Instance != null) AudioManager.Instance.PlayTowerMove();
        }

        Vector2 posMundo = ChessGridUtility.GridAPosicion(destino.x, destino.y);
        Vector3 posDestino = new Vector3(posMundo.x, posMundo.y, pieza.transform.position.z);

        // Deslizar la pieza
        while (Vector3.Distance(pieza.transform.position, posDestino) > 0.01f)
        {
            pieza.transform.position = Vector3.MoveTowards(pieza.transform.position, posDestino, 10f * Time.deltaTime);
            yield return null;
        }

        pieza.transform.position = posDestino;

        esTurnoBlancas = !esTurnoBlancas;
        if (MatchHudUI.Instance != null)
        {
            MatchHudUI.Instance.ActualizarTurno(esTurnoBlancas);
        }
        Debug.Log($"Turno de las: {(esTurnoBlancas ? "Blancas" : "Negras")}");
        isMoving = false;

        // Si es el turno de la IA, que piense
        if (!esTurnoBlancas && !juegoTerminado)
        {
            StartCoroutine(TurnoIA());
        }
    }

    /// <summary>
    /// Efectos de impacto cuando una torre captura: clang fuerte con eco,
    /// screen shake con retroceso direccional, micro-hitstop y chispas.
    /// </summary>
    private void PlayTowerImpact(Vector3 posicion, Vector3 desde)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayTowerCapture();

        Vector2 direccion = (Vector2)(posicion - desde);
        if (direccion.sqrMagnitude < 0.0001f) direccion = Vector2.up;
        direccion.Normalize();

        var shaker = CameraShaker.EnsureExists();
        if (shaker != null)
        {
            shaker.Shake(0.5f, 0.55f, direccion, 0.22f);
            shaker.HitStop();
        }

        SparkBurstVFX.Spawn(posicion, new Color(1f, 0.62f, 0.18f), 28, 8f, 1.2f, true, true, true);
    }

    /// <summary>Impacto sutil para capturas del resto de piezas.</summary>
    private void PlayGenericImpact(Vector3 posicion, bool fuerte)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayImpact(fuerte);

        var shaker = CameraShaker.EnsureExists();
        if (shaker != null)
            shaker.Shake(fuerte ? 0.3f : 0.18f, fuerte ? 0.30f : 0.14f);

        SparkBurstVFX.Spawn(posicion, new Color(1f, 0.55f, 0.2f),
            fuerte ? 16 : 9, fuerte ? 5f : 3.6f, fuerte ? 1f : 0.85f,
            false, fuerte, true);
    }

    private IEnumerator TurnoIA()
    {
        iaPensando = true;
        yield return new WaitForSeconds(1.5f);

        if (juegoTerminado) yield break;

        // Estrategia según el nivel activo.
        var estrategia = BlackAIStrategy.RandomCapture;
        var nivelActual = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;

        if (nivelActual != null && nivelActual.useAggressiveAI)
        {
            estrategia = BlackAIStrategy.AggressiveLongRange;
        }
        else if (nivelActual != null && nivelActual.useSiegeAI)
        {
            estrategia = BlackAIStrategy.Siege;
        }

        var eleccion = BlackAI.ElegirMovimiento(estrategia, highlighter);

        if (!eleccion.HasValue)
        {
            Debug.Log("La IA no tiene movimientos válidos.");
            juegoTerminado = true;
            iaPensando = false;
            yield break;
        }

        iaPensando = false;
        StartCoroutine(MoverPiezaCoroutine(eleccion.Value.pieza, eleccion.Value.destino));
    }

    /// <summary>Reinicia el estado de turnos/IA (al cambiar de nivel).</summary>
    public void ResetState()
    {
        StopAllCoroutines();
        juegoTerminado = false;
        esTurnoBlancas = true;
        iaPensando = false;
        isMoving = false;
        Deseleccionar();
        if (MatchHudUI.Instance != null)
        {
            MatchHudUI.Instance.ReiniciarHud();
        }
    }

    private void DestruirYTerminar(PieceSelector atacante, PieceSelector reyCapturado)
    {
        Vector2 posMundo = reyCapturado.transform.position;
        atacante.transform.position = new Vector3(posMundo.x, posMundo.y, atacante.transform.position.z);
        Destroy(reyCapturado.gameObject);

        juegoTerminado = true;
        Deseleccionar();

        string ganador = atacante.esBlanca ? "BLANCAS" : "NEGRAS";

        if (GameOverUI.Instance != null)
        {
            GameOverUI.Instance.MostrarGameOver(ganador);
        }

        Debug.Log($"<color=red><size=18>¡JAQUE MATE! GANAN LAS {ganador}.</size></color>");
    }
}