using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Orchard.Mvc.Html
{
    /// <summary>
    /// A form writing Orchard's anti-forgery token before the end of the form.
    /// </summary>
    public class MvcFormAntiForgeryPost : MvcForm
    {
        private readonly IHtmlHelper _htmlHelper;

        public MvcFormAntiForgeryPost(IHtmlHelper htmlHelper) : base(htmlHelper.ViewContext, HtmlEncoder.Default)
        {
            _htmlHelper = htmlHelper;
        }

        protected override void GenerateEndForm()
        {
            _htmlHelper.ViewContext.Writer.Write(_htmlHelper.AntiForgeryTokenOrchard().ToHtmlString());
            base.GenerateEndForm();
        }
    }
}
