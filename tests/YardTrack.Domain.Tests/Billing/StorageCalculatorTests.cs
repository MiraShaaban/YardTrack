using YardTrack.Domain.Billing;

namespace YardTrack.Domain.Tests.Billing;

public class StorageCalculatorTests
{
    private const int FiveFreeDays = 5;
    private const decimal Rate = 10.00m;

    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    /// <summary>Gated out; as-of far after, so the gate-out date is the end date.</summary>
    private static StorageCharge GatedOut(DateOnly gateIn, DateOnly gateOut, int freeDays = FiveFreeDays, decimal rate = Rate)
    {
        var result = StorageCalculator.Calculate(gateIn, gateOut, gateOut.AddDays(100), freeDays, rate);
        Assert.True(result.IsValid, $"Unexpected error {result.Error}");
        return result.Charge;
    }

    // ---------- PLAN.md table, 5 free days ----------

    [Theory]
    [InlineData(2027, 1, 1, 2027, 1, 1, 1, 0)]     // same day
    [InlineData(2027, 1, 1, 2027, 1, 5, 5, 0)]     // last free day
    [InlineData(2027, 1, 1, 2027, 1, 6, 6, 1)]     // first chargeable day
    [InlineData(2028, 2, 28, 2028, 3, 1, 3, 0)]    // leap year: 28 Feb, 29 Feb, 1 Mar
    [InlineData(2026, 12, 30, 2027, 1, 4, 6, 1)]   // year change
    public void PlanTable_DaysAndChargeableDays(int inY, int inM, int inD, int outY, int outM, int outD, int days, int chargeable)
    {
        var charge = GatedOut(D(inY, inM, inD), D(outY, outM, outD));

        Assert.Equal(days, charge.Days);
        Assert.Equal(chargeable, charge.ChargeableDays);
        Assert.Equal(chargeable * Rate, charge.Amount);
        Assert.True(charge.IsGatedOut);
    }

    [Fact]
    public void NotLeapYear_28FebTo1Mar_IsTwoDays()
    {
        Assert.Equal(2, GatedOut(D(2027, 2, 28), D(2027, 3, 1)).Days);
    }

    // ---------- Free days ----------

