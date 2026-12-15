using UnityEngine;

/// <summary>
/// Bootstrap de sistemas globales. Garantiza que AudioManager, LevelManager,
/// CameraShaker y FortressBuilder existan antes de que ChessGameManager haga
/// el spawn inicial (AfterSceneLoad se ejecuta antes de los Start de la escena).
/// </summary>
public static class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InicializarSistemas()
    {
        AudioManager.EnsureExists();
        LevelManager.EnsureExists();
        CameraShaker.EnsureExists();
        FortressBuilder.EnsureExists();
    }
}
