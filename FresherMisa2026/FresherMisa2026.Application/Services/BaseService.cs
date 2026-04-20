using FresherMisa2026.Application.Interfaces;
using FresherMisa2026.Application.Interfaces.Services;
using FresherMisa2026.Entities;
using FresherMisa2026.Entities.Enums;
using FresherMisa2026.Entities.Extensions;
using System.Reflection;

namespace FresherMisa2026.Application.Services
{
    /// <summary>
    /// Service dùng chung
    /// </summary>
    /// Created By: dvhai (09/04/2026)
    public class BaseService<TEntity> : IBaseService<TEntity> where TEntity : BaseModel
    {
        #region Declare
        protected readonly IBaseRepository<TEntity> _baseRepository;
        private readonly string _tableName;
        private const string SearchFieldSeparator = ";";
        #endregion

        #region Constructer
        public BaseService(IBaseRepository<TEntity> baseRepository)
        {
            _baseRepository = baseRepository;
            _tableName = typeof(TEntity).GetTableName().ToLowerInvariant();
        }
        #endregion

        #region Helpers
        protected static ServiceResponse CreateSuccessResponse(object? data = null) => new()
        {
            IsSuccess = true,
            Code = (int)ResponseCode.Success,
            Data = data
        };

        protected static ServiceResponse CreateErrorResponse(ResponseCode code, string devMessage, string? userMessage = null) => new()
        {
            IsSuccess = false,
            Code = (int)code,
            DevMessage = devMessage,
            Data = userMessage
        };
        #endregion

        #region Methods
        /// <summary>
        /// Lấy tất cả bản ghi
        /// </summary>
        public async Task<ServiceResponse> GetEntitiesAsync()
        {
            var entities = await _baseRepository.GetEntitiesAsync();
            return CreateSuccessResponse(entities.Cast<TEntity>().ToList());
        }

        /// <summary>
        /// Lấy bản ghi theo Id
        /// </summary>
        public async Task<ServiceResponse> GetEntityByIDAsync(Guid entityId)
        {
            if (entityId == Guid.Empty)
            {
                return CreateErrorResponse(ResponseCode.BadRequest, "Id không hợp lệ");
            }

            var entity = await _baseRepository.GetEntityByIDAsync(entityId);
            return entity != null 
                ? CreateSuccessResponse(entity) 
                : CreateErrorResponse(ResponseCode.NotFound, "Không tìm thấy bản ghi");
        }

        /// <summary>
        /// Xóa bản ghi
        /// </summary>
        public async Task<ServiceResponse> DeleteByIDAsync(Guid entityId)
        {
            if (entityId == Guid.Empty)
            {
                return CreateErrorResponse(ResponseCode.BadRequest, "Id không hợp lệ");
            }

            // Check xem có được xóa không
            bool canDelete = await ValidateBeforeDeleteAsync(entityId);
            if (!canDelete)
            {
                return CreateErrorResponse(ResponseCode.BadRequest, "Không thể xóa bản ghi này");
            }

            int rowAffects = await _baseRepository.DeleteAsync(entityId);
            
            if (rowAffects > 0)
            {
                return CreateSuccessResponse(rowAffects);
            }

            return CreateErrorResponse(ResponseCode.NotFound, "Không tìm thấy bản ghi để xóa");
        }

        /// <summary>
        /// Validate tất cả
        /// </summary>
        private List<ValidationError> Validate(TEntity entity)
        {
            var errors = new List<ValidationError>();
            var properties = entity.GetType().GetProperties();

            foreach (var property in properties)
            {
                // Kiểm tra attribute [IRequired]
                if (property.IsDefined(typeof(IRequired), false))
                {
                    var error = ValidateRequired(entity, property);
                    if (error != null)
                    {
                        errors.Add(error);
                    }
                }
            }

            // Validate custom
            var customErrors = ValidateCustom(entity);
            errors.AddRange(customErrors);

            return errors;
        }

