using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;

namespace TaskMind.Testing;

[TestClass]
public sealed class MoneyTests
{
    [TestMethod]
    public void Of_NormalizesCurrencyAndPreservesAmount()
    {
        var money = Money.Of(1500.50m, " usd ");

        Assert.AreEqual(1500.50m, money.Amount);
        Assert.AreEqual("USD", money.Currency);
    }

    [TestMethod]
    public void Of_WithNegativeAmount_Throws()
    {
        foreach (var amount in new[] { -1m, -0.01m })
        {
            Assert.ThrowsExactly<ArgumentException>(() => Money.Of(amount));
        }
    }

    [TestMethod]
    public void Add_WithSameCurrency_ReturnsCombinedMoney()
    {
        var result = Money.Of(100, "VND").Add(Money.Of(25, "VND"));

        Assert.AreEqual(125m, result.Amount);
        Assert.AreEqual("VND", result.Currency);
    }

    [TestMethod]
    public void Add_WithDifferentCurrencies_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(
            () => Money.Of(100, "VND").Add(Money.Of(10, "USD")));
    }

    [TestMethod]
    public void Subtract_WhenResultWouldBeNegative_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(
            () => Money.Of(10).Subtract(Money.Of(11)));
    }

    [TestMethod]
    public void Percentage_OutsideRange_Throws()
    {
        foreach (var percent in new[] { -1m, 101m })
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => Money.Of(100).Percentage(percent));
        }
    }

    [TestMethod]
    public void Percentage_ReturnsRoundedMoney()
    {
        var result = Money.Of(100).Percentage(12.5m);

        Assert.AreEqual(12.50m, result.Amount);
        Assert.AreEqual("VND", result.Currency);
    }
}
