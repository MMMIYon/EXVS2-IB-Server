using ServerInfinite.Context.Battle;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;

namespace ServerInfinite.Commands.SaveBattle.Common;

public class SaveNaviCommand : ISaveBattleDataCommand
{
    private readonly ServerDbContext _context;

    /// <summary>
    /// 亲密度增益倍率。实测客户端只会上报基础值（练习模式固定 +1），
    /// `guest_nav_boost` 仅用于游戏内「ブースト中」横幅，不会放大上报值，
    /// 所以倍率必须在这里乘。
    /// </summary>
    private readonly uint _gainMultiplier;

    public SaveNaviCommand(ServerDbContext context, uint gainMultiplier = 0)
    {
        _context = context;
        _gainMultiplier = gainMultiplier == 0 ? 1u : gainMultiplier;
    }

    public void Save(CardProfile cardProfile, BattleResultContext battleResultContext)
    {
        if (battleResultContext.NaviDomain.GuestNavId == battleResultContext.NaviDomain.BattleNavId)
        {
            UpdateForSameNavi(cardProfile, battleResultContext);
            return;
        }

        UpdateForDifferentNavis(cardProfile, battleResultContext);
    }
    
    void UpdateForSameNavi(CardProfile cardProfile, BattleResultContext battleResultContext)
    {
        var navi = _context.NaviDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile && x.GuestNavId == battleResultContext.NaviDomain.GuestNavId);

        if (navi is null)
        {
            return;
        }

        navi.GuestNavFamiliarity += Scale(battleResultContext.NaviDomain.GuestNavFamiliarityIncrement);
        navi.GuestNavFamiliarity += Scale(battleResultContext.NaviDomain.BattleNavFamiliarityIncrement);
    }
    
    void UpdateForDifferentNavis(CardProfile cardProfile, BattleResultContext battleResultContext)
    {
        var guestNavi = _context.NaviDbSet
            .FirstOrDefault(x => x.CardProfile == cardProfile && x.GuestNavId == battleResultContext.NaviDomain.GuestNavId);

        if (guestNavi is not null)
        {
            guestNavi.GuestNavFamiliarity += Scale(battleResultContext.NaviDomain.GuestNavFamiliarityIncrement);
        }

        var battleNavi = _context.NaviDbSet
            .FirstOrDefault(x =>
                x.CardProfile == cardProfile && x.GuestNavId == battleResultContext.NaviDomain.BattleNavId);

        if (battleNavi is not null)
        {
            battleNavi.GuestNavFamiliarity += Scale(battleResultContext.NaviDomain.BattleNavFamiliarityIncrement);
        }
    }

    private uint Scale(uint increment)
    {
        if (increment == 0 || _gainMultiplier == 1)
        {
            return increment;
        }

        var scaled = (ulong) increment * _gainMultiplier;
        return scaled > uint.MaxValue ? uint.MaxValue : (uint) scaled;
    }
}
