using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

namespace Aetheria.Core
{
    [RequireComponent(typeof(VideoPlayer))]
    public class IntroVideoController : MonoBehaviour
    {
        [Header("1. Video de Apertura")]
        [Tooltip("Arrastra aquí el archivo WhatsApp Video / IntroAetheria (.mp4).")]
        public VideoClip videoIntro;

        [Header("2. Música de Fondo sobre el Video")]
        [Tooltip("Arrastra aquí la música de fondo del juego (si queda vacío, intentará cargarla desde Resources).")]
        public AudioClip musicaDeFondo;

        [Tooltip("Ruta alternativa en Resources si no asignas el AudioClip arriba (sin extensión).")]
        public string rutaResourcesMusica = "Audio/MusicaFondo";

        [Range(0f, 1f)]
        public float volumenMusica = 0.45f;

        [Header("3. Transición al Nivel 1")]
        [Tooltip("Nombre exacto de la escena del Nivel 1 en Build Settings.")]
        public string escenaNivel1 = "Nivel1_Cementerio";

        [Tooltip("Permite saltar la intro con clic, Espacio o Escape.")]
        public bool permitirSaltar = true;

        VideoPlayer player;
        AudioSource musicaSource;
        GUIStyle skipStyle;
        bool terminando;
        float tiempoMostrandoBoton;

        void Awake()
        {
            // 1. Configurar cámara limpia con fondo negro
            var cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("CamaraIntro", typeof(Camera), typeof(AudioListener));
                cam = camObj.GetComponent<Camera>();
                cam.tag = "MainCamera";
            }
            if (cam.GetComponent<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            // 2. Configurar VideoPlayer silenciado
            player = GetComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.renderMode = VideoRenderMode.CameraNearPlane;
            player.targetCamera = cam;
            player.aspectRatio = VideoAspectRatio.FitInside;
            player.isLooping = false;
            player.audioOutputMode = VideoAudioOutputMode.None; // Silencia el audio interno del video

            if (videoIntro != null)
                player.clip = videoIntro;

            player.loopPointReached += AlTerminarVideo;
            player.errorReceived += (src, msg) =>
            {
                Debug.LogWarning("[Intro] No se pudo reproducir el video: " + msg);
                IrAlNivel1();
            };
        }

        IEnumerator Start()
        {
            // Espera 1 frame para que AudioManager (si existe en la escena) termine su Awake/Start
            yield return null;

            IniciarMusicaDeFondo();

            if (player.clip == null)
            {
                Debug.LogWarning("[Intro] Falta asignar el VideoClip. Cargando " + escenaNivel1);
                IrAlNivel1();
                yield break;
            }

            player.Prepare();
            while (!player.isPrepared)
                yield return null;

            player.Play();
        }

        void IniciarMusicaDeFondo()
        {
            AudioClip clipFinal = musicaDeFondo != null
                ? musicaDeFondo
                : Resources.Load<AudioClip>(rutaResourcesMusica);

            // Busca si ya existe un AudioManager global en la escena
            MonoBehaviour audioMgr = null;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb != null && mb.GetType().Name == "AudioManager")
                {
                    audioMgr = mb;
                    break;
                }
            }

            if (audioMgr != null)
            {
                var srcMgr = audioMgr.GetComponent<AudioSource>();
                if (clipFinal != null)
                {
                    var metodo = audioMgr.GetType().GetMethod("PlayLevelMusic");
                    if (metodo != null)
                    {
                        metodo.Invoke(audioMgr, new object[] { clipFinal });
                        return;
                    }
                }
                else if (srcMgr != null && srcMgr.clip != null)
                {
                    if (!srcMgr.isPlaying) srcMgr.Play();
                    return;
                }
            }

            // Si no hay AudioManager o no tenía clip, reproduce la música directamente en esta escena
            if (clipFinal != null)
            {
                musicaSource = gameObject.AddComponent<AudioSource>();
                musicaSource.clip = clipFinal;
                musicaSource.loop = true;
                musicaSource.volume = volumenMusica;
                musicaSource.spatialBlend = 0f;
                musicaSource.Play();
            }
        }

        void Update()
        {
            if (terminando || !permitirSaltar) return;

            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return))
            {
                if (tiempoMostrandoBoton <= 0f)
                    tiempoMostrandoBoton = 3.5f;
                else
                    IrAlNivel1();
            }

            if (tiempoMostrandoBoton > 0f)
                tiempoMostrandoBoton -= Time.deltaTime;
        }

        void OnGUI()
        {
            if (terminando || !permitirSaltar || tiempoMostrandoBoton <= 0f) return;

            if (skipStyle == null)
            {
                var tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, new Color(0.05f, 0.04f, 0.06f, 0.85f));
                tex.Apply();

                skipStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                skipStyle.normal.background = tex;
                skipStyle.normal.textColor = new Color(0.95f, 0.83f, 0.58f);
            }

            float w = 240f, h = 44f;
            if (GUI.Button(new Rect(Screen.width - w - 28f, Screen.height - h - 28f, w, h), "SALTAR INTRO  >>", skipStyle))
            {
                IrAlNivel1();
            }
        }

        void AlTerminarVideo(VideoPlayer vp)
        {
            IrAlNivel1();
        }

        void IrAlNivel1()
        {
            if (terminando) return;
            terminando = true;
            SceneManager.LoadScene(escenaNivel1);
        }

        void OnDestroy()
        {
            if (player != null)
                player.loopPointReached -= AlTerminarVideo;
        }
    }
}