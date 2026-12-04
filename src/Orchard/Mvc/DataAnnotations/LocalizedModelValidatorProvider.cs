using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Orchard.Localization;

namespace Orchard.Mvc.DataAnnotations
{
    /// <summary>
    /// Validates the data annotation attributes with Orchard's localized versions of the validation attributes,
    /// using the localizer of the current request. It runs before the default data annotations provider,
    /// which then skips the validators created here.
    /// </summary>
    public class LocalizedModelValidatorProvider : IModelValidatorProvider
    {
        private static readonly Dictionary<Type, Func<ValidationAttribute, Localizer, ValidationAttribute>> _validationAttributes;

        static LocalizedModelValidatorProvider()
        {
            _validationAttributes = new Dictionary<Type, Func<ValidationAttribute, Localizer, ValidationAttribute>> {
                { typeof(RequiredAttribute),            (attribute, t) => new LocalizedRequiredAttribute((RequiredAttribute)attribute, t)},
                { typeof(RangeAttribute),               (attribute, t) => new LocalizedRangeAttribute((RangeAttribute)attribute, t)},
                { typeof(StringLengthAttribute),        (attribute, t) => new LocalizedStringLengthAttribute((StringLengthAttribute)attribute, t)},
                { typeof(RegularExpressionAttribute),   (attribute, t) => new LocalizedRegularExpressionAttribute((RegularExpressionAttribute)attribute, t)}
            };
        }

        public void CreateValidators(ModelValidatorProviderContext context)
        {
            foreach (var validatorItem in context.Results.Where(r => r.Validator == null))
            {
                var attribute = validatorItem.ValidatorMetadata as ValidationAttribute;
                if (attribute == null)
                    continue;

                // The localizers depend on the current request (tenant and culture), so the validators are not reused.
                validatorItem.Validator = new LocalizedAttributeValidator(attribute);
                validatorItem.IsReusable = false;
            }
        }

        private class LocalizedAttributeValidator : IModelValidator
        {
            private readonly ValidationAttribute _attribute;

            public LocalizedAttributeValidator(ValidationAttribute attribute)
            {
                _attribute = attribute;
            }

            public IEnumerable<ModelValidationResult> Validate(ModelValidationContext context)
            {
                var metadata = context.ModelMetadata;
                var localizedAttribute = Localize(_attribute, context.ActionContext, metadata.ContainerType ?? metadata.ModelType);

                var memberName = metadata.Name ?? metadata.ModelType.Name;
                var validationContext = new ValidationContext(context.Container ?? context.Model ?? new object(), context.ActionContext.HttpContext.RequestServices, null)
                {
                    DisplayName = metadata.GetDisplayName(),
                    MemberName = memberName
                };

                var result = localizedAttribute.GetValidationResult(context.Model, validationContext);
                if (result != ValidationResult.Success)
                {
                    string errorMemberName = null;
                    if (result.MemberNames != null)
                    {
                        errorMemberName = result.MemberNames.FirstOrDefault();
                        if (string.Equals(errorMemberName, memberName, StringComparison.Ordinal))
                            errorMemberName = null;
                    }

                    return new[] { new ModelValidationResult(errorMemberName, result.ErrorMessage) };
                }

                return Enumerable.Empty<ModelValidationResult>();
            }

            private static ValidationAttribute Localize(ValidationAttribute attribute, ActionContext context, Type containerType)
            {
                // default translations use the attribute's scope, e.g., Orchard.Mvc.DataAnnotations.LocalizedRequiredAttribute
                var tProvider = new Lazy<Localizer>(() => LocalizationUtilities.Resolve(context, attribute.GetType().FullName));

                // substitute the attribute to its localized version if available
                Func<ValidationAttribute, Localizer, ValidationAttribute> localizedAttribute;
                if (_validationAttributes.TryGetValue(attribute.GetType(), out localizedAttribute))
                {
                    return localizedAttribute(attribute, tProvider.Value);
                }

                // try to inject the localizer if it's an unkown validation attribute
                var propertyInfo = attribute.GetType().GetProperty("T", typeof(Localizer));
                if (propertyInfo != null)
                {
                    propertyInfo.SetValue(attribute, tProvider.Value, null);
                }

                return attribute;
            }
        }
    }
}
