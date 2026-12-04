using System;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace Orchard
{
    /// <summary>
    /// Rendering helpers for <see cref="TagBuilder"/> and HTML helpers.
    /// </summary>
    public static class TagBuilderExtensions
    {
        /// <summary>
        /// Renders the tag (or a part of it) to an HTML string.
        /// </summary>
        public static string ToString(this TagBuilder tagBuilder, TagRenderMode renderMode)
        {
            switch (renderMode)
            {
                case TagRenderMode.StartTag:
                    return tagBuilder.RenderStartTag().ToHtmlString();
                case TagRenderMode.EndTag:
                    return tagBuilder.RenderEndTag().ToHtmlString();
                case TagRenderMode.SelfClosing:
                    return tagBuilder.RenderSelfClosingTag().ToHtmlString();
                default:
                    var previousRenderMode = tagBuilder.TagRenderMode;
                    tagBuilder.TagRenderMode = TagRenderMode.Normal;
                    try
                    {
                        return ((IHtmlContent)tagBuilder).ToHtmlString();
                    }
                    finally
                    {
                        tagBuilder.TagRenderMode = previousRenderMode;
                    }
            }
        }

        /// <summary>
        /// Sets the HTML content of the tag and returns the tag.
        /// </summary>
        public static TagBuilder WithInnerHtml(this TagBuilder tagBuilder, string innerHtml)
        {
            tagBuilder.InnerHtml.SetHtmlContent(innerHtml);
            return tagBuilder;
        }

        /// <summary>
        /// Sets the encoded text content of the tag.
        /// </summary>
        public static void SetInnerText(this TagBuilder tagBuilder, string innerText)
        {
            tagBuilder.InnerHtml.SetContent(innerText);
        }

        /// <summary>
        /// Sets the id attribute of the tag, replacing the invalid characters with underscores.
        /// </summary>
        public static void GenerateId(this TagBuilder tagBuilder, string name)
        {
            tagBuilder.GenerateId(name, "_");
        }

        /// <summary>
        /// Returns the text of a model expression (e.g. "Model.Property" gives "Property").
        /// </summary>
        public static string GetExpressionText<TModel, TResult>(this IHtmlHelper<TModel> html, Expression<Func<TModel, TResult>> expression)
        {
            var expressionProvider = html.ViewContext.HttpContext.RequestServices.GetRequiredService<ModelExpressionProvider>();
            return expressionProvider.GetExpressionText(expression);
        }

        /// <summary>
        /// Returns the id of a field from its partial name, prefixed with the current template prefix.
        /// </summary>
        public static string GetFullHtmlFieldId(this TemplateInfo templateInfo, string partialFieldName)
        {
            return TagBuilder.CreateSanitizedId(templateInfo.GetFullHtmlFieldName(partialFieldName), "_");
        }
    }
}
