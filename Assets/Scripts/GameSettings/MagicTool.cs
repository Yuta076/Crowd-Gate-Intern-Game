using UnityEngine;

/// <summary>
/// 魔道具のデータ（名前、説明など）を保持するためのクラス。
/// GameObjectにはアタッチしないので、「: MonoBehaviour」は付けない。
/// </summary>
[System.Serializable]
public class MagicTool
{
    public enum ToolType { Bind, Void, Heal, Steal, Boost, Ego, Charm } // アイテムの種類を定義
    public ToolType type; // このアイテムの種類
    public string name;   // アイテム名（例：「バインド」）
}