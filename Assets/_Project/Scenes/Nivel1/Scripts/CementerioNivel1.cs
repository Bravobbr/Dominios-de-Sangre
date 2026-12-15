using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using Aetheria.Nivel2; // reutiliza Posicion, Jugada, IANivel2 y GameOverUINivel2

namespace Aetheria.Nivel1
{
    [DisallowMultipleComponent]
    public class CementerioNivel1 : MonoBehaviour
    {
        [Header("Tutorial")]
        [Tooltip("Computadora pasiva: mueve al azar, nunca captura y evita dar jaque.")]
        public bool computadoraPasiva=true;
        [Tooltip("Verde para los movimientos libres; las capturas se marcan en rojo.")]
        public Color verdeMovimiento=new Color(.10f,.78f,.28f,.55f);
        // Los seis mensajes del tutorial (Documento final, tabla 4)
        static readonly string[,] Pasos={
            {"EL TABLERO","Este es el campo de batalla: 8 × 8 casillas en un campo santo. Tus tropas, la Luz Crepuscular, están abajo. La Sombra Eterna espera arriba."},
            {"SELECCIONAR","Haz clic izquierdo sobre una de tus fichas. Se marca con un borde rojo y aparecen las casillas a las que puede ir."},
            {"CÓMO SE MUEVEN","Peón: avanza y captura en diagonal. Caballo: salta en L. Alfil: diagonales. Torre: líneas rectas. Dama: ambas. Rey: un paso."},
            {"CAPTURAR","Las casillas verdes son movimientos libres. Las rojas son capturas: llega a una casilla con una ficha rival y desaparecerá."},
            {"PROTEGER AL REY","Si cae el Rey Aldric, la batalla está perdida. Vigila las amenazas y no dejes a tu rey en jaque. Torre, alfil y dama no saltan fichas."},
            {"EL PRIMER DOMINIO","Ya conoces lo básico, Estratega Supremo. Derrota al rey enemigo para completar la iniciación y marchar hacia la Guerra de Vanguardia."}
        };
        int paso;
        Transform nieblaRoot;
        [Tooltip("Opcional: 12 sprites originales del equipo (blancas 0-5, negras 6-11). Si no hay, se usa arte incluido.")]
        public Sprite[] spritesOriginales = new Sprite[12];
        [Range(1,3)] public int profundidadIA=2;

        [Header("Interfaz opcional")]
        [Tooltip("Activa el botón y menú de pausa, incluida la tecla Escape.")]
        public bool mostrarPausa=false;
        [Tooltip("Muestra el historial de jugadas en el panel derecho.")]
        public bool mostrarCronica=false;

        [Header("Indicadores de movimiento")]
        [Tooltip("Rojo intenso para las casillas de obsidiana.")]
        public Color rojoCasillaNegra=new Color(.92f,.035f,.075f,.70f);
        [Tooltip("Rojo más suave y transparente para las casillas de piedra.")]
        public Color rojoCasillaBlanca=new Color(.96f,.12f,.17f,.34f);

        [Header("Escena editable (asignación automática)")]
        [SerializeField] Transform escenarioGuardado;
        [SerializeField] Camera camaraGuardada;
        [SerializeField] Tilemap tableroGuardado;
        [SerializeField] Transform ejercitosGuardados;
        [SerializeField] Transform indicadoresGuardados;
        [SerializeField] SpriteRenderer[] fichasGuardadas=new SpriteRenderer[64];
        [SerializeField] AudioSource musicaGuardada;
        [SerializeField] AudioSource efectosGuardados;
        public Transform EscenarioGuardado => escenarioGuardado;

        public void AsignarEscena(Transform root,Camera camera,Tilemap board,
            Transform pieces,Transform markers,SpriteRenderer[] initial,AudioSource musica,AudioSource efectos)
        {
            escenarioGuardado=root;camaraGuardada=camera;tableroGuardado=board;
            ejercitosGuardados=pieces;indicadoresGuardados=markers;fichasGuardadas=initial;
            musicaGuardada=musica;efectosGuardados=efectos;
        }

        public event Action<string> PartidaTerminada;
        public Posicion Estado { get { return position; } }
        public GameOverUINivel2 Resultado { get { return gameOver; } }

        class Unit
        {
            public SpriteRenderer sr;
            public int piece,anim,initialOrder;
            public Vector3 baseScale,initialScale;
            public Color initialColor;
            public Quaternion initialRotation;
            public Sprite initialOverride,currentOverride;
        }

