using CoffeeNChill.Gateway.Clients;
using CoffeeNChill.Gateway.Mapping;
using CoffeeNChill.Gateway.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Coffee shop menu (stored in Azure Table Storage, served by the Functions app).</summary>
[Route("api/menu")]
[Tags("Menu")]
public class MenuController : ApiControllerBase
{
    private readonly IFunctionsApiClient _functions;

    public MenuController(IFunctionsApiClient functions)
    {
        _functions = functions;
    }

    /// <summary>Get the full menu.</summary>
    /// <response code="200">All menu items.</response>
    /// <response code="503">The Functions backend could not be reached.</response>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<MenuItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IEnumerable<MenuItemResponse>>> GetAll(CancellationToken ct)
    {
        var items = await _functions.GetMenuAsync(ct);
        return Ok(items.Select(i => i.ToResponse()));
    }

    /// <summary>Get the menu items in one category.</summary>
    /// <param name="category">Category name, e.g. Coffee.</param>
    /// <response code="200">Items in the category (empty list if none).</response>
    [HttpGet("category/{category}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IEnumerable<MenuItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MenuItemResponse>>> GetByCategory(string category, CancellationToken ct)
    {
        var items = await _functions.GetMenuByCategoryAsync(category, ct);
        return Ok(items.Select(i => i.ToResponse()));
    }

    /// <summary>Get a single menu item.</summary>
    /// <param name="category">Category the item belongs to.</param>
    /// <param name="id">Item id (the Id returned when it was created).</param>
    /// <response code="200">The menu item.</response>
    /// <response code="404">No such item.</response>
    [HttpGet("item/{category}/{id}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(MenuItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemResponse>> GetItem(string category, string id, CancellationToken ct)
    {
        var item = await _functions.GetMenuItemAsync(category, id, ct);
        return item is null
            ? NotFoundProblem($"Menu item {category}/{id} was not found.")
            : Ok(item.ToResponse());
    }

    /// <summary>Create a menu item.</summary>
    /// <remarks>Staff or Admin only.</remarks>
    /// <param name="request">The new menu item.</param>
    /// <response code="201">Created. The Location header points at the new item.</response>
    /// <response code="400">Validation failed.</response>
    [HttpPost]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType(typeof(MenuItemResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MenuItemResponse>> Create([FromBody] CreateMenuItemDto request, CancellationToken ct)
    {
        var created = (await _functions.CreateMenuItemAsync(request.ToFunctionsRequest(), ct)).ToResponse();
        return CreatedAtAction(nameof(GetItem), new { category = created.Category, id = created.Id }, created);
    }

    /// <summary>Update a menu item. Fields you leave out keep their current value.</summary>
    /// <remarks>Staff or Admin only.</remarks>
    /// <param name="category">Category the item belongs to.</param>
    /// <param name="id">Item id.</param>
    /// <param name="request">Fields to change.</param>
    /// <response code="200">The updated item.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="404">No such item.</response>
    [HttpPut("{category}/{id}")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType(typeof(MenuItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemResponse>> Update(
        string category, string id, [FromBody] UpdateMenuItemDto request, CancellationToken ct)
    {
        var updated = await _functions.UpdateMenuItemAsync(category, id, request.ToFunctionsRequest(), ct);
        return updated is null
            ? NotFoundProblem($"Menu item {category}/{id} was not found.")
            : Ok(updated.ToResponse());
    }

    /// <summary>Delete a menu item.</summary>
    /// <remarks>Staff or Admin only.</remarks>
    /// <param name="category">Category the item belongs to.</param>
    /// <param name="id">Item id.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="404">No such item.</response>
    [HttpDelete("{category}/{id}")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string category, string id, CancellationToken ct)
    {
        var deleted = await _functions.DeleteMenuItemAsync(category, id, ct);
        return deleted ? NoContent() : NotFoundProblem($"Menu item {category}/{id} was not found.");
    }
}
