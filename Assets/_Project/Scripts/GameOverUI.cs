using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameOverUI : MonoBehaviour
{
    public static GameOverUI Instance;

    [Header("Referencias de UI")]
    public GameObject panelGameOver;
    public UnityEngine.UI.Text textoGameOverLegacy; 
    public TMPro.TextMeshProUGUI textoGameOverTMP;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void MostrarGameOver(string bandoGanador)
    {
        if (panelGameOver != null)
        {
            panelGameOver.SetActive(true);
            
            string mensajeFinal = $"GAME OVER\n¡Ganan las {bandoGanador}!";

            if (textoGameOverLegacy != null) textoGameOverLegacy.text = mensajeFinal;
            if (textoGameOverTMP != null) textoGameOverTMP.text = mensajeFinal;

            // Iniciamos la animación de la sangre
            StartCoroutine(AnimarSangreYTexto());
        }
        else
        {
            Debug.LogError("¡Falta asignar el PanelGameOver en el Inspector!");
        }
    }

    private IEnumerator AnimarSangreYTexto()
    {
        // Usamos el nombre completo para evitar cualquier error de compilación
        UnityEngine.UI.Image fondo = panelGameOver.GetComponent<UnityEngine.UI.Image>();
        
        float tiempo = 0f;

        // Efecto de pulso infinito para la sangre
        while (true)
        {
            tiempo += Time.deltaTime * 4f;
            
            // Hacemos que el color rojo sangre oscile entre un tono oscuro y uno más brillante
            if (fondo != null)
            {
                float oscilacion = Mathf.PingPong(tiempo, 1f);
                Color colorSangre = Color.Lerp(new Color(0.3f, 0f, 0f, 0.9f), new Color(0.6f, 0f, 0f, 0.9f), oscilacion);
                fondo.color = colorSangre;
            }

            yield return null;
        }
    }
}