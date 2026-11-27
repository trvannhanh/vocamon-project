using Microsoft.Extensions.Logging;
using WordSoul.Application.DTOs.Common;
using WordSoul.Application.DTOs.Item;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Domain.Entities;

namespace WordSoul.Application.Services
{
    /// <summary>
    /// Cung cấp các chức năng xử lý Item như tạo mới, cập nhật, xoá và truy vấn dữ liệu Item.
    /// </summary>
    public class ItemService : IItemService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<ItemService> _logger;

        /// <summary>
        /// Khởi tạo <see cref="ItemService"/> với UnitOfWork và Logger.
        /// </summary>
        /// <param name="uow">Đối tượng UnitOfWork cho phép thao tác repository và commit transaction.</param>
        /// <param name="logger">Logger phục vụ ghi log.</param>
        public ItemService(IUnitOfWork uow, ILogger<ItemService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

        // ---------------------------------------------------------------------
        // READ
        // ---------------------------------------------------------------------

        public async Task<List<ItemDto>> GetAllItemsAsync(CancellationToken ct = default)
        {
            var items = await _uow.Item.GetItemAsync(ct);
            return items.Select(i => new ItemDto
            {
                Id = i.Id,
                Name = i.Name,
                Description = i.Description,
                ImageUrl = i.ImageUrl,
                Type = i.Type.ToString()
            }).ToList();
        }

        public async Task<ItemDto?> GetItemByIdAsync(int id, CancellationToken ct = default)
        {
            var item = await _uow.Item.GetItemByIdAsync(id, ct);
            if (item == null) return null;
            return new ItemDto
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                ImageUrl = item.ImageUrl,
                Type = item.Type.ToString()
            };
        }

        // ---------------------------------------------------------------------
        // CREATE
        // ---------------------------------------------------------------------

        /// <summary>
        /// Tạo mới một Item và lưu vào cơ sở dữ liệu thông qua UnitOfWork.
        /// </summary>
        /// <param name="createItemDto">Thông tin dùng để tạo Item.</param>
        /// <param name="imageUrl">Đường dẫn ảnh của Item, có thể null.</param>
        /// <param name="ct">Token hỗ trợ huỷ thao tác bất đồng bộ.</param>
        /// <returns>
        /// Trả về <see cref="ItemDto"/> chứa thông tin Item vừa tạo.
        /// </returns>
        /// <exception cref="ArgumentException">
        /// Ném ra khi Name không hợp lệ hoặc thiếu.
        /// </exception>
        /// <exception cref="Exception">
        /// Ném ra khi xảy ra lỗi trong quá trình tạo Item.
        /// </exception>
        public async Task<ItemDto> CreateItemAsync(
            CreateItemDto createItemDto,
            string? imageUrl,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(createItemDto.Name))
                throw new ArgumentException("Name is required.", nameof(createItemDto.Name));

            try
            {
                _logger.LogInformation("Creating item: {Name}", createItemDto.Name);

                var item = new Item
                {
                    Name = createItemDto.Name,
                    Description = createItemDto.Description,
                    ImageUrl = imageUrl,
                    Type = createItemDto.Type
                };

                await _uow.Item.CreateItemAsync(item, ct);

                await _uow.SaveChangesAsync(ct);

                _logger.LogInformation("Successfully created item {Name}", item.Name);

                return new ItemDto
                {
                    Id = item.Id,
                    Name = item.Name,
                    Description = item.Description,
                    ImageUrl = item.ImageUrl,
                    Type = item.Type.ToString()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating item: {Name}", createItemDto.Name);
                throw new Exception($"Error creating item: {ex.Message}", ex);
            }
        }

        // ---------------------------------------------------------------------
        // UPDATE
        // ---------------------------------------------------------------------

        public async Task<ItemDto> UpdateItemAsync(int id, UpdateItemDto dto, string? imageUrl, CancellationToken ct = default)
        {
            var item = await _uow.Item.GetItemByIdAsync(id, ct)
                ?? throw new KeyNotFoundException($"Item {id} not found.");

            item.Name = dto.Name;
            item.Description = dto.Description;
            item.Type = dto.Type;
            if (imageUrl != null)
                item.ImageUrl = imageUrl;

            await _uow.Item.UpdateItemAsync(item, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Updated item {Id} — {Name}", item.Id, item.Name);

            return new ItemDto
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                ImageUrl = item.ImageUrl,
                Type = item.Type.ToString()
            };
        }

        // ---------------------------------------------------------------------
        // DELETE
        // ---------------------------------------------------------------------

        public async Task DeleteItemAsync(int id, CancellationToken ct = default)
        {
            var item = await _uow.Item.GetItemByIdAsync(id, ct)
                ?? throw new KeyNotFoundException($"Item {id} not found.");

            await _uow.Item.DeleteItemAsync(id, ct);
            await _uow.SaveChangesAsync(ct);

            _logger.LogInformation("Deleted item {Id} — {Name}", id, item.Name);
        }

