using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
namespace BankSystem.Services;

public interface ICbrKeyRateProvider
{
    Task<decimal> GetCurrentKeyRatePercentAsync(CancellationToken cancellationToken = default);
}