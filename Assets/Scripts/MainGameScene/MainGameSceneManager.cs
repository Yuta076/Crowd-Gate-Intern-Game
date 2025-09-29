using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

#region /// データ保持用のクラス ///
public class Hint
{
    public string description;
    public enum HintType { Strong, Ambiguous, Useless }
    public HintType type;
}
#endregion

public class MainGameSceneManager : MonoBehaviour
{
    public static MainGameSceneManager Instance { get; private set; }

    #region /// 1. 変数定義エリア ///

    // --- ゲーム設定 ---
    [Header("Game Rules & Settings")]
    [SerializeField] private ManaRuleType currentManaRule = ManaRuleType.ApplyToTarget;
    [SerializeField] private AILevel currentAILevel = AILevel.Smart;
    public enum ManaRuleType { ApplyToTarget, ApplyToUser }
    public enum AILevel { Random, Smart }

    // --- UI参照 ---
    [Header("UI References")]
    [SerializeField] private TMP_Text introductionText;
    [SerializeField] private GameObject nameInputUIObject;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private Button confirmButton;
    [SerializeField] private GameObject playerNameUIObject;
    [SerializeField] private TMP_Text playerNameDisplayText;
    [SerializeField] private List<Image> playerLifeSegments;
    [SerializeField] private GameObject targetSelectionUIObject;
    [SerializeField] private GameObject hintUIObject;
    [SerializeField] private TMP_Text hintDisplayText;

    // --- ゲームオブジェクト参照 ---
    [Header("Game Elements")]
    [SerializeField] private GameObject magicStonePrefab;
    [SerializeField] private List<Transform> stoneSpawnPoints;
    [SerializeField] private GameObject magicToolPrefab;
    [SerializeField] private List<Transform> toolSpawnPoints;
    [SerializeField] private List<Transform> opponentToolSpawnPoints;

    // --- カメラ制御 ---
    [Header("Camera Controller")]
    [SerializeField] private ViewpointController viewpointController;

    // --- ゲーム進行状態 ---
    private GameState currentState;
    private enum GameState { Introduction, Playing }
    private int currentRound = 0;
    private int playerVictoryPoints = 0;
    private int opponentVictoryPoints = 0;
    private bool isPlayerTurn;
    private bool isNameConfirmed = false;
    private string playerName;
    public bool IsStoneSelectionLocked { get; private set; } = true;

    // --- プレイヤー/相手のステータス ---
    private int playerLife, opponentLife;
    private int playerMana, opponentMana;
    private bool isPlayerAttackBoosted, isOpponentAttackBoosted;
    private int playerNextRoundMaxLife = 3, opponentNextRoundMaxLife = 3;

    // --- 魔道具の効果フラグ ---
    private bool isPlayerDamageBoosted, isOpponentDamageBoosted;
    private bool isPlayerTurnSkipped, isOpponentTurnSkipped;
    private bool isOpponentTargetLockedToPlayer, isOpponentTargetLockedToSelf;
    private bool isStealingTool = false;

    // --- データ管理リスト ---
    private List<GameObject> spawnedStones = new List<GameObject>();
    private List<GameObject> spawnedTools = new List<GameObject>();
    private List<MagicTool> playerTools = new List<MagicTool>();
    private List<MagicTool> opponentTools = new List<MagicTool>();
    private List<Hint> playerHints = new List<Hint>();
    private List<Hint> opponentHints = new List<Hint>();

    // --- 内部管理用 ---
    private MagicStone lastHoveredStone = null;
    private MagicToolController lastHoveredTool = null;
    private MagicStone currentlySelectedStone;
    private Coroutine opponentTurnCoroutine = null;

    #endregion

    #region /// 2. ゲーム開始フロー ///

