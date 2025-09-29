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
        StartCoroutine(GameStartSequence());
    }
    
    IEnumerator GameStartSequence()
    {
        // フローチャート[ゲーム全体の初期設定]
        SetupGame();

        // フローチャート[導入演出]
        yield return StartCoroutine(IntroductionSequence());

        // フローチャート[名前入力]
        yield return StartCoroutine(WaitForNameInput());

        // フローチャート[導入演出2]
        yield return StartCoroutine(IntroductionSequence2());
        
        // ★修正: フローチャート[初回ターン決定]
        DetermineFirstTurn();

        // フローチャート[第1ラウンド開始]
        currentState = GameState.Playing;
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
    }
    #endregion

    #region /// 2.2. 導入演出 & 名前入力 ///
    IEnumerator IntroductionSequence()
    {
        currentState = GameState.Introduction;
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
    }

    public void OnConfirmNameButtonClicked()
    {
        if (nameInputField.text.Length > 0) isNameConfirmed = true;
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
        Debug.Log(isPlayerTurn ? "プレイヤーの先攻です" : "相手の先攻です");
    }
    #endregion

    #region /// 3. ラウンドとターンの進行 ///
    
    void StartNewRound()
    {
        currentRound++;
        Debug.Log($"--- ラウンド {currentRound} 開始 ---");
        
        // ★修正: 最初のターンはDetermineFirstTurnの結果を維持し、2ラウンド目以降は必ずプレイヤーから開始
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
        
        DistributeMagicTools();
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
        string turnMessage = isPlayerTurn && !string.IsNullOrEmpty(playerName) ? $"{playerName}のターン" : (isPlayerTurn ? "プレイヤーのターン" : "相手のターン");
        Debug.Log(turnMessage);
        viewpointController.SetControlEnabled(true);
        IsStoneSelectionLocked = false;
        if (isPlayerTurn && isPlayerTurnSkipped)
        {
            Debug.Log("バインドの効果であなたのターンはスキップされます。");
            isPlayerTurnSkipped = false;
            SwitchTurn();
        }
        else if (!isPlayerTurn && isOpponentTurnSkipped)
        {
            Debug.Log("バインドの効果で相手のターンはスキップされます。");
            isOpponentTurnSkipped = false;
            SwitchTurn();
        }
        else if (!isPlayerTurn)
        {
            opponentTurnCoroutine = StartCoroutine(OpponentTurnSequence());
        }
    }

    void SwitchTurn()
    {
        if (opponentTurnCoroutine != null)
        {
            StopCoroutine(opponentTurnCoroutine);
            opponentTurnCoroutine = null;
        }
        if (spawnedStones.Count == 0)
        {
            Debug.Log("魔石がなくなりました。再配布します。");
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
        if (isStealingTool)
        {
            Debug.Log("魔石を選択したため、スティールをキャンセルしました。");
            isStealingTool = false;
        }
        if (selectedStone == null) return;
        currentlySelectedStone = selectedStone;
        IsStoneSelectionLocked = true;
        if (isPlayerTurn) targetSelectionUIObject.SetActive(true);
    }

    public void OnToolSelected(MagicToolController selectedTool)
    {
        if (selectedTool == null || !isPlayerTurn || IsStoneSelectionLocked) return;
        if (isStealingTool)
        {
            if (opponentTools.Contains(selectedTool.toolData))
            {
                ApplyToolEffect(selectedTool.toolData, true);
                opponentTools.Remove(selectedTool.toolData);
                spawnedTools.Remove(selectedTool.gameObject);
                Destroy(selectedTool.gameObject);
                isStealingTool = false;
                IsStoneSelectionLocked = false;
            }
            return;
        }
        if (!playerTools.Contains(selectedTool.toolData)) return;
        IsStoneSelectionLocked = true;
        ApplyToolEffect(selectedTool.toolData, true);
        if (!isStealingTool)
        {
            playerTools.Remove(selectedTool.toolData);
            spawnedTools.Remove(selectedTool.gameObject);
            Destroy(selectedTool.gameObject);
            IsStoneSelectionLocked = false;
        }
    }
    
    public void OnSelectTarget_Self()
    {
        ApplyMagicStoneEffect(true);
        targetSelectionUIObject.SetActive(false);
    }

    public void OnSelectTarget_Opponent()
    {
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
        Debug.Log($"魔石を配布しました。合計:{totalCount}個 (当たり:{hitCount}, 外れ:{totalCount - hitCount})");
    }

    private void DistributeMagicTools()
    {
        foreach (var toolObj in spawnedTools) { Destroy(toolObj); }
        spawnedTools.Clear();
        playerTools.Clear();
        opponentTools.Clear();
        
        int toolCount = (currentRound >= 2) ? 2 : 0;
        if (toolCount == 0) return;

        List<MagicTool.ToolType> allToolTypes = System.Enum.GetValues(typeof(MagicTool.ToolType)).Cast<MagicTool.ToolType>().ToList();
        
        for (int i = 0; i < toolCount; i++)
        {
            if (i < toolSpawnPoints.Count)
            {
                Transform slot = toolSpawnPoints[i];
                GameObject pToolObj = Instantiate(magicToolPrefab, slot.position, slot.rotation, slot);
                MagicToolController pToolController = pToolObj.GetComponent<MagicToolController>();
                MagicTool pNewTool = new MagicTool { type = allToolTypes[Random.Range(0, allToolTypes.Count)] };
                pNewTool.name = pNewTool.type.ToString();
                pToolController.toolData = pNewTool;
                playerTools.Add(pNewTool);
                spawnedTools.Add(pToolObj);
            }
        }
        
        for (int i = 0; i < toolCount; i++)
        {
            if (i < opponentToolSpawnPoints.Count)
            {
                Transform slot = opponentToolSpawnPoints[i];
                GameObject oToolObj = Instantiate(magicToolPrefab, slot.position, slot.rotation, slot);
                MagicToolController oToolController = oToolObj.GetComponent<MagicToolController>();
                MagicTool oNewTool = new MagicTool { type = allToolTypes[Random.Range(0, allToolTypes.Count)] };
                oNewTool.name = oNewTool.type.ToString();
                oToolController.toolData = oNewTool;
                opponentTools.Add(oNewTool);
                spawnedTools.Add(oToolObj);
            }
        }
        Debug.Log($"魔道具を配布しました。プレイヤー: {playerTools.Count}個, 相手: {opponentTools.Count}個");
    }
    #endregion

    #region /// 6. 効果処理とAI ///

    private void ApplyMagicStoneEffect(bool targetIsPlayer)
    {
        if (currentlySelectedStone == null) return;
        
        bool wasHit = currentlySelectedStone.isHit;
        bool attackerIsPlayer = isPlayerTurn;
        string attackerName = attackerIsPlayer && !string.IsNullOrEmpty(playerName) ? playerName : "相手";
        string targetName = targetIsPlayer && !string.IsNullOrEmpty(playerName) ? playerName : "相手";
        
        int damageAmount = 1;
        if (attackerIsPlayer && isPlayerDamageBoosted && !targetIsPlayer) { damageAmount++; isPlayerDamageBoosted = false; }
        else if (!attackerIsPlayer && isOpponentDamageBoosted && targetIsPlayer) { damageAmount++; isOpponentDamageBoosted = false; }

        int manaAmount = 1;
        bool isBoostedAttack = false;
        if (attackerIsPlayer && isPlayerAttackBoosted && !targetIsPlayer) { isBoostedAttack = true; damageAmount *= 2; }
        else if (!attackerIsPlayer && isOpponentAttackBoosted && targetIsPlayer) { isBoostedAttack = true; damageAmount *= 2; }
        
        if (wasHit)
        {
            if (isBoostedAttack)
            {
                if (attackerIsPlayer) { playerMana = 0; playerMana += manaAmount; } else { opponentMana = 0; opponentMana += manaAmount; }
            }
            else
            {
                if (targetIsPlayer) { playerMana++; } else { opponentMana++; }
            }
        }
        else
        {
            if (targetIsPlayer) { playerLife -= damageAmount; } else { opponentLife -= damageAmount; }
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
        if (playerMana >= GetManaCap()) { isPlayerAttackBoosted = true; }
        if (opponentMana >= GetManaCap()) { isOpponentAttackBoosted = true; }

        spawnedStones.Remove(currentlySelectedStone.gameObject);
        Destroy(currentlySelectedStone.gameObject);
        currentlySelectedStone = null;
        UpdateLifeUI();
        
        if (playerLife <= 0 || opponentLife <= 0)
        {
            StartCoroutine(EndRoundSequence());
            return;
        }
        
        if ((attackerIsPlayer == targetIsPlayer) && wasHit)
        {
            if (spawnedStones.Count == 0) DealMagicStones(currentRound, true);
            if (attackerIsPlayer) IsStoneSelectionLocked = false;
        }
        else
        {
            SwitchTurn();
        }
    }

    private void ApplyToolEffect(MagicTool tool, bool isUsedByPlayer)
    {
        Debug.Log($"【効果発動: {tool.name}】");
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
                }
                break;
            case MagicTool.ToolType.Heal:
                if (isUsedByPlayer) playerLife = Mathf.Min(playerLife + 1, playerNextRoundMaxLife);
                else opponentLife = Mathf.Min(opponentLife + 1, opponentNextRoundMaxLife);
                UpdateLifeUI();
                break;
            case MagicTool.ToolType.Steal:
                if (isUsedByPlayer && opponentTools.Count > 0)
                {
                    isStealingTool = true;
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
                }
                else if (isOpponentTargetLockedToSelf)
                {
                    targetIsPlayerForAI = false; isOpponentTargetLockedToSelf = false;
                }
                else
                {
                    bool allAreHits = spawnedStones.All(s => s.GetComponent<MagicStone>().isHit);
                    bool allAreMisses = spawnedStones.All(s => !s.GetComponent<MagicStone>().isHit);
                    if (allAreHits) targetIsPlayerForAI = false;
                    else if (allAreMisses) targetIsPlayerForAI = true;
                    else targetIsPlayerForAI = (Random.Range(0, 2) == 0);
                }
                MagicStone selectedStoneByAI = spawnedStones[Random.Range(0, spawnedStones.Count)].GetComponent<MagicStone>();
                currentlySelectedStone = selectedStoneByAI;
                yield return new WaitForSeconds(1.0f);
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
        yield return new WaitForSeconds(2.0f);
        if (playerLife > 0)
        {
            playerVictoryPoints++;
        }
        else
        {
            opponentVictoryPoints++;
        }
        AssignRoundRewards();
        if (CheckForGameOver())
        {
            bool playerWonGame = (GameManager.Instance.CurrentGameMode == GameManager.GameMode.PvE) ? 
                                 (playerVictoryPoints >= 3) : 
                                 (currentRound >= 3 && playerLife > 0);
            if (playerWonGame)
            {
                SceneManager.LoadScene("ResultScene");
            }
            else
            {
                SceneManager.LoadScene("ExitScene");
            }
        }
        else
        {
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