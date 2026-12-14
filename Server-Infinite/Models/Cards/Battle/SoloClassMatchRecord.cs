using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ServerInfinite.Models.Cards.Battle;

[Table("exvs2ob_battle_solo_class_record")]
[Index(nameof(Id))]
[Index(nameof(CardId))]
public class SoloClassMatchRecord : BaseClassMatchRecord
{
    public SoloClassMatchRecord()
    {
        ClassId = 1;
        Grade = 1;
    }
}