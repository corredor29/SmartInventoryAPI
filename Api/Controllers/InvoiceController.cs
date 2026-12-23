using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Api.Security;
using Application.Contracts.Services.Invoices;
using Application.DTOs.Invoices.Invoice;

namespace Api.Controllers
{
    [ApiController]
    [Route("api/invoices")]
    public class InvoiceController : ControllerBase
    {
        private readonly IInvoiceService _invoiceService;

        private readonly ServiceAccess _serviceAccess;

        public InvoiceController(IInvoiceService invoiceService, ServiceAccess serviceAccess)
        {
            _invoiceService = invoiceService;
            _serviceAccess = serviceAccess;
        }

        [HttpGet]
        [Authorize(Roles = "Administrador,Asesor")]
        public async Task<IActionResult> GetAll()
        {
            var invoices = await _invoiceService.GetAllAsync();
            return Ok(invoices);
        }

        /// <summary>
        /// Facturas del usuario autenticado (solo las suyas).
        /// </summary>
        [HttpGet("mine")]
        [Authorize]
        public async Task<IActionResult> GetMine()
        {
            if (CurrentUserId() is not int userId)
                return Unauthorized(new { message = "Sesión inválida. Vuelve a iniciar sesión." });

            var invoices = await _invoiceService.GetMineAsync(userId);
            return Ok(invoices);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Administrador,Asesor")]
        public async Task<IActionResult> GetById(int id)
        {
            var invoice = await _invoiceService.GetByIdAsync(id);
            return invoice is null ? NotFound() : Ok(invoice);
        }

        [HttpGet("{id:int}/pdf")]
        [Authorize(Roles = "Administrador,Asesor")]
        public async Task<IActionResult> DownloadPdf(int id)
        {
            var pdf = await _invoiceService.GeneratePdfAsync(id);
            if (pdf is null)
                return NotFound(new { message = "No se encontro la factura." });

            return File(pdf.Value.Content, "application/pdf", pdf.Value.FileName);
        }

        /// <summary>
        /// Factura por número. El número es secuencial, así que no basta con conocerlo:
        /// el personal ve cualquiera, cada cliente las suyas y el chatbot un resumen
        /// sin datos personales.
        /// </summary>
        [HttpGet("number/{invoiceNumber}")]
        [AllowAnonymous] // El chatbot no usa JWT: el acceso se decide dentro.
        public async Task<IActionResult> GetByInvoiceNumber(string invoiceNumber)
        {
            var isChatbot = _serviceAccess.IsChatbot(Request);
            InvoiceDto? invoice;
            if (isChatbot || User.IsStaff())
                invoice = await _invoiceService.GetByInvoiceNumberAsync(invoiceNumber);
            else if (CurrentUserId() is int userId)
                invoice = (await _invoiceService.GetMineAsync(userId)).FirstOrDefault(i =>
                    string.Equals(i.InvoiceNumber, invoiceNumber, StringComparison.OrdinalIgnoreCase));
            else
                return Unauthorized(new { message = "Inicia sesión para ver tus facturas." });

            if (invoice is null)
                return NotFound(new { message = "No se encontró una factura con ese número." });

            return Ok(isChatbot
                ? new InvoiceSummary(invoice.InvoiceNumber, invoice.IssueDate, invoice.Total, invoice.Items)
                : invoice);
        }

        /// <summary>
        /// Alias para el chatbot Python: GET /api/invoices/{invoiceNumber}
        /// (ruta canónica: GET /api/invoices/number/{invoiceNumber}).
        /// </summary>
        [HttpGet("{invoiceNumber}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByInvoiceNumberAlias(string invoiceNumber)
        {
            // Evitar colisión con {id:int}: solo números de factura tipo FAC-...
            if (int.TryParse(invoiceNumber, out _))
                return NotFound();

            return await GetByInvoiceNumber(invoiceNumber);
        }

        private int? CurrentUserId()
        {
            var raw =
                User.FindFirstValue("nameid") ??
                User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                User.FindFirstValue("sub");
            return int.TryParse(raw, out var userId) && userId > 0 ? userId : null;
        }
    }

    /// <summary>Lo que el chatbot puede contar de una compra: sin nombre, dirección, teléfono ni documento.</summary>
    public sealed record InvoiceSummary(
        string InvoiceNumber, DateTime IssueDate, decimal Total, IReadOnlyList<InvoiceItemDto> Items);
}
