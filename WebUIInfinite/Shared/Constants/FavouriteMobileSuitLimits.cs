namespace WebUIInfinite.Shared.Constants;

public static class FavouriteMobileSuitLimits
{
    /// <summary>
    /// 收藏机体槽位上限。游戏内的收藏条数由服务端下发的记录决定，
    /// 网站与游戏共用这个上限：网站可以编辑 1 到 MaxCount 任意一个槽位，
    /// 空槽在第一次写入时补成占位记录。
    /// 注：上游原始值为 12，本服暂用 18，待机台实测游戏侧真实上限后再定。
    /// </summary>
    public const int MaxCount = 18;
}
