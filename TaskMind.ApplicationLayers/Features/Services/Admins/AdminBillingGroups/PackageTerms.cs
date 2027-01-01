using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record PackageTerms(string Name, string? Description, decimal TransactionRatePercent,
    decimal? FixedTransactionFee, decimal CooperationFee, decimal MonthlyMaintenanceFee, decimal AdvertisingFee,
    string SupportCommitment);
