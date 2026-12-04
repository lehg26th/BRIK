using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Web.Script.Serialization;
using System.Web.UI;
using BRIK.Domain.Enums;

namespace BRIK.Controls
{
    /// <summary>
    /// CodeMirror 5 editor with a C# / Python 3 / C++ dropdown (F-14). Switching language happens on the client
    /// (Scripts/editor.js): the starter code of every language is embedded in data-templates, and the editor asks
    /// for confirmation before overwriting code the user has edited (GĐ-30). The code is posted through a
    /// HiddenField; the selected language through the dropdown.
    /// </summary>
    /// <remarks>
    /// Properties are applied at PreRenderComplete, i.e. after the page's RegisterAsyncTask work has loaded the data.
    /// Set <see cref="ReadOnly"/> + <see cref="InitialCode"/> + <see cref="DefaultLanguage"/> to show a stored
    /// submission (T28).
    /// </remarks>
    public partial class CodeEditor : UserControl
    {
        public const string DefaultMissingStarterCodeMessage = "Bài chưa có hàm mẫu.";

        private static readonly IReadOnlyDictionary<Language, string> NoStarterCodes =
            new ReadOnlyDictionary<Language, string>(new Dictionary<Language, string>());

        private IReadOnlyDictionary<Language, string> _starterCodes = NoStarterCodes;
        private string _editorCode = string.Empty;

        public CodeEditor()
        {
            DefaultLanguage = Language.CSharp;
            MissingStarterCodeMessage = DefaultMissingStarterCodeMessage;
        }

        /// <summary>Starter code per language; languages missing from the map show <see cref="MissingStarterCodeMessage"/>.</summary>
        public IReadOnlyDictionary<Language, string> StarterCodes
        {
            get { return _starterCodes; }
            set { _starterCodes = value ?? NoStarterCodes; }
        }

        /// <summary>Language selected on the first GET (C# by default).</summary>
        public Language DefaultLanguage { get; set; }

        /// <summary>Read-only view: dropdown disabled, no reset button, CodeMirror readOnly.</summary>
        public bool ReadOnly { get; set; }

        /// <summary>Explicit code to show instead of the starter code (e.g. a stored submission). Null = use starter code.</summary>
        public string InitialCode { get; set; }

        public string MissingStarterCodeMessage { get; set; }

        /// <summary>Code posted by the user (raw, not validated). The service checks emptiness and length (GĐ-29).</summary>
        public string SourceCode
        {
            get { return hfSource.Value ?? string.Empty; }
        }

        /// <summary>Language of the dropdown; values outside the enum fall back to <see cref="DefaultLanguage"/>.</summary>
        public Language SelectedLanguage
        {
            get
            {
                Language parsed;
                string raw = ddlLanguage.SelectedValue;
                int numeric;
                if (!string.IsNullOrEmpty(raw)
                    && !int.TryParse(raw, out numeric)
                    && Enum.TryParse(raw, false, out parsed)
                    && Enum.IsDefined(typeof(Language), parsed))
                {
                    return parsed;
                }

                return DefaultLanguage;
            }
        }

        protected string EditorCode
        {
            get { return _editorCode; }
        }

        protected string NoticeHiddenAttribute
        {
            get { return ShowMissingNotice ? string.Empty : "hidden"; }
        }

        /// <summary>JSON object { "CSharp": "...", "Python": "...", "Cpp": "..." }; HTML-encoded by &lt;%: %&gt; in markup.</summary>
        protected string StarterCodesJson
        {
            get
            {
                var map = new Dictionary<string, string>();
                foreach (KeyValuePair<Language, string> pair in _starterCodes)
                {
                    map[pair.Key.ToString()] = pair.Value ?? string.Empty;
                }

                return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(map);
            }
        }

        private bool ShowMissingNotice
        {
            get { return !ReadOnly && InitialCode == null && !_starterCodes.ContainsKey(SelectedLanguage); }
        }

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            Page.PreRenderComplete += Page_PreRenderComplete;
        }

        private void Page_PreRenderComplete(object sender, EventArgs e)
        {
            if (!IsPostBack || ReadOnly)
            {
                ddlLanguage.SelectedValue = DefaultLanguage.ToString();
            }

            ddlLanguage.Enabled = !ReadOnly;
            phReset.Visible = !ReadOnly;

            _editorCode = ResolveEditorCode();
            hfSource.Value = _editorCode;
        }

        private string ResolveEditorCode()
        {
            // After a postback keep what the user typed (re-encoded on output), never the starter code.
            if (IsPostBack && !ReadOnly && !string.IsNullOrEmpty(hfSource.Value))
            {
                return hfSource.Value;
            }

            if (InitialCode != null)
            {
                return InitialCode;
            }

            string starter;
            return _starterCodes.TryGetValue(SelectedLanguage, out starter) ? starter ?? string.Empty : string.Empty;
        }
    }
}
