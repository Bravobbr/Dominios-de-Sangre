using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aetheria.Core
{
    [DisallowMultipleComponent]
    public class TransicionNivelController : MonoBehaviour
    {
        [Header("Progresión de Escenas")]
        [Tooltip("Nombre exacto de la escena del siguiente nivel (ej. Nivel2_CatedralGotica). Déjalo vacío en el Nivel 3 para mostrar el cierre de campaña.")]
        public string escenaSiguienteNivel = "Nivel2_CatedralGotica";

        [Tooltip("Nombre exacto de la escena a cargar si el jugador elige salir (ej. EscenaIntro o MenuPrincipal).")]
        public string escenaMenuPrincipal = "EscenaIntro";

        [Header("Textos del Aviso entre Niveles")]
        public string tituloVictoria = "¡DOMINIO CONQUISTADO!";

        [TextArea(2, 4)]
        public string mensajeContinuar = "Has derrotado a la Sombra Eterna en este campo de batalla.\n¿Deseas continuar hacia el siguiente dominio?";

        [TextArea(2, 4)]
        public string mensajeCampanaCompleta = "La Fortaleza de Hierro ha caído y Aetheria vuelve a respirar.\nHas completado los tres dominios.";

        MonoBehaviour controladorNivel;
        EventInfo eventoPartidaTerminada;
        Action<string> manejadorVictoria;

        bool mostrarAviso;
        bool esUltimoNivel;

        Texture2D panelTex, dimTex, accentTex, btnTex, hoverTex;
        GUIStyle titleStyle, bodyStyle, btnStyle;

        void Start()
        {
            esUltimoNivel = string.IsNullOrWhiteSpace(escenaSiguienteNivel);

            // Busca automáticamente el script del nivel activo (Nivel 1, Nivel 2 o Nivel 3)
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                EventInfo ev = mb.GetType().GetEvent("PartidaTerminada");
                if (ev != null)
                {
                    controladorNivel = mb;
                    eventoPartidaTerminada = ev;
                    manejadorVictoria = AlTerminarPartida;
                    eventoPartidaTerminada.AddEventHandler(controladorNivel, manejadorVictoria);
                    break;
                }
            }

            if (controladorNivel == null)
            {
                Debug.LogWarning("[TransicionNivelController] No se encontró ningún controlador de nivel con el evento 'PartidaTerminada' en esta escena.", this);
            }
        }

        void AlTerminarPartida(string resultado)
        {
            // Solo muestra el aviso de progreso si el jugador ganó la partida
            if (!string.Equals(resultado, "VICTORIA", StringComparison.OrdinalIgnoreCase))
                return;

            // Oculta el panel GameOver interno del nivel para que no se encimen dos ventanas
            OcultarPanelGameOverDelNivel();
            mostrarAviso = true;
        }

        void OcultarPanelGameOverDelNivel()
        {
            if (controladorNivel == null) return;

            PropertyInfo propResultado = controladorNivel.GetType().GetProperty("Resultado");
            if (propResultado == null) return;

            object gameOverObj = propResultado.GetValue(controladorNivel);
            if (gameOverObj == null) return;

            MethodInfo metodoHide = gameOverObj.GetType().GetMethod("Hide");
            if (metodoHide != null)
                metodoHide.Invoke(gameOverObj, null);
        }

        Texture2D CrearTextura(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void InicializarEstilos()
        {
            if (titleStyle != null) return;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            panelTex = CrearTextura(new Color(0.045f, 0.043f, 0.065f, 0.96f));
            dimTex = CrearTextura(new Color(0.015f, 0.012f, 0.025f, 0.86f));
            accentTex = CrearTextura(new Color(0.68f, 0.50f, 0.24f));
            btnTex = CrearTextura(new Color(0.24f, 0.10f, 0.14f));
            hoverTex = CrearTextura(new Color(0.45f, 0.16f, 0.21f));

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 36,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            titleStyle.normal.textColor = new Color(0.95f, 0.83f, 0.58f);

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = font,
                fontSize = 21,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            bodyStyle.normal.textColor = new Color(0.90f, 0.87f, 0.82f);

            btnStyle = new GUIStyle(GUI.skin.button)
            {
                font = font,
                fontSize = 19,
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            btnStyle.normal.background = btnTex;
            btnStyle.hover.background = hoverTex;
            btnStyle.active.background = accentTex;
            btnStyle.normal.textColor = new Color(0.97f, 0.86f, 0.70f);
            btnStyle.hover.textColor = Color.white;
        }

        void OnGUI()
        {
            if (!mostrarAviso) return;

            InicializarEstilos();

            // Escalado proporcional 1600x900 idéntico al HUD de los niveles
            Matrix4x4 oldMatrix = GUI.matrix;
            float scale = Screen.height / 900f;
            float virtualWidth = Screen.width / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            // Fondo oscuro
            GUI.DrawTexture(new Rect(0, 0, virtualWidth, 900f), dimTex);

            float boxW = 680f, boxH = 360f;
            float boxX = (virtualWidth - boxW) * 0.5f;
            float boxY = (900f - boxH) * 0.5f;

            // Marco dorado y fondo del cuadro
            GUI.DrawTexture(new Rect(boxX, boxY, boxW, boxH), accentTex);
            GUI.DrawTexture(new Rect(boxX + 3f, boxY + 3f, boxW - 6f, boxH - 6f), panelTex);

            GUI.Label(new Rect(boxX + 30f, boxY + 32f, boxW - 60f, 60f),
                esUltimoNivel ? "¡CAMPAÑA COMPLETADA!" : tituloVictoria, titleStyle);

            GUI.DrawTexture(new Rect(boxX + 60f, boxY + 102f, boxW - 120f, 1f), accentTex);

            string texto = esUltimoNivel ? mensajeCampanaCompleta : mensajeContinuar;
            GUI.Label(new Rect(boxX + 40f, boxY + 120f, boxW - 80f, 110f), texto, bodyStyle);

            if (!esUltimoNivel)
            {
                if (GUI.Button(new Rect(boxX + 60f, boxY + 255f, 260f, 58f), "CONTINUAR", btnStyle))
                {
                    mostrarAviso = false;
                    SceneManager.LoadScene(escenaSiguienteNivel);
                }

                if (GUI.Button(new Rect(boxX + 360f, boxY + 255f, 260f, 58f), "SALIR", btnStyle))
                {
                    mostrarAviso = false;
                    SceneManager.LoadScene(escenaMenuPrincipal);
                }
            }
            else
            {
                if (GUI.Button(new Rect(boxX + (boxW - 300f) * 0.5f, boxY + 255f, 300f, 58f), "FINALIZAR", btnStyle))
                {
                    mostrarAviso = false;
                    SceneManager.LoadScene(escenaMenuPrincipal);
                }
            }

            GUI.matrix = oldMatrix;
        }

        void OnDestroy()
        {
            if (controladorNivel != null && eventoPartidaTerminada != null && manejadorVictoria != null)
                eventoPartidaTerminada.RemoveEventHandler(controladorNivel, manejadorVictoria);

            if (panelTex != null) Destroy(panelTex);
            if (dimTex != null) Destroy(dimTex);
            if (accentTex != null) Destroy(accentTex);
            if (btnTex != null) Destroy(btnTex);
            if (hoverTex != null) Destroy(hoverTex);
        }
    }
}