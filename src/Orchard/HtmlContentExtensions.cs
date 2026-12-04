using System.IO;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace Orchard
{
    public static class HtmlContentExtensions
    {
        /// <summary>
        /// Renders an HTML content to its HTML string representation.
        /// </summary>
        public static string ToHtmlString(this IHtmlContent content)
        {
            if (content == null)
                return null;

            if (content is HtmlString htmlString)
                return htmlString.Value;

            using (var writer = new StringWriter())
            {
                content.WriteTo(writer, HtmlEncoder.Default);
                return writer.ToString();
            }
        }

        /// <summary>
        /// Returns true if the content is null or renders as an empty string.
        /// </summary>
        public static bool IsNullOrEmpty(this IHtmlContent content)
        {
            return content == null || string.IsNullOrEmpty(content.ToHtmlString());
        }
    }
}