        readonly Unit[] initialUnits=new Unit[64];
        Posicion position;
        Unit[] units=new Unit[64];
        readonly Dictionary<string,Sprite> sprites=new Dictionary<string,Sprite>();
        readonly Dictionary<string,int> repetitions=new Dictionary<string,int>();
        readonly List<string> log=new List<string>();
        readonly List<GameObject> markers=new List<GameObject>();
        List<Jugada> legalSelection=new List<Jugada>(), promotions=new List<Jugada>();
        GameOverUINivel2 gameOver = new GameOverUINivel2();
        Camera cam;
        Tilemap tablero;
        Material unlit;
        Transform arena, pieceRoot, markerRoot;
        AudioSource music, sfx;
        Texture2D logo, panel, accent, dim, buttonTex, hoverTex;
        GUIStyle title, body, small, button, left, heading;
        int selected=-1,lastFrom=-1,lastTo=-1;
        bool busy,muted,paused;
        float clock;
        string status="Tu turno";
        static readonly string[] Names={"","Peon","Caballo","Alfil","Torre","Reina","Rey"};
        static readonly string[] Labels={"","Peón","Caballo","Alfil","Torre","Dama","Rey"};
        static readonly string[] Frames={"Idle0","Idle1","Move0","Move1","Attack0","Attack1"};
        const string ArteNivel="Nivel1/Arte/",ArtePiezas="Nivel2/Arte/";
        const float CamHeight=11.5f;
        const float VirtualWidth=1600,VirtualHeight=900;
        Rect viewport;

        Vector3 World(int idx)
        {
            if(tablero!=null)return tablero.GetCellCenterWorld(new Vector3Int(idx%8,idx/8,0));
            return new Vector3(idx%8-3.5f,idx/8-3.5f,0);
        }

        void Awake()
        {
            if(escenarioGuardado!=null)
            {
                if(!BindSavedStage())
                {
                    Debug.LogError("[Nivel 1] La escena editable está incompleta. Revisa las referencias o usa la herramienta Construir escena editable.",this);
                    enabled=false;return;
                }
            }
            else BuildStage();
            gameOver.Reiniciar+=Restart;
            Restart();
        }

        bool BindSavedStage()
        {
            if(camaraGuardada==null||tableroGuardado==null||ejercitosGuardados==null||
               indicadoresGuardados==null||fichasGuardadas==null||fichasGuardadas.Length!=64)return false;
            var initial=Posicion.Inicial();
            var used=new HashSet<SpriteRenderer>();
            for(int i=0;i<64;i++)
            {
                if(initial.B[i]==0)continue;
                var sr=fichasGuardadas[i];
                if(sr==null||!sr.transform.IsChildOf(ejercitosGuardados)||!used.Add(sr))return false;
            }
            arena=escenarioGuardado;cam=camaraGuardada;tablero=tableroGuardado;nieblaRoot=arena.Find("Niebla");
            pieceRoot=ejercitosGuardados;markerRoot=indicadoresGuardados;
            var tr=tablero.GetComponent<TilemapRenderer>();
            if(tr!=null)unlit=tr.sharedMaterial;
            if(cam.GetComponent<AudioListener>()==null)cam.gameObject.AddComponent<AudioListener>();
            logo=Resources.Load<Texture2D>("Nivel2/Arte/Logo");
            ResizeCamera();
            for(int i=0;i<64;i++)if(initial.B[i]!=0)
                initialUnits[i]=RememberUnit(fichasGuardadas[i],initial.B[i]);
            return true;
        }

        void OnDestroy()
        {
            gameOver.Reiniciar-=Restart;
            AudioListener.pause=false;
        }

        void BuildStage()
        {
            var shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline!=null?Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"):null;
            if(shader==null)shader=Shader.Find("Sprites/Default");
            if(shader!=null)unlit=new Material(shader);
            arena=new GameObject("Cementerio | Escenario").transform; arena.SetParent(transform,false);
            var cameraObject=new GameObject("Cámara Nivel 1",typeof(Camera),typeof(AudioListener));
            cameraObject.transform.SetParent(arena,false);cameraObject.transform.position=new Vector3(0,0,-10);
            cam=cameraObject.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=CamHeight/2;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.025f,.023f,.035f);
            cam.tag="MainCamera";cam.nearClipPlane=.01f;cam.farClipPlane=40;
            ResizeCamera();
            
