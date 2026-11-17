using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly ICustomerRepository _customerRepository;

        public CustomerService(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
        }

        public async Task<List<CustomerResponse>> GetAllAsync()
        {
            var customers = await _customerRepository.GetAllAsync();
            return customers.Select(ToResponse).ToList();
        }

        public async Task<CustomerResponse?> GetByIdAsync(Guid id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);
            return customer == null ? null : ToResponse(customer);
        }

        public async Task<CustomerResponse> CreateAsync(CreateCustomerRequest request)
        {
            var customer = new Customer
            {
                CustomerName = request.CustomerName.Trim(),
                Address = request.Address,
                PhoneNumber = request.PhoneNumber,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _customerRepository.AddAsync(customer);
            await _customerRepository.SaveChangesAsync();

            return ToResponse(customer);
        }

        public async Task<CustomerResponse?> UpdateAsync(Guid id, UpdateCustomerRequest request)
        {
            var customer = await _customerRepository.GetByIdAsync(id);

            if (customer == null)
                return null;

            customer.CustomerName = request.CustomerName.Trim();
            customer.Address = request.Address;
            customer.PhoneNumber = request.PhoneNumber;
            customer.UpdatedAt = DateTime.UtcNow;

            await _customerRepository.SaveChangesAsync();

            return ToResponse(customer);
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);

            if (customer == null)
                return false;

            await _customerRepository.DeleteAsync(customer);   // sets IsActive = false
            customer.UpdatedAt = DateTime.UtcNow;
            await _customerRepository.SaveChangesAsync();

            return true;
        }

        public async Task<bool> ActivateAsync(Guid id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);

            if (customer == null)
                return false;

            customer.IsActive = true;
            customer.UpdatedAt = DateTime.UtcNow;
            await _customerRepository.SaveChangesAsync();

            return true;
        }

        private static CustomerResponse ToResponse(Customer c) => new()
        {
            CustomerId = c.CustomerId,
            CustomerName = c.CustomerName,
            Address = c.Address,
            PhoneNumber = c.PhoneNumber,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        };
    }
}