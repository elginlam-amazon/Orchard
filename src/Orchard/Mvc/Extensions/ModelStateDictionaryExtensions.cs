using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Orchard.Localization;

namespace Orchard.Mvc.Extensions
{
    public static class ModelStateDictionaryExtensions
    {
        public static void AddModelError(this ModelStateDictionary modelStateDictionary, string key, LocalizedString errorMessage)
        {
            modelStateDictionary.AddModelError(key, errorMessage.ToString());
        }

        /// <summary>
        /// Returns <c>true</c> when neither the given key nor any of its sub-keys has a validation error
        /// (same semantics as MVC 5 <c>ModelStateDictionary.IsValidField</c>).
        /// </summary>
        public static bool IsValidField(this ModelStateDictionary modelStateDictionary, string key)
        {
            return modelStateDictionary.GetFieldValidationState(key) != ModelValidationState.Invalid;
        }
    }
}
