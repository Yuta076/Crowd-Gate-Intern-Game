using UnityEngine;

public class ViewpointController : MonoBehaviour
{
    [Header("カメラの目的地マーカー")]
    [SerializeField] private Transform defaultView; // Sキー
    [SerializeField] private Transform upView;      // Wキー

    [Header("カメラの移動速度")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotateSpeed = 5f;

    [Header("首振り設定")]
    [SerializeField] private float shakeDistance = 0.2f; // 横にずれる距離
    [SerializeField] private float shakeAngle = 10f;   // 横に傾ける角度

    private Transform currentMainTarget; // 現在の主目標（DefaultかUp）
    private Vector3 targetPosition;      // 最終的な目標位置
    private Quaternion targetRotation;   // 最終的な目標角度

    private bool isControlEnabled = false;

    void Start()
    {
        // 初期位置はデフォルト視点に設定
        currentMainTarget = defaultView;
        UpdateTargetTransform();
    }

    void Update()
    {
        if (!isControlEnabled)
        {
            return;
        }

        // --- キー入力の受付 ---
        if (Input.GetKeyDown(KeyCode.W))
        {
            currentMainTarget = upView;
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            currentMainTarget = defaultView;
        }

        // 常に主目標をベースに目標座標を更新
        UpdateTargetTransform();

        // Aキーが押されている間だけ、目標を左にずらす
        if (Input.GetKey(KeyCode.A))
        {
            targetPosition = currentMainTarget.position - currentMainTarget.right * shakeDistance;
            targetRotation = currentMainTarget.rotation * Quaternion.Euler(0, -shakeAngle, 0);
        }
        // Dキーが押されている間だけ、目標を右にずらす
        else if (Input.GetKey(KeyCode.D))
        {
            targetPosition = currentMainTarget.position + currentMainTarget.right * shakeDistance;
            targetRotation = currentMainTarget.rotation * Quaternion.Euler(0, shakeAngle, 0);
        }

        // --- カメラの移動と回転 ---
        transform.position = Vector3.Lerp(transform.position, targetPosition, moveSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotateSpeed * Time.deltaTime);
    }

    // 主目標を最終目標に設定する
    private void UpdateTargetTransform()
    {
        if (currentMainTarget != null)
        {
            targetPosition = currentMainTarget.position;
            targetRotation = currentMainTarget.rotation;
        }
    }

    public void SetControlEnabled(bool isEnabled)
    {
        isControlEnabled = isEnabled;
        if (!isEnabled)
        {
            currentMainTarget = defaultView;
        }
    }
}