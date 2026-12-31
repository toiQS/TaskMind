using Microsoft.EntityFrameworkCore.Query.Internal;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Auths
{
    public static class LoginServices
    {
        private static readonly IApplicationDbContext _context;
        private static readonly ILogger _logger;


        public static ServiceResult<LoginStepDto>
    }
}
