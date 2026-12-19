namespace YardTrack.Domain.Yard;

/// <summary>One parking place in the yard, for example row "A", number 3. Row + Number is unique.</summary>
public class YardSlot
{
    public const int RowMaxLength = 5;

    // For EF Core only.
    private YardSlot()
    {
        Row = null!;
    }

    /// <summary>Row is required, max <see cref="RowMaxLength"/> characters; Number starts at 1 (enforced by the database for now).</summary>
    public YardSlot(string row, int number)
    {
        Row = row;
        Number = number;
    }

    public int Id { get; private set; }

    public string Row { get; private set; }

    public int Number { get; private set; }

    /// <summary>Row and number together, for example "A3". Not stored.</summary>
    public string Label => Row + Number;
}
