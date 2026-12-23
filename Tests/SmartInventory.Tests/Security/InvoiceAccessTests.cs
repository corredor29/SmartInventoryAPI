using Api.Controllers;
using Api.Security;
using Application.Contracts.Services.Invoices;
using Application.DTOs.Invoices.Invoice;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace SmartInventory.Tests.Security;

public class InvoiceAccessTests
{
    private const string Number = "FAC-000001";
    private readonly InvoiceDto _invoice = new()
    {
        InvoiceNumber = Number, CustomerName = "Ana", ContactPhone = "300", ContactDocument = "123", Total = 10,
    };

    private InvoiceController Controller(string? serviceKey = TestAccess.ServiceKey)
    {
        var service = new Mock<IInvoiceService>();
        service.Setup(s => s.GetByInvoiceNumberAsync(Number)).ReturnsAsync(_invoice);
        service.Setup(s => s.GetMineAsync(7)).ReturnsAsync([_invoice]);
        service.Setup(s => s.GetMineAsync(8)).ReturnsAsync([]);
        return new InvoiceController(service.Object, new ServiceAccess(TestAccess.Config(serviceKey)));
    }

    [Fact]
    public async Task Anonymous_visitors_cannot_read_an_invoice() =>
        Assert.IsType<UnauthorizedObjectResult>(
            await Controller().As(TestAccess.Anonymous()).GetByInvoiceNumber(Number));

    [Fact]
    public async Task The_alias_route_is_closed_too() =>
        Assert.IsType<UnauthorizedObjectResult>(
            await Controller().As(TestAccess.Anonymous()).GetByInvoiceNumberAlias(Number));

    [Fact]
    public async Task A_wrong_service_key_is_rejected() =>
        Assert.IsType<UnauthorizedObjectResult>(
            await Controller().As(TestAccess.Anonymous(), "otra").GetByInvoiceNumber(Number));

    [Fact]
    public async Task Without_a_configured_key_no_service_gets_in() =>
        Assert.IsType<UnauthorizedObjectResult>(
            await Controller(serviceKey: "").As(TestAccess.Anonymous(), "").GetByInvoiceNumber(Number));

    [Fact]
    public async Task The_chatbot_gets_the_purchase_without_personal_data()
    {
        var result = await Controller().As(TestAccess.Anonymous(), TestAccess.ServiceKey).GetByInvoiceNumber(Number);
        var summary = Assert.IsType<InvoiceSummary>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(Number, summary.InvoiceNumber);
        Assert.Equal(10, summary.Total);
    }

    [Fact]
    public async Task Customers_read_only_their_own_invoices()
    {
        Assert.IsType<OkObjectResult>(await Controller().As(TestAccess.User(7, "Cliente")).GetByInvoiceNumber(Number));
        Assert.IsType<NotFoundObjectResult>(await Controller().As(TestAccess.User(8, "Cliente")).GetByInvoiceNumber(Number));
    }

    [Theory]
    [InlineData("Administrador")]
    [InlineData("Asesor")]
    public async Task Staff_read_any_invoice(string role)
    {
        var result = await Controller().As(TestAccess.User(1, role)).GetByInvoiceNumber(Number);
        Assert.Same(_invoice, Assert.IsType<OkObjectResult>(result).Value);
    }
}
