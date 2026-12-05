using System.Web.UI;
using System.Web.UI.WebControls;

namespace BRIK.Common
{
    /// <summary>
    /// Renders a WebForms <see cref="Button"/> as a semantic HTML &lt;button type="submit"&gt;
    /// so child icon markup (such as Lucide icons) can be placed inside while preserving
    /// ValidationGroup, EventValidation, Enter-key submission, and data-brik-once behavior.
    /// </summary>
    [ParseChildren(false)]
    [PersistChildren(true)]
    public class SubmitButton : Button
    {
        protected override HtmlTextWriterTag TagKey
        {
            get { return HtmlTextWriterTag.Button; }
        }

        protected override void RenderContents(HtmlTextWriter writer)
        {
            if (HasControls())
            {
                RenderChildren(writer);
                return;
            }

            writer.WriteEncodedText(Text);
        }
    }
}
