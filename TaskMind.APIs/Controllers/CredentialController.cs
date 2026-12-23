using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using TaskMind.ApplicationLayer.Features.Oauths;
using TaskMind.ApplicationLayer.Models.Oaths;

namespace TaskMind.APIs.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CredentialController : ControllerBase
    {
        private readonly IMediator _mediator;
        public CredentialController(IMediator mediator)
        {
            _mediator = mediator;
        }

        public async Task<ActionResult<ApiResult>> ReadCredential(List<InputCredential> credentials)
        {
            var result = await _mediator.Send(new ReadCredentialCommand(credentials));
            var response = new ApiResult(
                result.IsSuccess,
                result.Status.ToString().ToLowerInvariant(),
                result.Message);
            return response;
        }
    }
}
