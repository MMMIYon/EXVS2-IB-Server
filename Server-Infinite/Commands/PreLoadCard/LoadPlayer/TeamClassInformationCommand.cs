using nue.protocol.exvs;
using ServerInfinite.Models.Cards;
using ServerInfinite.Persistence;
using ServerInfinite.Processor.Class.Effect;

namespace ServerInfinite.Commands.PreLoadCard.LoadPlayer;

public class TeamClassInformationCommand : IPreLoadPlayerCommand
{
    private readonly ServerDbContext _context;
    private readonly ClassEffectDeterminer _classEffectDeterminer = new ();

    public TeamClassInformationCommand(ServerDbContext context)
    {
        _context = context;
    }

    public void Fill(CardProfile cardProfile, Response.PreLoadCard.LoadPlayer loadPlayer)
    {
        var teamClassInformation = _context.TeamClassMatchRecordDbSet
            .First(x => x.CardProfile == cardProfile);

        var grade = Math.Clamp(teamClassInformation.Grade <= 0 ? 1 : teamClassInformation.Grade, 1, teamClassInformation.ClassId >= 4 ? 11 : 10);
        loadPlayer.ClassIdTeam = teamClassInformation.ClassId;
        loadPlayer.GradeTeam = (uint)grade;
        loadPlayer.Grade1Team = grade >= 10;
        loadPlayer.ClassChangeStatusTeam = teamClassInformation.ClassChangeStatus;
        
        loadPlayer.TopPointRankNumTeam = teamClassInformation.TopPointRankEntryCount;
        loadPlayer.RateTeam = teamClassInformation.Rate;
        
        if (teamClassInformation.ClassId < 4)
        {
            return;
        }
        
        var teamRank = _context.TeamOverRankViews
            .FirstOrDefault(rank => rank.CardId == cardProfile.Id && rank.Rank <= 1000);

        if (teamRank is not null)
        {
            loadPlayer.TopPointRankTeam = teamRank.Rank;
            _classEffectDeterminer.Determine(4, teamRank.Rank);
        }
    }
}
