using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Users;

public sealed record UpdateCurrentProfileCommand(string? DisplayName, string? Phone, string? Biography,
    string? Location) : IRequest<ServiceResult>;
