using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// タイトルシーンのUIと遷移を管理するクラス
/// </summary>
public class TitleSceneManager : MonoBehaviour
{
    // MainGameSceneの名前（Unityエディタで設定）
    [SerializeField] private string mainGameSceneName = "MainGameScene";

    private void Start()
    {
        // GameManagerが存在しない場合、ここで生成することもできる
        if (GameManager.Instance == null)
        {
            // 新しいGameObjectを作成し、GameManagerコンポーネントを追加
            GameObject gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
        }
    }

    /// <summary>
    /// スタートボタンが押されたときの処理
    /// </summary>
    public void OnStartButtonClicked()
    {
        // ※ここでは仮にPvPモードで開始する。
        // 本来はオプション画面などで設定された値を使用する。
        GameManager.Instance.CurrentGameMode = GameManager.GameMode.PvP;

        // メインゲームシーンへ遷移
        SceneManager.LoadScene(mainGameSceneName);
    }

    /// <summary>
    /// オプションボタンが押されたときの処理
    /// </summary>
    public void OnOptionsButtonClicked()
    {
        Debug.Log("オプション画面を開きます");
        // ここにオプション画面のUIを表示する処理を記述
    }

    /// <summary>
    /// クレジットボタンが押されたときの処理
    /// </summary>
    public void OnCreditsButtonClicked()
    {
        Debug.Log("クレジット画面を開きます");
        // ここにクレジット画面のUIを表示する処理を記述
    }



    /// <summary>
    /// 終了ボタンが押されたときの処理
    /// </summary>
    public void OnQuitButtonClicked()
    {
        Debug.Log("ゲームを終了します");
        Application.Quit();
    }
}