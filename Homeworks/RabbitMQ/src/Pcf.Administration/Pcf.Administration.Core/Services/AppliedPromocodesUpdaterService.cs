using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pcf.Administration.Core.Abstractions.Repositories;
using Pcf.Administration.Core.Domain.Administration;

namespace Pcf.Administration.Core.Services;

public class AppliedPromocodesUpdaterService(
    IRepository<Employee> repository,
    ILogger<AppliedPromocodesUpdaterService> logger
    )
{
    public async Task<bool?> Update(Guid employeeId)
    {
        try
        {
            var employee = await repository.GetByIdAsync(employeeId);
            if (employee == null)
            {
                logger.LogError("Employee not found: {id}", employeeId);
                return false;
            }
        
            employee.AppliedPromocodesCount++;
            await repository.UpdateAsync(employee);
        
            return true;
        }
        catch (Exception e)
        {
            logger.LogError("Update error: {msg}", e.Message);
            return null;
        }
    }
}