using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Tests.Vehicles;

public class VinTests
{
    private const string ValidNaVin = "1M8GDM9AXKP042788"; // check digit X (remainder 10)

    [Fact]
    public void Create_ValidVin_CheckDigitRequired_IsValid()
    {
        var result = Vin.Create(ValidNaVin, requireCheckDigit: true);

        Assert.True(result.IsValid);
        Assert.Equal(ValidNaVin, result.Vin.Value);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Create_WrongCheckDigit_CheckDigitRequired_ReturnsCheckDigitMismatch()
    {
        var result = Vin.Create("1M8GDM9A1KP042788", requireCheckDigit: true);

        Assert.False(result.IsValid);
        Assert.Null(result.Vin);
        Assert.Equal(VinError.CheckDigitMismatch, result.Error);
    }

    [Fact]
    public void Create_WrongCheckDigit_CheckDigitNotRequired_IsValid()
    {
        var result = Vin.Create("1M8GDM9A1KP042788", requireCheckDigit: false);

        Assert.True(result.IsValid);
        Assert.Equal("1M8GDM9A1KP042788", result.Vin.Value);
    }

    [Fact]
    public void Create_AllOnes_CheckDigitRequired_IsValid()
    {
        var result = Vin.Create("11111111111111111", requireCheckDigit: true);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_NumericCheckDigit_CheckDigitRequired_IsValid()
    {
        var result = Vin.Create("1HGCM82633A004352", requireCheckDigit: true);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_16Characters_ReturnsWrongLength(bool requireCheckDigit)
    {
        var result = Vin.Create("1M8GDM9AXKP04278", requireCheckDigit);

        Assert.Equal(VinError.WrongLength, result.Error);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Create_18Characters_ReturnsWrongLength(bool requireCheckDigit)
    {
        var result = Vin.Create("1M8GDM9AXKP0427888", requireCheckDigit);

        Assert.Equal(VinError.WrongLength, result.Error);
    }

    [Fact]
    public void Create_ContainsO_ReturnsForbiddenLetter()
    {
        var result = Vin.Create("1M8GDM9AXKP04278O", requireCheckDigit: false);

        Assert.Equal(VinError.ForbiddenLetter, result.Error);
    }

    [Fact]
    public void Create_ContainsI_ReturnsForbiddenLetter()
    {
        var result = Vin.Create("1M8GDM9AXKP04278I", requireCheckDigit: false);

        Assert.Equal(VinError.ForbiddenLetter, result.Error);
    }

    [Fact]
    public void Create_ContainsQ_ReturnsForbiddenLetter()
    {
        var result = Vin.Create("1M8GDM9AXKP04278Q", requireCheckDigit: false);

        Assert.Equal(VinError.ForbiddenLetter, result.Error);
    }

    [Fact]
    public void Create_LowercaseO_ReturnsForbiddenLetter()
    {
        var result = Vin.Create("1m8gdm9axkp04278o", requireCheckDigit: false);

        Assert.Equal(VinError.ForbiddenLetter, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Create_NullEmptyOrWhitespace_ReturnsEmpty(string? input)
    {
        var result = Vin.Create(input, requireCheckDigit: false);

        Assert.False(result.IsValid);
        Assert.Equal(VinError.Empty, result.Error);
    }

    [Theory]
    [InlineData("1M8GDM9A KP042788")] // inner space
    [InlineData("1M8GDM9AXKP04278-")]
    [InlineData("1M8GDM9AXKP04278É")]
    public void Create_InvalidCharacter_ReturnsInvalidCharacter(string input)
    {
        var result = Vin.Create(input, requireCheckDigit: false);

        Assert.Equal(VinError.InvalidCharacter, result.Error);
    }

    [Fact]
    public void Create_LowercaseInput_IsValidAndStoredUppercase()
    {
        var result = Vin.Create("1m8gdm9axkp042788", requireCheckDigit: true);

        Assert.True(result.IsValid);
        Assert.Equal(ValidNaVin, result.Vin.Value);
    }

    [Fact]
    public void Create_LeadingAndTrailingSpaces_AreTrimmed()
    {
        var result = Vin.Create("  1M8GDM9AXKP042788  ", requireCheckDigit: true);

        Assert.True(result.IsValid);
        Assert.Equal(ValidNaVin, result.Vin.Value);
    }

    [Fact]
    public void Create_SameVinDifferentCase_AreEqual()
    {
        var upper = Vin.Create(ValidNaVin, requireCheckDigit: true);
        var lower = Vin.Create("1m8gdm9axkp042788", requireCheckDigit: true);

        Assert.True(upper.IsValid);
        Assert.True(lower.IsValid);
        Assert.Equal(upper.Vin, lower.Vin);
    }

    [Fact]
    public void ToString_ReturnsValue()
    {
        var result = Vin.Create(ValidNaVin, requireCheckDigit: true);

        Assert.True(result.IsValid);
        Assert.Equal(ValidNaVin, result.Vin.ToString());
    }
}
