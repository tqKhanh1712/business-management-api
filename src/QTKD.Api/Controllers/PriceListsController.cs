namespace QTKD.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Dtos;
using QTKD.Api.Services;

[ApiController]
[Route("api/pricelists")]
public class PriceListsController : QtkdControllerBase
{
    private readonly IPriceListService _priceListService;

    public PriceListsController(IPriceListService priceListService)
    {
        _priceListService = priceListService;
    }

    /// <summary>
    /// Lấy danh sách tất cả bảng giá kèm các hạng mục giá
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<PriceListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PriceListDto>>> GetAll()
    {
        var priceLists = await _priceListService.GetAllPriceListsAsync();
        return Ok(priceLists);
    }

    /// <summary>
    /// Lấy chi tiết bảng giá theo Id
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PriceListDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceListDto>> GetById(int id)
    {
        var priceList = await _priceListService.GetPriceListByIdAsync(id);
        if (priceList is null)
        {
            return NotFound(new ApiErrorResponse("PRICELIST_NOT_FOUND", $"PriceList {id} was not found."));
        }
        return Ok(priceList);
    }

    /// <summary>
    /// Tạo mới bảng giá
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PriceListDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PriceListDto>> Create([FromBody] CreatePriceListRequest request)
    {
        var result = await _priceListService.CreatePriceListAsync(request);
        var location = result.IsSuccess ? $"/api/pricelists/{result.Data!.Id}" : null;
        return FromServiceResult(result, location);
    }

    /// <summary>
    /// Xem danh sách đơn giá (PriceItem) thuộc một bảng giá
    /// </summary>
    [HttpGet("{id:int}/items")]
    [ProducesResponseType(typeof(List<PriceItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PriceItemDto>>> GetItems(int id)
    {
        var result = await _priceListService.GetPriceItemsAsync(id);
        return FromServiceResult(result);
    }

    /// <summary>
    /// Thêm mới đơn giá (PriceItem) vào bảng giá
    /// </summary>
    [HttpPost("{id:int}/items")]
    [ProducesResponseType(typeof(PriceItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PriceItemDto>> AddItem(int id, [FromBody] AddPriceItemRequest request)
    {
        var result = await _priceListService.AddPriceItemAsync(id, request);
        var location = result.IsSuccess ? $"/api/pricelists/{id}/items" : null;
        return FromServiceResult(result, location);
    }
}
