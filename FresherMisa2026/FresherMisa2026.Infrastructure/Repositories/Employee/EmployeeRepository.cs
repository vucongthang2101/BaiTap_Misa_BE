using Dapper;
using FresherMisa2026.Application.Extensions;
using FresherMisa2026.Application.Interfaces.Repositories;
using FresherMisa2026.Entities.Employee;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace FresherMisa2026.Infrastructure.Repositories
{
    public class EmployeeRepository : BaseRepository<Employee>, IEmployeeRepository
    {
        public EmployeeRepository(IConfiguration configuration, IMemoryCache cache) : base(configuration, cache)
        {
        }

        public async Task<Employee> GetEmployeeByCode(string code)
        {
            string query = SQLExtension.GetQuery("Employee.GetByCode");
            var param = new Dictionary<string, object>
            {
                {"@EmployeeCode", code }
            };
            return await _dbConnection.QueryFirstOrDefaultAsync<Employee>(query, param, commandType: CommandType.Text);
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByDepartmentId(Guid departmentId)
        {
            string query = SQLExtension.GetQuery("Employee.GetByDepartmentId");
            var param = new Dictionary<string, object>
            {
                {"@DepartmentID", departmentId }
            };
            return await _dbConnection.QueryAsync<Employee>(query, param, commandType: CommandType.Text);
        }

        public async Task<IEnumerable<Employee>> GetEmployeesByPositionId(Guid positionId)
        {
            string query = SQLExtension.GetQuery("Employee.GetByPositionId");
            var param = new Dictionary<string, object>
            {
                {"@PositionID", positionId }
            };
            return await _dbConnection.QueryAsync<Employee>(query, param, commandType: CommandType.Text);
        }

        // Task 2.1: Check trùng mã
        public async Task<bool> CheckDuplicateCode(string code, Guid? excludeId = null)
        {
            string query;
            object param;

            if (excludeId.HasValue)
            {
                query = "SELECT COUNT(1) FROM Employee WHERE EmployeeCode = @Code AND EmployeeID <> @ExcludeId";
                param = new { Code = code, ExcludeId = excludeId.Value.ToString() };
            }
            else
            {
                query = "SELECT COUNT(1) FROM Employee WHERE EmployeeCode = @Code";
                param = new { Code = code };
            }

            var count = await _dbConnection.ExecuteScalarAsync<int>(query, param, commandType: CommandType.Text);
            return count > 0;
        }

        // Task 2.2 + Task 3.3: Lọc nhân viên + phân trang
        public async Task<(long Total, IEnumerable<Employee> Data)> FilterEmployeesAsync(EmployeeFilterRequest filter)
        {
            var whereClause = new StringBuilder("WHERE 1=1");
            var parameters = new DynamicParameters();

            // Phòng ban
            if (filter.DepartmentId.HasValue)
            {
                whereClause.Append(" AND DepartmentID = @DepartmentId");
                parameters.Add("@DepartmentId", filter.DepartmentId.Value.ToString(), DbType.String);
            }

            // Vị trí
            if (filter.PositionId.HasValue)
            {
                whereClause.Append(" AND PositionID = @PositionId");
                parameters.Add("@PositionId", filter.PositionId.Value.ToString(), DbType.String);
            }

            // Lương từ
            if (filter.SalaryFrom.HasValue)
            {
                whereClause.Append(" AND Salary >= @SalaryFrom");
                parameters.Add("@SalaryFrom", filter.SalaryFrom.Value);
            }

            // Lương đến
            if (filter.SalaryTo.HasValue)
            {
                whereClause.Append(" AND Salary <= @SalaryTo");
                parameters.Add("@SalaryTo", filter.SalaryTo.Value);
            }

            // Giới tính
            if (filter.Gender.HasValue)
            {
                whereClause.Append(" AND Gender = @Gender");
                parameters.Add("@Gender", filter.Gender.Value);
            }

            if (filter.HireDateFrom.HasValue)
            {
                whereClause.Append(" AND CreatedDate >= @HireDateFrom");
                parameters.Add("@HireDateFrom", filter.HireDateFrom.Value);
            }

            if (filter.HireDateTo.HasValue)
            {
                whereClause.Append(" AND CreatedDate <= @HireDateTo");
                parameters.Add("@HireDateTo", filter.HireDateTo.Value);
            }

            int offset = (filter.PageIndex - 1) * filter.PageSize;

            // Query data
            string dataQuery = $"SELECT * FROM Employee {whereClause} ORDER BY CreatedDate DESC LIMIT @Offset, @PageSize";
            parameters.Add("@Offset", offset);
            parameters.Add("@PageSize", filter.PageSize);

            // Count
            string countQuery = $"SELECT COUNT(*) FROM Employee {whereClause}";
            var countParameters = new DynamicParameters();
            if (filter.DepartmentId.HasValue)
                countParameters.Add("@DepartmentId", filter.DepartmentId.Value.ToString(), DbType.String);
            if (filter.PositionId.HasValue)
                countParameters.Add("@PositionId", filter.PositionId.Value.ToString(), DbType.String);
            if (filter.SalaryFrom.HasValue)
                countParameters.Add("@SalaryFrom", filter.SalaryFrom.Value);
            if (filter.SalaryTo.HasValue)
                countParameters.Add("@SalaryTo", filter.SalaryTo.Value);
            if (filter.Gender.HasValue)
                countParameters.Add("@Gender", filter.Gender.Value);
            if (filter.HireDateFrom.HasValue)
                countParameters.Add("@HireDateFrom", filter.HireDateFrom.Value);
            if (filter.HireDateTo.HasValue)
                countParameters.Add("@HireDateTo", filter.HireDateTo.Value);

            var data = await _dbConnection.QueryAsync<Employee>(dataQuery, parameters, commandType: CommandType.Text);
            var total = await _dbConnection.ExecuteScalarAsync<long>(countQuery, countParameters, commandType: CommandType.Text);

            return (total, data);
        }
    }
}