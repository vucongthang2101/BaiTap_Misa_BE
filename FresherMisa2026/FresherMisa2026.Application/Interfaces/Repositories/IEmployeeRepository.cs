using FresherMisa2026.Entities.Employee;
using System;
using System.Collections.Generic;

namespace FresherMisa2026.Application.Interfaces.Repositories
{
    public interface IEmployeeRepository : IBaseRepository<Employee>
    {
        Task<Employee> GetEmployeeByCode(string code);
        Task<IEnumerable<Employee>> GetEmployeesByDepartmentId(Guid departmentId);
        Task<IEnumerable<Employee>> GetEmployeesByPositionId(Guid positionId);

        /// <summary>
        /// Kiểm tra mã nhân viên trùng lặp
        /// </summary>
        /// <param name="code">Mã nhân viên</param>
        /// <param name="excludeId">Id loại trừ (dùng khi update)</param>
        /// <returns>true nếu đã tồn tại</returns>
        Task<bool> CheckDuplicateCode(string code, Guid? excludeId = null);

        /// <summary>
        /// Lọc nhân viên theo nhiều điều kiện + phân trang
        /// </summary>
        Task<(long Total, IEnumerable<Employee> Data)> FilterEmployeesAsync(EmployeeFilterRequest filter);
    }
}
