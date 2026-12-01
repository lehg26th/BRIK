using System;
using System.Web.UI;
using BRIK.Application.Abstractions;

namespace BRIK
{
    /// <summary>
    /// Home page. Content is static for now: there is no statistics/problem query service yet.
    /// Services arrive through the constructor (HttpRuntime.WebObjectActivator, App_Start\DependencyConfig.cs).
    /// TODO(T12/T37): also inject the problem/statistics services, load featured problems and site stats
    /// with RegisterAsyncTask and bind them (F-15).
    /// </summary>
    public partial class _Default : Page
    {
        private readonly ICurrentUser _currentUser;

        public _Default(ICurrentUser currentUser)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            _currentUser = currentUser;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            // Dark, grid-background look of the home page (landing.css is linked in HeadContent).
            Master.UseLandingLayout();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // "Create account" call-to-action only makes sense for guests.
            phCtaRegister.Visible = !_currentUser.IsAuthenticated;
        }
    }
}
