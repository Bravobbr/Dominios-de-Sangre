#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aetheria.Nivel1;
using Aetheria.Nivel2;
using System;
using System.Linq;

public static class Nivel1Herramientas
{
    const string ScenePath="Assets/_Project/Nivel1/Scenes/Nivel1_Cementerio.unity";
    [MenuItem("Dominios de Sangre/Nivel 1/Abrir El Cementerio")]
    static void Open()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Detén Play primero.");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Nivel 1 | El Cementerio",typeof(CementerioNivel1));
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        else
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            if(UnityEngine.Object.FindObjectOfType<CementerioNivel1>()==null){new GameObject("Nivel 1 | El Cementerio",typeof(CementerioNivel1));EditorSceneManager.SaveScene(scene);}
        }
        Selection.activeGameObject=UnityEngine.Object.FindObjectOfType<CementerioNivel1>()?.gameObject;
    }

    [MenuItem("Dominios de Sangre/Nivel 1/Usar sprites del juego si están disponibles")]
    static void UseOriginal()
    {
        if(EditorApplication.isPlaying)return;
        var level=UnityEngine.Object.FindObjectOfType<CementerioNivel1>();
        if(level==null){EditorUtility.DisplayDialog("Nivel 1","Abre primero la escena Nivel1_Cementerio.","Aceptar");return;}
        string[] files={"PeonBlanco","CaballoBlanco  Variant","AlfilBlanco Variant","TorreBlanco Variant","ReinaBlanco  Variant","ReyBlanco Variant",
            "PeonNegro Variant","CaballoNegro  Variant","AlfilNegro Variant","TorreNegro Variant","RinaNegro  Variant","ReyNegro Variant"};
        Undo.RecordObject(level,"Asignar arte original");
        var replacements=new Sprite[12];int count=0;
        for(int i=0;i<files.Length;i++)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/"+files[i]+".prefab");
            if(prefab==null)continue;
            var renderer=prefab.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(r=>r.sprite!=null);
            if(renderer!=null&&renderer.sprite.texture!=null){replacements[i]=renderer.sprite;count++;}
        }
        level.spritesOriginales=replacements;EditorUtility.SetDirty(level);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Nivel 1",count+" de 12 sprites originales recuperados. El resto utilizará los sprites incluidos. Guarda la escena.","Aceptar");
    }

    [MenuItem("Dominios de Sangre/Nivel 1/Verificar reglas")]
    static void Verify()
    {
        int tests=0;
        void Assert(bool condition,string msg){if(!condition)throw new Exception("[Nivel 1] FALLÓ: "+msg);tests++;Debug.Log("[Nivel 1] OK: "+msg);}
        Posicion p=Posicion.Inicial();
        Assert(p.B.Count(x=>x>0)==16&&p.B.Count(x=>x<0)==16,"disposición clásica: 16 contra 16");
        Assert(Posicion.Perft(p,1)==20,"perft 1 = 20");
        Assert(Posicion.Perft(p,2)==400,"perft 2 = 400");
        // La computadora pasiva nunca captura si dispone de otra jugada ni da jaque si puede evitarlo
        p=Posicion.Inicial();var r=new System.Random(7);int capturas=0,jaques=0;
        for(int i=0;i<60;i++)
        {
            var legales=p.Legal();if(legales.Count==0)break;
            if(p.Turn==1){p.Play(legales[r.Next(legales.Count)]);continue;}
            var calmas=legales.FindAll(m=>!p.Capture(m));
            if(calmas.Count>0&&calmas.Any(m=>p.Capture(m)))capturas++;
            if(calmas.Count==0)calmas=legales;
            var sinJaque=calmas.FindAll(m=>!p.After(m).Check(1));var lista=sinJaque.Count>0?sinJaque:calmas;
            var elegida=lista[r.Next(lista.Count)];if(p.Capture(elegida)&&legales.Any(m=>!p.Capture(m)))capturas++;
            if(p.After(elegida).Check(1)&&sinJaque.Count>0)jaques++;
            p.Play(elegida);
        }
        Assert(capturas==0&&jaques==0,"la computadora pasiva no captura ni da jaque cuando puede evitarlo");
        EditorUtility.DisplayDialog("Pruebas Nivel 1",tests+" comprobaciones superadas. Consulta Console.","Aceptar");
    }
}
#endif
