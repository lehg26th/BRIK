using System.Web.UI;
using BRIK.Domain.Enums;

namespace BRIK.Controls
{
    public partial class VerdictBadge : UserControl
    {
        public Verdict? Verdict { get; set; }
        public bool IsPending { get; set; }

        protected string CssModifier
        {
            get { return Describe()[0]; }
        }

        protected string LabelText
        {
            get { return Describe()[1]; }
        }

        private string[] Describe()
        {
            if (IsPending || !Verdict.HasValue)
            {
                return new[] { "brik-badge--pending", "Pending" };
            }

            switch (Verdict.Value)
            {
                case Domain.Enums.Verdict.Accepted:
                    return new[] { "brik-badge--ac", "Accepted" };
                case Domain.Enums.Verdict.WrongAnswer:
                    return new[] { "brik-badge--wa", "Wrong Answer" };
                case Domain.Enums.Verdict.TimeLimitExceeded:
                    return new[] { "brik-badge--tle", "Time Limit Exceeded" };
                case Domain.Enums.Verdict.MemoryLimitExceeded:
                    return new[] { "brik-badge--mle", "Memory Limit Exceeded" };
                case Domain.Enums.Verdict.RuntimeError:
                    return new[] { "brik-badge--re", "Runtime Error" };
                case Domain.Enums.Verdict.CompilationError:
                    return new[] { "brik-badge--ce", "Compilation Error" };
                default:
                    return new[] { "brik-badge--ie", "Internal Error" };
            }
        }
    }
}