            var bg=Render("Campo santo",LoadSprite(ArteNivel+"Cementerio"),Vector3.zero,-20,arena);
            Fit(bg,20.45f,CamHeight);
            var gridObject=new GameObject("Grid",typeof(Grid));gridObject.transform.SetParent(arena,false);
            gridObject.transform.localPosition=new Vector3(-4,-4,0);
            var boardObject=new GameObject("Tilemap | Losas claras y oscuras",typeof(Tilemap),typeof(TilemapRenderer));
            boardObject.transform.SetParent(gridObject.transform,false);
            var tilemap=boardObject.GetComponent<Tilemap>();tablero=tilemap;var tileRenderer=boardObject.GetComponent<TilemapRenderer>();tileRenderer.sortingOrder=0;if(unlit!=null)tileRenderer.sharedMaterial=unlit;
            var pale=ScriptableObject.CreateInstance<Tile>();pale.sprite=LoadSprite(ArteNivel+"LosaClara",192);pale.colliderType=Tile.ColliderType.None;
            var obs=ScriptableObject.CreateInstance<Tile>();obs.sprite=LoadSprite(ArteNivel+"LosaOscura",192);obs.colliderType=Tile.ColliderType.None;
            for(int x=0;x<8;x++)for(int y=0;y<8;y++)tilemap.SetTile(new Vector3Int(x,y,0),(x+y)%2==0?obs:pale);
            var frame=Render("Marco de piedra",SolidSprite(),Vector3.zero,-1,arena); Fit(frame,8.18f,8.18f);frame.color=new Color(.13f,.16f,.19f);
            nieblaRoot=new GameObject("Niebla").transform;nieblaRoot.SetParent(arena,false);
            for(int i=0;i<3;i++)
            {
                var fog=Render("Niebla "+(i+1),LoadSprite(ArteNivel+"Niebla",100),new Vector3(-8+i*8f,new[]{-2.6f,.5f,2.9f}[i],0),1,nieblaRoot);
                fog.color=new Color(1,1,1,.20f);
            }
            pieceRoot=new GameObject("Ejércitos").transform;pieceRoot.SetParent(arena,false);
            markerRoot=new GameObject("Indicadores").transform;markerRoot.SetParent(arena,false);
            logo=Resources.Load<Texture2D>("Nivel2/Arte/Logo");
        }

