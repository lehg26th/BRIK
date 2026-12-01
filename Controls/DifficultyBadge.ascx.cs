using System.Web.UI;
using BRIK.Domain.Enums;

namespace BRIK.Controls
{
    public partial class DifficultyBadge : UserControl
    {
        public Difficulty Difficulty { get; set; } = Difficulty.Easy;

        protected string CssModifier
        {
            get
            {
                switch (Difficulty)
                {
                    case Difficulty.Medium:
                        return "brik-badge--medium";
                    case Difficulty.Hard:
                        return "brik-badge--hard";
                    default:
                        return "brik-badge--easy";
                }
            }
        }

        protected string LabelText
        {
            get
            {
                switch (Difficulty)
                {
                    case Difficulty.Medium:
                        return "Medium";
                    case Difficulty.Hard:
                        return "Hard";
                    default:
                        return "Easy";
                }
            }
        }
    }
}
