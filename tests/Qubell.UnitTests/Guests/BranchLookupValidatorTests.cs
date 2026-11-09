using Qubell.Application.ApiModels.GuestDtos;
using Qubell.Application.Validators;
using Shouldly;
using Xunit;
namespace Qubell.UnitTests.Guests;

public sealed class BranchLookupValidatorTests
{
    [Theory]
    [InlineData(" 001 ", 1)]
    [InlineData("\u0660\u0664\u0662", 42)]
    [InlineData("\u06f4\u06f2", 42)]
    [InlineData("0", null)]
    [InlineData("-1", null)]
    [InlineData("1e2", null)]
    [InlineData("2147483648", null)]
    [InlineData("", null)]
    public void Normalizes_receipt_numbers(string input, int? expected)
    {
        BranchLookupRequestValidator.Normalize(input).ShouldBe(expected);
        new BranchLookupRequestValidator().Validate(new BranchLookupRequest(Guid.NewGuid(), input)).IsValid.ShouldBe(expected.HasValue);
    }
}
