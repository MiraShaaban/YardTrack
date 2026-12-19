using YardTrack.Domain.Inspections;

namespace YardTrack.Domain.Tests.Inspections;

public class DamageCodesTests
{
    public static TheoryData<string, string> AllCodes()
    {
        var data = new TheoryData<string, string>();
        foreach (var (code, name) in DamageCodes.Areas)
        {
            data.Add("area " + code, name);
        }

        foreach (var (code, name) in DamageCodes.Types)
        {
            data.Add("type " + code, name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void EveryCode_IsTwoDigitsAndHasAName(string label, string name)
    {
        var code = label[(label.IndexOf(' ') + 1)..];

        Assert.Equal(DamageLine.CodeLength, code.Length);
        Assert.All(code, c => Assert.True(char.IsAsciiDigit(c)));
        Assert.False(string.IsNullOrWhiteSpace(name));
    }

    [Fact]
    public void Lists_AreNotEmpty()
    {
        Assert.NotEmpty(DamageCodes.Areas);
        Assert.NotEmpty(DamageCodes.Types);
    }

    [Fact]
    public void IsKnown_Null_IsFalse()
    {
        Assert.False(DamageCodes.IsKnownArea(null));
        Assert.False(DamageCodes.IsKnownType(null));
    }
}