        Sprite LoadSprite(string key,float ppu=100)
        {
            if(sprites.TryGetValue(key,out Sprite result))return result;
            var persistent=Resources.Load<Sprite>(key);
            if(persistent!=null&&Mathf.Approximately(persistent.pixelsPerUnit,ppu))
            {sprites[key]=persistent;return persistent;}
            var t=Resources.Load<Texture2D>(key);
            if(t==null&&persistent!=null)t=persistent.texture;
            if(t==null){Debug.LogError("Falta recurso del Nivel 1: "+key);return SolidSprite();}
            result=Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,.5f),ppu,0,SpriteMeshType.FullRect);
            sprites[key]=result;return result;
        }

        Sprite SolidSprite()
        {
            if(sprites.TryGetValue("_solid",out Sprite s))return s;
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);tex.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});tex.Apply();
            s=Sprite.Create(tex,new Rect(0,0,2,2),new Vector2(.5f,.5f),2);sprites["_solid"]=s;return s;
        }

        SpriteRenderer Render(string n,Sprite s,Vector3 pos,int order,Transform parent)
        {
            var obj=new GameObject(n,typeof(SpriteRenderer));obj.transform.SetParent(parent,false);obj.transform.localPosition=pos;
            var sr=obj.GetComponent<SpriteRenderer>();sr.sprite=s;sr.sortingOrder=order;if(unlit!=null)sr.sharedMaterial=unlit;return sr;
        }

        static void Fit(SpriteRenderer sr,float w,float h)
        {
            var b=sr.sprite.bounds.size;sr.transform.localScale=new Vector3(w/Mathf.Max(.001f,b.x),h/Mathf.Max(.001f,b.y),1);
        }

        Sprite UnitSprite(int piece,int frame)
        {
            int idx=(piece>0?0:6)+Math.Abs(piece)-1;
            if(spritesOriginales!=null&&idx<spritesOriginales.Length&&spritesOriginales[idx]!=null)return spritesOriginales[idx];
            return LoadSprite(ArtePiezas+(piece>0?"Luz_":"Sombra_")+Names[Math.Abs(piece)]+"_"+Frames[frame]);
        }

        Unit Spawn(int p,int idx)
        {
            var sr=Render((p>0?"Luz ":"Sombra ")+Labels[Math.Abs(p)]+" "+Jugada.Casilla(idx),UnitSprite(p,0),World(idx),10,pieceRoot);
            sr.transform.position=World(idx);
            FitUnit(sr);
            return RememberUnit(sr,p);
        }

        Unit RememberUnit(SpriteRenderer sr,int p)
        {
            var expected=UnitSprite(p,0);
            var fallback=LoadSprite(ArtePiezas+(p>0?"Luz_":"Sombra_")+Names[Math.Abs(p)]+"_Idle0");
            Sprite custom=sr.sprite!=null&&sr.sprite!=expected&&sr.sprite!=fallback?sr.sprite:null;
            return new Unit {sr=sr,piece=p,anim=0,baseScale=sr.transform.localScale,
                initialScale=sr.transform.localScale,initialColor=sr.color,
                initialRotation=sr.transform.localRotation,initialOrder=sr.sortingOrder,
                initialOverride=custom,currentOverride=custom};
        }

        static void FitUnit(SpriteRenderer sr)
        {
            var b=sr.sprite.bounds.size;float scale=.98f/Mathf.Max(.001f,Mathf.Max(b.x,b.y));sr.transform.localScale=new Vector3(scale,scale,1);
        }

        IEnumerator Start()
        {
            // Espera 1 frame para que SceneManager.sceneLoaded y AudioManager.ProcesarAudioDeEscena() terminen primero
            yield return null;
            BuildAudio();
        }

        void BuildAudio()
        {
            AudioClip clipNivel = musicaGuardada != null && musicaGuardada.clip != null
                ? musicaGuardada.clip
                : (Resources.Load<AudioClip>("Nivel1/Audio/MusicaCementerio") ?? Resources.Load<AudioClip>("Nivel2/Audio/MarchaCatedral"));

            // Busca AudioManager sin depender de namespaces ni generar errores de compilación
            Component audioMgr = null;
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (mb != null && mb.GetType().Name == "AudioManager")
                {
                    audioMgr = mb;
                    break;
                }
            }

            if (audioMgr != null && clipNivel != null)
            {
                if (musicaGuardada != null)
                {
                    musicaGuardada.Stop();
                    musicaGuardada.enabled = false;
                }
                var metodo = audioMgr.GetType().GetMethod("PlayLevelMusic");
                if (metodo != null) metodo.Invoke(audioMgr, new object[] { clipNivel });
            }
            else
            {
                music = musicaGuardada;
                if (music == null)
                {
                    music = gameObject.AddComponent<AudioSource>();
                    music.volume = .32f;
                    music.spatialBlend = 0;
                    music.clip = clipNivel;
                }
                music.enabled = true;
                music.playOnAwake = false;
                music.loop = true;
                if (music.clip != null && !music.isPlaying) music.Play();
            }

            sfx = efectosGuardados;
            if (sfx == null)
            {
                sfx = gameObject.AddComponent<AudioSource>();
                sfx.spatialBlend = 0;
                sfx.volume = .72f;
            }
            sfx.playOnAwake = false;
        }

        void Sound(string key)
        {
            var clip = Resources.Load<AudioClip>("Nivel1/Audio/" + key) ?? Resources.Load<AudioClip>("Nivel2/Audio/" + key);
            if (!muted && clip != null && sfx != null) sfx.PlayOneShot(clip);
        }

        void ToggleAudio()
        {
            muted = !muted;
            AudioListener.pause = muted;
            if (music != null) music.mute = muted;
            if (sfx != null) sfx.mute = muted;
        }

        public void Restart()
        {
            if(pieceRoot==null||cam==null)return;
            StopAllCoroutines();ClearMarkers();
            position=Posicion.Inicial();units=new Unit[64];
            for(int i=0;i<64;i++)
            {
                int p=position.B[i];if(p==0)continue;
                var u=initialUnits[i];
                if(u==null||u.sr==null){u=Spawn(p,i);initialUnits[i]=u;}
                u.piece=p;u.anim=0;u.currentOverride=u.initialOverride;
                u.baseScale=u.initialScale;
                u.sr.transform.position=World(i);
                u.sr.transform.localRotation=u.initialRotation;
                u.sr.transform.localScale=u.initialScale;
                u.sr.color=u.initialColor;u.sr.sortingOrder=u.initialOrder;
                u.sr.sprite=u.currentOverride!=null?u.currentOverride:UnitSprite(p,0);
                u.sr.gameObject.SetActive(true);
                units[i]=u;
            }
            selected=-1;lastFrom=lastTo=-1;legalSelection.Clear();promotions.Clear();repetitions.Clear();log.Clear();
            repetitions[position.Key()]=1;gameOver.Hide();busy=false;paused=false;status="Tu turno";paso=0;
            Debug.Log("[Nivel 1] Tutorial: 32 unidades (16 Luz Crepuscular + 16 Sombra Eterna), computadora "+(computadoraPasiva?"pasiva":"activa")+".");
        }

        void ResizeCamera()
        {
            float aspect=(float)Screen.width/Mathf.Max(1,Screen.height), target=16f/9f;
            if(aspect>target){float w=target/aspect;cam.rect=new Rect((1-w)/2,0,w,1);}
            else {float h=aspect/target;cam.rect=new Rect(0,(1-h)/2,1,h);}
            viewport=cam.pixelRect;
        }

        void Update()
        {
            if(cam==null||position==null)return;
            ResizeCamera();
            if(!mostrarPausa)paused=false;
            if(!paused)
            {
                clock+=Time.deltaTime;
                if(nieblaRoot!=null)for(int i=0;i<nieblaRoot.childCount;i++)
                {
                    var f=nieblaRoot.GetChild(i);var fp=f.localPosition;
                    fp.x+=(.18f+.07f*i)*Time.deltaTime;if(fp.x>14f)fp.x=-14f;f.localPosition=fp;
                }
                foreach(var u in units)if(u!=null&&u.sr!=null)
                {
                    int f=u.anim*2+((int)(clock*(u.anim==0?2.5f:11f))%2);u.sr.sprite=u.currentOverride!=null?u.currentOverride:UnitSprite(u.piece,f);
                    float pulse=u.anim==0?1+.018f*Mathf.Sin(clock*3+u.sr.transform.position.x):u.anim==1?1+.035f*Mathf.Sin(clock*16):1+.09f*Mathf.Sin(clock*22);
                    u.sr.transform.localScale=u.baseScale*pulse;
                }
            }
        }

        void HandleInput()
        {
            Event e=Event.current;
            if(mostrarPausa&&e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape&&!gameOver.Visible&&promotions.Count==0&&!busy)
            {paused=!paused;e.Use();return;}
            if(paused||busy||gameOver.Visible||promotions.Count>0||position.Turn!=1)return;
            if(e.type!=EventType.MouseDown||e.button!=0)return;

            Vector2 mouse=new Vector2(e.mousePosition.x,Screen.height-e.mousePosition.y);
            if(!viewport.Contains(mouse))return;

            var ray=cam.ScreenPointToRay(new Vector3(mouse.x,mouse.y,0));
            var plane=new Plane(tablero!=null?tablero.transform.forward:Vector3.forward,World(0));
            if(!plane.Raycast(ray,out float distance))return;

            Vector3 m=ray.GetPoint(distance);
            Vector3Int cell=tablero!=null?tablero.WorldToCell(m):new Vector3Int(Mathf.FloorToInt(m.x+4),Mathf.FloorToInt(m.y+4),0);
            int x=cell.x,y=cell.y;
            if(x<0||x>7||y<0||y>7)return;
            e.Use();
            int sq=y*8+x;
            if(selected>=0)
            {
                var candidates=legalSelection.FindAll(j=>j.To==sq);
                if(candidates.Count>0)
                {
                    if(candidates.Count>1){promotions=candidates;status="Elige la coronación";return;}
                    BeginMove(candidates[0]);return;
                }
            }
            if(position.B[sq]>0)Select(sq);else Deselect();
        }

        void ClearMarkers(){foreach(var m in markers)if(m!=null){m.SetActive(false);Destroy(m);}markers.Clear();}

        void Mark(int idx,Color c,float size,int order)
        {
            var sr=Render("Marca "+Jugada.Casilla(idx),SolidSprite(),World(idx),order,markerRoot);sr.transform.position=World(idx);sr.color=c;Fit(sr,size,size);markers.Add(sr.gameObject);
        }

        void DrawLast()
        {
            if(lastFrom>=0)Mark(lastFrom,new Color(.85f,.62f,.19f,.25f),.98f,2);
            if(lastTo>=0)Mark(lastTo,new Color(.85f,.62f,.19f,.30f),.98f,2);
        }

        void Deselect(){selected=-1;legalSelection.Clear();ClearMarkers();DrawLast();}

        Color ColorMovimiento(int idx)
        {
            int x=idx%8,y=idx/8;
            return (x+y)%2==0?rojoCasillaNegra:rojoCasillaBlanca;
        }

        void Borde(int idx,Color color,int orden,float grosor=.065f)
        {
            Vector3 centro=World(idx);
            float desplazamiento=.49f-grosor/2f;
            for(int i=0;i<4;i++)
            {
                bool horizontal=i<2;
                float signo=(i%2==0)?1f:-1f;
                Vector3 offset=horizontal
                    ?new Vector3(0,signo*desplazamiento,0)
                    :new Vector3(signo*desplazamiento,0,0);
                var sr=Render("Borde "+Jugada.Casilla(idx),SolidSprite(),centro+offset,orden,markerRoot);
                sr.transform.position=centro+offset;
                sr.color=color;Fit(sr,horizontal ? .98f : grosor,horizontal ? grosor : .98f);
                markers.Add(sr.gameObject);
            }
        }

        void Select(int sq)
        {
            ClearMarkers();
            selected=sq;legalSelection=position.Legal().FindAll(m=>m.From==sq);

            Borde(sq,new Color(1f,.055f,.10f,.98f),5,.075f);
            var seen=new HashSet<int>();
            foreach(var m in legalSelection)
            {
                if(!seen.Add(m.To))continue;
                Color rojo=ColorMovimiento(m.To);
                Mark(m.To,position.Capture(m)?rojo:verdeMovimiento,.98f,4);
                if(position.Capture(m))
                    Borde(m.To,new Color(rojo.r,rojo.g,rojo.b,Mathf.Clamp01(rojo.a+.18f)),5);
            }
        }

        void BeginMove(Jugada m){busy=true;promotions.Clear();Deselect();StartCoroutine(AnimateMove(m));}

        IEnumerator AnimateMove(Jugada move)
        {
            int p=position.B[move.From];bool capture=position.Capture(move);
            int target=move.To;
            if(capture&&position.B[target]==0)target=move.To-position.Turn*8;
            Unit actor=units[move.From],victim=capture?units[target]:null;
            bool castle=Math.Abs(p)==6&&Math.Abs(move.To-move.From)==2;
            Unit rook=null;int rookFrom=-1,rookTo=-1;
            if(castle){int home=move.From/8*8;rookFrom=move.To>move.From?home+7:home;rookTo=move.To>move.From?home+5:home+3;rook=units[rookFrom];}
            actor.anim=1;if(rook!=null)rook.anim=1;
            if(sfx!=null)sfx.pitch=1;
            Sound(Math.Abs(p)==4?"Torre":Math.Abs(p)==5?"Reina":"Paso");
            float duration=.2f+Vector3.Distance(World(move.From),World(move.To))*.045f;
            for(float elapsed=0;elapsed<duration;elapsed+=Time.deltaTime)
            {
                float t=Mathf.SmoothStep(0,1,elapsed/duration);
                actor.sr.transform.position=Vector3.Lerp(World(move.From),World(move.To),t);
                if(rook!=null)rook.sr.transform.position=Vector3.Lerp(World(rookFrom),World(rookTo),t);
                yield return null;
            }
            actor.sr.transform.position=World(move.To);
            if(rook!=null){rook.sr.transform.position=World(rookTo);rook.anim=0;units[rookFrom]=null;units[rookTo]=rook;}
            if(victim!=null)
            {
                actor.anim=2;Sound("Impacto");victim.sr.sortingOrder=9;
                for(float t=0;t<.25f;t+=Time.deltaTime)
                {victim.sr.color=new Color(1,.25f,.28f,Mathf.Clamp01(1-t/.25f));yield return null;}
                victim.sr.gameObject.SetActive(false);units[target]=null;
            }
            units[move.From]=null;units[move.To]=actor;actor.anim=0;
            position.Play(move);
            if(move.Promotion!=0){actor.piece=position.B[move.To];actor.currentOverride=null;actor.sr.sprite=UnitSprite(actor.piece,0);FitUnit(actor.sr);actor.baseScale=actor.sr.transform.localScale;}
            lastFrom=move.From;lastTo=move.To;Deselect();
            log.Add((p>0?"Luz  ":"Sombra  ")+move+(capture?"  ×":""));
            string key=position.Key();repetitions.TryGetValue(key,out int count);repetitions[key]=count+1;
            if(FinishIfNeeded()){busy=false;yield break;}
            status=position.Check(position.Turn)?"¡Jaque!":position.Turn==1?"Tu turno":"La Sombra piensa…";
            if(position.Turn==-1)
            {
                yield return new WaitForSeconds(.55f);
                var answer=ElegirComputadora();
                yield return AnimateMove(answer);
            }
            else busy=false;
        }

        Jugada ElegirComputadora()
        {
            if(!computadoraPasiva)return IANivel2.Choose(position,profundidadIA);
            var legales=position.Legal();
            var calmas=legales.FindAll(m=>!position.Capture(m));
            if(calmas.Count==0)calmas=legales;
            var sinJaque=calmas.FindAll(m=>!position.After(m).Check(1));
            var lista=sinJaque.Count>0?sinJaque:calmas;
            return lista[UnityEngine.Random.Range(0,lista.Count)];
        }

        bool FinishIfNeeded()
        {
            var moves=position.Legal();string result=null,why=null;
            if(moves.Count==0)
            {if(position.Check(position.Turn)){result=position.Turn==-1?"VICTORIA":"DERROTA";why=position.Turn==-1?"Jaque mate. La Luz Crepuscular vence.":"Jaque mate. La Sombra Eterna vence.";}
             else{result="TABLAS";why="Rey ahogado: sin jugadas legales.";}}
            else if(position.Insufficient()){result="TABLAS";why="Material insuficiente para dar mate.";}
            else if(position.Halfmove>=100){result="TABLAS";why="50 movimientos sin captura ni avance de peón.";}
            else if(repetitions[position.Key()]>=3){result="TABLAS";why="Triple repetición de posición.";}
            if(result==null)return false;
            status=result;gameOver.Show(result,why);PartidaTerminada?.Invoke(result);return true;
        }

        Texture2D ColorTexture(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}

        void Styles()
        {
            if(title!=null)return;
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            panel=ColorTexture(new Color(.045f,.043f,.065f,.86f));dim=ColorTexture(new Color(.018f,.017f,.03f,.87f));accent=ColorTexture(new Color(.61f,.46f,.27f));
            buttonTex=ColorTexture(new Color(.22f,.105f,.15f));hoverTex=ColorTexture(new Color(.40f,.16f,.21f));
            title=TextStyle(font,42,new Color(.94f,.83f,.60f),TextAnchor.MiddleCenter,true);
            body=TextStyle(font,23,new Color(.88f,.85f,.81f),TextAnchor.MiddleCenter,false);
            small=TextStyle(font,17,new Color(.65f,.63f,.65f),TextAnchor.MiddleCenter,false);
            left=TextStyle(font,19,new Color(.86f,.82f,.74f),TextAnchor.UpperLeft,false);
            heading=TextStyle(font,22,new Color(.90f,.71f,.42f),TextAnchor.MiddleLeft,true);
            button=TextStyle(font,20,new Color(.97f,.86f,.70f),TextAnchor.MiddleCenter,true);button.normal.background=buttonTex;button.hover.background=hoverTex;button.active.background=accent;button.hover.textColor=Color.white;button.active.textColor=Color.white;
        }

        GUIStyle TextStyle(Font f,int size,Color color,TextAnchor align,bool bold)
        {var s=new GUIStyle(GUI.skin.label){font=f,fontSize=size,alignment=align,wordWrap=true,fontStyle=bold?FontStyle.Bold:FontStyle.Normal};s.normal.textColor=color;return s;}

        void Box(Rect r)
        {GUI.DrawTexture(r,accent);GUI.DrawTexture(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),panel);}

        int Count(int side){int n=0;foreach(int p in position.B)if(p*side>0)n++;return n;}

        Vector2 PuntoHUD(Vector3 world)
        {
            var screen=cam.WorldToScreenPoint(world);
            return new Vector2((screen.x-viewport.x)*VirtualWidth/Mathf.Max(1,viewport.width),
                (viewport.yMax-screen.y)*VirtualHeight/Mathf.Max(1,viewport.height));
        }

        void OnGUI()
        {
            if(position==null||cam==null)return;
            HandleInput();
            Styles();
            Matrix4x4 old=GUI.matrix;float scale=viewport.height/VirtualHeight;
            GUI.matrix=Matrix4x4.TRS(new Vector3(viewport.x,Screen.height-viewport.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));

            bool pa=mostrarPausa;
            Box(new Rect(30,32,410,pa?836:806));
            if(mostrarCronica)Box(new Rect(1160,32,410,836));
            if(logo!=null)GUI.DrawTexture(new Rect(49,55,372,112),logo,ScaleMode.ScaleToFit);
            GUI.Label(new Rect(54,169,362,39),"NIVEL I  ·  EL CEMENTERIO",small);
            GUI.DrawTexture(new Rect(56,214,358,1),accent);
            GUI.Label(new Rect(56,222,358,34),"INICIACIÓN  ·  "+(paso+1)+" / "+Pasos.GetLength(0),small);
            GUI.Label(new Rect(56,258,358,38),Pasos[paso,0],heading);
            GUI.Label(new Rect(56,300,358,250),Pasos[paso,1],left);
            GUI.enabled=!gameOver.Visible&&promotions.Count==0;
            GUI.enabled=GUI.enabled&&paso>0;
            if(GUI.Button(new Rect(56,556,174,44),"ANTERIOR",button))paso--;
            GUI.enabled=!gameOver.Visible&&promotions.Count==0&&paso<Pasos.GetLength(0)-1;
            if(GUI.Button(new Rect(240,556,174,44),"SIGUIENTE",button))paso++;
            GUI.enabled=true;
            GUI.DrawTexture(new Rect(56,612,358,1),accent);
            GUI.Label(new Rect(56,620,358,34),"ESTADO",heading);
            GUI.Label(new Rect(56,656,358,34),status,left);
            GUI.Label(new Rect(56,692,358,30),"Luz  "+Count(1)+"   ·   Sombra  "+Count(-1),small);
            GUI.enabled=!busy&&promotions.Count==0&&!gameOver.Visible;
            if(pa&&GUI.Button(new Rect(56,730,358,40),paused?"REANUDAR":"PAUSA",button))paused=!paused;
            if(GUI.Button(new Rect(56,pa?776:734,358,42),"REINICIAR",button))Restart();
            GUI.enabled=!gameOver.Visible&&promotions.Count==0;
            if(GUI.Button(new Rect(56,pa?824:784,358,36),muted?"AUDIO DESACTIVADO":"AUDIO ACTIVADO",button))ToggleAudio();
            GUI.enabled=true;
            if(mostrarCronica)
            {
                GUI.Label(new Rect(1184,56,362,50),"CRÓNICA DEL COMBATE",heading);
                GUI.DrawTexture(new Rect(1184,111,362,1),accent);
                GUI.Label(new Rect(1184,125,362,32),"Ronda "+position.Fullmove,small);
                int start=Math.Max(0,log.Count-15);
                for(int i=start;i<log.Count;i++)GUI.Label(new Rect(1184,173+(i-start)*34,362,31),(i+1)+".  "+log[i],left);
                GUI.DrawTexture(new Rect(1184,707,362,1),accent);
                GUI.Label(new Rect(1184,723,362,110),"P  Peón    C  Caballo\nA  Alfil     T  Torre\nD  Dama    R  Rey",left);
            }
            Vector3 right=World(1)-World(0),up=World(8)-World(0);
            for(int i=0;i<8;i++)
            {
                Vector2 file=PuntoHUD(World(i)-up*.80f);
                Vector2 rank=PuntoHUD(World(i*8)-right*.73f);
                GUI.Label(new Rect(file.x-39,file.y-15,78,30),((char)('a'+i)).ToString(),small);
                GUI.Label(new Rect(rank.x-17,rank.y-39,34,78),(i+1).ToString(),small);
            }
            if(mostrarPausa&&paused)
            {GUI.DrawTexture(new Rect(0,0,1600,900),dim);Box(new Rect(540,310,520,280));GUI.Label(new Rect(560,340,480,72),"PAUSA",title);if(GUI.Button(new Rect(650,452,300,60),"REANUDAR",button))paused=false;}
            if(promotions.Count>0)
            {
                GUI.DrawTexture(new Rect(0,0,1600,900),dim);Box(new Rect(445,285,710,330));GUI.Label(new Rect(455,307,690,70),"CORONACIÓN",title);
                GUI.Label(new Rect(470,384,660,48),"Escoge la nueva unidad de tu peón.",body);
                var copy=new List<Jugada>(promotions);
                for(int i=0;i<copy.Count;i++){var choice=copy[i];if(GUI.Button(new Rect(469+i*166,470,158,74),Labels[choice.Promotion],button)){BeginMove(choice);break;}}
            }
            gameOver.Draw(title,body,button,dim,accent);
            GUI.matrix=old;
        }
    }
}