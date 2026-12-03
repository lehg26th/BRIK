using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace BRIK.Common
{
    /// <summary>
    /// Server-side presentation helpers for forms that use Validation Controls, so the error state
    /// is visible even without JavaScript (Scripts/site.js does the same on the client).
    /// </summary>
    public static class ValidationDisplay
    {
        public const string InvalidCssClass = "is-invalid";
        private const string AriaInvalid = "aria-invalid";

        /// <summary>
        /// Turns off the browser's native constraint validation (e.g. the English tooltip of type="email"),
        /// so only the Vietnamese messages of the Validation Controls are shown. Call from PreRender
        /// (in Init of a control inside the form, Page.Form is still null).
        /// </summary>
        public static void DisableNativeValidation(Page page)
        {
            if (page == null) throw new ArgumentNullException("page");
            if (page.Form != null)
            {
                page.Form.Attributes["novalidate"] = "novalidate";
            }
        }

        /// <summary>
        /// Adds <see cref="InvalidCssClass"/> and aria-invalid="true" to every input that has a failed
        /// validator, and removes them from the others (the class is kept in ViewState, so it must be
        /// cleared explicitly once the input is valid again). Call from Page_PreRender.
        /// </summary>
        public static void HighlightInvalidInputs(Page page)
        {
            if (page == null) throw new ArgumentNullException("page");

            var invalidByInput = new Dictionary<WebControl, bool>();
            foreach (BaseValidator validator in page.Validators.OfType<BaseValidator>())
            {
                WebControl input = FindInput(validator);
                if (input == null)
                {
                    continue;
                }

                bool alreadyInvalid;
                invalidByInput.TryGetValue(input, out alreadyInvalid);
                invalidByInput[input] = alreadyInvalid || !validator.IsValid;
            }

            foreach (KeyValuePair<WebControl, bool> entry in invalidByInput)
            {
                SetInvalid(entry.Key, entry.Value);
            }
        }

        private static WebControl FindInput(BaseValidator validator)
        {
            if (string.IsNullOrEmpty(validator.ControlToValidate) || validator.NamingContainer == null)
            {
                return null;
            }

            return validator.NamingContainer.FindControl(validator.ControlToValidate) as WebControl;
        }

        private static void SetInvalid(WebControl input, bool invalid)
        {
            var classes = new List<string>(
                (input.CssClass ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
            classes.RemoveAll(c => string.Equals(c, InvalidCssClass, StringComparison.Ordinal));

            if (invalid)
            {
                classes.Add(InvalidCssClass);
                input.Attributes[AriaInvalid] = "true";
            }
            else
            {
                input.Attributes.Remove(AriaInvalid);
            }

            input.CssClass = string.Join(" ", classes);
        }
    }
}
