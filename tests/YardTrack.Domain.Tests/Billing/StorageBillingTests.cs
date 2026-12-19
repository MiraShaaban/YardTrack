using YardTrack.Domain.Billing;

namespace YardTrack.Domain.Tests.Billing;

public class StorageBillingTests
{
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");
    private static readonly DateOnly AsOf = new(2027, 1, 10);

    private static DateTimeOffset Utc(int month, int day, int hour = 10, int minute = 0, int year = 2027) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    private static StayToBill Stay(
        int vehicleId,
        int customerId,
        DateTimeOffset gateIn,
        DateTimeOffset? gateOut = null,
        int freeDays = 5,
        decimal rate = 10.00m,
        string currency = "USD") =>
        new(vehicleId, customerId, gateIn, gateOut, freeDays, rate, currency);

    [Fact]
    public void GateInOnAsOfDateInBeirut_IsIncluded_GateInNextBeirutDay_IsExcluded()
    {
        var bill = StorageBilling.Bill(
            [
                Stay(1, 1, Utc(1, 10, 21, 30)), // 10 Jan 23:30 Beirut: included
                Stay(2, 1, Utc(1, 10, 22, 30)), // 11 Jan 00:30 Beirut: after the as-of date
            ],
            AsOf,
            Beirut);

        var line = Assert.Single(bill.Lines);
        Assert.Equal(1, line.Stay.VehicleId);
        Assert.Equal(1, line.Result.Charge!.Days);
    }

    [Fact]
    public void GatedOutVehicle_BeforeAsOf_IsStillBilled()
    {
        var bill = StorageBilling.Bill([Stay(1, 1, Utc(1, 1), gateOut: Utc(1, 7))], AsOf, Beirut);

        var charge = Assert.Single(bill.Lines).Result.Charge!;
        Assert.True(charge.IsGatedOut);
        Assert.Equal(7, charge.Days);
        Assert.Equal(20.00m, charge.Amount);
    }

    [Fact]
    public void CustomerTotal_IsSumOfRoundedVehicleAmounts()
    {
        // Each vehicle: 5 days x 0.001 = 0.005 -> 0.01. Total 0.02 (rounding the sum 0.010 would give 0.01).
        var bill = StorageBilling.Bill(
            [
                Stay(1, 1, Utc(1, 6), freeDays: 0, rate: 0.001m),
                Stay(2, 1, Utc(1, 6), freeDays: 0, rate: 0.001m),
            ],
            AsOf,
            Beirut);

        Assert.All(bill.Lines, l => Assert.Equal(0.01m, l.Result.Charge!.Amount));
        var total = Assert.Single(bill.Totals);
        Assert.Equal(0.02m, total.Amount);
        Assert.Equal(2, total.VehicleCount);
    }

    [Fact]
    public void Totals_ArePerCustomerAndCurrency()
    {
        // As of 10 Jan, gate-in 1 Jan = 10 days.
        var bill = StorageBilling.Bill(
            [
                Stay(1, 1, Utc(1, 1), freeDays: 5, rate: 10.00m, currency: "USD"), // 5 x 10.00 = 50.00
                Stay(2, 1, Utc(1, 1), freeDays: 0, rate: 1.00m, currency: "USD"),  // 10 x 1.00 = 10.00
                Stay(3, 1, Utc(1, 1), freeDays: 3, rate: 7.50m, currency: "EUR"),  // 7 x 7.50 = 52.50
                Stay(4, 2, Utc(1, 1), freeDays: 0, rate: 12.00m, currency: "USD"), // 10 x 12.00 = 120.00
            ],
            AsOf,
            Beirut);

        Assert.Equal(
            [
                new CustomerTotal(1, "EUR", 52.50m, 1),
                new CustomerTotal(1, "USD", 60.00m, 2),
                new CustomerTotal(2, "USD", 120.00m, 1),
            ],
            bill.Totals);
    }

    [Fact]
    public void LineWithError_IsShownButNotInTotals()
    {
        var bill = StorageBilling.Bill(
            [
                Stay(1, 1, Utc(1, 1), freeDays: 0, rate: 1.00m),
                Stay(2, 1, Utc(1, 1), freeDays: -1, rate: 1.00m),
            ],
            AsOf,
            Beirut);

        Assert.Equal(2, bill.Lines.Count);
        Assert.Equal(1, bill.ErrorCount);
        Assert.Equal(BillingError.NegativeFreeDays, bill.Lines.Single(l => l.Stay.VehicleId == 2).Result.Error);
        var total = Assert.Single(bill.Totals);
        Assert.Equal(10.00m, total.Amount);
        Assert.Equal(1, total.VehicleCount);
    }

    [Fact]
    public void Lines_AreOrderedByGateInThenVehicleId()
    {
        var bill = StorageBilling.Bill(
            [
                Stay(3, 1, Utc(1, 2)),
                Stay(2, 1, Utc(1, 1)),
                Stay(1, 1, Utc(1, 2)),
            ],
            AsOf,
            Beirut);

        Assert.Equal([2, 1, 3], bill.Lines.Select(l => l.Stay.VehicleId));
    }

    [Fact]
    public void NoStays_EmptyBill()
    {
        var bill = StorageBilling.Bill([], AsOf, Beirut);

        Assert.Empty(bill.Lines);
        Assert.Empty(bill.Totals);
        Assert.Equal(0, bill.ErrorCount);
        Assert.Equal(AsOf, bill.AsOfDate);
    }
}
