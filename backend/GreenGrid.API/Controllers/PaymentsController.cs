using System.Text;
using GreenGrid.API.Extensions;
using GreenGrid.Application.DTOs;
using GreenGrid.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenGrid.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PaymentDto>>> GetPayments(CancellationToken cancellationToken)
    {
        var items = await _paymentService.GetPaymentsAsync(User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(items);
    }

    [HttpPost("process")]
    [Authorize(Policy = "CustomerOnly")]
    public async Task<ActionResult<PaymentDto>> ProcessPayment([FromBody] InitiatePaymentDto dto, CancellationToken cancellationToken)
    {
        var payment = await _paymentService.ProcessPaymentAsync(User.GetUserId(), dto, cancellationToken);
        return Ok(payment);
    }

    [HttpGet("{id:int}/receipt")]
    public async Task<ActionResult<PaymentReceiptDto>> GetReceipt(int id, CancellationToken cancellationToken)
    {
        var receipt = await _paymentService.GetReceiptAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        return Ok(receipt);
    }

    [HttpGet("{id:int}/receipt/download")]
    public async Task<IActionResult> DownloadReceipt(int id, CancellationToken cancellationToken)
    {
        var receipt = await _paymentService.GetReceiptAsync(id, User.GetUserId(), User.GetRole(), cancellationToken);
        var html = $$"""
            <!DOCTYPE html>
            <html>
            <head><meta charset="utf-8"><title>Receipt {{receipt.ReceiptNumber}}</title>
            <style>body{font-family:Segoe UI,sans-serif;max-width:640px;margin:40px auto;padding:24px;border:1px solid #d1e7dd;border-radius:12px}h1{color:#14532d}table{width:100%;border-collapse:collapse;margin-top:16px}td{padding:8px 4px;border-bottom:1px solid #eee}.total{font-weight:700;color:#14532d;font-size:1.1em}</style>
            </head>
            <body>
            <h1>GreenGrid Solar — Official Payment Receipt</h1>
            <p><strong>Receipt Number:</strong> {{receipt.ReceiptNumber}}</p>
            <p><strong>Payment Reference:</strong> {{receipt.PaymentReference}}</p>
            <p><strong>Transaction ID:</strong> {{receipt.GatewayTransactionId}}</p>
            <p><strong>Customer:</strong> {{receipt.CustomerName}} ({{receipt.CustomerEmail}})</p>
            <p><strong>Site:</strong> {{receipt.Location}} ({{receipt.CapacityKw}} kW)</p>
            <table>
            <tr><td>Application / Quote</td><td>{{receipt.ApplicationNumber}} / {{receipt.QuoteNumber}}</td></tr>
            <tr><td>Gross Installation Total</td><td>{{receipt.Currency}} {{receipt.GrossTotal:N2}}</td></tr>
            <tr><td>Government Subsidy</td><td>-{{receipt.Currency}} {{receipt.GovernmentSubsidyAmount:N2}}</td></tr>
            <tr><td>GreenGrid Green Rebate</td><td>-{{receipt.Currency}} {{receipt.GreenRebateAmount:N2}}</td></tr>
            <tr class="total"><td>Total Paid ({{receipt.PaymentMethod}})</td><td>{{receipt.Currency}} {{receipt.PaidAmount:N2}}</td></tr>
            <tr><td>Paid At (UTC)</td><td>{{receipt.PaidAtUtc:yyyy-MM-dd HH:mm:ss}}</td></tr>
            </table>
            </body>
            </html>
            """;

        return File(Encoding.UTF8.GetBytes(html), "text/html", $"GreenGrid-Receipt-{receipt.ReceiptNumber}.html");
    }
}
