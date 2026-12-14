using System.Linq;
using Acolyte.Assertions;
using Acolyte.Linq;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ProjectV.CommonWebApi.Models.Extensions
{
    public static class ModelStateDictionaryExtensions
    {
        public static ModelStateValidationResult ValidateModel(
            this ModelStateDictionary modelState)
        {
            modelState.ThrowIfNull(nameof(modelState));

            if (modelState.IsValid)
            {
                return new ModelStateValidationResult(IsValid: true, Error: null);
            }

            var errors = modelState.Values
                .SelectMany(x => x.Errors.Select(c => c.ErrorMessage))
                .ToReadOnlyList();

            string combinedError = $"{string.Join(",", errors)}";

            return new ModelStateValidationResult(IsValid: false, Error: combinedError);
        }
    }
}
