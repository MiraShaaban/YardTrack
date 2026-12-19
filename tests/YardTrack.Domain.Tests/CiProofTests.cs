namespace YardTrack.Domain.Tests;

public class CiProofTests
{
    [Fact]
    public void Deliberately_fails_to_prove_CI_blocks_the_merge()
    {
        Assert.Equal(1, 2);
    }
}