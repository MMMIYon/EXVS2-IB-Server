namespace ServerInfinite.Common.Utils;

/// <summary>
/// 服务端内部自增 CardProfile.Id 与游戏客户端协议 PilotId 之间的偏移转换。
/// 数据库内始终保存原始自增 CardId（保持与老程序完全兼容），
/// 仅在“服务端 ↔ 游戏客户端”协议收发边界加减 PilotIdOffset，避免跨服联机时与外服自增 ID 撞号。
/// </summary>
public static class PilotIdCodec
{
    public static uint Offset { get; private set; }

    public static void Configure(uint offset) => Offset = offset;

    /// <summary>本服真实 CardId -> 下发给游戏的协议 PilotId。</summary>
    public static uint ToWire(int cardId) => cardId <= 0 ? 0u : (uint) cardId + Offset;

    /// <summary>本服真实 CardId -> 下发给游戏的协议 PilotId。</summary>
    public static uint ToWire(uint cardId) => cardId == 0 ? 0u : cardId + Offset;

    /// <summary>
    /// 将游戏回传的协议 PilotId 解析为本服真实 CardId。
    /// 当 Offset &gt; 0 且回传值不在本服偏移区间（&lt;= Offset）时返回 false（判定为外服/非本服玩家）。
    /// </summary>
    public static bool TryToLocal(uint wirePilotId, out int cardId)
    {
        if (wirePilotId == 0)
        {
            cardId = 0;
            return false;
        }

        if (Offset == 0)
        {
            if (wirePilotId > int.MaxValue)
            {
                cardId = 0;
                return false;
            }
            cardId = (int) wirePilotId;
            return true;
        }

        if (wirePilotId <= Offset)
        {
            cardId = 0;
            return false;
        }

        var local = wirePilotId - Offset;
        if (local > int.MaxValue)
        {
            cardId = 0;
            return false;
        }

        cardId = (int) local;
        return true;
    }

    /// <summary>解析游戏回传的本服玩家 PilotId；不命中时返回 0。</summary>
    public static int ToLocalOrZero(uint wirePilotId) => TryToLocal(wirePilotId, out var id) ? id : 0;
}
