using FluentAssertions;
using Pentice.Backend.Infrastructure;

namespace Pentice.Backend.Tests.Unit;

public class CodeGeneratorTests
{
    [Fact]
    public void Generate_ShouldReturnFiveAlphanumericChars()
    {
        var gen = new AlphanumericCodeGenerator();
        var code = gen.Generate();

        code.Should().HaveLength(5);
        code.Should().MatchRegex("^[a-z0-9]{5}$");
    }

    [Fact]
    public void Generate_ShouldProduceDifferentCodes()
    {
        var gen = new AlphanumericCodeGenerator();
        var codes = Enumerable.Range(0, 1000).Select(_ => gen.Generate()).ToHashSet();
        codes.Count.Should().BeGreaterThan(950); // practically no collisions in 1000
    }
}