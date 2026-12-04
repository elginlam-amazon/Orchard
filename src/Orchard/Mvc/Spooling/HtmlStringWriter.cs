using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;

namespace Orchard.Mvc.Spooling
{
    public class HtmlStringWriter : TextWriter, IHtmlContent
    {
        private readonly StringWriter _writer;

        public HtmlStringWriter()
        {
            _writer = new StringWriter();
        }

        public override Encoding Encoding => _writer.Encoding;

        public string ToHtmlString()
        {
            return _writer.ToString();
        }

        public override string ToString()
        {
            return _writer.ToString();
        }

        public override void Write(string value)
        {
            _writer.Write(value);
        }

        public override void Write(char value)
        {
            _writer.Write(value);
        }

        public override void Write(object value)
        {
            // HTML contents are written raw, like they were with IHtmlContent.
            if (value is IHtmlContent htmlContent)
            {
                htmlContent.WriteTo(_writer, HtmlEncoder.Default);
                return;
            }

            base.Write(value);
        }

        public void WriteTo(TextWriter writer, HtmlEncoder encoder)
        {
            writer.Write(_writer.ToString());
        }
    }
}
