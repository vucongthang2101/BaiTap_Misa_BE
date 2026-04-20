using Dapper;
using FresherMisa2026.Application.Interfaces;
using FresherMisa2026.Entities;
using FresherMisa2026.Entities.Department;
using FresherMisa2026.Entities.Extensions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FresherMisa2026.Infrastructure.Repositories
{
    /// <summary>
    /// Base repository - có cache và connection pooling (Task 3.1)
    /// </summary>
    /// Created By: dvhai (09/04/2026)
    public class BaseRepository<TEntity> : IBaseRepository<TEntity>, IDisposable where TEntity : BaseModel
    {
        //Properties
        protected readonly string _connectionString;
        protected readonly IConfiguration _configuration;
        protected IDbConnection _dbConnection = null;
        protected string _tableName;
        public Type _modelType = null;
        private readonly IMemoryCache _cache;
        private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

        //Constructor  
        public BaseRepository(IConfiguration configuration, IMemoryCache cache)
        {
            _configuration = configuration;
            _connectionString = _configuration.GetConnectionString("DefaultConnection")!;
            _dbConnection = new MySqlConnection(_connectionString);
            _modelType = typeof(TEntity);
            _tableName = _modelType.GetTableName();
            _cache = cache;
        }

        #region Cache Helpers
        // Task 3.1: Caching strategy
        // Dùng IMemoryCache vì đây là single-server app, không cần cache phân tán
        // Nếu sau này scale ra nhiều server thì nên đổi sang IDistributedCache (Redis)
        // Cache 5 phút: đủ ngắn để data không bị stale quá lâu, đủ dài để giảm query DB
        private string GetCacheKey(string suffix = "") => $"{_tableName}_{suffix}";

        // Khi có thay đổi data (Insert/Update/Delete) thì xóa cache GetAll
        // Cache GetByID sẽ tự hết hạn sau 5 phút (không xóa hết được vì IMemoryCache không hỗ trợ xóa theo pattern)
        private void InvalidateCache()
        {
            _cache.Remove(GetCacheKey("all"));
        }
        #endregion

        /// <summary>
        /// Dispose connection
        /// </summary>
        /// Created By: dvhai (09/04/2026)
        public void Dispose()
        {
            if (_dbConnection != null && _dbConnection.State == ConnectionState.Open)
            {
                _dbConnection.Close();
                _dbConnection.Dispose();
            }
        }

        /// <summary>
        /// Mở kết nối database
        /// </summary>
        private async Task OpenConnectionAsync()
        {
            if (_dbConnection.State != ConnectionState.Open)
            {
                if (_dbConnection is MySqlConnection mySqlConnection)
                {
                    await mySqlConnection.OpenAsync();
                }
                else
                {
                    _dbConnection.Open();
                }
            }
        }

        #region Method Get
        /// <summary>
        /// Task 3.1: Lấy tất cả - có cache 5 phút
        /// </summary>
        public async Task<IEnumerable<BaseModel>> GetEntitiesAsync()
        {
            string cacheKey = GetCacheKey("all");

            // Kiểm tra cache trước
            if (_cache.TryGetValue(cacheKey, out IEnumerable<TEntity> cachedEntities))
            {
                return cachedEntities.Cast<BaseModel>();
            }

            var entities = await GetEntitiesUsingCommandTextAsync();

            // Lưu cache
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(CacheDuration);

            _cache.Set(cacheKey, entities, cacheOptions);

            return entities;
        }

        /// <summary>
        /// Lấy tất cả bằng SQL
        /// </summary>
        private async Task<IEnumerable<TEntity>> GetEntitiesUsingCommandTextAsync()
        {
            var query = new StringBuilder($"select * from {_tableName}");
            int whereCount = 0;

            if (_modelType.GetHasDeletedColumn())
            {
                whereCount++;
                query.Append($" where IsDeleted = FALSE");
            }

            var entities = await _dbConnection.QueryAsync<TEntity>(query.ToString(), commandType: CommandType.Text);

            return entities.ToList();
        }

        /// <summary>
        /// Task 3.1: Lấy theo id - có cache 5 phút
        /// </summary>
        public async Task<TEntity> GetEntityByIDAsync(Guid entityId)
        {
            string cacheKey = GetCacheKey($"id_{entityId}");

            // Kiểm tra cache trước
            if (_cache.TryGetValue(cacheKey, out TEntity cachedEntity))
            {
                return cachedEntity;
            }

            var entity = await GetEntitieByIdUsingCommandTextAsync(entityId.ToString());

            // Lưu cache
            if (entity != null)
            {
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(CacheDuration);

                _cache.Set(cacheKey, entity, cacheOptions);
            }

            return entity;
        }

        /// <summary>
        /// Lấy theo id bằng SQL
        /// </summary>
        private async Task<TEntity> GetEntitieByIdUsingCommandTextAsync(string id)
        {
            var query = new StringBuilder($"select * from {_tableName} where ");
            var conditions = new List<string>();

            var primaryKey = _modelType.GetKeyName();

            if (primaryKey != null)
            {
                conditions.Add($"{primaryKey} = @Id");
            }

            if (_modelType.GetHasDeletedColumn())
            {
                conditions.Add("IsDeleted = FALSE");
            }

            query.Append(string.Join(" AND ", conditions));

            var entities = await _dbConnection.QueryFirstOrDefaultAsync<TEntity>(query.ToString(), new { Id = id }, commandType: CommandType.Text);

            return entities;
        }

        /// <summary>
        /// Xóa bản ghi
        /// </summary>
        public async Task<int> DeleteAsync(Guid entityId)
        {
            var rowAffects = 0;
            await OpenConnectionAsync();

            using (var transaction = _dbConnection.BeginTransaction())
            {
                try
                {
                    //1. Lấy tên của khóa chính
                    var keyName = _modelType.GetKeyName();

                    var dynamicParams = new DynamicParameters();
                    dynamicParams.Add($"@v_{keyName}", entityId);

                    rowAffects = await _dbConnection.ExecuteAsync($"Proc_Delete{_tableName}ById", param: dynamicParams, transaction: transaction, commandType: CommandType.StoredProcedure);

                    transaction.Commit();

                    // Task 3.1: Clear cache sau khi xóa
                    InvalidateCache();
                    _cache.Remove(GetCacheKey($"id_{entityId}"));
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            //4. Trả về số bản ghi bị ảnh hưởng
            return rowAffects;
        }


        /// <summary>
        /// Thêm mới
        /// </summary>
        public async Task<int> InsertAsync(TEntity entity)
        {
            var rowAffects = 0;
            await OpenConnectionAsync();
            
            using (var transaction = _dbConnection.BeginTransaction())
            {
                try
                {
                    var parameters = MappingDbType(entity);

                    rowAffects = await _dbConnection.ExecuteAsync($"Proc_Insert{_tableName}", param: parameters, transaction: transaction, commandType: CommandType.StoredProcedure);

                    transaction.Commit();

                    // Task 3.1: Clear cache sau khi insert
                    InvalidateCache();
                }
                catch (MySqlException ex) when (ex.Number == 1062)
                {
                    // Task 3.2: Xử lý race condition - duplicate key từ DB
                    transaction.Rollback();
                    throw new InvalidOperationException($"Mã đã tồn tại trong hệ thống", ex);
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            //3.Trả về số bản ghi thêm mới
            return rowAffects;
        }

        /// <summary>
        /// Cập nhật
        /// </summary>
        public async Task<int> UpdateAsync(Guid entityId, TEntity entity)
        {
            var rowAffects = 0;
            await OpenConnectionAsync();
            
            using (var transaction = _dbConnection.BeginTransaction())
            {
                try
                {
                    var parameters = MappingDbType(entity);

                    var keyName = _modelType.GetKeyName();
                    entity.GetType().GetProperty(keyName).SetValue(entity, entityId);

                    rowAffects = await _dbConnection.ExecuteAsync($"Proc_Update{_tableName}", param: parameters, transaction: transaction, commandType: CommandType.StoredProcedure);

                    transaction.Commit();

                    // Task 3.1: Clear cache sau khi update
                    InvalidateCache();
                    _cache.Remove(GetCacheKey($"id_{entityId}"));
                }
                catch (MySqlException ex) when (ex.Number == 1062)
                {
                    // Task 3.2: Race condition - duplicate key
                    transaction.Rollback();
                    throw new InvalidOperationException($"Mã đã tồn tại trong hệ thống", ex);
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            //Trả về
            return rowAffects;
        }

        /// <summary>
        /// Paging
        /// </summary>
        public async Task<(long Total,
            IEnumerable<TEntity> Data)> GetFilterPagingAsync(
            int pageSize,
            int pageIndex,
            string search,
            List<string> searchFields,
            string sort)
        {
            long total = 0;
            var data = Enumerable.Empty<TEntity>();

            await OpenConnectionAsync();

            string store = string.Format("Proc_{0}_FilterPaging", _tableName);
            var parameters = new DynamicParameters();
            parameters.Add("@v_pageIndex", pageIndex);
            parameters.Add("@v_pageSize", pageSize);
            parameters.Add("@v_search", search);
            parameters.Add("@v_sort", sort);
            parameters.Add("@v_searchFields", JsonSerializer.Serialize(searchFields));

            using var reader = await _dbConnection.QueryMultipleAsync(
                new CommandDefinition(store, parameters, commandType: CommandType.StoredProcedure));

            data = (await reader.ReadAsync<TEntity>()).ToList();
            total = await reader.ReadFirstAsync<long>();

            return (total, data);
        }

        /// <summary>
        /// Map properties sang DynamicParameters
        /// </summary>
            private DynamicParameters MappingDbType(TEntity entity)
        {
            var parameters = new DynamicParameters();

            var properties = entity.GetType().GetProperties();

            foreach (var property in properties)
            {
                var propertyName = property.Name;
                var propertyValue = property.GetValue(entity);
                var propertyType = property.PropertyType;

                if (propertyType == typeof(Guid) || propertyType == typeof(Guid?))
                    parameters.Add($"@v_{propertyName}", propertyValue, DbType.String);
                else
                    parameters.Add($"@v_{propertyName}", propertyValue);
            }

            return parameters;
        }

        #endregion
    }
}
