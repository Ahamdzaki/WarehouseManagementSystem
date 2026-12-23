using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;
using WMS.Core.Utilities;

namespace WMS.Infrastructure.Services
{
    public class ExchangeRateService : IExchangeRateService
    {
        private readonly IExchangeRateRepository _exchangeRateRepository;
        private readonly ICurrencyRepository _currencyRepository;

        public ExchangeRateService(
            IExchangeRateRepository exchangeRateRepository,
            ICurrencyRepository currencyRepository)
        {
            _exchangeRateRepository = exchangeRateRepository;
            _currencyRepository = currencyRepository;
        }

        public async Task<List<ExchangeRateResponse>> GetAllAsync()
        {
            var rates = await _exchangeRateRepository.GetAllAsync();
            return rates.Select(ToResponse).ToList();
        }

        public async Task<ExchangeRateResponse?> GetByIdAsync(Guid id)
        {
            var rate = await _exchangeRateRepository.GetByIdAsync(id);
            return rate == null ? null : ToResponse(rate);
        }

        public async Task<ExchangeRateResponse?> CreateAsync(CreateExchangeRateRequest request)
        {
            KabulClock.EnsureNotFuture(request.EffectiveDate, "Exchange-rate date");

            // the currency must exist and be active
            var currency = await _currencyRepository.GetByIdAsync(request.CurrencyId);

            if (currency == null || !currency.IsActive)
                return null;

            var rate = new ExchangeRate
            {
                CurrencyId = request.CurrencyId,
                Rate = request.Rate,
                EffectiveDate = request.EffectiveDate.Date,   // date only, no time
                CreatedAt = DateTime.UtcNow
            };

            await _exchangeRateRepository.AddAsync(rate);
            await _exchangeRateRepository.SaveChangesAsync();

            return ToResponse(rate);
        }

        public async Task<ExchangeRateResponse?> UpdateAsync(Guid id, UpdateExchangeRateRequest request)
        {
            var rate = await _exchangeRateRepository.GetByIdAsync(id);

            if (rate == null)
                return null;

            KabulClock.EnsureNotFuture(request.EffectiveDate, "Exchange-rate date");

            rate.Rate = request.Rate;
            rate.EffectiveDate = request.EffectiveDate.Date;

            await _exchangeRateRepository.SaveChangesAsync();

            return ToResponse(rate);
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var rate = await _exchangeRateRepository.GetByIdAsync(id);

            if (rate == null)
                return false;

            await _exchangeRateRepository.DeleteAsync(rate);
            await _exchangeRateRepository.SaveChangesAsync();

            return true;
        }

        private static ExchangeRateResponse ToResponse(ExchangeRate r) => new()
        {
            ExchangeRateId = r.ExchangeRateId,
            CurrencyId = r.CurrencyId,
            Rate = r.Rate,
            EffectiveDate = r.EffectiveDate,
            CreatedAt = r.CreatedAt
        };
    }
}