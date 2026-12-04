using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TechXpress.Data.Entities;
using TechXpress.Services.Implementations;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;
using TechXpress.Tests.Helpers;

namespace TechXpress.Tests.Unit;

// Stripe is replaced by a mock (TC-29). Order 1 is two laptops at 1,000 = 2,000 = 200,000 cents.
public class PaymentServiceTests
{
    private const string UserId = "user-1";

    private readonly UowMocks _m = new();
    private readonly Mock<IStripeGateway> _stripe = new();
    private readonly StripeSettings _settings = new() { Currency = "usd" };
    private readonly List<Payment> _addedPayments = new();

    public PaymentServiceTests()
    {
        _m.Payments.Setup(p => p.AddAsync(It.IsAny<Payment>()))
            .Callback<Payment>(p => _addedPayments.Add(p))
            .Returns(Task.CompletedTask);
    }

    private PaymentService CreateService() =>
        new(_m.Uow.Object, _stripe.Object, _settings, NullLogger<PaymentService>.Instance);

    private Order GivenOrder(
        string status = OrderStatus.Pending, string userId = UserId,
        decimal price = 1000m, int quantity = 2, decimal? total = null)
    {
        var product = TestData.NewProduct(id: 1, name: "Laptop", price: price);
        var order = TestData.NewOrder(product, quantity, status, userId, total);
        _m.Orders.Setup(o => o.GetWithDetailsAsync(order.Id)).ReturnsAsync(order);
        return order;
    }

    private void GivenSession(StripeSessionInfo? session) =>
        _stripe.Setup(s => s.GetSessionAsync("cs_1")).ReturnsAsync(session);

    private static StripeSessionInfo Session(
        string paymentStatus = "paid", long amount = 200000, string orderRef = "1",
        string currency = "usd", string? paymentIntent = "pi_123") =>
        new("cs_1", null, paymentStatus, amount, currency, paymentIntent, orderRef);

    // ---------- ConfirmPaymentAsync ----------

