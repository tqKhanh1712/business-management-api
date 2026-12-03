namespace QTKD.Api.Services;

using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Dtos;
using QTKD.Api.Entities;

public class PriceListService : IPriceListService
{
    private readonly QtkdDbContext _db;

    public PriceListService(QtkdDbContext db)
    {
        _db = db;
    }

    public async Task<List<PriceListDto>> GetAllPriceListsAsync()
    {
        return await _db.PriceLists
            .AsNoTracking()
            .Include(p => p.Items)
            .OrderBy(p => p.Id)
            .Select(p => MapToDto(p))
            .ToListAsync();
    }

    public async Task<PriceListDto?> GetPriceListByIdAsync(int id)
    {
        var priceList = await _db.PriceLists
            .AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == id);

        return priceList is null ? null : MapToDto(priceList);
    }

    public async Task<ServiceResult<PriceListDto>> CreatePriceListAsync(CreatePriceListRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<PriceListDto>.Fail(400, "VALIDATION_ERROR", "PriceList Name is required.");
        }

        if (request.Name.Trim().Length > 200)
        {
            return ServiceResult<PriceListDto>.Fail(400, "VALIDATION_ERROR", "PriceList Name must not exceed 200 characters.");
        }

        var priceList = new PriceList
        {
            Name = request.Name.Trim(),
            EffectiveDate = request.EffectiveDate
        };

        _db.PriceLists.Add(priceList);
        await _db.SaveChangesAsync();

        return ServiceResult<PriceListDto>.Created(MapToDto(priceList));
    }

    public async Task<ServiceResult<List<PriceItemDto>>> GetPriceItemsAsync(int priceListId)
    {
        var exists = await _db.PriceLists.AnyAsync(p => p.Id == priceListId);
        if (!exists)
        {
            return ServiceResult<List<PriceItemDto>>.Fail(404, "PRICELIST_NOT_FOUND", $"PriceList {priceListId} was not found.");
        }

        var items = await _db.PriceItems
            .AsNoTracking()
            .Where(i => i.PriceListId == priceListId)
            .OrderBy(i => i.ServiceCode)
            .Select(i => new PriceItemDto(i.PriceListId, i.ServiceCode, i.UnitPrice))
            .ToListAsync();

        return ServiceResult<List<PriceItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<PriceItemDto>> AddPriceItemAsync(int priceListId, AddPriceItemRequest request)
    {
        var priceListExists = await _db.PriceLists.AnyAsync(p => p.Id == priceListId);
        if (!priceListExists)
        {
            return ServiceResult<PriceItemDto>.Fail(404, "PRICELIST_NOT_FOUND", $"PriceList {priceListId} was not found.");
        }

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(request.ServiceCode))
        {
            errors.Add("ServiceCode is required.");
        }
        else if (request.ServiceCode.Trim().Length > 50)
        {
            errors.Add("ServiceCode must not exceed 50 characters.");
        }

        if (request.UnitPrice <= 0)
        {
            errors.Add("UnitPrice must be greater than 0.");
        }

        if (errors.Count > 0)
        {
            return ServiceResult<PriceItemDto>.Fail(400, "VALIDATION_ERROR", "Invalid price item data.", errors);
        }

        var normalizedCode = request.ServiceCode.Trim().ToUpperInvariant();
        var duplicate = await _db.PriceItems.AnyAsync(i => i.PriceListId == priceListId && i.ServiceCode == normalizedCode);
        if (duplicate)
        {
            return ServiceResult<PriceItemDto>.Fail(409, "DUPLICATE_SERVICE_CODE", $"ServiceCode '{normalizedCode}' already exists in PriceList {priceListId}.");
        }

        var item = new PriceItem
        {
            PriceListId = priceListId,
            ServiceCode = normalizedCode,
            UnitPrice = request.UnitPrice
        };

        _db.PriceItems.Add(item);
        await _db.SaveChangesAsync();

        return ServiceResult<PriceItemDto>.Created(new PriceItemDto(item.PriceListId, item.ServiceCode, item.UnitPrice));
    }

    private static PriceListDto MapToDto(PriceList p) => new(
        p.Id,
        p.Name,
        p.EffectiveDate,
        p.Items.OrderBy(i => i.ServiceCode)
            .Select(i => new PriceItemDto(i.PriceListId, i.ServiceCode, i.UnitPrice))
            .ToList()
    );
}
