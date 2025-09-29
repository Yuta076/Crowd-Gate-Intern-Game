using UnityEngine;

/// <summary>
/// シーンに配置される魔道具オブジェクトの動き（ホバー、クリック）を制御するクラス。
/// GameObjectにアタッチするので、「: MonoBehaviour」が必須。
/// </summary>
public class MagicToolController : MonoBehaviour
{
    // この魔道具がどんなデータを持つかは、この変数で管理する
    public MagicTool toolData;

    [Header("動かす対象のTransform")]
    [SerializeField] private Transform visualsTransform; // 見た目担当のオブジェクト

    [Header("ホバー演出の設定")]
    [SerializeField] private float hoverHeight = 0.2f;
    [SerializeField] private float moveSpeed = 8f;

    private Vector3 originalPosition;
    private Vector3 targetPosition;

    void Awake()
    {
        if (visualsTransform == null)
        {
            Debug.LogError("visualsTransformが設定されていません！", this.gameObject);
            return;
        }
        originalPosition = visualsTransform.localPosition; 
        targetPosition = originalPosition;
    }

    void Update()
    {
        if (visualsTransform == null) return;
        visualsTransform.localPosition = Vector3.Lerp(visualsTransform.localPosition, targetPosition, moveSpeed * Time.deltaTime);
    }

    // Managerからホバー状態の切り替えを命令される
    public void SetHover(bool isHovering)
    {
        if (MainGameSceneManager.Instance.IsStoneSelectionLocked)
        {
            targetPosition = originalPosition;
            return;
        }

        if (isHovering)
        {
            targetPosition = originalPosition + new Vector3(0, hoverHeight, 0);
        }
        else
        {
            targetPosition = originalPosition;
        }
    }

    // Managerからクリックされたことを知らされる
    public void OnClicked()
    {
        if (MainGameSceneManager.Instance.IsStoneSelectionLocked)
        {
            return;
        }
        Debug.Log("魔道具「" + toolData.name + "」がクリックされました！");
        MainGameSceneManager.Instance.OnToolSelected(this);
    }
}