    // TC-24, TC-29
    [Fact]
    public async Task Confirm_PaidSession_MarksOrderPaidAndSavesOnePayment()
    {
        var order = GivenOrder();
        GivenSession(Session());

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(OrderStatus.Paid, order.Status);

        var payment = Assert.Single(_addedPayments);
        Assert.Equal(1, payment.OrderId);
        Assert.Equal("pi_123", payment.StripePaymentIntentId);
        Assert.Equal(2000m, payment.Amount);
        Assert.Equal(PaymentStatuses.Succeeded, payment.PaymentStatus);

        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Once);
    }

    // TC-29
    [Theory]
    [InlineData("unpaid")]
    [InlineData("no_payment_required_but_not_paid")]
    public async Task Confirm_SessionThatIsNotPaid_FailsAndSavesNothing(string paymentStatus)
    {
        var order = GivenOrder();
        GivenSession(Session(paymentStatus: paymentStatus));

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Empty(_addedPayments);
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    // TC-29
    [Fact]
    public async Task Confirm_WhenStripeThrows_FailsAndSavesNothing()
    {
        var order = GivenOrder();
        _stripe.Setup(s => s.GetSessionAsync("cs_1"))
            .ThrowsAsync(new PaymentGatewayException("Stripe is down"));

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Empty(_addedPayments);
    }

    [Fact]
    public async Task Confirm_SessionBelongingToAnotherOrder_Fails()
    {
        var order = GivenOrder();
        GivenSession(Session(orderRef: "99"));

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Empty(_addedPayments);
    }

    // TC-27
    [Fact]
    public async Task Confirm_PaidAmountDifferentFromOrderTotal_Fails()
    {
        var order = GivenOrder();
        GivenSession(Session(amount: 100));   // customer paid 1.00 instead of 2,000.00

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Empty(_addedPayments);
    }

    [Fact]
    public async Task Confirm_PaidInAnotherCurrency_Fails()
    {
        var order = GivenOrder();
        GivenSession(Session(currency: "eur"));

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    // TC-28
    [Fact]
    public async Task Confirm_OrderAlreadyPaid_SucceedsWithoutAskingStripeOrSavingAgain()
    {
        GivenOrder(status: OrderStatus.Paid);

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.True(result.Succeeded);
        Assert.Empty(_addedPayments);
        _stripe.Verify(s => s.GetSessionAsync(It.IsAny<string>()), Times.Never);
        _m.Uow.Verify(u => u.SaveChangesAsync(), Times.Never);
    }

    // TC-28
    [Fact]
    public async Task Confirm_PaymentAlreadyRecorded_DoesNotAddASecondPayment()
    {
        var order = GivenOrder();
        GivenSession(Session());
        _m.Payments.Setup(p => p.GetByStripeIdAsync("pi_123"))
            .ReturnsAsync(new Payment { Id = 7, OrderId = 1, StripePaymentIntentId = "pi_123" });

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.True(result.Succeeded);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Empty(_addedPayments);
    }

    [Fact]
    public async Task Confirm_OrderOfAnotherUser_FailsAsNotFound()
    {
        GivenOrder(userId: "someone-else");

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Equal("Order not found.", result.Error);
        _stripe.Verify(s => s.GetSessionAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Confirm_CancelledOrder_Fails()
    {
        GivenOrder(status: OrderStatus.Cancelled);
        GivenSession(Session());

        var result = await CreateService().ConfirmPaymentAsync(1, UserId, "cs_1");

        Assert.False(result.Succeeded);
        Assert.Empty(_addedPayments);
    }

    // ---------- CreatePaymentAsync ----------

    // TC-27
    [Fact]
    public async Task Create_WithoutDiscount_SendsOneLinePerProductAndTheAmountsAddUpToTheOrderTotal()
    {
        GivenOrder();   // 2 x 1,000
        CheckoutSessionRequest? sent = null;
        _stripe.Setup(s => s.CreateCheckoutSessionAsync(It.IsAny<CheckoutSessionRequest>()))
            .Callback<CheckoutSessionRequest>(r => sent = r)
            .ReturnsAsync(new StripeSessionInfo("cs_1", "https://stripe.test/pay", null, null, null, null, null));

        var result = await CreateService().CreatePaymentAsync(1, UserId, "https://x/ok", "https://x/cancel");

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal("https://stripe.test/pay", result.Value);
        Assert.NotNull(sent);

        var line = Assert.Single(sent!.Lines);
        Assert.Equal("Laptop", line.Name);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(200000, sent.Lines.Sum(l => l.UnitAmountMinor * l.Quantity));
        Assert.Equal("usd", sent.Currency);
        Assert.Equal(1, sent.OrderId);
    }

    // TC-27
    [Fact]
    public async Task Create_WithDiscount_SendsASingleLineWithTheFinalTotal()
    {
        // Items cost 100,000 but the order total is 90,000 after the discount.
        GivenOrder(price: 100000m, quantity: 1, total: 90000m);
        CheckoutSessionRequest? sent = null;
        _stripe.Setup(s => s.CreateCheckoutSessionAsync(It.IsAny<CheckoutSessionRequest>()))
            .Callback<CheckoutSessionRequest>(r => sent = r)
            .ReturnsAsync(new StripeSessionInfo("cs_1", "https://stripe.test/pay", null, null, null, null, null));

        var result = await CreateService().CreatePaymentAsync(1, UserId, "https://x/ok", "https://x/cancel");

        Assert.True(result.Succeeded, result.Error);
        var line = Assert.Single(sent!.Lines);
        Assert.Equal(9000000, line.UnitAmountMinor);
        Assert.Equal(1, line.Quantity);
    }

    [Theory]
    [InlineData(OrderStatus.Paid)]
    [InlineData(OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped)]
    public async Task Create_OrderThatIsNotPending_FailsWithoutCallingStripe(string status)
    {
        GivenOrder(status: status);

        var result = await CreateService().CreatePaymentAsync(1, UserId, "https://x/ok", "https://x/cancel");

        Assert.False(result.Succeeded);
        _stripe.Verify(s => s.CreateCheckoutSessionAsync(It.IsAny<CheckoutSessionRequest>()), Times.Never);
    }

    [Fact]
    public async Task Create_WhenStripeThrows_ReturnsAFriendlyError()
    {
        GivenOrder();
        _stripe.Setup(s => s.CreateCheckoutSessionAsync(It.IsAny<CheckoutSessionRequest>()))
            .ThrowsAsync(new PaymentGatewayException("Invalid API key"));

        var result = await CreateService().CreatePaymentAsync(1, UserId, "https://x/ok", "https://x/cancel");

        Assert.False(result.Succeeded);
        Assert.DoesNotContain("API key", result.Error);   // internal details are not shown to the customer
    }

    [Fact]
    public async Task Create_OrderOfAnotherUser_FailsAsNotFound()
    {
        GivenOrder(userId: "someone-else");

        var result = await CreateService().CreatePaymentAsync(1, UserId, "https://x/ok", "https://x/cancel");

        Assert.False(result.Succeeded);
        Assert.Equal("Order not found.", result.Error);
    }
}
