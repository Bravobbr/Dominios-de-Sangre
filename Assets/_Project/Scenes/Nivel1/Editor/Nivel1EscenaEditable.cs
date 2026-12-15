#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using Aetheria.Nivel1;
using Aetheria.Nivel2;

/// <summary>Construye objetos persistentes en edición; nunca ejecuta lógica de partida.</summary>
public static class Nivel1EscenaEditable
{
    const string BasePath="Assets/_Project/Nivel1";
    const string PiezasPath="Assets/_Project/Nivel2/Resources/Nivel2/Arte/";
    const string ArtPath=BasePath+"/Resources/Nivel1/Arte/";
    const string AudioPath=BasePath+"/Resources/Nivel1/Audio/";
    const string AssetsPath=BasePath+"/EscenaGenerada";
    const string RootName="Cementerio | Escenario";
    static readonly string[] Names={"","Peon","Caballo","Alfil","Torre","Reina","Rey"};
    static readonly string[] Labels={"","Peón","Caballo","Alfil","Torre","Dama","Rey"};

    [MenuItem("Dominios de Sangre/Nivel 1/Construir escena editable")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {EditorUtility.DisplayDialog("Nivel 1","Detén Play antes de construir la escena.","Aceptar");return;}
        var scene=SceneManager.GetActiveScene();
        if(!scene.IsValid()||!scene.isLoaded)
        {EditorUtility.DisplayDialog("Nivel 1","Abre la escena del Nivel 1.","Aceptar");return;}
        var controllers=scene.GetRootGameObjects()
            .SelectMany(g=>g.GetComponentsInChildren<CementerioNivel1>(true)).ToArray();
        if(controllers.Length!=1)
        {EditorUtility.DisplayDialog("Nivel 1","Debe haber exactamente un CementerioNivel1 en la escena activa. Abre Nivel2_CatedralGotica.","Aceptar");return;}
        var level=controllers[0];
        var previous=level.EscenarioGuardado;
        if(previous==null)previous=level.transform.Find(RootName);
        if(previous!=null&&(previous==level.transform||!previous.IsChildOf(level.transform)))
        {EditorUtility.DisplayDialog("Nivel 1","La referencia del escenario no pertenece al controlador. Revísala en el Inspector.","Aceptar");return;}
        if(previous!=null&&!EditorUtility.DisplayDialog("Reconstruir escenario",
            "Ya hay un escenario guardado. Reconstruir reemplazará los objetos de ese escenario y sus cambios manuales. Los demás objetos de tu escena no se tocarán.",
            "Reconstruir","Cancelar"))return;

        Transform root=null;
        try
        {
            EnsureAssetFolder();
            // Las referencias de la escena apuntan a sprites importados y a Tile assets reales.
            var background=ImportSprite(ArtPath+"Cementerio.png",100);
            var pale=GetTile("LosaClara",ImportSprite(ArtPath+"LosaClara.png",192));
            var dark=GetTile("LosaOscura",ImportSprite(ArtPath+"LosaOscura.png",192));
            var white=WhiteSprite();
            var mat=GetMaterial();
            Sprite[] idle=new Sprite[12];
            for(int i=0;i<12;i++)
            {
                int k=i%6+1;
                if(level.spritesOriginales!=null&&i<level.spritesOriginales.Length&&level.spritesOriginales[i]!=null)
                    idle[i]=level.spritesOriginales[i];
                else idle[i]=ImportSprite(PiezasPath+(i<6?"Luz_":"Sombra_")+Names[k]+"_Idle0.png",100);
            }
            AssetDatabase.SaveAssets();

            root=Child(level.transform,RootName);
            var cameraObject=Child(root,"Cámara Nivel 1");
            cameraObject.localPosition=new Vector3(0,0,-10);
            cameraObject.gameObject.tag="MainCamera";
            var camera=cameraObject.gameObject.AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=5.75f;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.023f,.035f);
            camera.nearClipPlane=.01f;camera.farClipPlane=40;
            cameraObject.gameObject.AddComponent<AudioListener>();

            var bg=Render(root,"Campo santo",background,mat,-20,Vector3.zero);
            Fit(bg,20.45f,11.5f);
            var bronze=Render(root,"Marco de piedra",white,mat,-1,Vector3.zero);
            bronze.color=new Color(.13f,.16f,.19f);
            Fit(bronze,8.18f,8.18f);

            var gridRoot=Child(root,"Grid");
            gridRoot.localPosition=new Vector3(-4,-4,0);
            gridRoot.gameObject.AddComponent<Grid>();
            var boardRoot=Child(gridRoot,"Tilemap | Losas claras y oscuras");
            var board=boardRoot.gameObject.AddComponent<Tilemap>();
            var tileRenderer=boardRoot.gameObject.AddComponent<TilemapRenderer>();
            tileRenderer.sortingOrder=0;tileRenderer.sharedMaterial=mat;
            for(int x=0;x<8;x++)for(int y=0;y<8;y++)
                board.SetTile(new Vector3Int(x,y,0),(x+y)%2==0?dark:pale);
            board.RefreshAllTiles();

            var fogRoot=Child(root,"Niebla");
            var fogSprite=ImportSprite(ArtPath+"Niebla.png",100);
            for(int i=0;i<3;i++)
            {
                var fog=Render(fogRoot,"Niebla "+(i+1),fogSprite,mat,1,new Vector3(-8+i*8f,new[]{-2.6f,.5f,2.9f}[i],0));
                fog.color=new Color(1,1,1,.20f);
            }
            var armies=Child(root,"Ejércitos");
            var luz=Child(armies,"Luz Crepuscular");
            var sombra=Child(armies,"Sombra Eterna");
            var position=Posicion.Inicial();
            var pieces=new SpriteRenderer[64];
            for(int i=0;i<64;i++)
            {
                int p=position.B[i];if(p==0)continue;
                int index=(p>0?0:6)+Math.Abs(p)-1;
                var sr=Render(p>0?luz:sombra,Labels[Math.Abs(p)]+" "+Jugada.Casilla(i),idle[index],mat,10,Vector3.zero);
                sr.transform.position=board.GetCellCenterWorld(new Vector3Int(i%8,i/8,0));
                float size=.98f/Mathf.Max(.001f,Mathf.Max(sr.sprite.bounds.size.x,sr.sprite.bounds.size.y));
                sr.transform.localScale=new Vector3(size,size,1);
                pieces[i]=sr;
            }
            var indicators=Child(root,"Indicadores de selección");
            var audioRoot=Child(root,"Audio");
            var music=Child(audioRoot,"Música del cementerio").gameObject.AddComponent<AudioSource>();
            music.playOnAwake=false;music.loop=true;music.volume=.32f;music.spatialBlend=0;
            music.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(AudioPath+"MusicaCementerio.wav");
            var effects=Child(audioRoot,"Efectos de combate").gameObject.AddComponent<AudioSource>();
            effects.playOnAwake=false;effects.loop=false;effects.volume=.72f;effects.spatialBlend=0;
            if(music.clip==null)throw new InvalidOperationException("Falta MusicaCementerio.wav.");

            // Primero terminamos la construcción; después sustituimos la referencia anterior.
            Undo.RegisterCreatedObjectUndo(root.gameObject,"Construir escenario editable del Nivel 1");
            Undo.RecordObject(level,"Guardar referencias de la Catedral");
            level.AsignarEscena(root,camera,board,armies,indicators,pieces,music,effects);
            if(previous!=null)Undo.DestroyObjectImmediate(previous.gameObject);
            EditorUtility.SetDirty(level);EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject=root.gameObject;
            Debug.Log("[Nivel 1] Escena editable construida: 64 casillas, 32 fichas, cámara y audio.",level);
            EditorUtility.DisplayDialog("Escena editable preparada",
                "Ya puedes expandir Catedral | Escenario en Hierarchy. Guarda la escena con Ctrl+S y pulsa Play. No es necesario volver a construirla cada vez.",
                "Aceptar");
        }
        catch(Exception ex)
        {
            if(root!=null&&level.EscenarioGuardado!=root)UnityEngine.Object.DestroyImmediate(root.gameObject);
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("No se pudo construir",
                "Revisa Console. Detalle: "+ex.Message,"Aceptar");
        }
    }

    [MenuItem("Dominios de Sangre/Nivel 1/Comprobar escena editable")]
    public static void Check()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var level=SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(g=>g.GetComponentsInChildren<CementerioNivel1>(true)).FirstOrDefault();
        if(level==null||level.EscenarioGuardado==null)
        {EditorUtility.DisplayDialog("Nivel 1","Primero construye la escena editable.","Aceptar");return;}
        var root=level.EscenarioGuardado;
        var board=root.GetComponentInChildren<Tilemap>(true);
        int tiles=0;
        if(board!=null)for(int x=0;x<8;x++)for(int y=0;y<8;y++)if(board.HasTile(new Vector3Int(x,y,0)))tiles++;
        int units=0;var armies=root.Find("Ejércitos");
        if(armies!=null)units=armies.GetComponentsInChildren<SpriteRenderer>(true).Length;
        int cameras=root.GetComponentsInChildren<Camera>(true).Length;
        int listeners=root.GetComponentsInChildren<AudioListener>(true).Length;
        string report=$"Casillas: {tiles}/64\nFichas: {units}/32\nCámaras: {cameras}/1\nAudioListener: {listeners}/1";
        bool ok=tiles==64&&units==32&&cameras==1&&listeners==1;
        if(ok)Debug.Log("[Nivel 1] "+report,level);else Debug.LogWarning("[Nivel 1] "+report,level);
        EditorUtility.DisplayDialog(ok?"Escena correcta":"Revisar escena",report,"Aceptar");
    }

    static void EnsureAssetFolder()
    {
        if(!AssetDatabase.IsValidFolder(AssetsPath))AssetDatabase.CreateFolder(BasePath,"EscenaGenerada");
    }
    static Transform Child(Transform parent,string name)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;
    }
    static SpriteRenderer Render(Transform parent,string name,Sprite sprite,Material material,int order,Vector3 pos)
    {
        var t=Child(parent,name);t.localPosition=pos;
        var sr=t.gameObject.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=material;sr.sortingOrder=order;return sr;
    }
    static void Fit(SpriteRenderer sr,float w,float h)
    {
        var b=sr.sprite.bounds.size;
        sr.transform.localScale=new Vector3(w/Mathf.Max(.001f,b.x),h/Mathf.Max(.001f,b.y),1);
    }
    static Sprite ImportSprite(string path,float ppu)
    {
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new FileNotFoundException("No se encontró la textura: "+path);
        var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
        if(importer.textureType!=TextureImporterType.Sprite||
           importer.spriteImportMode!=SpriteImportMode.Single||
           !Mathf.Approximately(importer.spritePixelsPerUnit,ppu)||
           settings.spriteMeshType!=SpriteMeshType.FullRect||
           settings.spriteAlignment!=(int)SpriteAlignment.Center)
        {
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=ppu;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;
            settings.spriteAlignment=(int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if(sprite==null)throw new InvalidOperationException("No se pudo importar como sprite: "+path);
        return sprite;
    }
    static Sprite WhiteSprite()
    {
        string path=AssetsPath+"/CuadradoBlanco.png";
        if(!File.Exists(path))
        {
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
            t.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});t.Apply();
            File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        }
        return ImportSprite(path,2);
    }
    static Tile GetTile(string name,Sprite sprite)
    {
        string path=AssetsPath+"/"+name+".asset";
        var tile=AssetDatabase.LoadAssetAtPath<Tile>(path);
        if(tile==null)
        {
            tile=ScriptableObject.CreateInstance<Tile>();
            tile.sprite=sprite;tile.colliderType=Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile,path);
        }
        return tile;
    }
    static Material GetMaterial()
    {
        string path=AssetsPath+"/MaterialSprites.mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat!=null)return mat;
        var shader=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline!=null
            ?Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"):null;
        if(shader==null)shader=Shader.Find("Sprites/Default");
        if(shader==null)throw new InvalidOperationException("No se encontró un shader para sprites.");
        mat=new Material(shader);AssetDatabase.CreateAsset(mat,path);return mat;
    }
}
#endif
