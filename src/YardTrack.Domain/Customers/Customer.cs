namespace YardTrack.Domain.Customers;

/// <summary>The consignee: who the vehicle is for. Later decides the storage price.</summary>
public class Customer
{
    public Customer(string name)
    {
        Name = name;
    }

    public int Id { get; private set; }

    /// <summary>Required, max 200 characters (enforced by the database for now).</summary>
    public string Name { get; private set; }
}
