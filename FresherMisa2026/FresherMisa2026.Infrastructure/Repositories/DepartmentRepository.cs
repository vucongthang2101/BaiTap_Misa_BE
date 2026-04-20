using Dapper;
using FresherMisa2026.Application.Extensions;
using FresherMisa2026.Application.Interfaces.Repositories;
using FresherMisa2026.Entities.Department;
using FresherMisa2026.Entities.Employee;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace FresherMisa2026.Infrastructure.Repositories
{
    /// <summary>
    /// Repository for Department entity
    /// </summary>
    /// Created By: dvhai (09/04/2026)
    public class DepartmentRepository : BaseRepository<Department>, IDepartmentRepository
    {
        public DepartmentRepository(IConfiguration configuration, IMemoryCache cache) : base(configuration, cache)
        {

        }

        /// <summary>
        /// Lấy department theo code
        /// </summary>
        public async Task<Department> GetDepartmentByCode(string code)
        {
            string query = SQLExtension.GetQuery("Department.GetByCode");
            var @param = new Dictionary<string, object>
            {
                {"@DepartmentCode", code }
            };
            return await _dbConnection.QueryFirstOrDefaultAsync<Department>(query, @param, commandType: CommandType.Text);
        }

        /// <summary>
        /// Lấy nhân viên theo mã phòng ban
        /// </summary>
        public async Task<IEnumerable<Employee>> GetEmployeesByDepartmentCode(string code)
        {
            string query = SQLExtension.GetQuery("Department.GetEmployeesByCode");
            var param = new Dictionary<string, object>
            {
                {"@DepartmentCode", code }
            };
            return await _dbConnection.QueryAsync<Employee>(query, param, commandType: CommandType.Text);
        }

        /// <summary>
        /// Đếm nhân viên trong phòng ban
        /// </summary>
        public async Task<int> GetEmployeeCountByDepartmentCode(string code)
        {
            string query = SQLExtension.GetQuery("Department.GetEmployeeCountByCode");
            var param = new Dictionary<string, object>
            {
                {"@DepartmentCode", code }
            };
            return await _dbConnection.ExecuteScalarAsync<int>(query, param, commandType: CommandType.Text);
        }
    }
}
