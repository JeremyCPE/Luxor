using System;
using Luxor.Services;
using Xunit;

namespace Luxor.Test;

public class GammaRampTests
{
    [Fact]
    public void No_reduction_is_the_identity_ramp()
    {
        var ramp = GammaRamp.WithBlueReduction(0);

        for (int i = 0; i < GammaRamp.Size; i++)
        {
            Assert.Equal(i * 257, ramp.Red[i]);
            Assert.Equal(i * 257, ramp.Green[i]);
            Assert.Equal(i * 257, ramp.Blue[i]);
        }
    }

    [Theory]
    [InlineData(40, 39321)]
    [InlineData(100, 0)]
    public void Only_blue_is_reduced(int percent, int expectedBlue)
    {
        var ramp = GammaRamp.WithBlueReduction(percent);

        Assert.Equal(ushort.MaxValue, ramp.Red[255]);
        Assert.Equal(ushort.MaxValue, ramp.Green[255]);
        Assert.Equal(expectedBlue, ramp.Blue[255]);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Percentage_out_of_range_is_refused(int percent)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GammaRamp.WithBlueReduction(percent));
    }
}
