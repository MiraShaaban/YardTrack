namespace YardTrack.Domain.Customers;

/// <summary>The consignee: who the vehicle is for. Its tariff decides the storage price.</summary>
public class Customer
{
    public Customer(string name, int freeDays, decimal dailyRate, string currency)
    {
        Name = name;
        FreeDays = freeDays;
        DailyRate = dailyRate;
        Currency = currency;
    }

    public int Id { get; private set; }

    /// <summary>Required, max 200 characters (enforced by the database for now).</summary>
    public string Name { get; private set; }

    /// <summary>Storage days not charged, counted from gate-in. 0 or more (enforced by the database).</summary>
    public int FreeDays { get; private set; }

    /// <summary>Storage price per chargeable day, in <see cref="Currency"/>. 0 or more, 2 decimals (enforced by the database).</summary>
    public decimal DailyRate { get; private set; }

    /// <summary>3 capital letters, for example "USD" (enforced by the database).</summary>
    public string Currency { get; private set; }
}
