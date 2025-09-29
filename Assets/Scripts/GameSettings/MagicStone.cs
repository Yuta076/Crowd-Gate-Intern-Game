using UnityEngine;

public class MagicStone : MonoBehaviour
{
    public bool isHit;

    [Header("動かす対象のTransform")]
    [SerializeField] private Transform visualsTransform; // ★追加：見た目担当のオブジェクト

    [Header("ホバー演出の設定")]
    public float hoverHeight = 0.2f;
    public float moveSpeed = 8f;

    private Vector3 originalPosition;
    private Vector3 targetPosition;

    void Awake()
    {
        // ★修正：動かす対象のローカル座標を記憶
        originalPosition = visualsTransform.localPosition; 
        targetPosition = originalPosition;
    }

    void Update()
    {
        // ★修正：動かす対象のローカル座標を滑らかに動かす
        visualsTransform.localPosition = Vector3.Lerp(visualsTransform.localPosition, targetPosition, moveSpeed * Time.deltaTime);
    }

    public void SetHover(bool isHovered)
    {
        if (MainGameSceneManager.Instance.IsStoneSelectionLocked)
        {
            targetPosition = originalPosition;
            return;
        }

        if (isHovered)
        {
            // ★修正：目標位置はY軸方向のみ
            targetPosition = originalPosition + new Vector3(0, hoverHeight, 0);
        }
        else
        {
            targetPosition = originalPosition;
        }
    }

    public void OnClicked()
    {
        if (MainGameSceneManager.Instance.IsStoneSelectionLocked)
        {
            return;
        }
        Debug.Log(gameObject.name + " がクリックされました！");
        MainGameSceneManager.Instance.OnStoneSelected(this);
    }
}