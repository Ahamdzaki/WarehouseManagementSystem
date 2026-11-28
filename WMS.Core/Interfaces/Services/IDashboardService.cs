using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardResponse> GetDashboardAsync();
}
