using CoffeeNChill.Gateway.Clients;
using CoffeeNChill.Gateway.Mapping;
using CoffeeNChill.Gateway.Models;
using CoffeeNChill.Gateway.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Customer orders (Azure Queue for intake, Azure Table Storage for status).</summary>
[Route("api/orders")]
[Tags("Orders")]
public class OrdersController : ApiControllerBase
{
    private readonly IFunctionsApiClient _functions;
    private readonly IOrderStatusService _orderStatus;

    public OrdersController(IFunctionsApiClient functions, IOrderStatusService orderStatus)
    {
        _functions = functions;
        _orderStatus = orderStatus;
    }

    /// <summary>Place an order on the processing queue.</summary>
    /// <remarks>
    /// Open to everyone (no token). The order is accepted immediately and processed in the background:
    /// Received, then Preparing, then Ready, then Collected. If orderId is left out one is generated.
    /// </remarks>
    /// <param name="request">The order.</param>
    /// <response code="202">Accepted onto the queue.</response>
    /// <response code="400">Validation failed.</response>
    [HttpPost("queue")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(QueueOrderResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<QueueOrderResponse>> Queue([FromBody] QueueOrderDto request, CancellationToken ct)
    {
        var orderId = string.IsNullOrWhiteSpace(request.OrderId)
            ? $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
            : request.OrderId.Trim();

        var result = await _functions.QueueOrderAsync(request.ToFunctionsRequest(orderId), ct);
        return Accepted(result.ToResponse());
    }

    /// <summary>Change the status of an order.</summary>
    /// <remarks>Staff or Admin only. Valid statuses: Received, Preparing, Ready, Collected.</remarks>
    /// <param name="request">The order id and its new status.</param>
    /// <response code="200">Status updated.</response>
    /// <response code="400">Unknown status or missing fields.</response>
    /// <response code="404">No order with that id (it may not have been processed off the queue yet).</response>
    [HttpPut("status")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType(typeof(OrderStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderStatusResponse>> UpdateStatus([FromBody] UpdateOrderStatusDto request, CancellationToken ct)
    {
        if (!OrderStatuses.TryNormalize(request.Status, out var status))
        {
            ModelState.AddModelError(nameof(request.Status),
                $"Status must be one of: {string.Join(", ", OrderStatuses.All)}.");
            return ValidationProblem(ModelState);
        }

        var result = await _orderStatus.UpdateStatusAsync(request.OrderId.Trim(), status, ct);
        return result is null
            ? NotFoundProblem($"Order '{request.OrderId}' was not found.")
            : Ok(result);
    }
}
