using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Users
{
    public class RegisterTrainingInstitutionCommand(FacilityRegistrationRequest request)  : IRequest<ServiceResult>
    {
        public FacilityRegistrationRequest Request { get; } = request;
    }
    public class RegisterTrainingInstitutionHandler : IRequestHandler<RegisterTrainingInstitutionCommand, ServiceResult>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ILogger _logger;
        public RegisterTrainingInstitutionHandler(IApplicationDbContext dbContext, ILogger logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public Task<ServiceResult> Handle(RegisterTrainingInstitutionCommand request, CancellationToken cancellationToken)
        {
            
            throw new NotImplementedException();
        }
    }
}
