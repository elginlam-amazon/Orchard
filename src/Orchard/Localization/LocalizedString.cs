using System;
using Microsoft.AspNetCore.Html;

namespace Orchard.Localization
{

    /// <summary>
    /// An HTML-encoded localized string
    /// </summary>
    public class LocalizedString : MarshalByRefObject, IHtmlContent
    {
        public LocalizedString(string languageNeutral)
        {
            Text = languageNeutral;
            TextHint = languageNeutral;
        }

        public LocalizedString(string localized, string scope, string textHint, object[] args)
        {
            Text = localized;
            Scope = scope;
            TextHint = textHint;
            Args = args;
        }

        public static LocalizedString TextOrDefault(string text, LocalizedString defaultValue)
        {
            if (string.IsNullOrEmpty(text))
                return defaultValue;
            return new LocalizedString(text);
        }

        public string Scope { get; }

        /// <summary>
        /// The HTML-Encoded original text
        /// </summary>
        public string TextHint { get; }

        public object[] Args { get; }

        /// <summary>
        /// The HTML-encoded localized text
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// The HTML-encoded localized text
        /// </summary>
        public override string ToString()
        {
            return Text;
        }

        /// <summary>
        /// Localized strings are written as HTML (they are not encoded), like they were with IHtmlContent.
        /// </summary>
        public void WriteTo(System.IO.TextWriter writer, System.Text.Encodings.Web.HtmlEncoder encoder)
        {
            writer.Write(Text);
        }

        public override int GetHashCode()
        {
            var hashCode = 0;
            if (Text != null)
                hashCode ^= Text.GetHashCode();
            return hashCode;
        }

        public override bool Equals(object obj)
        {
            if (obj == null || obj.GetType() != GetType())
                return false;

            var that = (LocalizedString)obj;
            return string.Equals(Text, that.Text);
        }

        public override object InitializeLifetimeService()
        {
            // never expire the cross-AppDomain lease on this object
            return null;
        }
    }
}
