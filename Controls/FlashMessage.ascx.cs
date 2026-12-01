using System;
using System.Web.UI;
using BRIK.Common;

namespace BRIK.Controls
{
    public partial class FlashMessage : UserControl
    {
        private FlashNotice _notice;

        protected bool HasNotice
        {
            get { return _notice != null; }
        }

        protected string NoticeText
        {
            get { return _notice != null ? _notice.Message : string.Empty; }
        }

        protected string AlertCssClass
        {
            get
            {
                if (_notice == null)
                {
                    return string.Empty;
                }

                switch (_notice.Type)
                {
                    case FlashType.Success:
                        return "brik-flash--success alert-success";
                    case FlashType.Warning:
                        return "brik-flash--warning alert-warning";
                    case FlashType.Error:
                        return "brik-flash--error alert-danger";
                    default:
                        return "brik-flash--info alert-info";
                }
            }
        }

        protected string AriaRole
        {
            get
            {
                if (_notice != null && (_notice.Type == FlashType.Error || _notice.Type == FlashType.Warning))
                {
                    return "alert";
                }

                return "status";
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            _notice = Flash.Take(Context);
        }
    }
}