        /// <summary>
        /// Validate bắt buộc nhập
        /// </summary>
        private ValidationError? ValidateRequired(TEntity entity, PropertyInfo propertyInfo)
        {
            var propertyName = propertyInfo.Name;
            var propertyValue = propertyInfo.GetValue(entity);
            var propertyDisplayName = typeof(TEntity).GetColumnDisplayName(propertyName);

            if (propertyValue == null || string.IsNullOrEmpty(propertyValue.ToString()))
            {
                return new ValidationError(propertyName, $"Trường {propertyDisplayName} bắt buộc nhập");
            }

            return null;
        }

        /// <summary>
        /// Validate tùy chỉnh - override ở service con
        /// </summary>
        protected virtual List<ValidationError> ValidateCustom(TEntity entity)
        {
            return new List<ValidationError>();
        }


        /// <summary>
        /// Thêm mới
        /// </summary>
        public async Task<ServiceResponse> InsertAsync(TEntity entity)
        {
            entity.State = ModelSate.Add;

            // Validate required + custom
            var errors = Validate(entity);
            if (errors.Count > 0)
            {
                return CreateErrorResponse(
                    ResponseCode.BadRequest, 
                    "Validate thất bại", 
                    string.Join("; ", errors.Select(e => e.Message))
                );
            }

            // Validate async (check trùng mã,...)
            var asyncErrors = await ValidateBusinessRulesAsync(entity);
            if (asyncErrors.Count > 0)
            {
                return CreateErrorResponse(
                    ResponseCode.BadRequest,
                    "Validate thất bại",
                    string.Join("; ", asyncErrors.Select(e => e.Message))
                );
            }

            var result = await _baseRepository.InsertAsync(entity);
            return CreateSuccessResponse(result);
        }

        /// <summary>
        /// Cập nhật bản ghi
        /// </summary>
        public async Task<ServiceResponse> UpdateAsync(Guid entityId, TEntity entity)
        {
            if (entityId == Guid.Empty)
            {
                return CreateErrorResponse(ResponseCode.BadRequest, "Id không hợp lệ");
            }

            entity.State = ModelSate.Update;

            var errors = Validate(entity);
            if (errors.Count > 0)
            {
                return CreateErrorResponse(
                    ResponseCode.BadRequest,
                    "Validate thất bại",
                    string.Join("; ", errors.Select(e => e.Message))
                );
            }

            var asyncErrors = await ValidateBusinessRulesAsync(entity);
            if (asyncErrors.Count > 0)
            {
                return CreateErrorResponse(
                    ResponseCode.BadRequest,
                    "Validate thất bại",
                    string.Join("; ", asyncErrors.Select(e => e.Message))
                );
            }

            int rowAffects = await _baseRepository.UpdateAsync(entityId, entity);
            if (rowAffects > 0)
            {
                return CreateSuccessResponse(rowAffects);
            }
            return CreateErrorResponse(ResponseCode.NotFound, "Không tìm thấy bản ghi để cập nhật");
        }

        /// <summary>
        /// Lấy danh sách có phân trang
        /// </summary>
        public async Task<ServiceResponse> GetFilterPagingAsync(PagingRequest pagingRequest)
        {
            var fields = string.IsNullOrEmpty(pagingRequest.SearchFields)
                ? new List<string>()
                : pagingRequest.SearchFields.Split(SearchFieldSeparator, StringSplitOptions.RemoveEmptyEntries).ToList();

            var (total, data) = await _baseRepository.GetFilterPagingAsync(
                pagingRequest.PageSize, 
                pagingRequest.PageIndex, 
                pagingRequest.Search,
                fields, 
                pagingRequest.Sort
            );

            var response = new PagingResponse<TEntity>
            {
                Total = total,
                PageSize = pagingRequest.PageSize,
                PageIndex = pagingRequest.PageIndex,
                Data = data.ToList()
            };

            return CreateSuccessResponse(response);
        }
        #endregion

        #region Virtual methods
        protected virtual Task<bool> ValidateBeforeDeleteAsync(Guid entityId)
        {
            return Task.FromResult(true);
        }

        /// <summary>
        /// Validate async - override để check trùng mã
        /// </summary>
        protected virtual Task<List<ValidationError>> ValidateBusinessRulesAsync(TEntity entity)
        {
            return Task.FromResult(new List<ValidationError>());
        }
        #endregion
    }

    public record ValidationError(string Field, string Message);
}
