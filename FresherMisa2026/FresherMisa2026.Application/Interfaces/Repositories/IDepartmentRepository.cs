using FresherMisa2026.Entities.Department;
using FresherMisa2026.Entities.Employee;
using System;
using System.Collections.Generic;
using System.Text;

namespace FresherMisa2026.Application.Interfaces.Repositories
{
    public interface IDepartmentRepository : IBaseRepository<Department>
    {
        /// <summary>
        /// Lấy phòng ban theo mã
        /// </summary>
        Task<Department> GetDepartmentByCode(string code);

        /// <summary>
        /// Lấy danh sách nhân viên theo mã phòng ban (Task 2.3)
        /// </summary>
        Task<IEnumerable<Employee>> GetEmployeesByDepartmentCode(string code);

        /// <summary>
        /// Đếm số nhân viên trong phòng ban theo mã (Task 2.3)
        /// </summary>
        Task<int> GetEmployeeCountByDepartmentCode(string code);
    }
}
