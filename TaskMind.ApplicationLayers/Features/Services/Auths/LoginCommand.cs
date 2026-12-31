using System;
using System.Collections.Generic;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Auths
{
    public class LoginCommand : IRequest<ServiceResult<LoginStepDto>>
    {
        public string Emaill { get; set; }
        public string Password {  get; set; }
    }
    public class LoginHandler : IRequestHandler<LoginCommand, ServiceResult<LoginStepDto?>>
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger _logger;
        public LoginHandler(IApplicationDbContext context, ILogger<LoginHandler> logger)
        {
            _context = context;
            _logger = logger;
        }
        public Task<ServiceResult<LoginStepDto?>> Handle(LoginCommand request, CancellationToken cancellationToken)
        {

            throw new NotImplementedException();
        }
    }
}
