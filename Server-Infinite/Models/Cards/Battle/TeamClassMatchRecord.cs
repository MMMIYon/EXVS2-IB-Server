using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Cards.Battle;

[Table("exvs2ob_battle_team_class_record")]
[Index(nameof(Id))]
[Index(nameof(CardId))]
public class TeamClassMatchRecord : BaseClassMatchRecord
{
    public TeamClassMatchRecord()
    {
        // 队伍段位最低为 Class 2，内部 Grade 正序 1(GRADE 10) -> 10(GRADE 1)，初始默认 2-1（Valiant GRADE 10）
        ClassId = 2;
        Grade = 1;
    }
}