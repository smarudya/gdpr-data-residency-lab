namespace GdprDataResidency.Tests;

public class ResidencyPolicyTests
{
    [Theory]
    [InlineData(DataRegion.EU)]
    [InlineData(DataRegion.AU)]
    [InlineData(DataRegion.US)]
    public void Strict_mode_allows_a_write_in_the_home_region(DataRegion region)
    {
        var policy = new ResidencyPolicy(region, strict: true);

        policy.EnsureWrite(region);

        Assert.Equal(region, policy.Home);
        Assert.True(policy.Strict);
    }

    [Theory]
    [InlineData(DataRegion.EU, DataRegion.US)]
    [InlineData(DataRegion.EU, DataRegion.AU)]
    [InlineData(DataRegion.AU, DataRegion.EU)]
    [InlineData(DataRegion.AU, DataRegion.US)]
    [InlineData(DataRegion.US, DataRegion.EU)]
    [InlineData(DataRegion.US, DataRegion.AU)]
    public void Strict_mode_refuses_a_cross_region_write(DataRegion home, DataRegion target)
    {
        var policy = new ResidencyPolicy(home, strict: true);

        var ex = Assert.Throws<CrossRegionWriteException>(() => policy.EnsureWrite(target));

        Assert.Equal(home, ex.Home);
        Assert.Equal(target, ex.Target);
        Assert.Contains(home.ToString(), ex.Message);
        Assert.Contains(target.ToString(), ex.Message);
    }

    [Fact]
    public void Non_strict_mode_allows_a_cross_region_write()
    {
        var policy = new ResidencyPolicy(DataRegion.AU, strict: false);

        policy.EnsureWrite(DataRegion.EU);
        policy.EnsureWrite(DataRegion.US);

        Assert.False(policy.Strict);
    }

    [Fact]
    public void Undefined_region_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ResidencyPolicy((DataRegion)0, strict: true));

        var policy = new ResidencyPolicy(DataRegion.EU, strict: true);
        Assert.Throws<ArgumentOutOfRangeException>(() => policy.EnsureWrite((DataRegion)99));
    }
}
