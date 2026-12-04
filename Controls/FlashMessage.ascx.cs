using System;
using System.Web.UI;
using BRIK.Common;

namespace BRIK.Controls
{
    /// <summary>
    /// Renders the pending one-time <see cref="FlashNotice"/> of Site.Master. Scripts/site.js turns the
    /// element carrying data-brik-toast into a toast (BRIK.toast); without JavaScript it stays an alert.
    /// </summary>
    /// <remarks>
    /// The notice is taken on <see cref="Page.PreRenderComplete"/>, not on PreRender: tasks registered with
    /// RegisterAsyncTask run after PreRender and before PreRenderComplete, so a notice set by an async
    /// handler that does not redirect is shown in the same response. Redirecting responses never take the
    /// notice, so it survives until the page the browser lands on.
    /// </remarks>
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

        /// <summary>Client toast type: success, info, warning or error.</summary>
        protected string ToastType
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
                        return "success";
                    case FlashType.Warning:
                        return "warning";
                    case FlashType.Error:
                        return "error";
                    default:
                        return "info";
                }
            }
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

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            Page.PreRenderComplete += Page_PreRenderComplete;
        }

        private void Page_PreRenderComplete(object sender, EventArgs e)
        {
            if (Response.IsRequestBeingRedirected)
            {
                return;
            }

            _notice = Flash.Take(Context);
        }
    }
}
