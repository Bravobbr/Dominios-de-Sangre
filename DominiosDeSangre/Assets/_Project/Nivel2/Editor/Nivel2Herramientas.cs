#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aetheria.Nivel2;
using System;
using System.Linq;

public static class Nivel2Herramientas
{
    const string ScenePath="Assets/_Project/Nivel2/Scenes/Nivel2_CatedralGotica.unity";
    [MenuItem("Dominios de Sangre/Nivel 2/Abrir Catedral Gótica")]
    static void Open()
    {
        if(EditorApplication.isPlaying){Debug.LogWarning("Detén Play primero.");return;}
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)==null)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Nivel 2 | Catedral Gótica",typeof(CatedralNivel2));
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        else
        {
            var scene=EditorSceneManager.OpenScene(ScenePath);
            if(UnityEngine.Object.FindObjectOfType<CatedralNivel2>()==null){new GameObject("Nivel 2 | Catedral Gótica",typeof(CatedralNivel2));EditorSceneManager.SaveScene(scene);}
        }
        Selection.activeGameObject=UnityEngine.Object.FindObjectOfType<CatedralNivel2>()?.gameObject;
    }

    [MenuItem("Dominios de Sangre/Nivel 2/Usar sprites del juego si están disponibles")]
    static void UseOriginal()
    {
        if(EditorApplication.isPlaying)return;
        var level=UnityEngine.Object.FindObjectOfType<CatedralNivel2>();
        if(level==null){EditorUtility.DisplayDialog("Nivel 2","Abre primero la escena Nivel2_CatedralGotica.","Aceptar");return;}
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
        EditorUtility.DisplayDialog("Nivel 2",count+" de 12 sprites originales recuperados. El resto utilizará los sprites incluidos. Guarda la escena.","Aceptar");
    }

    [MenuItem("Dominios de Sangre/Nivel 2/Verificar reglas")]
    static void Verify()
    {
        int tests=0;
        void Assert(bool condition,string msg){if(!condition)throw new Exception("[Nivel 2] FALLÓ: "+msg);tests++;Debug.Log("[Nivel 2] OK: "+msg);}
        Posicion p=Posicion.Inicial();
        Assert(p.B.Count(x=>x>0)==16&&p.B.Count(x=>x<0)==16,"16 vs 16");
        Assert(Posicion.Perft(p,1)==20,"perft 1 = 20");
        Assert(Posicion.Perft(p,2)==400,"perft 2 = 400");
        Assert(Posicion.Perft(p,3)==8902,"perft 3 = 8902");
        p=new Posicion();p.B[4]=6;p.B[0]=4;p.B[7]=4;p.B[60]=-6;
        Assert(p.Legal().Any(m=>m.From==4&&m.To==6)&&p.Legal().Any(m=>m.From==4&&m.To==2),"Enroques corto y largo");
        p.B[61]=-4;
        Assert(!p.Legal().Any(m=>m.From==4&&m.To==6),"Enroque bloqueado por ataque al tránsito");
        p.B[61]=0;var c=p.Legal().First(m=>m.From==4&&m.To==2);p.Play(c);
        Assert(p.B[2]==6&&p.B[3]==4&&p.B[0]==0&&p.Rights==12,"Traslado de torre y pérdida de derecho");
        p=new Posicion();p.B[4]=6;p.B[63]=-6;p.B[48]=1;
        Assert(p.Legal().Count(m=>m.From==48&&m.To==56)==4,"Cuatro opciones de coronación");
        p.Play(p.Legal().First(m=>m.From==48&&m.Promotion==2));Assert(p.B[56]==2,"Subcoronación a caballo");
        p=new Posicion();p.B[4]=6;p.B[60]=-6;p.B[36]=1;p.B[35]=-1;p.Ep=43;
        Assert(p.Legal().Any(m=>m.From==36&&m.To==43),"Captura al paso");
        p.Play(p.Legal().First(m=>m.From==36&&m.To==43));Assert(p.B[35]==0&&p.B[43]==1,"Captura al paso elimina peón");
        p=Posicion.Inicial();
        foreach(var pair in new[]{(13,21),(52,36),(14,30),(59,31)})p.Play(p.Legal().First(m=>m.From==pair.Item1&&m.To==pair.Item2));
        Assert(p.Check(1)&&p.Legal().Count==0,"Jaque mate del loco");
        p=new Posicion();p.B[63]=-6;p.B[46]=6;p.B[53]=5;p.Turn=-1;
        Assert(!p.Check(-1)&&p.Legal().Count==0,"Rey ahogado");
        p=Posicion.Inicial();var move=IANivel2.Choose(p);Assert(p.Legal().Any(m=>m.From==move.From&&m.To==move.To&&m.Promotion==move.Promotion),"IA devuelve jugada legal");
        EditorUtility.DisplayDialog("Pruebas Nivel 2",tests+" comprobaciones superadas. Consulta Console.","Aceptar");
    }
}
#endif
