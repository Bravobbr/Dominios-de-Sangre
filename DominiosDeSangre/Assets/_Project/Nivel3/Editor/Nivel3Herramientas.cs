#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aetheria.Nivel3;
using Aetheria.Nivel2;
using System;
using System.Linq;

public static class Nivel3Herramientas
{
    const string ScenePath="Assets/_Project/Nivel3/Scenes/Nivel3_FortalezaDeHierro.unity";
    [MenuItem("Dominios de Sangre/Nivel 3/Abrir Fortaleza de Hierro")]
    static void Open()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Detén Play primero.");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Nivel 3 | Fortaleza de Hierro",typeof(FortalezaNivel3));
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        else
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            if(UnityEngine.Object.FindObjectOfType<FortalezaNivel3>()==null){new GameObject("Nivel 3 | Fortaleza de Hierro",typeof(FortalezaNivel3));EditorSceneManager.SaveScene(scene);}
        }
        Selection.activeGameObject=UnityEngine.Object.FindObjectOfType<FortalezaNivel3>()?.gameObject;
    }

    [MenuItem("Dominios de Sangre/Nivel 3/Usar sprites del juego si están disponibles")]
    static void UseOriginal()
    {
        if(EditorApplication.isPlaying)return;
        var level=UnityEngine.Object.FindObjectOfType<FortalezaNivel3>();
        if(level==null){EditorUtility.DisplayDialog("Nivel 3","Abre primero la escena Nivel3_FortalezaDeHierro.","Aceptar");return;}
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
        EditorUtility.DisplayDialog("Nivel 3",count+" de 12 sprites originales recuperados. El resto utilizará los sprites incluidos. Guarda la escena.","Aceptar");
    }

    [MenuItem("Dominios de Sangre/Nivel 3/Verificar reglas")]
    static void Verify()
    {
        int tests=0;
        void Assert(bool condition,string msg){if(!condition)throw new Exception("[Nivel 3] FALLÓ: "+msg);tests++;Debug.Log("[Nivel 3] OK: "+msg);}
        Posicion p=FortalezaNivel3.NuevaPosicion();
        Assert(p.B.Count(x=>x>0)==16&&p.B.Count(x=>x<0)==16,"16 contra 16");
        Assert(p.B.Count(x=>x==-4)==4,"la Sombra Eterna tiene cuatro torres");
        Assert(p.B.Count(x=>x==4)==2,"la Luz Crepuscular conserva sus dos torres");
        Assert(p.B[4]==6&&p.B[60]==-6,"ambos reyes en su casilla");
        Assert(p.Legal().Count==20,"20 jugadas legales iniciales para la Luz");
        var move=IANivel2.Choose(p,2);Assert(p.Legal().Any(m=>m.From==move.From&&m.To==move.To),"la IA devuelve una jugada legal");
        EditorUtility.DisplayDialog("Pruebas Nivel 3",tests+" comprobaciones superadas. Consulta Console.","Aceptar");
    }
}
#endif
