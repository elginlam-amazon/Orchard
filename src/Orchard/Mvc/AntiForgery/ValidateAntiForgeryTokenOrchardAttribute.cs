using System;

namespace Orchard.Mvc.AntiForgery
{
    /// <summary>
    /// Enables or disables the anti-forgery token validation of an action (see <see cref="AntiForgeryAuthorizationFilter"/>).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public class ValidateAntiForgeryTokenOrchardAttribute : Attribute
    {
        public ValidateAntiForgeryTokenOrchardAttribute() : this(true) { }

        public ValidateAntiForgeryTokenOrchardAttribute(bool enabled)
        {
            Enabled = enabled;
        }

        public bool Enabled { get; } = true;
    }
}
