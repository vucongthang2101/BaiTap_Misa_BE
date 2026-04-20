using FresherMisa2026.Entities.Employee;
using FresherMisa2026.Entities;
using System;
using System.Collections.Generic;

namespace FresherMisa2026.Application.Interfaces.Services
{
    public interface IEmployeeService : IBaseService<Employee>
    {
        /// <summary>
        /// Lấy nhân viên theo mã
        /// </summary>
        Task<Employee> GetEmployeeByCodeAsync(string code);

        /// <summary>
        /// Lấy danh sách nhân viên theo phòng ban
        /// </summary>
        Task<IEnumerable<Employee>> GetEmployeesByDepartmentIdAsync(Guid departmentId);

        /// <summary>
        /// Lấy danh sách nhân viên theo vị trí
        /// </summary>
        Task<IEnumerable<Employee>> GetEmployeesByPositionIdAsync(Guid positionId);

        /// <summary>
        /// Lọc nhân viên theo nhiều điều kiện + phân trang
        /// </summary>
        Task<ServiceResponse> FilterEmployeesAsync(EmployeeFilterRequest filter);
    }
}