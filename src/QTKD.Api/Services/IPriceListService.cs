namespace QTKD.Api.Services;

using QTKD.Api.Dtos;

public interface IPriceListService
{
    Task<List<PriceListDto>> GetAllPriceListsAsync();
    Task<PriceListDto?> GetPriceListByIdAsync(int id);
    Task<ServiceResult<PriceListDto>> CreatePriceListAsync(CreatePriceListRequest request);
    Task<ServiceResult<List<PriceItemDto>>> GetPriceItemsAsync(int priceListId);
    Task<ServiceResult<PriceItemDto>> AddPriceItemAsync(int priceListId, AddPriceItemRequest request);
}
