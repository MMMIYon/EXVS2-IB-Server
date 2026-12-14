using nue.protocol.exvs;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using ServerInfinite.Processor.Class.Effect;

namespace ServerInfinite.Commands.PreLoadCard.LoadPlayer;

public class SoloClassInformationCommand : IPreLoadPlayerCommand
{
    private readonly ServerDbContext _context;
    private readonly ClassEffectDeterminer _classEffectDeterminer = new ();

    public SoloClassInformationCommand(ServerDbContext context)
    {
        _context = context;
    }

    public void Fill(CardProfile cardProfile, Response.PreLoadCard.LoadPlayer loadPlayer)
    {
        var soloClassInformation = _context.SoloClassMatchRecordDbSet
            .First(x => x.CardProfile == cardProfile);

        var grade = Math.Clamp(soloClassInformation.Grade <= 0 ? 1 : soloClassInformation.Grade, 1, soloClassInformation.ClassId >= 4 ? 11 : 10);
        loadPlayer.ClassIdSolo = soloClassInformation.ClassId;
        loadPlayer.GradeSolo = (uint)grade;
        loadPlayer.Grade1Solo = grade >= 10;
        loadPlayer.ClassChangeStatusSolo = soloClassInformation.ClassChangeStatus;

        loadPlayer.TopPointRankNumSolo = soloClassInformation.TopPointRankEntryCount;
        loadPlayer.RateSolo = soloClassInformation.Rate;

        if (soloClassInformation.ClassId < 4)
        {
            return;
        }
        
        var soloRank = _context.SoloOverRankViews
            .FirstOrDefault(rank => rank.CardId == cardProfile.Id && rank.Rank <= 1000);

        if (soloRank is not null)
        {
            loadPlayer.TopPointRankSolo = soloRank.Rank;
            _classEffectDeterminer.Determine(4, soloRank.Rank);
        }
    }
}