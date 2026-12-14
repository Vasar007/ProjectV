using System;
using System.Collections.Generic;
using AwesomeAssertions;
using AwesomeAssertions.Execution;
using ProjectV.CommonWebApi.Models.Extensions;
using Xunit;
using ModelStateDictionary = Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary;

namespace ProjectV.CommunicationWebService.Tests.Models
{
    [Trait("Category", "Unit")]
    public sealed class ModelStateDictionaryExtensionsTests
    {
        public ModelStateDictionaryExtensionsTests()
        {
        }

        #region ValidateModel Tests

        [Fact]
        public void ValidateModel_ShouldThrowArgumentNullException_ForEachRequiredArgument()
        {
            // Arrange.
            var actions = new List<Action>
            {
                () => ModelStateDictionaryExtensions.ValidateModel(modelState: null!),
            };

            // Act & Assert.
            foreach (var act in actions)
            {
                act.Should().ThrowExactly<ArgumentNullException>().WithParameterName("modelState");
            }
        }

        [Fact]
        public void ValidateModel_NoErrors_ReturnsSuccessWithoutAMessage()
        {
            // Arrange.
            var modelState = new ModelStateDictionary();

            // Act.
            var result = modelState.ValidateModel();

            // Assert.
            using var scope = new AssertionScope();
            result.IsValid.Should().BeTrue();
            result.Error.Should().BeNull();
        }

        [Fact]
        public void ValidateModel_MultipleErrors_ReturnsBothMessages()
        {
            // Arrange.
            const string fieldName = "name";
            const string firstError = "Too short";
            const string secondError = "Invalid character";
            var modelState = new ModelStateDictionary();
            modelState.AddModelError(fieldName, firstError);
            modelState.AddModelError(fieldName, secondError);

            // Act.
            var result = modelState.ValidateModel();

            // Assert.
            using var scope = new AssertionScope();
            result.IsValid.Should().BeFalse();
            result.Error.Should().Be($"{firstError},{secondError}");
        }

        #endregion
    }
}
