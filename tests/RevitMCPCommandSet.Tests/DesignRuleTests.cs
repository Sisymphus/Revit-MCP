using RevitMCPCommandSet.Models.Structure;
using TUnit.Core;

namespace RevitMCPCommandSet.Tests;

public class DesignRuleTests
{
    [Test]
    public async Task Accepts_LimitWithRoundingNoise_Passes()
    {
        var rule = new DesignRule { Min = 400, Max = 600 };
        await Assert.That(rule.Accepts(400 / 304.8 * 304.8 - 1e-10)).IsTrue();
        await Assert.That(rule.Accepts(399.9)).IsFalse();
        await Assert.That(rule.Accepts(600.1)).IsFalse();
    }

    [Test]
    public async Task Accepts_Text_IgnoresCaseAndSpaces()
    {
        var rule = new DesignRule { OneOf = { "fc 25", "fc 30" } };
        await Assert.That(rule.Accepts("FC 30 ")).IsTrue();
        await Assert.That(rule.Accepts("fc 20")).IsFalse();
    }
}
