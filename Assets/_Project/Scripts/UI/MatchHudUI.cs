using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD ligero para mostrar turno, nivel, piezas capturadas/puntaje y mensajes del rival.
/// Crea su propia UI básica si no se asignan referencias, para no perder tiempo armando paneles.
/// </summary>
public class MatchHudUI : MonoBehaviour
{
    public static MatchHudUI Instance { get; private set; }

    private Text _txtNivelTurno;
    private Text _txtCapturasPuntaje;
    private Text _txtMensajeRival;

    private int _capturasBlancas; // Piezas negras capturadas por el jugador
    private int _capturasNegras;  // Piezas blancas capturadas por la IA
    private int _puntajeJugador;
    private float _tiempoMensajeRival;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        ConstruirHudSiNoExiste();
        ActualizarTextos();
    }

    private void Update()
    {
        if (_tiempoMensajeRival > 0f)
        {
            _tiempoMensajeRival -= Time.deltaTime;
            if (_tiempoMensajeRival <= 0f && _txtMensajeRival != null)
            {
                _txtMensajeRival.text = "";
            }
        }
    }

    public void ReiniciarHud(string nombreNivel = null)
    {
        _capturasBlancas = 0;
        _capturasNegras = 0;
        _puntajeJugador = 0;
        _tiempoMensajeRival = 0f;

        if (_txtMensajeRival != null)
        {
            string lvl = !string.IsNullOrEmpty(nombreNivel) ? nombreNivel : ObtenerNombreNivel();
            MostrarMensajeRival($"{lvl}: ¡A mover pieza!");
        }

        ActualizarTurno(true);
        ActualizarTextos();
    }

    public void ActualizarTurno(bool esTurnoBlancas)
    {
        if (_txtNivelTurno == null) return;
        string nivel = ObtenerNombreNivel();
        string turno = esTurnoBlancas ? "TURNO: BLANCAS" : "TURNO: NEGRAS (IA)";
        _txtNivelTurno.text = $"{nivel}  |  {turno}";
    }

    public void RegistrarCaptura(PieceSelector capturada, bool capturoBlanca)
    {
        if (capturada == null) return;

        int valor = ValorPieza(capturada.tipoPieza);

        if (capturoBlanca)
        {
            _capturasBlancas++;
            _puntajeJugador += valor;
        }
        else
        {
            _capturasNegras++;
            MostrarMensajeRival(LineaRivalPorCaptura(capturada.tipoPieza));
        }

        ActualizarTextos();
    }

    public void MostrarMensajeRival(string mensaje, float duracion = 3.2f)
    {
        if (_txtMensajeRival == null) return;
        _txtMensajeRival.text = mensaje;
        _tiempoMensajeRival = duracion;
    }

    private void ActualizarTextos()
    {
        if (_txtCapturasPuntaje != null)
        {
            _txtCapturasPuntaje.text =
                $"Puntos: {_puntajeJugador}   |   Bajas negras: {_capturasBlancas}   |   Bajas blancas: {_capturasNegras}";
        }
    }

    private string ObtenerNombreNivel()
    {
        if (LevelManager.Instance != null && LevelManager.Instance.CurrentLevel != null)
            return LevelManager.Instance.CurrentLevel.displayName;
        return "Nivel";
    }

    private static int ValorPieza(PieceSelector.TipoPieza tipo)
    {
        switch (tipo)
        {
            case PieceSelector.TipoPieza.Peon: return 100;
            case PieceSelector.TipoPieza.Caballo: return 300;
            case PieceSelector.TipoPieza.Alfil: return 350;
            case PieceSelector.TipoPieza.Torre: return 500;
            case PieceSelector.TipoPieza.Reina: return 900;
            case PieceSelector.TipoPieza.Rey: return 5000;
            default: return 0;
        }
    }

    private static string LineaRivalPorCaptura(PieceSelector.TipoPieza tipo)
    {
        switch (tipo)
        {
            case PieceSelector.TipoPieza.Reina: return "Rival: ¡Tu Reina ha caído!";
            case PieceSelector.TipoPieza.Torre: return "Rival: ¡Muro derribado!";
            case PieceSelector.TipoPieza.Caballo:
            case PieceSelector.TipoPieza.Alfil: return "Rival: Buena captura de las sombras.";
            default: return "Rival: Un paso más cerca.";
        }
    }

    private void ConstruirHudSiNoExiste()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject cGo = new GameObject("HUDCanvas");
            canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            cGo.AddComponent<CanvasScaler>();
            cGo.AddComponent<GraphicRaycaster>();
        }

        Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject panel = new GameObject("TopMatchHudPanel");
        panel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -8f);
        panelRect.sizeDelta = new Vector2(-24f, 68f);

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.06f, 0.09f, 0.78f);

        _txtNivelTurno = CrearTexto(panel.transform, fuente, 15, FontStyle.Bold,
            new Color(0.95f, 0.90f, 0.78f),
            new Vector2(12f, -6f), new Vector2(520f, 24f), TextAnchor.MiddleLeft);

        _txtCapturasPuntaje = CrearTexto(panel.transform, fuente, 14, FontStyle.Normal,
            new Color(0.82f, 0.85f, 0.90f),
            new Vector2(12f, -32f), new Vector2(650f, 26f), TextAnchor.MiddleLeft);

        _txtMensajeRival = CrearTexto(panel.transform, fuente, 14, FontStyle.Italic,
            new Color(1f, 0.55f, 0.45f),
            new Vector2(-12f, -18f), new Vector2(420f, 34f), TextAnchor.MiddleRight);

        RectTransform rivalRect = _txtMensajeRival.GetComponent<RectTransform>();
        rivalRect.anchorMin = new Vector2(1f, 1f);
        rivalRect.anchorMax = new Vector2(1f, 1f);
        rivalRect.pivot = new Vector2(1f, 1f);
    }

    private static Text CrearTexto(Transform padre, Font fuente, int tam, FontStyle estilo,
        Color color, Vector2 pos, Vector2 tamano, TextAnchor ancla)
    {
        GameObject go = new GameObject("HudText");
        go.transform.SetParent(padre, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamano;

        Text txt = go.AddComponent<Text>();
        txt.font = fuente;
        txt.fontSize = tam;
        txt.fontStyle = estilo;
        txt.color = color;
        txt.alignment = ancla;
        txt.raycastTarget = false;
        return txt;
    }
}