        public async Task<BulkOperationResultDto<ItemDto>> CreateItemsBulkAsync(
            BulkCreateItemsRequestDto request,
            CancellationToken ct = default)
        {
            var result = new BulkOperationResultDto<ItemDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Items.Count
            };

            if (request.Items.Count == 0)
                return result;

            var existingItems = await _uow.Item.GetItemAsync(ct);
            var existingNames = existingItems
                .Select(i => i.Name.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var batchNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var validEntities = new List<Item>();

            for (var index = 0; index < request.Items.Count; index++)
            {
                var entry = request.Items[index];
                var name = entry.Name?.Trim() ?? string.Empty;

                if (string.IsNullOrWhiteSpace(name))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, ErrorCode = "ITEM_NAME_REQUIRED", Message = "Item name is required." });
                    continue;
                }

                if (!Enum.IsDefined(entry.Type))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = name, ErrorCode = "INVALID_ITEM_TYPE", Message = $"Invalid ItemType '{entry.Type}'." });
                    continue;
                }

                if (!batchNames.Add(name))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = name, ErrorCode = "DUPLICATE_IN_BATCH", Message = $"Duplicate item name '{name}' in batch." });
                    continue;
                }

                if (existingNames.Contains(name))
                {
                    if (request.SkipExistingNames)
                    {
                        result.SkippedCount++;
                        continue;
                    }
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = name, ErrorCode = "ITEM_ALREADY_EXISTS", Message = $"Item '{name}' already exists." });
                    continue;
                }

                validEntities.Add(new Item
                {
                    Name = name,
                    Description = entry.Description?.Trim() ?? string.Empty,
                    Type = entry.Type,
                    ImageUrl = entry.ImageUrl?.Trim()
                });
            }

            result.FailedCount = result.Errors.Count;
            if (request.DryRun || result.Errors.Count > 0 || validEntities.Count == 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.CreatedItems = validEntities.Select(MapToDto).ToList();
                    result.SucceededCount = result.CreatedItems.Count;
                }
                return result;
            }

            foreach (var entity in validEntities)
                await _uow.Item.CreateItemAsync(entity, ct);
            await _uow.SaveChangesAsync(ct);

            result.CreatedItems = validEntities.Select(MapToDto).ToList();
            result.SucceededCount = result.CreatedItems.Count;
            return result;
        }

        public async Task<BulkOperationResultDto<ItemDto>> UpdateItemsBulkAsync(
            BulkUpdateItemsRequestDto request,
            CancellationToken ct = default)
        {
            var result = new BulkOperationResultDto<ItemDto>
            {
                DryRun = request.DryRun,
                TotalSubmitted = request.Items.Count
            };

            var toUpdate = new List<Item>();
            for (var index = 0; index < request.Items.Count; index++)
            {
                var entry = request.Items[index];
                if (entry.Id is null or <= 0)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = entry.Name, ErrorCode = "ITEM_ID_REQUIRED", Message = "Valid Item Id is required for bulk update." });
                    continue;
                }

                var existing = await _uow.Item.GetItemByIdAsync(entry.Id.Value, ct);
                if (existing == null)
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = entry.Id.Value.ToString(), ErrorCode = "ITEM_NOT_FOUND", Message = $"Item ID {entry.Id.Value} not found." });
                    continue;
                }

                if (string.IsNullOrWhiteSpace(entry.Name))
                {
                    result.Errors.Add(new BulkOperationRowErrorDto { RowIndex = index, Key = entry.Id.Value.ToString(), ErrorCode = "ITEM_NAME_REQUIRED", Message = "Item name is required." });
                    continue;
                }

                existing.Name = entry.Name.Trim();
                existing.Description = entry.Description?.Trim() ?? string.Empty;
                existing.Type = entry.Type;
                if (entry.ImageUrl != null)
                    existing.ImageUrl = entry.ImageUrl.Trim();
                toUpdate.Add(existing);
            }

            result.FailedCount = result.Errors.Count;
            if (request.DryRun || result.Errors.Count > 0 || toUpdate.Count == 0)
            {
                if (request.DryRun && result.Errors.Count == 0)
                {
                    result.UpdatedItems = toUpdate.Select(MapToDto).ToList();
                    result.SucceededCount = result.UpdatedItems.Count;
                }
                return result;
            }

            foreach (var entity in toUpdate)
                await _uow.Item.UpdateItemAsync(entity, ct);
            await _uow.SaveChangesAsync(ct);

            result.UpdatedItems = toUpdate.Select(MapToDto).ToList();
            result.SucceededCount = result.UpdatedItems.Count;
            return result;
        }

        private static ItemDto MapToDto(Item item) => new()
        {
            Id = item.Id,
            Name = item.Name,
            Description = item.Description,
            ImageUrl = item.ImageUrl,
            Type = item.Type.ToString()
        };
    }
}
