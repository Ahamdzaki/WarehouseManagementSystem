using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services
{
    public interface IExchangeRateService
    {
        Task<List<ExchangeRateResponse>> GetAllAsync();
        Task<ExchangeRateResponse?> GetByIdAsync(Guid id);

        // returns null when the currency does not exist or is inactive
        Task<ExchangeRateResponse?> CreateAsync(CreateExchangeRateRequest request);

        Task<ExchangeRateResponse?> UpdateAsync(Guid id, UpdateExchangeRateRequest request);
        Task<bool> DeleteAsync(Guid id);
    }
}