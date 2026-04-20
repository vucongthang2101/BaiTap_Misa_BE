using FresherMisa2026.Application.Interfaces;
using FresherMisa2026.Application.Interfaces.Repositories;
using FresherMisa2026.Application.Interfaces.Services;
using FresherMisa2026.Entities;
using FresherMisa2026.Entities.Employee;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace FresherMisa2026.Application.Services
{
    public class EmployeeService : BaseService<Employee>, IEmployeeService
    {
        private readonly IEmployeeRepository _employeeRepository;

        public EmployeeService(
            IBaseRepository<Employee> baseRepository,
            IEmployeeRepository employeeRepository
            ) : base(baseRepository)
        {
            _employeeRepository = employeeRepository;
        }

        public async Task<Employee> GetEmployeeByCodeAsync(string code)
        {
            var employee = await _employeeRepository.GetEmployeeByCode(code);
            if (employee == null)
                throw new Exception("Employee not found");

            return employee;
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByDepartmentIdAsync(Guid departmentId)
        {
            return await _employeeRepository.GetEmployeesByDepartmentId(departmentId);
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByPositionIdAsync(Guid positionId)
        {
            return await _employeeRepository.GetEmployeesByPositionId(positionId);
        }

        /// <summary>
        /// Lọc nhân viên theo điều kiện + phân trang (Task 2.2 + Task 3.3)
        /// </summary>
        public async Task<ServiceResponse> FilterEmployeesAsync(EmployeeFilterRequest filter)
        {
            if (filter.PageIndex < 1) filter.PageIndex = 1;
            if (filter.PageSize < 1) filter.PageSize = 10;
            if (filter.PageSize > 100) filter.PageSize = 100;

            var (total, data) = await _employeeRepository.FilterEmployeesAsync(filter);

            var response = new PagingResponse<Employee>
            {
                Total = total,
                PageSize = filter.PageSize,
                PageIndex = filter.PageIndex,
                Data = data.ToList()
            };

            return CreateSuccessResponse(response);
        }

        #region Validation

        // Task 2.1: Validation
        protected override List<ValidationError> ValidateCustom(Employee employee)
        {
            var errors = new List<ValidationError>();

            // Check độ dài mã
            if (!string.IsNullOrEmpty(employee.EmployeeCode) && employee.EmployeeCode.Length > 20)
            {
                errors.Add(new ValidationError("EmployeeCode", "Mã nhân viên không được vượt quá 20 ký tự"));
            }

            // Check email
            if (!string.IsNullOrEmpty(employee.Email))
            {
                var emailRegex = new Regex(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$");
                if (!emailRegex.IsMatch(employee.Email))
                {
                    errors.Add(new ValidationError("Email", "Email không đúng định dạng"));
                }
            }

            // Check sđt
            if (!string.IsNullOrEmpty(employee.PhoneNumber))
            {
                var phoneRegex = new Regex(@"^(\+84|84|0)(3|5|7|8|9)[0-9]{8}$");
                if (!phoneRegex.IsMatch(employee.PhoneNumber.Replace(" ", "").Replace("-", "")))
                {
                    errors.Add(new ValidationError("PhoneNumber", "Số điện thoại không đúng định dạng"));
                }
            }

            // Check ngày sinh
            if (employee.DateOfBirth.HasValue && employee.DateOfBirth.Value >= DateTime.Now)
            {
                errors.Add(new ValidationError("DateOfBirth", "Ngày sinh phải nhỏ hơn ngày hiện tại"));
            }

            return errors;
        }

        // Task 2.1: Check trùng mã nhân viên (async vì cần query DB)
        protected override async Task<List<ValidationError>> ValidateBusinessRulesAsync(Employee employee)
        {
            var errors = new List<ValidationError>();

            if (!string.IsNullOrEmpty(employee.EmployeeCode))
            {
                // Nếu update thì loại trừ chính nó
                Guid? excludeId = employee.State == ModelSate.Update ? employee.EmployeeID : null;
                
                bool isDuplicate = await _employeeRepository.CheckDuplicateCode(employee.EmployeeCode, excludeId);
                if (isDuplicate)
                {
                    errors.Add(new ValidationError("EmployeeCode", "Mã nhân viên đã tồn tại"));
                }
            }

            return errors;
        }

        #endregion
    }
}