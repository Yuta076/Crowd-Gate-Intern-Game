using UnityEngine;

/// <summary>
/// ゲーム全体の設定を管理し、シーン間で情報を引き継ぐシングルトンクラス
/// </summary>
public class GameManager : MonoBehaviour
{
    // シングルトンインスタンス
    public static GameManager Instance { get; private set; }

    // ゲームモード（PvEかPvPか）
    public enum GameMode
    {
        PvE,
        PvP
    }
    public GameMode CurrentGameMode { get; set; }

    private void Awake()
    {
        // シングルトンパターンの実装
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // シーンをまたいでもこのオブジェクトを破棄しない
        }
        else
        {
            Destroy(gameObject);
        }
    }
}