using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TwoFaNET10.Features.Accounts.Commands;
using TwoFaNET10.Features.Accounts.Queries;
using TwoFaNET10.Models.Dtos;

namespace TwoFaNET10.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController(IMediator mediator) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDtoInp model)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        // 1. Convert DTO to a structural command message wrapper
        var command = new RegisterCommand(model.Email, model.Password, model.FirstName, model.LastName);

        // 2. Dispatch it onto the MediatR communication channel pipeline
        var result = await mediator.Send(command);

        if (result.Success)
            return Ok(result);

        return BadRequest(result.Errors);
    }

    [Authorize]
    [HttpGet("2fa/setup-uri")]
    public async Task<IActionResult> Get2FaUri()
    {
        // Pass the structural user principal context seamlessly down through the pipeline
        var query = new Get2FaUriQuery(User);
        var result = await mediator.Send(query);

        if (!result.IsAuthorized)
            return Unauthorized();

        return Ok(new { qrUri = result.QrUri, secret = result.Secret });
    }
}