    [Fact]
    public void ZeroFreeDays_EveryDayIsChargeable()
    {
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 1), freeDays: 0, rate: 12.00m);

        Assert.Equal(1, charge.Days);
        Assert.Equal(1, charge.ChargeableDays);
        Assert.Equal(12.00m, charge.Amount);
    }

    [Fact]
    public void MoreFreeDaysThanDays_ChargeableIsZeroNotNegative()
    {
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 3), freeDays: 30);

        Assert.Equal(3, charge.Days);
        Assert.Equal(0, charge.ChargeableDays);
        Assert.Equal(0m, charge.Amount);
    }

    [Fact]
    public void ZeroRate_AmountIsZero()
    {
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 20), rate: 0m);

        Assert.Equal(15, charge.ChargeableDays);
        Assert.Equal(0m, charge.Amount);
    }

    [Fact]
    public void Amount_IsChargeableDaysTimesRate()
    {
        // 1 Jan to 10 Jan = 10 days, 5 chargeable x 7.50
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 10), rate: 7.50m);

        Assert.Equal(37.50m, charge.Amount);
    }

    // ---------- Rounding ----------

    [Fact]
    public void Rounding_HalfGoesAwayFromZero()
    {
        // 1 chargeable day x 7.125 = 7.125. Banker's rounding (the .NET default) would give 7.12.
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 1), freeDays: 0, rate: 7.125m);

        Assert.Equal(7.13m, charge.Amount);
    }

    [Fact]
    public void Rounding_HappensOnceOnTheAmount_NotOnTheRate()
    {
        // 3 x 0.333 = 0.999 -> 1.00. Rounding the rate first would give 3 x 0.33 = 0.99.
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 3), freeDays: 0, rate: 0.333m);

        Assert.Equal(1.00m, charge.Amount);
    }

    [Fact]
    public void Rounding_BelowHalf_GoesDown()
    {
        var charge = GatedOut(D(2027, 1, 1), D(2027, 1, 1), freeDays: 0, rate: 7.1249m);

        Assert.Equal(7.12m, charge.Amount);
    }

    // ---------- As-of date ----------

    [Fact]
    public void StillInTerminal_BilledAsOfDate()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), null, D(2027, 1, 8), FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.Equal(D(2027, 1, 8), result.Charge.EndDate);
        Assert.False(result.Charge.IsGatedOut);
        Assert.Equal(8, result.Charge.Days);
        Assert.Equal(3, result.Charge.ChargeableDays);
        Assert.Equal(30.00m, result.Charge.Amount);
    }

    [Fact]
    public void StillInTerminal_AsOfGateInDay_IsOneDay()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), null, D(2027, 1, 1), FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.Equal(1, result.Charge.Days);
    }

    [Fact]
    public void AsOfAfterGateOut_UsesGateOutDate()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), D(2027, 1, 7), D(2027, 2, 15), FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.Equal(D(2027, 1, 7), result.Charge.EndDate);
        Assert.True(result.Charge.IsGatedOut);
        Assert.Equal(7, result.Charge.Days);
        Assert.Equal(2, result.Charge.ChargeableDays);
    }

    [Fact]
    public void GateOutOnAsOfDate_CountsAsGatedOut()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), D(2027, 1, 7), D(2027, 1, 7), FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.True(result.Charge.IsGatedOut);
        Assert.Equal(D(2027, 1, 7), result.Charge.EndDate);
    }

    [Fact]
    public void GateOutAfterAsOfDate_BilledAsOfDate_StillInTerminal()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), D(2027, 1, 20), D(2027, 1, 7), FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.False(result.Charge.IsGatedOut);
        Assert.Equal(D(2027, 1, 7), result.Charge.EndDate);
        Assert.Equal(7, result.Charge.Days);
    }

    // ---------- Errors ----------

    [Fact]
    public void GateOutBeforeGateIn_IsError()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 5), D(2027, 1, 4), D(2027, 2, 1), FiveFreeDays, Rate);

        Assert.False(result.IsValid);
        Assert.Equal(BillingError.EndBeforeGateIn, result.Error);
        Assert.Null(result.Charge);
    }

    [Fact]
    public void AsOfBeforeGateIn_IsError()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 5), null, D(2027, 1, 4), FiveFreeDays, Rate);

        Assert.False(result.IsValid);
        Assert.Equal(BillingError.EndBeforeGateIn, result.Error);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void FreeDays_BelowZeroIsError_ZeroIsAllowed(int freeDays, bool valid)
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), D(2027, 1, 2), D(2027, 1, 2), freeDays, Rate);

        Assert.Equal(valid, result.IsValid);
        if (!valid)
        {
            Assert.Equal(BillingError.NegativeFreeDays, result.Error);
        }
    }

    [Theory]
    [InlineData("-0.01", false)]
    [InlineData("0", true)]
    public void DailyRate_BelowZeroIsError_ZeroIsAllowed(string rate, bool valid)
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 1), D(2027, 1, 2), D(2027, 1, 2), FiveFreeDays, decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(valid, result.IsValid);
        if (!valid)
        {
            Assert.Equal(BillingError.NegativeDailyRate, result.Error);
        }
    }

    [Fact]
    public void SeveralErrors_FirstInEnumOrderIsReported()
    {
        var result = StorageCalculator.Calculate(D(2027, 1, 5), D(2027, 1, 1), D(2027, 1, 5), -1, -1m);

        Assert.Equal(BillingError.NegativeFreeDays, result.Error);
    }

    // ---------- Instants -> Beirut dates ----------

    [Fact]
    public void GateOutAt2330Utc_Winter_IsCountedOnTheNextBeirutDate()
    {
        // Gate-in 1 Jan 10:00 UTC (12:00 Beirut). Gate-out 5 Jan 23:30 UTC = 6 Jan 01:30 Beirut (UTC+2).
        // By UTC date it would be 5 days, 0 chargeable; by Beirut date it is 6 days, 1 chargeable.
        var gateIn = new DateTimeOffset(2027, 1, 1, 10, 0, 0, TimeSpan.Zero);
        var gateOut = new DateTimeOffset(2027, 1, 5, 23, 30, 0, TimeSpan.Zero);

        var result = StorageCalculator.Calculate(gateIn, gateOut, D(2027, 2, 1), Beirut, FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.Equal(D(2027, 1, 6), result.Charge.EndDate);
        Assert.Equal(6, result.Charge.Days);
        Assert.Equal(1, result.Charge.ChargeableDays);
        Assert.Equal(10.00m, result.Charge.Amount);
    }

    [Fact]
    public void GateOutAt2330Utc_Summer_IsCountedOnTheNextBeirutDate()
    {
        // Summer time, UTC+3. Gate-out 5 Jul 23:30 UTC = 6 Jul 02:30 Beirut.
        var gateIn = new DateTimeOffset(2027, 7, 1, 10, 0, 0, TimeSpan.Zero);
        var gateOut = new DateTimeOffset(2027, 7, 5, 23, 30, 0, TimeSpan.Zero);

        var result = StorageCalculator.Calculate(gateIn, gateOut, D(2027, 8, 1), Beirut, FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.Equal(D(2027, 7, 6), result.Charge.EndDate);
        Assert.Equal(6, result.Charge.Days);
        Assert.Equal(1, result.Charge.ChargeableDays);
    }

    [Fact]
    public void GateInLateUtc_IsCountedOnTheNextBeirutDate()
    {
        // Gate-in 31 Dec 22:30 UTC = 1 Jan 00:30 Beirut, so day 1 is 1 Jan.
        var gateIn = new DateTimeOffset(2026, 12, 31, 22, 30, 0, TimeSpan.Zero);

        var result = StorageCalculator.Calculate(gateIn, null, D(2027, 1, 1), Beirut, FiveFreeDays, Rate);

        Assert.True(result.IsValid);
        Assert.Equal(D(2027, 1, 1), result.Charge.GateInDate);
        Assert.Equal(1, result.Charge.Days);
    }

    [Fact]
    public void GateOutBeforeGateIn_Instants_IsError()
    {
        var gateIn = new DateTimeOffset(2027, 1, 5, 10, 0, 0, TimeSpan.Zero);
        var gateOut = new DateTimeOffset(2027, 1, 3, 10, 0, 0, TimeSpan.Zero);

        var result = StorageCalculator.Calculate(gateIn, gateOut, D(2027, 2, 1), Beirut, FiveFreeDays, Rate);

        Assert.Equal(BillingError.EndBeforeGateIn, result.Error);
    }
}