    void Awake()
    {
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); }
    }

    void Start()
    {
        // フローチャート[ゲーム開始]に相当
        Debug.Log(">>> ゲームシーケンス開始 <<<");
        StartCoroutine(GameStartSequence());
    }
    
    IEnumerator GameStartSequence()
    {
        // フローチャート[ゲーム全体の初期設定]
        Debug.Log("[Setup] ゲーム全体の初期設定を開始");
        SetupGame();

        // フローチャート[導入演出]
        Debug.Log("[Intro] 導入演出1を開始");
        yield return StartCoroutine(IntroductionSequence());

        // フローチャート[名前入力]
        Debug.Log("[Input] 名前入力を待機");
        yield return StartCoroutine(WaitForNameInput());

        // フローチャート[導入演出2]
        Debug.Log("[Intro] 導入演出2を開始");
        yield return StartCoroutine(IntroductionSequence2());

        DetermineFirstTurn();

        // フローチャート[第1ラウンド開始]
        currentState = GameState.Playing;
        Debug.Log("[Game State] -> Playing");
        StartNewRound();
    }
    #endregion

    #region /// 2.1. ゲーム全体の初期設定 ///
    void SetupGame()
    {
        // 仕様書通り、ラウンド数と勝利ポイントのみを初期化
        currentRound = 0;
        playerVictoryPoints = 0;
        opponentVictoryPoints = 0;
        Debug.Log($"[Setup] ラウンドと勝利ポイントを初期化しました: Round={currentRound}, PlayerVP={playerVictoryPoints}, OpponentVP={opponentVictoryPoints}");
    }
    #endregion

    #region /// 2.2. 導入演出 & 名前入力 ///
    IEnumerator IntroductionSequence()
    {
        currentState = GameState.Introduction;
        Debug.Log("[Game State] -> Introduction");
        viewpointController.SetControlEnabled(false);
        introductionText.gameObject.SetActive(true);
        introductionText.text = "テキスト１";
        yield return new WaitUntil(() => Input.GetMouseButtonDown(0));
        yield return null; // 1フレーム待機
        introductionText.text = "テキスト２";
        yield return new WaitUntil(() => Input.GetMouseButtonDown(0));
        introductionText.gameObject.SetActive(false);
    }

    IEnumerator WaitForNameInput()
    {
        nameInputUIObject.SetActive(true);
        isNameConfirmed = false;
        nameInputField.interactable = true;
        confirmButton.interactable = true;

        yield return new WaitUntil(() => isNameConfirmed);

        playerName = nameInputField.text;
        if (playerNameDisplayText != null) playerNameDisplayText.text = playerName;
        if (playerNameUIObject != null) playerNameUIObject.SetActive(true);
        nameInputUIObject.SetActive(false);
        Debug.Log($"[Input] プレイヤー名が '{playerName}' に決定されました。");
    }

    public void OnConfirmNameButtonClicked()
    {
        if (nameInputField.text.Length > 0)
        {
            isNameConfirmed = true;
        }
        else
        {
            Debug.LogWarning("[Input] 名前が入力されていません。");
        }
    }
    
    IEnumerator IntroductionSequence2()
    {
        introductionText.gameObject.SetActive(true);
        introductionText.text = "テキスト３";
        yield return new WaitUntil(() => Input.GetMouseButtonDown(0));
        introductionText.gameObject.SetActive(false);
    }
    #endregion

    #region /// 2.3. 初回ターン決定 ///
    void DetermineFirstTurn()
    {
        isPlayerTurn = (GameManager.Instance.CurrentGameMode == GameManager.GameMode.PvP) ? (Random.Range(0, 2) == 0) : true;
        Debug.Log(isPlayerTurn ? "[Turn] プレイヤーの先攻です" : "[Turn] 相手の先攻です");
    }
    #endregion

    #region /// 3. ラウンドとターンの進行 ///
    
    void StartNewRound()
    {
        currentRound++;
        Debug.Log($"--- ラウンド {currentRound} 開始 ---");
        
        if (currentRound > 1)
        {
            isPlayerTurn = true;
        }

        if (opponentTurnCoroutine != null)
        {
            StopCoroutine(opponentTurnCoroutine);
            opponentTurnCoroutine = null;
        }
        playerLife = playerNextRoundMaxLife;
        opponentLife = opponentNextRoundMaxLife;
        playerMana = 0;
        opponentMana = 0;
        UpdateLifeUI();
        
        // ★修正点: isSupplementをfalseにして呼び出す
        DistributeMagicTools(false); 
        
        DealMagicStones(currentRound, false);

        if (hintUIObject != null) hintUIObject.SetActive(false);
        if (playerHints.Count > 0 && hintUIObject != null && hintDisplayText != null)
        {
            string fullHintText = string.Join("\n", playerHints.Select(h => h.description));
            hintDisplayText.text = fullHintText;
            hintUIObject.SetActive(true);
        }
        StartTurn();
    }

    void StartTurn()
    {
        if (isPlayerTurn && isPlayerTurnSkipped)
        {
            Debug.Log("[Effect] バインドの効果であなたのターンはスキップされます。");
            isPlayerTurnSkipped = false; // スキップフラグをリセット
            SwitchTurn(); // 即座にターンを相手に戻す
            return; // この関数の以降の処理は行わない
        }
    
        if (!isPlayerTurn && isOpponentTurnSkipped)
        {
            Debug.Log("[Effect] バインドの効果で相手のターンはスキップされます。");
            isOpponentTurnSkipped = false; // スキップフラグをリセット
            SwitchTurn(); // 即座にターンをプレイヤーに戻す
            return; // この関数の以降の処理は行わない
        }
    
        // --- スキップが発生しなかった場合、通常のターン処理を開始する ---
        string turnMessage = isPlayerTurn && !string.IsNullOrEmpty(playerName) ? $"{playerName}のターン" : (isPlayerTurn ? "プレイヤーのターン" : "相手のターン");
        Debug.Log($"--- {turnMessage} ---");
        viewpointController.SetControlEnabled(true);
        IsStoneSelectionLocked = false;
        Debug.Log("[Action] 魔石選択ロックを解除しました。");

        if (!isPlayerTurn)
        {
            Debug.Log("[AI] 相手のターンシーケンスを開始します。");
            opponentTurnCoroutine = StartCoroutine(OpponentTurnSequence());
        }
    }

    void SwitchTurn()
    {
        Debug.Log(">>> ターンを切り替えます <<<");
        if (opponentTurnCoroutine != null)
        {
            StopCoroutine(opponentTurnCoroutine);
            opponentTurnCoroutine = null;
        }
        if (spawnedStones.Count == 0)
        {
            Debug.Log("[System] 魔石がなくなりました。再配布します。");
            // ★修正点: isSupplementをtrueにして呼び出す
            DistributeMagicTools(true); 
            DealMagicStones(currentRound, true);
        }
        isPlayerTurn = !isPlayerTurn;
        StartTurn();
    }
    #endregion

    #region /// 4. プレイヤー入力とインタラクション ///

    void Update()
    {
        if (currentState == GameState.Introduction || IsStoneSelectionLocked || !isPlayerTurn)
        {
            if (lastHoveredStone != null) { lastHoveredStone.SetHover(false); lastHoveredStone = null; }
            if (lastHoveredTool != null) { lastHoveredTool.SetHover(false); lastHoveredTool = null; }
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        MagicStone currentHoveredStone = null;
        MagicToolController currentHoveredTool = null;

        if (Physics.Raycast(ray, out hit))
        {
            currentHoveredStone = hit.collider.GetComponent<MagicStone>();
            currentHoveredTool = hit.collider.GetComponent<MagicToolController>();
        }

        bool isToolInteractable = (currentHoveredTool != null) &&
                                  (playerTools.Contains(currentHoveredTool.toolData) ||
                                  (isStealingTool && opponentTools.Contains(currentHoveredTool.toolData)));

        if (lastHoveredTool != currentHoveredTool)
        {
            if (lastHoveredTool != null) lastHoveredTool.SetHover(false);
            if (isToolInteractable) currentHoveredTool.SetHover(true);
            lastHoveredTool = isToolInteractable ? currentHoveredTool : null;
        }

        if (lastHoveredStone != currentHoveredStone)
        {
            if (lastHoveredStone != null) lastHoveredStone.SetHover(false);
            if (currentHoveredStone != null) currentHoveredStone.SetHover(true);
            lastHoveredStone = currentHoveredStone;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (currentHoveredStone != null)
            {
                currentHoveredStone.OnClicked();
            }
            else if (isToolInteractable)
            {
                currentHoveredTool.OnClicked();
            }
        }
    }

    public void OnStoneSelected(MagicStone selectedStone)
    {
        if (selectedStone == null) return;
        Debug.Log($"[Action] 魔石が選択されました。効果: {selectedStone.isHit}");

        if (isStealingTool)
        {
            Debug.Log("[Action] 魔石を選択したため、スティールをキャンセルしました。");
            isStealingTool = false;
        }
        
        currentlySelectedStone = selectedStone;
        IsStoneSelectionLocked = true;

        if (isPlayerTurn)
        {
            targetSelectionUIObject.SetActive(true);
        }
    }

    public void OnToolSelected(MagicToolController selectedTool)
    {
        // ▼▼▼ ここからが修正箇所です ▼▼▼

        if (selectedTool == null || !isPlayerTurn) return;

        // --- スティール効果で【相手の魔道具を選択する】フェーズ ---
        if (isStealingTool)
        {
            // 相手の魔道具でなければ反応しない
            if (!opponentTools.Contains(selectedTool.toolData))
            {
                Debug.Log("[Action] スティール対象ではありません。相手の魔道具を選択してください。");
                return;
            }

            Debug.Log($"[Action] 相手の魔道具 '{selectedTool.toolData.name}' を選択しました。");
        
            // 盗んだ魔道具の効果をプレイヤーが使用する
            ApplyToolEffect(selectedTool.toolData, true);

            // 盗まれた相手の魔道具を消去
            opponentTools.Remove(selectedTool.toolData);
            spawnedTools.Remove(selectedTool.gameObject);
            Destroy(selectedTool.gameObject);

            MagicTool toolToRemove = playerTools.FirstOrDefault(t => t.type == MagicTool.ToolType.Steal);
            if (toolToRemove != null)
            {
                GameObject toolObjectToDestroy = null;
                // spawnedToolsリストから対応するゲームオブジェクトを探す
                foreach (var go in spawnedTools)
                {
                    var controller = go.GetComponent<MagicToolController>();
                    if (controller != null && controller.toolData == toolToRemove)
                    {
                        toolObjectToDestroy = go;
                        break;
                    }
                }

                if (toolObjectToDestroy != null)
                {
                    playerTools.Remove(toolToRemove);
                    spawnedTools.Remove(toolObjectToDestroy);
                    Destroy(toolObjectToDestroy);
                    Debug.Log("[Effect] 使用した「スティール」を消費しました。");
                }
            }
            // ▲▲▲ ここまでが修正箇所です ▲▲▲

            // スティール状態を解除し、ロックも解除
            isStealingTool = false;
            IsStoneSelectionLocked = false;
            Debug.Log($"[Effect] スティール成功。'{selectedTool.toolData.name}' を奪って使用しました。");
            return;
        }

        // --- 通常時に【自分の魔道具を使用する】フェーズ ---
        if (IsStoneSelectionLocked) return;
    
        // 自分の魔道具でなければ反応しない
        if (!playerTools.Contains(selectedTool.toolData)) return;

        Debug.Log($"[Action] 魔道具 '{selectedTool.toolData.name}' が選択されました。");
        IsStoneSelectionLocked = true; // 他の行動を一旦ロック

        // 選択した魔道具の効果を発動
        ApplyToolEffect(selectedTool.toolData, true);

        // --- 使用した魔道具の後処理 ---
        if (selectedTool.toolData.type == MagicTool.ToolType.Steal)
        {
            // ★スティールの場合：魔道具を消さずに、ロックを解除して相手の選択を待つ
            IsStoneSelectionLocked = false;
            Debug.Log("[Action] 魔道具選択ロックを解除しました。(スティール対象選択)");
        }
        else
        {
            // ★スティール以外の場合：使用した魔道具を消去し、ロックを解除する
            playerTools.Remove(selectedTool.toolData);
            spawnedTools.Remove(selectedTool.gameObject);
            Destroy(selectedTool.gameObject);
            IsStoneSelectionLocked = false;
            Debug.Log($"[Effect] 魔道具 '{selectedTool.toolData.name}' を使用しました。");
        }
        // ▲▲▲ ここまでが修正箇所です ▲▲▲
    }
    
    public void OnSelectTarget_Self()
    {
        Debug.Log("[Action] 使用先として「自分」が選択されました。");
        ApplyMagicStoneEffect(true);
        targetSelectionUIObject.SetActive(false);
    }

    public void OnSelectTarget_Opponent()
    {
        Debug.Log("[Action] 使用先として「相手」が選択されました。");
        ApplyMagicStoneEffect(false);
        targetSelectionUIObject.SetActive(false);
    }
    #endregion

    #region /// 5. オブジェクト配布 (魔石・魔道具) ///
    
    void DealMagicStones(int round, bool isRedeal)
    {
        foreach (var stone in spawnedStones) { Destroy(stone); }
        spawnedStones.Clear();

        int totalCount = 0;
        int hitCount = 0;
        float hitRate = 0f;

        if (isRedeal)
        {
            switch (round)
            {
                case 1: totalCount = Random.Range(3, 6); hitRate = Random.Range(0.4f, 0.6f); break;
                case 2: totalCount = Random.Range(3, 8); hitRate = Random.Range(0.3f, 0.7f); break;
                default: totalCount = Random.Range(7, 14); hitRate = Random.Range(0.4f, 0.6f); break;
            }
        }
        else
        {
            switch (round)
            {
                case 1: totalCount = Random.Range(3, 6); hitRate = Random.Range(0.3f, 0.7f); break;
                case 2: totalCount = Random.Range(3, 8); hitRate = Random.Range(0.4f, 0.6f); break;
                default: totalCount = Random.Range(5, 8); hitRate = Random.Range(0.3f, 0.5f); break;
            }
        }

        hitCount = Mathf.FloorToInt(totalCount * hitRate);

        List<bool> stoneProperties = new List<bool>();
        for (int i = 0; i < totalCount; i++) { stoneProperties.Add(i < hitCount); }
        
        for (int i = 0; i < stoneProperties.Count; i++)
        {
            var temp = stoneProperties[i];
            int randomIndex = Random.Range(i, stoneProperties.Count);
            stoneProperties[i] = stoneProperties[randomIndex];
            stoneProperties[randomIndex] = temp;
        }

        List<Transform> shuffledSpawnPoints = new List<Transform>(stoneSpawnPoints);
        for (int i = 0; i < shuffledSpawnPoints.Count; i++)
        {
            var temp = shuffledSpawnPoints[i];
            int randomIndex = Random.Range(i, shuffledSpawnPoints.Count);
            shuffledSpawnPoints[i] = shuffledSpawnPoints[randomIndex];
            shuffledSpawnPoints[randomIndex] = temp;
        }

        for (int i = 0; i < totalCount; i++)
        {
            if (i >= shuffledSpawnPoints.Count) break;
            GameObject newStone = Instantiate(magicStonePrefab, shuffledSpawnPoints[i].position, shuffledSpawnPoints[i].rotation);
            MagicStone stoneData = newStone.GetComponent<MagicStone>();
            if (stoneData != null)
            {
                stoneData.isHit = stoneProperties[i];
            }
            spawnedStones.Add(newStone);
        }
        Debug.Log($"[System] 魔石を配布しました。合計:{totalCount}個 (当たり:{hitCount}, 外れ:{totalCount - hitCount})");
    }

    private void DistributeMagicTools(bool isSupplement)
    {
        // --- ① 古い魔道具オブジェクトをすべてシーンから削除 ---
        foreach (var toolObj in spawnedTools)
        {
            if (toolObj != null) Destroy(toolObj);
        }
        spawnedTools.Clear();

        // --- ② ラウンド切り替え時（補充でない）場合のみ、データリストをリセット ---
        if (!isSupplement)
        {
            playerTools.Clear();
            opponentTools.Clear();
            Debug.Log("[System] ラウンド切り替えのため、魔道具データをリセットしました。");
        }

        int maxSlots = 5;
        List<MagicTool.ToolType> allToolTypes = System.Enum.GetValues(typeof(MagicTool.ToolType)).Cast<MagicTool.ToolType>().ToList();

        // --- ③ 配布/補充する基準数を決定 ---
        int baseToolCountForRound = 0;
        if (currentRound == 2) { baseToolCountForRound = 2; }
        else if (currentRound >= 3) { baseToolCountForRound = 3; }

        // --- ④ プレイヤーの魔道具を補充/配布 ---
        int playerInitialCount = playerTools.Count;
        int playerToolsToAdd = isSupplement ? baseToolCountForRound : baseToolCountForRound - playerInitialCount;
        
        for (int i = 0; i < playerToolsToAdd; i++)
        {
            if (playerTools.Count >= maxSlots) break;
            MagicTool pNewTool = new MagicTool { type = allToolTypes[Random.Range(0, allToolTypes.Count)] };
            pNewTool.name = pNewTool.type.ToString();
            playerTools.Add(pNewTool);
        }

        // --- ⑤ 相手の魔道具を補充/配布 ---
        int opponentInitialCount = opponentTools.Count;
        int opponentToolsToAdd = isSupplement ? baseToolCountForRound : baseToolCountForRound - opponentInitialCount;

        for (int i = 0; i < opponentToolsToAdd; i++)
        {
            if (opponentTools.Count >= maxSlots) break;
            MagicTool oNewTool = new MagicTool { type = allToolTypes[Random.Range(0, allToolTypes.Count)] };
            oNewTool.name = oNewTool.type.ToString();
            opponentTools.Add(oNewTool);
        }

        // --- ⑥ データに基づいて、すべての魔道具オブジェクトをスロットに再配置 ---
        for (int i = 0; i < playerTools.Count; i++)
        {
            if(i < toolSpawnPoints.Count)
            {
                Transform slot = toolSpawnPoints[i];
                GameObject pToolObj = Instantiate(magicToolPrefab, slot.position, slot.rotation, slot);
                pToolObj.GetComponent<MagicToolController>().toolData = playerTools[i];
                spawnedTools.Add(pToolObj);
            }
        }
        for (int i = 0; i < opponentTools.Count; i++)
        {
            if(i < opponentToolSpawnPoints.Count)
            {
                Transform slot = opponentToolSpawnPoints[i];
                GameObject oToolObj = Instantiate(magicToolPrefab, slot.position, slot.rotation, slot);
                oToolObj.GetComponent<MagicToolController>().toolData = opponentTools[i];
                spawnedTools.Add(oToolObj);
            }
        }
        Debug.Log($"[System] 魔道具を配布/補充しました。プレイヤー: {playerTools.Count}個, 相手: {opponentTools.Count}個");
    }
    #endregion

    #region /// 6. 効果処理とAI ///

    private void ApplyMagicStoneEffect(bool targetIsPlayer)
    {
        if (currentlySelectedStone == null) return;
        
        bool wasHit = currentlySelectedStone.isHit;
        bool attackerIsPlayer = isPlayerTurn;
        string attackerName = attackerIsPlayer && !string.IsNullOrEmpty(playerName) ? playerName : "相手";
        string targetName = targetIsPlayer ? (playerName ?? "プレイヤー") : "相手";
        Debug.Log($"[Effect] {attackerName}が{targetName}に魔石を使用。結果: {(wasHit ? "当たり" : "外れ")}");
        
        int damageAmount = 1;
        if (attackerIsPlayer && isPlayerDamageBoosted && !targetIsPlayer) { damageAmount++; isPlayerDamageBoosted = false; Debug.Log("[Effect] プレイヤーのブースト効果！ダメージ+1"); }
        else if (!attackerIsPlayer && isOpponentDamageBoosted && targetIsPlayer) { damageAmount++; isOpponentDamageBoosted = false; Debug.Log("[Effect] 相手のブースト効果！ダメージ+1"); }

        int manaAmount = 1;
        bool isBoostedAttack = false;
        if (attackerIsPlayer && isPlayerAttackBoosted && !targetIsPlayer) { isBoostedAttack = true; damageAmount *= 2; Debug.Log("[Effect] プレイヤーの強化魔法！ダメージ2倍"); }
        else if (!attackerIsPlayer && isOpponentAttackBoosted && targetIsPlayer) { isBoostedAttack = true; damageAmount *= 2; Debug.Log("[Effect] 相手の強化魔法！ダメージ2倍"); }
        
        if (wasHit)
        {
            if (isBoostedAttack)
            {
                if (attackerIsPlayer) { playerMana = 0; playerMana += manaAmount; } else { opponentMana = 0; opponentMana += manaAmount; }
            }
            else
            {
                // mana rule is ignored, assuming ApplyToTarget for simplicity in logging
                if (targetIsPlayer)
                {
                    playerMana++;
                }
                else
                {
                    opponentMana++;
                }
            }
        }
        else
        {
            if (targetIsPlayer) { playerLife -= damageAmount; } else { opponentLife -= damageAmount; }
             Debug.Log($"[Effect] {targetName}は{damageAmount}ダメージを受けた！");
            if (isBoostedAttack)
            {
                if (attackerIsPlayer) { playerMana = 0; } else { opponentMana = 0; }
            }
        }
        
        playerMana = Mathf.Min(playerMana, GetManaCap());
        opponentMana = Mathf.Min(opponentMana, GetManaCap());
        if (isBoostedAttack)
        {
            if (attackerIsPlayer) { isPlayerAttackBoosted = false; } else { isOpponentAttackBoosted = false; }
        }
        if (playerMana >= GetManaCap()) { isPlayerAttackBoosted = true; Debug.Log("[Status] プレイヤーのマナが最大に！次の攻撃は強化されます。"); }
        if (opponentMana >= GetManaCap()) { isOpponentAttackBoosted = true; Debug.Log("[Status] 相手のマナが最大に！次の攻撃は強化されます。"); }

        Debug.Log($"[Status] 結果 -> Player: Life={playerLife}, Mana={playerMana} | Opponent: Life={opponentLife}, Mana={opponentMana}");

        spawnedStones.Remove(currentlySelectedStone.gameObject);
        Destroy(currentlySelectedStone.gameObject);
        currentlySelectedStone = null;
        UpdateLifeUI();
        
        if (playerLife <= 0 || opponentLife <= 0)
        {
            Debug.Log("[System] ライフが0になりました。ラウンド終了シーケンスへ。");
            StartCoroutine(EndRoundSequence());
            return;
        }
        
        bool grantExtraTurn = false;
        // ルール：使用者と使用先が一致しているか判定
        if (attackerIsPlayer && targetIsPlayer) // プレイヤーが自分を対象にした場合
        {
            grantExtraTurn = true;
        }
        else if (!attackerIsPlayer && !targetIsPlayer) // 相手が自分(相手)を対象にした場合
        {
            grantExtraTurn = true;
        }

        // 上記の条件が満たされ、かつ魔石が「当たり」だった場合のみ追加ターン
        if ((attackerIsPlayer == targetIsPlayer) && wasHit)
        {
            Debug.Log("[Effect] 使用者と使用先が一致したため、追加ターン！");
            if (spawnedStones.Count == 0)
            {
                // ★修正点: isSupplementをtrueにして呼び出す
                DistributeMagicTools(true); 
                DealMagicStones(currentRound, true);
            }
            if (attackerIsPlayer)
            {
                IsStoneSelectionLocked = false;
            }
        }
        else
        {
            SwitchTurn();
        }
    }

    private void ApplyToolEffect(MagicTool tool, bool isUsedByPlayer)
    {
        string userName = isUsedByPlayer ? (playerName ?? "プレイヤー") : "相手";
        Debug.Log($"[Effect] {userName}が魔道具【{tool.name}】を使用！");
        switch (tool.type)
        {
            case MagicTool.ToolType.Bind:
                if (isUsedByPlayer) isOpponentTurnSkipped = true; else isPlayerTurnSkipped = true;
                break;
            case MagicTool.ToolType.Void:
                if (spawnedStones.Count > 0)
                {
                    GameObject stoneToDestroy = spawnedStones[Random.Range(0, spawnedStones.Count)];
                    spawnedStones.Remove(stoneToDestroy); Destroy(stoneToDestroy);
                    Debug.Log("[Effect] 場の魔石を1つ消し去った。");
                }
                break;
            case MagicTool.ToolType.Heal:
                if (isUsedByPlayer) playerLife = Mathf.Min(playerLife + 1, playerNextRoundMaxLife);
                else opponentLife = Mathf.Min(opponentLife + 1, opponentNextRoundMaxLife);
                UpdateLifeUI();
                Debug.Log($"[Effect] ライフが1回復した。現在ライフ -> Player:{playerLife}, Opponent:{opponentLife}");
                break;
            case MagicTool.ToolType.Steal:
                if (isUsedByPlayer && opponentTools.Count > 0)
                {
                    isStealingTool = true;
                    Debug.Log("[Action] スティール発動。相手の魔道具を選択してください。");
                }
                else
                {
                    IsStoneSelectionLocked = false;
                }
                break;
            case MagicTool.ToolType.Boost:
                if (isUsedByPlayer) isPlayerDamageBoosted = true; else isOpponentDamageBoosted = true;
                break;
            case MagicTool.ToolType.Ego:
                if (isUsedByPlayer) isOpponentTargetLockedToSelf = true;
                break;
            case MagicTool.ToolType.Charm:
                if (isUsedByPlayer) isOpponentTargetLockedToPlayer = true;
                break;
        }
    }

    IEnumerator OpponentTurnSequence()
    {
        while (!isPlayerTurn)
        {
            yield return new WaitForSeconds(1.5f);
            
            if (opponentTools.Count > 0)
            {
                MagicTool toolToUse = null;
                if (opponentLife < opponentNextRoundMaxLife && opponentTools.Any(t => t.type == MagicTool.ToolType.Heal))
                {
                    toolToUse = opponentTools.First(t => t.type == MagicTool.ToolType.Heal);
                }
                else if (playerMana >= GetManaCap() - 1 || isPlayerAttackBoosted)
                {
                    if (opponentTools.Any(t => t.type == MagicTool.ToolType.Bind))
                        toolToUse = opponentTools.First(t => t.type == MagicTool.ToolType.Bind);
                    else if (opponentTools.Any(t => t.type == MagicTool.ToolType.Void))
                        toolToUse = opponentTools.First(t => t.type == MagicTool.ToolType.Void);
                }
                if (toolToUse != null)
                {
                    Debug.Log($"[AI] 相手が魔道具を使用: {toolToUse.name}");
                    UseOpponentTool(toolToUse);
                    yield return new WaitForSeconds(2.0f);
                }
            }
            
            if (spawnedStones.Count > 0)
            {
                bool targetIsPlayerForAI = false;
                if (isOpponentTargetLockedToPlayer)
                {
                    targetIsPlayerForAI = true; isOpponentTargetLockedToPlayer = false;
                    Debug.Log("[AI] チャームの効果で、対象はプレイヤーに固定されます。");
                }
                else if (isOpponentTargetLockedToSelf)
                {
                    targetIsPlayerForAI = false; isOpponentTargetLockedToSelf = false;
                    Debug.Log("[AI] エゴの効果で、対象は自分自身に固定されます。");
                }
                else
                {
                    bool allAreHits = spawnedStones.All(s => s.GetComponent<MagicStone>().isHit);
                    bool allAreMisses = spawnedStones.All(s => !s.GetComponent<MagicStone>().isHit);
                    if (allAreHits) { targetIsPlayerForAI = false; Debug.Log("[AI Logic] 全て当たりなので自分に使用します。"); }
                    else if (allAreMisses) { targetIsPlayerForAI = true; Debug.Log("[AI Logic] 全て外れなので相手に使用します。");}
                    else { targetIsPlayerForAI = (Random.Range(0, 2) == 0); Debug.Log($"[AI Logic] ランダムで使用先を決定。対象は {(targetIsPlayerForAI ? "プレイヤー" : "自分")}");}
                }
                MagicStone selectedStoneByAI = spawnedStones[Random.Range(0, spawnedStones.Count)].GetComponent<MagicStone>();
                currentlySelectedStone = selectedStoneByAI;
                Debug.Log($"[AI] 魔石を選択しました。効果: {selectedStoneByAI.isHit}");
                yield return new WaitForSeconds(1.0f);
                Debug.Log($"[AI] 使用先を選択しました: {(targetIsPlayerForAI ? "プレイヤー" : "自分")}");
                yield return new WaitForSeconds(1.0f);
                ApplyMagicStoneEffect(targetIsPlayerForAI);
            }
            else
            {
                SwitchTurn();
            }
            
            if (!isPlayerTurn)
            {
                yield return new WaitForSeconds(1.5f);
            }
        }
    }
    
    private void UseOpponentTool(MagicTool toolDataToUse)
    {
        MagicToolController toolControllerToUse = null;
        foreach (var toolObj in spawnedTools)
        {
            var controller = toolObj.GetComponent<MagicToolController>();
            if (controller != null && opponentTools.Contains(controller.toolData) && controller.toolData == toolDataToUse)
            {
                toolControllerToUse = controller;
                break;
            }
        }
        if (toolControllerToUse != null)
        {
            ApplyToolEffect(toolDataToUse, false);
            opponentTools.Remove(toolDataToUse);
            spawnedTools.Remove(toolControllerToUse.gameObject);
            Destroy(toolControllerToUse.gameObject);
        }
    }
    #endregion

    #region /// 7. UIとゲーム終了関連 ///
    void UpdateLifeUI()
    {
        if (playerLifeSegments == null) return;
        for (int i = 0; i < playerLifeSegments.Count; i++)
        {
            if (playerLifeSegments[i] != null)
                playerLifeSegments[i].enabled = (i < playerLife);
        }
    }

    IEnumerator EndRoundSequence()
    {
        IsStoneSelectionLocked = true;
        viewpointController.SetControlEnabled(false);
        Debug.Log($"--- ラウンド {currentRound} 終了 ---");
        yield return new WaitForSeconds(2.0f);
        if (playerLife > 0)
        {
            playerVictoryPoints++;
            Debug.Log($"[Result] プレイヤーがラウンド勝利。勝利ポイント: {playerVictoryPoints}");
        }
        else
        {
            opponentVictoryPoints++;
            Debug.Log($"[Result] 相手がラウンド勝利。勝利ポイント: {opponentVictoryPoints}");
        }
        AssignRoundRewards();

        if (CheckForGameOver())
        {
            Debug.Log("[System] ゲーム終了条件を満たしました。");
            bool playerWonGame = (GameManager.Instance.CurrentGameMode == GameManager.GameMode.PvE) ? 
                                 (playerVictoryPoints >= 3) : 
                                 (currentRound >= 3 && playerLife > 0);
            if (playerWonGame)
            {
                Debug.Log("ゲーム勝利！リザルトシーンへ。");
                SceneManager.LoadScene("ResultScene");
            }
            else
            {
                Debug.Log("ゲーム敗北...終了シーンへ。");
                SceneManager.LoadScene("ExitScene");
            }
        }
        else
        {
            Debug.Log("[System] 次のラウンドへ進みます。");
            yield return new WaitForSeconds(1.0f);
            StartNewRound();
        }
    }

    bool CheckForGameOver()
    {
        if (GameManager.Instance.CurrentGameMode == GameManager.GameMode.PvE)
        {
            return playerVictoryPoints >= 3 || opponentVictoryPoints >= 1;
        }
        else
        {
            return currentRound >= 3;
        }
    }
    #endregion

    #region /// 8. 報酬とヒント ///
    private void AssignRoundRewards()
    {
        bool playerIsWinner = playerLife > 0;
        int winnerHintCount = (currentRound == 1) ? 1 : 2;
        int loserHintCount = (currentRound == 1) ? 2 : 3;
        playerHints.Clear();
        opponentHints.Clear();

        Debug.Log($"[Reward] ラウンド報酬を割り当てます。勝者: {(playerIsWinner ? playerName : "相手")}");

        if (playerIsWinner)
        {
            playerNextRoundMaxLife++;
            for (int i = 0; i < winnerHintCount; i++) playerHints.Add(GenerateSingleHint(i + 1));
            for (int i = 0; i < loserHintCount; i++) opponentHints.Add(GenerateSingleHint(i + 1));
        }
        else
        {
            opponentNextRoundMaxLife++;
            for (int i = 0; i < loserHintCount; i++) playerHints.Add(GenerateSingleHint(i + 1));
            for (int i = 0; i < winnerHintCount; i++) opponentHints.Add(GenerateSingleHint(i + 1));
        }
        Debug.Log($"[Reward] 次のラウンドの最大ライフ -> Player: {playerNextRoundMaxLife}, Opponent: {opponentNextRoundMaxLife}");
        Debug.Log($"[Reward] 次のラウンドのヒント数 -> Player: {playerHints.Count}, Opponent: {opponentHints.Count}");
    }

    private Hint GenerateSingleHint(int hintOrder)
    {
        float strongChance = 0, ambiguousChance = 0;
        if (hintOrder == 1) { strongChance = 0.6f; ambiguousChance = 0.3f; }
        else if (hintOrder == 2) { strongChance = 0.3f; ambiguousChance = 0.45f; }
        else { strongChance = 0.2f; ambiguousChance = 0.5f; }
        
        float randomValue = Random.value;
        Hint newHint = new Hint();
        if (randomValue < strongChance)
        {
            newHint.type = Hint.HintType.Strong;
            newHint.description = "・（仮）強力なヒントです。";
        }
        else if (randomValue < strongChance + ambiguousChance)
        {
            newHint.type = Hint.HintType.Ambiguous;
            newHint.description = "・（仮）曖昧なヒントです。";
        }
        else
        {
            newHint.type = Hint.HintType.Useless;
            newHint.description = "・（仮）役に立たないヒントです。";
        }
        return newHint;
    }
    
    private int GetManaCap()
    {
        return Mathf.Max(2, currentRound + 1);
    }
    #endregion
}